using MetricsHub.Api.Extensions;
using MetricsHub.Core.DTOs;
using MetricsHub.Core.Interfaces;

namespace MetricsHub.Api.Endpoints;

public class EventQueryEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api");

        group.MapGet("/events", HandleAsync)
            .WithName("GetEvents")
            .WithSummary("Query normalized events with filters and pagination");
    }

    private static async Task<IResult> HandleAsync(
        [AsParameters] EventQueryParams q,
        IEventRepository repository,
        CancellationToken cancellationToken)
    {
        var result = await repository.QueryAsync(q);
        return TypedResults.Ok(result);
    }
}
