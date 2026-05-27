namespace MetricsHub.Api.Extensions;

public static class EndpointExtensions
{
    public static void MapEndpoints(this WebApplication app)
    {
        var groupType = typeof(IEndpointGroup);

        var groups = typeof(EndpointExtensions).Assembly
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && groupType.IsAssignableFrom(t));

        foreach (var type in groups)
        {
            var instance = (IEndpointGroup)Activator.CreateInstance(type)!;
            instance.Map(app);
        }
    }
}
