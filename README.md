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

### API Layer

- **`IEndpointGroup` auto-discovery** — `EndpointExtensions.MapEndpoints()` reflects over the assembly and instantiates every class that implements `IEndpointGroup`. Adding a new endpoint group requires zero changes to `Program.cs`; the pattern scales cleanly across many feature areas.
- **`TypedResults` only** — all handler return types use `TypedResults` (e.g. `TypedResults.Accepted`, `TypedResults.UnprocessableEntity`) rather than raw `Results`. This provides compile-time correctness and makes the response shape explicit in the IDE.
- **FluentValidation at the API boundary** — validators run at the HTTP layer before the normaliser is invoked. The normaliser also guards required fields internally, providing a second line of defence when called outside the HTTP pipeline (e.g. batch jobs, tests).
- **EF Core + raw SQL hybrid** — LINQ is used for all composable query filters (`GET /api/events`), where readability and type safety matter most. A single `ExecuteSqlRawAsync` handles the upsert (`ON CONFLICT DO NOTHING`), where EF Core has no native equivalent.
- **Rate limiter scoped to `/webhooks` only** — the fixed-window policy is applied via `.RequireRateLimiting("webhook")` on the route group, not globally. Query and health endpoints remain unrestricted by design.

---

## Quick Start

### Docker (recommended)

```bash
# 1. Copy the env file and fill in credentials
cp .env.example .env

# 2. Build images and start all services
docker compose up --build
```

The `postgres` container must pass its health check (`pg_isready`) before the `api` container starts. EF Core migrations run automatically on first boot — no `dotnet ef` step needed.

**Smoke-test after startup:**

```bash
curl http://localhost:8080/health
```

### Local development (no Docker)

```bash
dotnet restore
dotnet build
dotnet test
```

A running PostgreSQL instance is required. Set `ConnectionStrings__DefaultConnection` via `appsettings.Development.json` or as an environment variable before running `dotnet run`.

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
curl -X POST http://localhost:8080/webhooks/events \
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
curl http://localhost:8080/api/events

# filtered by source
curl "http://localhost:8080/api/events?source=pulse"

# filtered by time range and resource
curl "http://localhost:8080/api/events?from=2026-05-07T00:00:00Z&resource=worker-us-east-07"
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
curl http://localhost:8080/health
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

---

## Correlation Strategy

`CorrelationId` is stored as a nullable `string` — there is no foreign-key constraint to the `NormalizedEvent` table.

**Why no FK?** Sentry alerts can arrive before the corresponding Pulse event has been ingested. A FK would reject valid out-of-order deliveries; the link is resolved at read time instead.

**How resolution works:**

1. `GET /api/events` returns `NormalizedEventDto` records.
2. For any Sentry event where `correlationId` is non-null, the repository performs a batch lookup on `source_event_id` across all Pulse events returned in the page.
3. The matching Pulse `NormalizedEventDto` is embedded as `correlatedEvent` in the Sentry DTO.
4. If the Pulse event is not yet present (or never arrives), `correlatedEvent` is `null` — this is expected and not an error.

Arrival order is not guaranteed and not enforced. Correlation is eventual.

---

## Idempotency

The webhook endpoint is fully idempotent. Re-delivering the same event has no effect.

**Mechanism:** a composite `UNIQUE` index on `(source_event_id, source)` is defined at the database level. The repository uses a single `INSERT … ON CONFLICT DO NOTHING` statement, so:

- No read-before-write is needed.
- There is no TOCTOU race under concurrent delivery.
- A duplicate POST returns `202 Accepted` — the same status as a first-time insert. The caller cannot distinguish the two cases by design.

**Scope:** idempotency is keyed on `(source_event_id, source)`. The same `pulse_id` re-sent with `X-Source: sentry` would be treated as a different event (different source system).

---

## Rate Limiting

Only the `POST /webhooks/events` endpoint is rate-limited. Query and health endpoints are unrestricted.

| Policy | Value |
|--------|-------|
| Algorithm | Fixed window |
| Limit | 100 requests / minute |
| Scope | Per client (by IP) |
| Response when exceeded | `429 Too Many Requests` |

The policy is registered via `AddRateLimiter` in `Program.cs` and applied with `.RequireRateLimiting("webhook")` on the `/webhooks` route group. The limit is configured at startup and is not dynamically adjustable at runtime.

---

## Production Notes

- **Secrets** — all credentials are supplied via environment variables (see `.env.example`). No secrets are committed to the repository.
- **Migrations** — EF Core migrations run automatically on API startup via `context.Database.MigrateAsync()`. For zero-downtime deployments, run migrations out-of-band before rolling the new image.
- **Logging** — Serilog structured JSON logs are written to stdout. In production, pipe stdout to your log aggregator (e.g. Datadog, Loki, CloudWatch). Each request is enriched with the `X-Source` value.
- **Health endpoint** — `GET /health` performs a live `CanConnectAsync` probe against PostgreSQL. Wire this to your load-balancer or orchestrator readiness check.
- **Database** — PostgreSQL 16 with `jsonb` for `RawMetrics`. The `pgdata` named volume persists data across `docker compose` restarts; omit `-v` on `down` to preserve data.
- **Scaling** — the API is stateless; multiple replicas can run behind a load balancer. The idempotency guarantee holds under concurrent delivery because it relies on a DB-level unique constraint, not application-level locking.

---

## What I Would Do Differently

With more time or in a production context, the following changes would significantly improve the system.

### Event-Driven Ingestion with Kafka and Event Sourcing

The current design ingests events synchronously over HTTP and writes directly to PostgreSQL. Under high throughput this creates backpressure at the database and couples the ingest rate to write latency.

A production architecture would replace the direct HTTP-to-database path with a **Kafka topic** (`events.raw`) as the ingestion backbone. Webhook receivers publish raw JSON messages and return `202 Accepted` immediately, decoupling ingest from processing. A consumer group reads from the topic, normalises events, and appends them to an **event store** — producing an immutable, append-only log (Event Sourcing). The log becomes the source of truth; all derived read models are built from it, enabling full replay and audit without data loss.

### CQRS Read/Write Split

With Event Sourcing in place, a **CQRS** split becomes natural:

- **Write side** — appends normalised events to the event log. No aggregations, no complex queries.
- **Read side** — projections consume the event stream and maintain purpose-built read models (a pre-aggregated metrics view, a correlated-alert index). `GET /api/events` queries the read model, not the write store.

This allows the query API and the ingestion pipeline to scale and evolve independently, and opens the door to materialised views tailored to specific consumer patterns.

### Authentication on the Query Endpoint

`GET /api/events` is currently unauthenticated. In production it would sit behind JWT bearer middleware or an API gateway with API-key enforcement, preventing unauthorised reads of the full event history.

### Cursor-Based Pagination

`GET /api/events` uses `SKIP/TAKE` (offset pagination). For large datasets this degrades because the database must scan and discard skipped rows on every request. A keyset approach (paginating by a stable cursor such as `(occurred_at DESC, id)`) maintains constant query cost regardless of page depth.

### Integration Test Suite

Only normaliser-level unit tests exist today. A complete suite would add `WebApplicationFactory`-based HTTP integration tests (ingest round-trips, idempotency verification, query filter combinations) and Testcontainers-based repository tests against a real PostgreSQL instance.

### Observability: OpenTelemetry + Distributed Tracing

Serilog structured logs are written to stdout, but there is no distributed trace context. In production: `AddOpenTelemetry()` with an OTLP exporter, wiring up HTTP request traces, EF Core query spans, and a custom span around the normalisation step. This makes it possible to trace a single event from HTTP ingest through normalisation to database write.

### Out-of-Band Migrations

`MigrateAsync()` on API startup is convenient but can acquire table-level locks during schema changes, causing downtime in a multi-replica deployment. In production, migrations would run as a dedicated pre-deployment job (a Kubernetes init container or a CI/CD step) before the new API image is rolled out.

---

## Known Limitations

- **Offset pagination only** — `GET /api/events` uses `SKIP/TAKE` (page + pageSize). For very large datasets this degrades; cursor-based pagination is not implemented.
- **No authentication on query endpoint** — `GET /api/events` is unauthenticated. In production, place it behind an API gateway or add JWT/API-key middleware.
- **Rate limit not runtime-configurable** — the fixed-window limit (100 req/min) is set at startup. Changing it requires an application restart.
- **Correlation resolves Pulse events only** — `correlatedEvent` is populated only when the correlated event exists in the same MetricsHub database. Cross-system or cross-instance correlation is not supported.
- **No retry / dead-letter queue** — failed ingestion (e.g. 422 or 500) is not automatically retried. The caller is responsible for re-delivery.
- **`ValidationFilter<T>` is not wired** — the `ValidationFilter<T>` class exists but is never added to any endpoint via `.AddEndpointFilter<>()`. Validation is performed inline in `WebhookEndpoints.cs` instead. The filter is dead code left over from an earlier approach.
- **Silent `null` for unknown severity** — `SentryNormalizer` maps unrecognised `rule.severity` values (anything other than `"warning"` or `"critical"`) to `null` without logging a warning, creating a quiet data quality gap.
- **`PulseMetrics` is a typed record** — despite `RawMetrics` being stored as schema-less `jsonb`, the C# `PulseMetrics` record is strongly typed. Any new field in the Pulse payload that is not declared in the record is silently dropped at deserialisation before reaching the database; the `jsonb` flexibility only applies to fields the record already knows about.
