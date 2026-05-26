namespace MetricsHub.Core.Normalizers;

public static class NormalizerFactory
{
    public static INormalizer Resolve(string source) =>
        source.ToLowerInvariant() switch
        {
            "pulse" => new PulseNormalizer(),
            "sentry" => new SentryNormalizer(),
            _ => throw new ArgumentException($"Unknown source: '{source}'.", nameof(source)),
        };
}
