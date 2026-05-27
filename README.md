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
