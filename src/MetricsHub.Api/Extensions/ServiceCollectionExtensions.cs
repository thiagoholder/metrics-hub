using FluentValidation;
using MetricsHub.Api.Validators;
using MetricsHub.Core.Contracts;
using MetricsHub.Core.Interfaces;
using MetricsHub.Infrastructure.Data;
using MetricsHub.Infrastructure.Repositories;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

namespace MetricsHub.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings__DefaultConnection is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IEventRepository, EventRepository>();

        services.AddTransient<IValidator<PulsePayload>, PulsePayloadValidator>();
        services.AddTransient<IValidator<SentryPayload>, SentryPayloadValidator>();

        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("webhook", limiter =>
            {
                limiter.Window = TimeSpan.FromMinutes(1);
                limiter.PermitLimit = 100;
                limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                limiter.QueueLimit = 0;
            });

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });

        services.AddExceptionHandler<Middleware.GlobalExceptionHandler>();
        services.AddProblemDetails();

        return services;
    }
}
