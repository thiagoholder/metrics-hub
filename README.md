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

## Testing

- **How to run:** `dotnet test`
- **Coverage:** normalizer unit tests, all SDD edge cases #1–#26
  - `PulseNormalizerTests` — rows #1, #2–#4, #5, #6, #16, #18–#21
  - `SentryNormalizerTests` — rows #7, #8–#10, #11–#13, #14, #15, #17, #22–#26
