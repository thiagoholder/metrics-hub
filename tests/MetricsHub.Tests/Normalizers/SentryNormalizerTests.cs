using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using FluentAssertions;
using MetricsHub.Core.Models;
using MetricsHub.Core.Normalizers;

namespace MetricsHub.Tests.Normalizers;

public sealed class SentryNormalizerTests
{
    private readonly SentryNormalizer _sut = new();

    // Row #7 — correlation_id: "p-88a1c3e7" → CorrelationId = "p-88a1c3e7"
    [Fact]
    public void Normalize_CorrelationIdPresent_MapsToCorrelationId()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" },
              "correlation_id": "p-88a1c3e7"
            }
            """;

        var result = _sut.Normalize(json);

        result.CorrelationId.Should().Be("p-88a1c3e7");
    }

    // Rows #8, #9, #10 — correlation_id: null | "" | "   " → CorrelationId = null
    [Theory]
    [InlineData("""{"alert_id":"a-44f1-9bc2","fired_at":"2026-05-07T14:32:18Z","resource":{"name":"worker-us-east-07","group":"us-east-1","environment":"production"},"rule":{"name":"High CPU","threshold":70.0,"actual":72.4,"metric":"cpu_pct","severity":"warning"},"correlation_id":null}""")]
    [InlineData("""{"alert_id":"a-44f1-9bc2","fired_at":"2026-05-07T14:32:18Z","resource":{"name":"worker-us-east-07","group":"us-east-1","environment":"production"},"rule":{"name":"High CPU","threshold":70.0,"actual":72.4,"metric":"cpu_pct","severity":"warning"},"correlation_id":""}""")]
    [InlineData("""{"alert_id":"a-44f1-9bc2","fired_at":"2026-05-07T14:32:18Z","resource":{"name":"worker-us-east-07","group":"us-east-1","environment":"production"},"rule":{"name":"High CPU","threshold":70.0,"actual":72.4,"metric":"cpu_pct","severity":"warning"},"correlation_id":"   "}""")]
    public void Normalize_CorrelationIdNullEmptyOrWhitespace_CorrelationIdIsNull(string json)
    {
        var result = _sut.Normalize(json);

        result.CorrelationId.Should().BeNull();
    }

    // Row #11 — rule.severity: "warning" → Severity = Warning
    [Fact]
    public void Normalize_SeverityWarning_MapsSeverityWarning()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" },
              "correlation_id": "p-88a1c3e7"
            }
            """;

        var result = _sut.Normalize(json);

        result.Severity.Should().Be(SeverityLevel.Warning);
    }

    // Row #12 — rule.severity: "critical" → Severity = Critical
    [Fact]
    public void Normalize_SeverityCritical_MapsSeverityCritical()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "critical" },
              "correlation_id": "p-88a1c3e7"
            }
            """;

        var result = _sut.Normalize(json);

        result.Severity.Should().Be(SeverityLevel.Critical);
    }

    // Row #13 — rule.severity: "unknown" → Severity = null
    [Fact]
    public void Normalize_SeverityUnknown_SeverityIsNull()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "unknown" },
              "correlation_id": "p-88a1c3e7"
            }
            """;

        var result = _sut.Normalize(json);

        result.Severity.Should().BeNull();
    }

    // Row #14 — resource.group: absent → Region = null
    [Fact]
    public void Normalize_ResourceGroupAbsent_RegionIsNull()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" },
              "correlation_id": "p-88a1c3e7"
            }
            """;

        var result = _sut.Normalize(json);

        result.Region.Should().BeNull();
    }

    // Row #15 — resource.environment: absent → Environment = null
    [Fact]
    public void Normalize_ResourceEnvironmentAbsent_EnvironmentIsNull()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" },
              "correlation_id": "p-88a1c3e7"
            }
            """;

        var result = _sut.Normalize(json);

        result.Environment.Should().BeNull();
    }

    // Row #17 — malformed JSON → JsonException
    [Fact]
    public void Normalize_MalformedJson_ThrowsJsonException()
    {
        const string json = "{ not valid json }";

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<JsonException>();
    }

    // Row #22 — missing alert_id → ValidationException
    [Fact]
    public void Normalize_MissingAlertId_ThrowsValidationException()
    {
        const string json = """
            {
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }

    // Row #23 — missing fired_at → ValidationException
    [Fact]
    public void Normalize_MissingFiredAt_ThrowsValidationException()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }

    // Row #24 — missing resource.name → ValidationException
    [Fact]
    public void Normalize_MissingResourceName_ThrowsValidationException()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }

    // Row #25 — missing rule.name → ValidationException
    [Fact]
    public void Normalize_MissingRuleName_ThrowsValidationException()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct", "severity": "warning" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }

    // Row #26 — missing rule.severity → ValidationException
    [Fact]
    public void Normalize_MissingRuleSeverity_ThrowsValidationException()
    {
        const string json = """
            {
              "alert_id": "a-44f1-9bc2",
              "fired_at": "2026-05-07T14:32:18Z",
              "resource": { "name": "worker-us-east-07", "group": "us-east-1", "environment": "production" },
              "rule": { "name": "High CPU", "threshold": 70.0, "actual": 72.4, "metric": "cpu_pct" }
            }
            """;

        Action act = () => _sut.Normalize(json);

        act.Should().Throw<ValidationException>();
    }
}
