namespace MetricsHub.Core.Models;

public class NormalizedEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string SourceEventId { get; init; }
    public SourceSystem Source { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public required string ResourceName { get; init; }
    public string? Region { get; init; }
    public string? Environment { get; init; }
    public SeverityLevel? Severity { get; init; }
    public string? CorrelationId { get; init; }
    public string? RawMetrics { get; init; }
    public string? RuleName { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
