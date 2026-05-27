# AI Prompt Log

## [2026-05-27 03:34] README — five-dimension project analysis update
**Prompt:** Analyse and document in README.md: Quick Start (Docker), port mappings, design decisions (organised), what would be done differently (Kafka, Event Sourcing, CQRS, etc.), and known limitations / shortcuts.
**Files affected:** README.md

## [2026-05-27 02:32] Task 08 TEST phase — fix case-insensitive source filter + all HTTP scenarios verified
**Prompt:** Execute TEST phase for task-08: run all requests.http scenarios against container, verify response codes match SDD edge cases table.
**Files affected:** src/MetricsHub.Core/DTOs/EventQueryParams.cs, src/MetricsHub.Infrastructure/Repositories/EventRepository.cs

## [2026-05-27 02:32] Task 08 — requests.http and complete README
**Prompt:** Explore and plan task-08 (requests.http + README gaps), then proceed with implementation.
**Files affected:** requests.http, README.md, tasks/task-08-docs-http-tests.md

## [2026-05-27 02:02] Docker multi-stage build and compose setup — task-07

**Prompt:** Explore and plan task-07-docker.md; implement Dockerfile, docker-compose.yml, .env.example, MigrateAsync on startup, and README Running the Application section.
**Files affected:** Dockerfile, docker-compose.yml, .env.example, src/MetricsHub.Api/Program.cs, README.md, tasks/task-07-docker.md

## [2026-05-27 01:49] Query and health endpoints — task-06

**Prompt:** EXPLORE and PLAN task-06-query-health.md; confirm skill rules; implement GET /api/events with [AsParameters] binding and PagedResult, and GET /health with real EF DB ping.
**Files affected:** src/MetricsHub.Api/Endpoints/EventQueryEndpoints.cs, src/MetricsHub.Api/Endpoints/HealthEndpoints.cs, README.md, tasks/task-06-query-health.md

## [2026-05-27 01:37] Webhook endpoint with validation and rate limiting — task-05

**Prompt:** EXPLORE and PLAN task-05-webhook.md; implement POST /webhooks/events using IEndpointGroup pattern, FluentValidation, GlobalExceptionHandler, fixed-window rate limiter (100/min), Serilog enrichment, and full Program.cs pipeline.
**Files affected:** src/MetricsHub.Api/Extensions/IEndpointGroup.cs, src/MetricsHub.Api/Extensions/EndpointExtensions.cs, src/MetricsHub.Api/Extensions/ServiceCollectionExtensions.cs, src/MetricsHub.Api/Middleware/GlobalExceptionHandler.cs, src/MetricsHub.Api/Endpoints/WebhookEndpoints.cs, src/MetricsHub.Api/Validators/PulsePayloadValidator.cs, src/MetricsHub.Api/Validators/SentryPayloadValidator.cs, src/MetricsHub.Api/Filters/ValidationFilter.cs, src/MetricsHub.Api/Program.cs, src/MetricsHub.Api/appsettings.json, README.md, tasks/task-05-webhook.md

## [2026-05-27 01:24] EF Core infrastructure — AppDbContext, entity config, repository, migration — task-04

**Prompt:** EXPLORE and PLAN task-04-infrastructure.md; wait for approval; implement EF Core DbContext, NormalizedEventConfiguration with all 5 SDD indexes, EventRepository with ON CONFLICT upsert and paginated query, IDesignTimeDbContextFactory, initial migration, README persistence section.
**Files affected:** src/MetricsHub.Infrastructure/Data/AppDbContext.cs, src/MetricsHub.Infrastructure/Data/NormalizedEventConfiguration.cs, src/MetricsHub.Infrastructure/Data/AppDbContextFactory.cs, src/MetricsHub.Infrastructure/Repositories/EventRepository.cs, src/MetricsHub.Infrastructure/Migrations/20260527002228_InitialCreate.cs, src/MetricsHub.Infrastructure/Migrations/20260527002228_InitialCreate.Designer.cs, src/MetricsHub.Infrastructure/Migrations/AppDbContextModelSnapshot.cs, README.md, tasks/task-04-infrastructure.md

## [2026-05-27 01:10] Unit tests for PulseNormalizer and SentryNormalizer — task-03

**Prompt:** Follow EXPLORE and PLAN steps for task-03-unit-tests.md, approve exception type change to ValidationException, and proceed to implement.
**Files affected:** tests/MetricsHub.Tests/Normalizers/PulseNormalizerTests.cs, tests/MetricsHub.Tests/Normalizers/SentryNormalizerTests.cs, src/MetricsHub.Core/Normalizers/PulseNormalizer.cs, src/MetricsHub.Core/Normalizers/SentryNormalizer.cs, README.md, tasks/task-03-unit-tests.md

## [2026-05-27 00:58] Implement Core domain — task-02

**Prompt:** Follow EXPLORE and PLAN steps for task-02-core-domain.md, then proceed to implement on approval.
**Files affected:** src/MetricsHub.Core/Models/Enums.cs, src/MetricsHub.Core/Models/NormalizedEvent.cs, src/MetricsHub.Core/Contracts/PulsePayload.cs, src/MetricsHub.Core/Contracts/SentryPayload.cs, src/MetricsHub.Core/Normalizers/INormalizer.cs, src/MetricsHub.Core/Normalizers/PulseNormalizer.cs, src/MetricsHub.Core/Normalizers/SentryNormalizer.cs, src/MetricsHub.Core/Normalizers/NormalizerFactory.cs, src/MetricsHub.Core/DTOs/NormalizedEventDto.cs, src/MetricsHub.Core/DTOs/EventQueryParams.cs, src/MetricsHub.Core/DTOs/PagedResult.cs, src/MetricsHub.Core/Interfaces/IEventRepository.cs, README.md, tasks/task-02-core-domain.md

## [2026-05-27 00:30] Scaffold solution structure (task-01)

**Prompt:** Execute task-01-scaffold.md — create solution, four projects, project references, NuGet packages, .gitignore, README.
**Files affected:** metricshub.slnx, src/MetricsHub.Api/MetricsHub.Api.csproj, src/MetricsHub.Core/MetricsHub.Core.csproj, src/MetricsHub.Infrastructure/MetricsHub.Infrastructure.csproj, tests/MetricsHub.Tests/MetricsHub.Tests.csproj, .gitignore, README.md, tasks/task-01-scaffold.md

## [2026-05-27 00:15] Fix four issues in CLAUDE.md

**Prompt:** Review CLAUDE.md and apply fixes for skill paths, date command, task file location, and dangling phrase.
**Files affected:** CLAUDE.md
