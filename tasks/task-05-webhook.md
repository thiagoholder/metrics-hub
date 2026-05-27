# Task 05 — Webhook Endpoint

Status: DONE — commit 03f288b

## Goal
POST /webhooks/events: IEndpointGroup pattern,
FluentValidation filter, GlobalExceptionHandler,
rate limiter 100/min, Serilog enrichment, DI wiring, Program.cs.

## Skills
Apply BOTH skills for this task:
- aspnet-minimal-api-openapi: IEndpointGroup pattern,
  TypedResults, endpoint filters, rate limiting
- dotnet-best-practices: DI registration, middleware ordering,
  async patterns, explicit over clever

Confirm these rules before planning:
- IEndpointGroup auto-discovery via reflection
- TypedResults only — never Results<T>
- ValidationFilter<T> as endpoint filter
- Rate limiter applied to this endpoint group only
- Serilog: enrich with Source, ResourceName, SourceEventId

## Interaction Opener
Read tasks/task-05-webhook-endpoint.md.
Read docs/SDD.md sections: API Contract (POST),
Edge Cases rows #16–#28, Technical Decisions.
Read files: NormalizerFactory.cs, IEventRepository.cs,
EventRepository.cs, Program.cs.
List rules from BOTH aspnet-minimal-api-openapi
and dotnet-best-practices skills you will follow.
EXPLORE and PLAN. Stop and wait.

## Read
- docs/SDD.md: API Contract (POST /webhooks/events),
  Edge Cases #16–#28, Technical Decisions
- src/MetricsHub.Core/Normalizers/NormalizerFactory.cs
- src/MetricsHub.Core/Interfaces/IEventRepository.cs
- src/MetricsHub.Infrastructure/Repositories/EventRepository.cs
- src/MetricsHub.Api/Program.cs (if exists)

## Files to Create or Modify
- src/MetricsHub.Api/Extensions/IEndpointGroup.cs — interface: void Map(IEndpointRouteBuilder app)
- src/MetricsHub.Api/Extensions/EndpointExtensions.cs — MapEndpoints() auto-discovery via reflection
- src/MetricsHub.Api/Extensions/ServiceCollectionExtensions.cs — register DbContext, repositories, normalizers, Serilog, rate limiter
- src/MetricsHub.Api/Middleware/GlobalExceptionHandler.cs — IExceptionHandler: all unhandled → 500 ProblemDetails
- src/MetricsHub.Api/Endpoints/WebhookEndpoints.cs — POST /webhooks/events, TypedResults, rate limiter on this group only
- src/MetricsHub.Api/Program.cs — middleware pipeline + MapEndpoints()
- src/MetricsHub.Api/appsettings.json — Serilog config, connection string placeholder

## Test
dotnet build → 0 errors.
Manual verify (dotnet run):
  Row #27 POST no X-Source header → 400
  Row #28 POST X-Source:garbage → 400
  Row #18 POST missing pulse_id → 422
  Row #16 POST malformed JSON → 400
  Happy path: POST valid Pulse payload → 202
  Happy path: POST valid Sentry payload → 202

## README Section
## Endpoints
### POST /webhooks/events
Append:
- Description, required header, response codes
- curl example using EXACT Pulse payload from SDD.md

## Commit Message
feat(api): webhook receiver with validation and rate limiting