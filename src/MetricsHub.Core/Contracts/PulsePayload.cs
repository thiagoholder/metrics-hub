using System.Text.Json.Serialization;

namespace MetricsHub.Core.Contracts;

public record PulsePayload(
    [property: JsonPropertyName("pulse_id")] string? PulseId,
    [property: JsonPropertyName("ts")] string? Ts,
    [property: JsonPropertyName("node")] string? Node,
    [property: JsonPropertyName("region")] string? Region,
    [property: JsonPropertyName("metrics")] PulseMetrics? Metrics,
    [property: JsonPropertyName("tags")] List<string>? Tags
);

public record PulseMetrics(
    [property: JsonPropertyName("cpu_pct")] double CpuPct,
    [property: JsonPropertyName("mem_mb")] int MemMb,
    [property: JsonPropertyName("active_conns")] int ActiveConns,
    [property: JsonPropertyName("status")] string? Status
);
