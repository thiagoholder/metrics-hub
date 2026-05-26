# Task 02 — Core Domain

Status: DONE — commit pending

## Goal
Implement all domain types in MetricsHub.Core:
entity, enums, input contracts, normalizers, DTOs, repository interface.
No Infrastructure or API code.

## Skills
Apply dotnet-best-practices skill for all C# code.
Key rules to confirm before planning:
- Explicit over clever
- Records for DTOs and contracts
- Nullable reference types enabled
- No AutoMapper, no MediatR

## Read
- docs/SDD.md sections: Unified Event Model, Field Mapping,
  Source Payload Contracts, Edge Cases table, Project Structure (Core only)

## Files to Create or Modify
- src/MetricsHub.Core/Models/NormalizedEvent.cs — domain entity, all fields per SDD
- src/MetricsHub.Core/Models/Enums.cs — SourceSystem (Pulse|Sentry), SeverityLevel (Warning|Critical)
- src/MetricsHub.Core/Contracts/PulsePayload.cs — deserialization contract, exact SDD field names
- src/MetricsHub.Core/Contracts/SentryPayload.cs — deserialization contract, exact SDD field names
- src/MetricsHub.Core/Normalizers/INormalizer.cs — interface: NormalizedEvent Normalize(string json)
- src/MetricsHub.Core/Normalizers/PulseNormalizer.cs — maps Pulse → NormalizedEvent per Field Mapping table
- src/MetricsHub.Core/Normalizers/SentryNormalizer.cs — maps Sentry → NormalizedEvent per Field Mapping table
- src/MetricsHub.Core/Normalizers/NormalizerFactory.cs — resolves INormalizer by source string
- src/MetricsHub.Core/DTOs/NormalizedEventDto.cs — response shape, includes correlatedEvent: NormalizedEventDto?
- src/MetricsHub.Core/DTOs/EventQueryParams.cs — [AsParameters] binding: from, to, source, resource, page, pageSize
- src/MetricsHub.Core/DTOs/PagedResult.cs — generic: data, total, page, pageSize
- src/MetricsHub.Core/Interfaces/IEventRepository.cs — Task SaveAsync(NormalizedEvent) + Task<PagedResult<NormalizedEventDto>> QueryAsync(EventQueryParams)

## Test
dotnet build MetricsHub.Core → 0 errors.

## README Section
## Design Decisions
### Unified Event Model
Append this exact content:
- Why nullable fields represent "not applicable" not "missing"
- Why RawMetrics is jsonb (schema flexibility for future Pulse metrics)
- Why CorrelationId has no FK constraint (arrival order not guaranteed)
- Why Severity is nullable (Pulse has no severity concept)
- Field mapping summary table (Source Field → Target Field, both sources)

## Commit Message
feat(core): domain models, normalizers, and contracts