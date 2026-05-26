# MetricsHub — System Design Document

---

## The Problem

MetricsHub ingests webhook events from two source systems (Pulse and Sentry),
normalizes them into a unified model, persists them, and exposes a query API.

---

## Source Payload Contracts — Exact Schemas (Never Deviate)

### Pulse — Header: X-Source: pulse

```json
{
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
}
```

Required: pulse_id, ts, node, metrics
Optional: region, tags

### Sentry — Header: X-Source: sentry

```json
{
  "alert_id": "a-44f1-9bc2",
  "fired_at": "2026-05-07T14:32:18Z",
  "resource": {
    "name": "worker-us-east-07",
    "group": "us-east-1",
    "environment": "production"
  },
  "rule": {
    "name": "High CPU",
    "threshold": 70.0,
    "actual": 72.4,
    "metric": "cpu_pct",
    "severity": "warning"
  },
  "correlation_id": "p-88a1c3e7"
}
```

Required: alert_id, fired_at, resource.name, rule.name, rule.severity
Optional: resource.group, resource.environment, correlation_id

---

## Field Mapping

### Pulse → NormalizedEvent

| Source Field     | Target Field  | Rule                            |
|------------------|---------------|---------------------------------|
| pulse_id         | SourceEventId |                                 |
| ts               | OccurredAt    | parse as DateTimeOffset         |
| node             | ResourceName  |                                 |
| region           | Region        | null if absent                  |
| tags[0]          | Environment   | null if tags null/absent/empty  |
| metrics (object) | RawMetrics    | store full object as jsonb      |
| —                | Source        | always Pulse                    |
| —                | Severity      | always null                     |
| —                | CorrelationId | always null                     |
| —                | RuleName      | always null                     |

### Sentry → NormalizedEvent

| Source Field         | Target Field  | Rule                                   |
|----------------------|---------------|----------------------------------------|
| alert_id             | SourceEventId |                                        |
| fired_at             | OccurredAt    | parse as DateTimeOffset                |
| resource.name        | ResourceName  |                                        |
| resource.group       | Region        | null if absent                         |
| resource.environment | Environment   | null if absent                         |
| rule.severity        | Severity      | "warning"→Warning "critical"→Critical  |
|                      |               | any other value → null                 |
| rule.name            | RuleName      |                                        |
| correlation_id       | CorrelationId | null if absent/empty/whitespace        |
| —                    | Source        | always Sentry                          |
| —                    | RawMetrics    | always null                            |

---

## Edge Cases — Every Test Must Come From This Table

| #  | Input                                   | Expected Output                   |
|----|-----------------------------------------|-----------------------------------|
| 1  | Pulse tags: ["production","tier-1"]     | Environment = "production"        |
| 2  | Pulse tags: []                          | Environment = null                |
| 3  | Pulse tags: absent from JSON            | Environment = null                |
| 4  | Pulse tags: null                        | Environment = null                |
| 5  | Pulse region: absent                    | Region = null                     |
| 6  | Pulse metrics: all 4 fields present     | RawMetrics = full object as jsonb |
| 7  | Sentry correlation_id: "p-88a1c3e7"    | CorrelationId = "p-88a1c3e7"      |
| 8  | Sentry correlation_id: null             | CorrelationId = null              |
| 9  | Sentry correlation_id: ""              | CorrelationId = null              |
| 10 | Sentry correlation_id: "   "           | CorrelationId = null              |
| 11 | Sentry rule.severity: "warning"         | Severity = Warning                |
| 12 | Sentry rule.severity: "critical"        | Severity = Critical               |
| 13 | Sentry rule.severity: "unknown"         | Severity = null                   |
| 14 | Sentry resource.group: absent           | Region = null                     |
| 15 | Sentry resource.environment: absent     | Environment = null                |
| 16 | Pulse malformed JSON                    | 400 Bad Request                   |
| 17 | Sentry malformed JSON                   | 400 Bad Request                   |
| 18 | Pulse missing pulse_id                  | 422 Unprocessable Entity          |
| 19 | Pulse missing ts                        | 422 Unprocessable Entity          |
| 20 | Pulse missing node                      | 422 Unprocessable Entity          |
| 21 | Pulse missing metrics                   | 422 Unprocessable Entity          |
| 22 | Sentry missing alert_id                 | 422 Unprocessable Entity          |
| 23 | Sentry missing fired_at                 | 422 Unprocessable Entity          |
| 24 | Sentry missing resource.name            | 422 Unprocessable Entity          |
| 25 | Sentry missing rule.name                | 422 Unprocessable Entity          |
| 26 | Sentry missing rule.severity            | 422 Unprocessable Entity          |
| 27 | X-Source header absent                  | 400 Bad Request                   |
| 28 | X-Source: unknown_value                 | 400 Bad Request                   |
| 29 | Same event posted twice (same pulse_id) | second insert ignored             |

---

## Unified Event Model

```csharp
NormalizedEvent {
  Id:            Guid              // PK, server-generated
  SourceEventId: string            // pulse_id or alert_id
  Source:        SourceSystem      // Pulse | Sentry
  OccurredAt:    DateTimeOffset    // ts or fired_at
  ResourceName:  string            // node or resource.name
  Region:        string?           // region or resource.group
  Environment:   string?           // tags[0] or resource.environment
  Severity:      SeverityLevel?    // null=Pulse | Warning | Critical
  CorrelationId: string?           // Sentry only, nullable
  RawMetrics:    jsonb?            // Pulse metrics object, null for Sentry
  RuleName:      string?           // rule.name, null for Pulse
  CreatedAt:     DateTimeOffset    // server insert timestamp
}
```

---

## Database Indexes

| Index                         | Type   | Purpose            |
|-------------------------------|--------|--------------------|
| UNIQUE (SourceEventId,Source) | UNIQUE | idempotency        |
| (OccurredAt DESC)             | INDEX  | time-range filter  |
| (ResourceName)                | INDEX  | resource filter    |
| (Source)                      | INDEX  | source filter      |
| (CorrelationId)               | INDEX  | correlation lookup |

---

## API Contract

### POST /webhooks/events
Header:  X-Source: pulse | sentry
Body:    raw JSON payload
Returns:
202 Accepted              → event stored
400 Bad Request           → X-Source missing or unknown
422 Unprocessable Entity  → validation failure (ProblemDetails)
500 Internal Server Error → unhandled exception (ProblemDetails)

### GET /api/events
Query params:
from=2026-05-01T00:00:00Z   optional, OccurredAt >=
to=2026-05-31T23:59:59Z     optional, OccurredAt <=
source=pulse|sentry         optional, exact match
resource=worker-us-east-07  optional, contains (case-insensitive)
page=1                      optional, default 1
pageSize=50                 optional, default 50, max 100
Response 200:
{
"data": [ NormalizedEventDto ],
"total": 42,
"page": 1,
"pageSize": 50
}

### GET /health
Response 200:
{
"status": "healthy",
"db": "ok"
}

---

## Project Structure
src/
MetricsHub.Api/
Endpoints/
WebhookEndpoints.cs
EventQueryEndpoints.cs
HealthEndpoints.cs
Middleware/
GlobalExceptionHandler.cs
Extensions/
IEndpointGroup.cs
EndpointExtensions.cs
ServiceCollectionExtensions.cs
Program.cs
appsettings.json
MetricsHub.Core/
Models/
NormalizedEvent.cs
Enums.cs
DTOs/
NormalizedEventDto.cs
EventQueryParams.cs
PagedResult.cs
Normalizers/
INormalizer.cs
PulseNormalizer.cs
SentryNormalizer.cs
NormalizerFactory.cs
Contracts/
PulsePayload.cs
SentryPayload.cs
Interfaces/
IEventRepository.cs
MetricsHub.Infrastructure/
Data/
AppDbContext.cs
NormalizedEventConfiguration.cs
Repositories/
EventRepository.cs
Migrations/
tests/
MetricsHub.Tests/
Normalizers/
PulseNormalizerTests.cs
SentryNormalizerTests.cs

---

## Required NuGet Packages
MetricsHub.Api:
Serilog.AspNetCore
Serilog.Sinks.Console
FluentValidation
MetricsHub.Infrastructure:
Microsoft.EntityFrameworkCore
Npgsql.EntityFrameworkCore.PostgreSQL
Microsoft.EntityFrameworkCore.Design
MetricsHub.Tests:
xunit
xunit.runner.visualstudio
FluentAssertions
Microsoft.NET.Test.Sdk
coverlet.collector

---

## Technical Decisions

| Decision      | Choice                            | Reason                           |
|---------------|-----------------------------------|----------------------------------|
| Pattern       | Strategy (normalizers)            | clean per-source, easy to extend |
| Idempotency   | UNIQUE index + ON CONFLICT IGNORE | no duplicate events              |
| Correlation   | stored as string, no FK           | Pulse event may not exist yet    |
| Pagination    | offset (page + pageSize)          | sufficient for scope             |
| Logging       | Serilog structured                | enrich per-request with Source   |
| Rate limiting | ASP.NET Core fixed window 100/min | webhook endpoint only            |
| Persistence   | PostgreSQL 16 + EF Core 8         | real DB, compose-friendly        |
| Validation    | FluentValidation                  | explicit, testable rules         |
| No MediatR    | direct service calls              | avoid over-engineering           |
| No AutoMapper | explicit DTO mapping              | explicit over clever             |

---

## Correlation Strategy

- Store `correlation_id` as nullable string — no FK constraint
- On `GET /api/events`: if Sentry event has `CorrelationId`,
  resolve linked Pulse event by `SourceEventId`
- Include resolved Pulse event inline as `correlatedEvent` in DTO
- If Pulse not found: `correlatedEvent: null`
- Arrival order not guaranteed — eventual, not enforced