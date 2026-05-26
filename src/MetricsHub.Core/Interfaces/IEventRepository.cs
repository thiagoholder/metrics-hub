using MetricsHub.Core.DTOs;
using MetricsHub.Core.Models;

namespace MetricsHub.Core.Interfaces;

public interface IEventRepository
{
    Task SaveAsync(NormalizedEvent normalizedEvent);
    Task<PagedResult<NormalizedEventDto>> QueryAsync(EventQueryParams queryParams);
}
