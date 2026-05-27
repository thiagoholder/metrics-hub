# Task 04 — Infrastructure

Status: DONE — commit 47bbfd4

## Goal
EF Core DbContext, entity config with all SDD indexes,
EventRepository (upsert + paginated query), initial migration.

## Skills
Apply dotnet-best-practices skill for all C# code.
Key rules to confirm before planning:
- IEntityTypeConfiguration pattern for entity config
- Async/await all repository methods
- No raw SQL except for upsert ON CONFLICT
- Connection string from env var only

## Interaction Opener
Read tasks/task-04-infrastructure.md and docs/SDD.md sections:
Unified Event Model, Database Indexes, Technical Decisions.
Read files: IEventRepository.cs, NormalizedEvent.cs, Enums.cs.
Confirm dotnet-best-practices skill rules before planning.
EXPLORE and PLAN. Stop and wait.

## Read
- docs/SDD.md sections: Unified Event Model, Database Indexes,
  Technical Decisions
- src/MetricsHub.Core/Interfaces/IEventRepository.cs
- src/MetricsHub.Core/Models/NormalizedEvent.cs
- src/MetricsHub.Core/Models/Enums.cs

## Files to Create or Modify
- src/MetricsHub.Infrastructure/Data/AppDbContext.cs — DbSet<NormalizedEvent>, conn from ConnectionStrings__DefaultConnection
- src/MetricsHub.Infrastructure/Data/NormalizedEventConfiguration.cs — IEntityTypeConfiguration: all 5 SDD indexes, RawMetrics as jsonb
- src/MetricsHub.Infrastructure/Repositories/EventRepository.cs — SaveAsync: ON CONFLICT (SourceEventId,Source) DO NOTHING. QueryAsync: from/to/source/resource filters + offset pagination
- src/MetricsHub.Infrastructure/Migrations/ — initial EF migration (auto-generated)

## Test
dotnet build MetricsHub.Infrastructure → 0 errors.
Verify Migrations/ folder contains generated files.

## README Section
## Design Decisions
### Persistence
Append:
- PostgreSQL choice and reason
- Idempotency via UNIQUE index + ON CONFLICT DO NOTHING
- Why correlation has no FK constraint
- RawMetrics as jsonb rationale

## Commit Message
feat(infrastructure): EF Core repository and migrations