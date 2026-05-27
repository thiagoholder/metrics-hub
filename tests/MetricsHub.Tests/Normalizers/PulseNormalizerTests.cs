using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using FluentAssertions;
using MetricsHub.Core.Normalizers;

namespace MetricsHub.Tests.Normalizers;

public sealed class PulseNormalizerTests
{
    private readonly PulseNormalizer _sut = new();

    // Row #1 — tags: ["production","tier-1"] → Environment = "production"
    [Fact]
    public void Normalize_TagsFirstValue_MapsToEnvironment()
    {
        const string json = """
            {
              "pulse_id": "p-88a1c3e7",
              "ts": "2026-05-07T14:32:01.442Z",
              "node": "worker-us-east-07",
              "region": "us-east-1",
              "metrics": { "cpu_pct": 72.4, "mem_mb": 3021, "active_conns": 148, "status": "healthy" },
              "tags": ["production", "tier-1"]
            }
            """;

        var result = _sut.Normalize(json);

        result.Environment.Should().Be("production");
    }

    // Rows #2, #3, #4 — tags: [] | absent | null → Environment = null
    [Theory]
    [InlineData("""{"pulse_id":"p-88a1c3e7","ts":"2026-05-07T14:32:01.442Z","node":"worker-us-east-07","metrics":{"cpu_pct":72.4,"mem_mb":3021,"active_conns":148,"status":"healthy"},"tags":[]}""")]
    [InlineData("""{"pulse_id":"p-88a1c3e7","ts":"2026-05-07T14:32:01.442Z","node":"worker-us-east-07","metrics":{"cpu_pct":72.4,"mem_mb":3021,"active_conns":148,"status":"healthy"}}""")]
    [InlineData("""{"pulse_id":"p-88a1c3e7","ts":"2026-05-07T14:32:01.442Z","node":"worker-us-east-07","metrics":{"cpu_pct":72.4,"mem_mb":3021,"active_conns":148,"status":"healthy"},"tags":null}""")]
    public void Normalize_TagsEmptyAbsentOrNull_EnvironmentIsNull(string json)
    {
        var result = _sut.Normalize(json);

        result.Environment.Should().BeNull();
    }

    // Row #5 — region: absent → Region = null
    [Fact]
    public void Normalize_RegionAbsent_RegionIsNull()
    {
        const string json = """
            {
              "pulse_id": "p-88a1c3e7",
              "ts": "2026-05-07T14:32:01.442Z",
              "node": "worker-us-east-07",
              "metrics": { "cpu_pct": 72.4, "mem_mb": 3021, "active_conns": 148, "status": "healthy" }
            }
            """;

        var result = _sut.Normalize(json);

        result.Region.Should().BeNull();
    }

    // Row #6 — metrics: all 4 fields present → RawMetrics = full object
    [Fact]
    public void Normalize_AllMetricsFields_RawMetricsIsFullObject()
    {
        const string json = """
            {
              "pulse_id": "p-88a1c3e7",
              "ts": "2026-05-07T14:32:01.442Z",
              "node": "worker-us-east-07",
              "region": "us-east-1",
              "metrics": { "cpu_pct": 72.4, "mem_mb": 3021, "active_conns": 148, "status": "healthy" },
              "tags": ["production", "tier-1"]
            }
            """;

        var result = _sut.Normalize(json);

        result.RawMetrics.Should().NotBeNull();
        var metrics = JsonSerializer.Deserialize<JsonElement>(result.RawMetrics!);
        metrics.GetProperty("cpu_pct").GetDouble().Should().Be(72.4);
        metrics.GetProperty("mem_mb").GetInt32().Should().Be(3021);
        metrics.GetProperty("active_conns").GetInt32().Should().Be(148);
        metrics.GetProperty("status").GetString().Should().Be("healthy");
    }

    // Row #16 — malformed JSON → JsonException
    [Fact]
    public void Normalize_MalformedJson_ThrowsJsonException()
    {
        const string json = "{ not valid json }";

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<JsonException>();
    }

    // Row #18 — missing pulse_id → ValidationException
    [Fact]
    public void Normalize_MissingPulseId_ThrowsValidationException()
    {
        const string json = """
            {
              "ts": "2026-05-07T14:32:01.442Z",
              "node": "worker-us-east-07",
              "metrics": { "cpu_pct": 72.4, "mem_mb": 3021, "active_conns": 148, "status": "healthy" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }

    // Row #19 — missing ts → ValidationException
    [Fact]
    public void Normalize_MissingTs_ThrowsValidationException()
    {
        const string json = """
            {
              "pulse_id": "p-88a1c3e7",
              "node": "worker-us-east-07",
              "metrics": { "cpu_pct": 72.4, "mem_mb": 3021, "active_conns": 148, "status": "healthy" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }

    // Row #20 — missing node → ValidationException
    [Fact]
    public void Normalize_MissingNode_ThrowsValidationException()
    {
        const string json = """
            {
              "pulse_id": "p-88a1c3e7",
              "ts": "2026-05-07T14:32:01.442Z",
              "metrics": { "cpu_pct": 72.4, "mem_mb": 3021, "active_conns": 148, "status": "healthy" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }

    // Row #21 — missing metrics → ValidationException
    [Fact]
    public void Normalize_MissingMetrics_ThrowsValidationException()
    {
        const string json = """
            {
              "pulse_id": "p-88a1c3e7",
              "ts": "2026-05-07T14:32:01.442Z",
              "node": "worker-us-east-07"
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }
}
