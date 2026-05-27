# MetricsHub

## Design Decisions

### Unified Event Model

- **Nullable fields represent "not applicable", not "missing"** — `Severity` is null for Pulse events because Pulse has no severity concept, not because the value was omitted by mistake. `RawMetrics` is null for Sentry for the same reason. Consumers can rely on this distinction.
- **`RawMetrics` is stored as `jsonb`** — the Pulse `metrics` object has a fixed shape today but may grow new fields. Storing it as a schema-less JSON blob lets future metrics keys pass through without a migration.
- **`CorrelationId` has no FK constraint** — Sentry alerts can arrive before the corresponding Pulse event has been ingested. Enforcing a FK would reject valid events; instead, the query layer resolves the link at read time and returns `null` for the `correlatedEvent` if the Pulse event is not yet present.
- **`Severity` is nullable** — Pulse emits health metrics, not alerts; it has no severity concept. A non-nullable `Severity` would require a sentinel value (e.g. `None`) that leaks a Sentry-specific concept into the shared model.

#### Field Mapping Summary

| Source Field            | Target Field    | Pulse | Sentry |
|-------------------------|-----------------|-------|--------|
| `pulse_id`              | `SourceEventId` | ✓     |        |
| `alert_id`              | `SourceEventId` |       | ✓      |
| `ts`                    | `OccurredAt`    | ✓     |        |
| `fired_at`              | `OccurredAt`    |       | ✓      |
| `node`                  | `ResourceName`  | ✓     |        |
| `resource.name`         | `ResourceName`  |       | ✓      |
| `region`                | `Region`        | ✓     |        |
| `resource.group`        | `Region`        |       | ✓      |
| `tags[0]`               | `Environment`   | ✓     |        |
| `resource.environment`  | `Environment`   |       | ✓      |
| `metrics` (object)      | `RawMetrics`    | ✓     | null   |
| `rule.severity`         | `Severity`      | null  | ✓      |
| `rule.name`             | `RuleName`      | null  | ✓      |
| `correlation_id`        | `CorrelationId` | null  | ✓      |

### Persistence

- **PostgreSQL 16** was chosen as the backing store because it is compose-friendly, supports `jsonb` natively, and is the database specified by the SDD. EF Core 8 + Npgsql provides full LINQ query translation and migration support without requiring raw SQL for day-to-day operations.
- **Idempotency via UNIQUE index + ON CONFLICT DO NOTHING** — a composite UNIQUE index on `(source_event_id, source)` guarantees that re-delivering the same webhook has no effect. The upsert uses one raw SQL statement (`INSERT ... ON CONFLICT DO NOTHING`) rather than a read-before-write, eliminating the TOCTOU race under concurrent delivery.
- **No FK constraint on `correlation_id`** — Sentry alerts can arrive before their correlated Pulse event has been ingested. A FK would reject valid out-of-order events. The link is resolved at query time via a batch lookup on `source_event_id`; if the Pulse event is not yet present, `correlatedEvent` is returned as `null`.
- **`RawMetrics` stored as `jsonb`** — the Pulse `metrics` object has a fixed schema today but may grow new fields. Storing the full object as `jsonb` lets future metric keys pass through without a schema migration, while still allowing Postgres-side JSON operators if needed later.

---

## Quick Start

```bash
# restore & build
dotnet restore
dotnet build

# run tests
dotnet test

# run the API (fill in later)
```

---

## Endpoints

### POST /webhooks/events

Ingests a webhook event from Pulse or Sentry, normalises it into the unified model, and persists it.

**Required header:** `X-Source: pulse` or `X-Source: sentry`

**Response codes:**

| Code                      | Meaning                                                                                           |
|---------------------------|---------------------------------------------------------------------------------------------------|
| 202 Accepted              | Event stored (or silently ignored as duplicate)                                                   |
| 400 Bad Request           | `X-Source` header missing, unknown value, or malformed JSON body                                  |
| 422 Unprocessable Entity  | Payload fails validation (missing required fields) — returns ProblemDetails with per-field errors |
| 429 Too Many Requests     | Rate limit exceeded (100 requests / minute)                                                       |
| 500 Internal Server Error | Unhandled exception — returns ProblemDetails                                                      |

**curl example (Pulse):**

```bash
curl -X POST http://localhost:5000/webhooks/events \
  -H "Content-Type: application/json" \
  -H "X-Source: pulse" \
  -d '{
    "pulse_id": "p-88a1c3e7",
    "ts": "2026-05-07T14:32:01.442Z",
    "node": "worker-us-east-07",
    "region": "us-east-1",
    "metrics": {
      "cpu_pct": 72.4,
      "mem_mb": 3021,
      "active_conns": 148,
      "status": "healthy"
    },
    "tags": ["production", "tier-1"]
  }'
```

### GET /api/events

Queries normalized events with optional filters and pagination.

**Query parameters:**

| Parameter  | Type                 | Default | Description                                        |
|------------|----------------------|---------|----------------------------------------------------|
| `from`     | ISO 8601 datetime    | —       | Filter events where `OccurredAt >= from`           |
| `to`       | ISO 8601 datetime    | —       | Filter events where `OccurredAt <= to`             |
| `source`   | `pulse` or `sentry`  | —       | Exact match on source system                       |
| `resource` | string               | —       | Case-insensitive substring match on `ResourceName` |
| `page`     | int                  | 1       | Page number (1-based)                              |
| `pageSize` | int                  | 50      | Items per page (max 100)                           |

**Response 200:**

```json
{
  "data": [ /* NormalizedEventDto[] */ ],
  "total": 42,
  "page": 1,
  "pageSize": 50
}
```

Each item in `data` is a `NormalizedEventDto`. Sentry events with a `correlationId` will have `correlatedEvent` populated inline if the linked Pulse event exists; otherwise `correlatedEvent` is `null`.

**curl example:**

```bash
# all events
curl http://localhost:5000/api/events

# filtered by source
curl "http://localhost:5000/api/events?source=pulse"

# filtered by time range and resource
curl "http://localhost:5000/api/events?from=2026-05-07T00:00:00Z&resource=worker-us-east-07"
```

---

### GET /health

Live health check — pings the database to confirm connectivity.

**Response 200:**

```json
{
  "status": "healthy",
  "db": "ok"
}
```

`db` is `"ok"` when the database is reachable, `"unavailable"` otherwise.

**curl example:**

```bash
curl http://localhost:5000/health
```

---

## Testing

- **How to run:** `dotnet test`
- **Coverage:** normalizer unit tests, all SDD edge cases #1–#26
  - `PulseNormalizerTests` — rows #1, #2–#4, #5, #6, #16, #18–#21
  - `SentryNormalizerTests` — rows #7, #8–#10, #11–#13, #14, #15, #17, #22–#26

---

## Running the Application

### Prerequisites

- Docker and Docker Compose installed
- Copy `.env.example` to `.env` and fill in your values:

```bash
cp .env.example .env
```

The `.env` file supplies all secrets and connection strings to both the `postgres` and `api` containers. It is git-ignored and never committed.

| Variable | Description |
| --- | --- |
| `POSTGRES_USER` | PostgreSQL superuser name |
| `POSTGRES_PASSWORD` | PostgreSQL superuser password |
| `POSTGRES_DB` | Database name |
| `ConnectionStrings__DefaultConnection` | Full Npgsql connection string used by the API |

### Start

```bash
docker compose up --build
```

The `api` container waits for `postgres` to pass its healthcheck before starting. EF Core migrations run automatically on startup — no manual `dotnet ef` step required.

### Stop and clean up

```bash
docker compose down -v
```

The `-v` flag removes the named `pgdata` volume, wiping the database.

### Port mappings

| Service | Host port | Container port |
| --- | --- | --- |
| api | 8080 | 8080 |
| postgres | (not exposed) | 5432 |

### Verify

```bash
# Health check
curl http://localhost:8080/health

# Ingest a Pulse event
curl -X POST http://localhost:8080/webhooks/events \
  -H "Content-Type: application/json" \
  -H "X-Source: pulse" \
  -d '{"pulse_id":"p-1","ts":"2026-05-07T14:32:01Z","node":"worker-01","metrics":{"cpu_pct":72.4,"mem_mb":3021,"active_conns":148,"status":"healthy"}}'

# Query events
curl http://localhost:8080/api/events
```
