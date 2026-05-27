# Task 06 — Query + Health Endpoints

Status: DONE — commit 2fa4c14

## Goal
GET /api/events (all SDD filters, pagination, inline
correlation resolution) and GET /health (DB ping).

## Skills
Apply BOTH skills for this task:
- aspnet-minimal-api-openapi: [AsParameters] binding,
  TypedResults, endpoint registration pattern
- dotnet-best-practices: async repository calls,
  nullable handling, explicit mapping

Confirm these rules before planning:
- [AsParameters] for EventQueryParams binding
- TypedResults.Ok() only
- Correlation: resolve inline, null if not found
- Health: real DB ping via EF, not hardcoded string

## Interaction Opener
Read tasks/task-06-query-health.md.
Read docs/SDD.md sections: API Contract (GET /api/events,
GET /health), Correlation Strategy.
Read files: EventRepository.cs, NormalizedEventDto.cs,
EventQueryParams.cs, WebhookEndpoints.cs.
List rules from BOTH aspnet-minimal-api-openapi and
dotnet-best-practices skills you will follow.
EXPLORE and PLAN. Stop and wait.

## Read
- docs/SDD.md: API Contract (GET), Correlation Strategy
- src/MetricsHub.Infrastructure/Repositories/EventRepository.cs
- src/MetricsHub.Core/DTOs/NormalizedEventDto.cs
- src/MetricsHub.Core/DTOs/EventQueryParams.cs
- src/MetricsHub.Api/Endpoints/WebhookEndpoints.cs

## Files to Create or Modify
- src/MetricsHub.Api/Endpoints/EventQueryEndpoints.cs — GET /api/events: [AsParameters] binding, PagedResult<NormalizedEventDto>, inline correlatedEvent for Sentry results
- src/MetricsHub.Api/Endpoints/HealthEndpoints.cs — GET /health: EF DB ping, { status, db }

## Test
dotnet build → 0 errors.
Manual verify:
  GET /api/events → 200 { data:[], total:0, page:1, pageSize:50 }
  GET /api/events?source=pulse → 200 filtered
  GET /api/events?from=2026-05-07T00:00:00Z&resource=worker-us-east-07 → 200
  GET /health → 200 { status:"healthy", db:"ok" }

## README Section
## Endpoints
### GET /api/events
Append: all query params, response shape, curl example
### GET /health
Append: response shape

## Commit Message
feat(api): query endpoint with filters, pagination, and health check