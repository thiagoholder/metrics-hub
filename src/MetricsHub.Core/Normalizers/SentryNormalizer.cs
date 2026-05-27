using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using MetricsHub.Core.Contracts;
using MetricsHub.Core.Models;

namespace MetricsHub.Core.Normalizers;

public class SentryNormalizer : INormalizer
{
    public NormalizedEvent Normalize(string json)
    {
        var payload = JsonSerializer.Deserialize<SentryPayload>(json)
            ?? throw new JsonException("Sentry payload deserialized to null.");

        if (string.IsNullOrEmpty(payload.AlertId))
            throw new ValidationException("alert_id is required.");
        if (string.IsNullOrEmpty(payload.FiredAt))
            throw new ValidationException("fired_at is required.");
        if (payload.Resource is null || string.IsNullOrEmpty(payload.Resource.Name))
            throw new ValidationException("resource.name is required.");
        if (payload.Rule is null || string.IsNullOrEmpty(payload.Rule.Name))
            throw new ValidationException("rule.name is required.");
        if (string.IsNullOrEmpty(payload.Rule.Severity))
            throw new ValidationException("rule.severity is required.");

        return new NormalizedEvent
        {
            SourceEventId = payload.AlertId,
            Source = SourceSystem.Sentry,
            OccurredAt = DateTimeOffset.Parse(payload.FiredAt, null, DateTimeStyles.RoundtripKind),
            ResourceName = payload.Resource.Name,
            Region = payload.Resource.Group,
            Environment = payload.Resource.Environment,
            Severity = payload.Rule.Severity switch
            {
                "warning" => SeverityLevel.Warning,
                "critical" => SeverityLevel.Critical,
                _ => null,
            },
            RuleName = payload.Rule.Name,
            CorrelationId = string.IsNullOrWhiteSpace(payload.CorrelationId) ? null : payload.CorrelationId,
            RawMetrics = null,
        };
    }
}
