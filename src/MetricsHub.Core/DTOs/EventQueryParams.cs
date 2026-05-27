namespace MetricsHub.Core.DTOs;

public record EventQueryParams(
    DateTimeOffset? From,
    DateTimeOffset? To,
    string? Source,
    string? Resource,
    int Page = 1,
    int PageSize = 50
);
