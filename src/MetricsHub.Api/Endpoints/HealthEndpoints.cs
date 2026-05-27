using MetricsHub.Api.Extensions;
using MetricsHub.Infrastructure.Data;

namespace MetricsHub.Api.Endpoints;

public class HealthEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/health", HandleAsync)
            .WithName("GetHealth")
            .WithSummary("Health check with live database connectivity verification");
    }

    private static async Task<IResult> HandleAsync(
        AppDbContext context,
        CancellationToken cancellationToken)
    {
        var dbReachable = await context.Database.CanConnectAsync(cancellationToken);
        return TypedResults.Ok(new { status = "healthy", db = dbReachable ? "ok" : "unavailable" });
    }
}
