using MetricsHub.Core.Models;

namespace MetricsHub.Core.Normalizers;

public interface INormalizer
{
    NormalizedEvent Normalize(string json);
}
