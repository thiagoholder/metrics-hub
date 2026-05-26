using MetricsHub.Core.Models;

namespace MetricsHub.Core.DTOs;

public record NormalizedEventDto(
    Guid Id,
    string SourceEventId,
    SourceSystem Source,
    DateTimeOffset OccurredAt,
    string ResourceName,
    string? Region,
    string? Environment,
    SeverityLevel? Severity,
    string? CorrelationId,
    string? RawMetrics,
    string? RuleName,
    DateTimeOffset CreatedAt,
    NormalizedEventDto? CorrelatedEvent
);
