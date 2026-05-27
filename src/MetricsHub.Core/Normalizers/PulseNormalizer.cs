using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using MetricsHub.Core.Contracts;
using MetricsHub.Core.Models;

namespace MetricsHub.Core.Normalizers;

public class PulseNormalizer : INormalizer
{
    public NormalizedEvent Normalize(string json)
    {
        var payload = JsonSerializer.Deserialize<PulsePayload>(json)
            ?? throw new JsonException("Pulse payload deserialized to null.");

        if (string.IsNullOrEmpty(payload.PulseId))
            throw new ValidationException("pulse_id is required.");
        if (string.IsNullOrEmpty(payload.Ts))
            throw new ValidationException("ts is required.");
        if (string.IsNullOrEmpty(payload.Node))
            throw new ValidationException("node is required.");
        if (payload.Metrics is null)
            throw new ValidationException("metrics is required.");

        return new NormalizedEvent
        {
            SourceEventId = payload.PulseId,
            Source = SourceSystem.Pulse,
            OccurredAt = DateTimeOffset.Parse(payload.Ts, null, DateTimeStyles.RoundtripKind),
            ResourceName = payload.Node,
            Region = payload.Region,
            Environment = payload.Tags is { Count: > 0 } ? payload.Tags[0] : null,
            Severity = null,
            CorrelationId = null,
            RuleName = null,
            RawMetrics = JsonSerializer.Serialize(payload.Metrics),
        };
    }
}
