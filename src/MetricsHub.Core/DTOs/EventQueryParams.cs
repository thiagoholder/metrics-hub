using MetricsHub.Core.Models;

namespace MetricsHub.Core.DTOs;

public record EventQueryParams(
    DateTimeOffset? From,
    DateTimeOffset? To,
    SourceSystem? Source,
    string? Resource,
    int Page = 1,
    int PageSize = 50
);
