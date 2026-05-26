using System.Text.Json.Serialization;

namespace MetricsHub.Core.Contracts;

public record SentryPayload(
    [property: JsonPropertyName("alert_id")] string? AlertId,
    [property: JsonPropertyName("fired_at")] string? FiredAt,
    [property: JsonPropertyName("resource")] SentryResource? Resource,
    [property: JsonPropertyName("rule")] SentryRule? Rule,
    [property: JsonPropertyName("correlation_id")] string? CorrelationId
);

public record SentryResource(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("group")] string? Group,
    [property: JsonPropertyName("environment")] string? Environment
);

public record SentryRule(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("threshold")] double? Threshold,
    [property: JsonPropertyName("actual")] double? Actual,
    [property: JsonPropertyName("metric")] string? Metric,
    [property: JsonPropertyName("severity")] string? Severity
);
