using FluentValidation;
using MetricsHub.Api.Extensions;
using MetricsHub.Core.Contracts;
using MetricsHub.Core.Interfaces;
using MetricsHub.Core.Normalizers;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace MetricsHub.Api.Endpoints;

public class WebhookEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/webhooks")
            .RequireRateLimiting("webhook");

        group.MapPost("/events", HandleAsync)
            .WithName("PostWebhookEvent")
            .WithSummary("Ingest a webhook event from Pulse or Sentry");
    }

    private static async Task<IResult> HandleAsync(
        HttpContext httpContext,
        IEventRepository repository,
        IValidator<PulsePayload> pulseValidator,
        IValidator<SentryPayload> sentryValidator,
        CancellationToken cancellationToken)
    {
        var source = httpContext.Request.Headers["X-Source"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(source))
            return TypedResults.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Missing header.",
                Detail = "The X-Source header is required.",
            });

        source = source.Trim().ToLowerInvariant();

        if (source is not ("pulse" or "sentry"))
            return TypedResults.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Unknown source.",
                Detail = $"X-Source value '{source}' is not recognised. Accepted values: pulse, sentry.",
            });

        JsonElement body;
        try
        {
            using var document = await JsonDocument.ParseAsync(
                httpContext.Request.Body, cancellationToken: cancellationToken);
            body = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            return TypedResults.BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Malformed JSON.",
                Detail = "The request body could not be parsed as JSON.",
            });
        }

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        if (source == "pulse")
        {
            PulsePayload? payload;
            try
            {
                payload = body.Deserialize<PulsePayload>(options);
            }
            catch (JsonException)
            {
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Malformed JSON.",
                    Detail = "The request body could not be parsed as a Pulse payload.",
                });
            }

            if (payload is null)
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Empty payload.",
                });

            var validation = await pulseValidator.ValidateAsync(payload, cancellationToken);
            if (!validation.IsValid)
            {
                var errors = validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

                return TypedResults.UnprocessableEntity(new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Validation failed.",
                });
            }

            var normalizer = NormalizerFactory.Resolve("pulse");
            var normalized = normalizer.Normalize(body.GetRawText());

            using (Serilog.Context.LogContext.PushProperty("Source", normalized.Source))
            using (Serilog.Context.LogContext.PushProperty("ResourceName", normalized.ResourceName))
            using (Serilog.Context.LogContext.PushProperty("SourceEventId", normalized.SourceEventId))
            {
                await repository.SaveAsync(normalized);
            }
        }
        else
        {
            SentryPayload? payload;
            try
            {
                payload = body.Deserialize<SentryPayload>(options);
            }
            catch (JsonException)
            {
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Malformed JSON.",
                    Detail = "The request body could not be parsed as a Sentry payload.",
                });
            }

            if (payload is null)
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Empty payload.",
                });

            var validation = await sentryValidator.ValidateAsync(payload, cancellationToken);
            if (!validation.IsValid)
            {
                var errors = validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

                return TypedResults.UnprocessableEntity(new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status422UnprocessableEntity,
                    Title = "Validation failed.",
                });
            }

            var normalizer = NormalizerFactory.Resolve("sentry");
            var normalized = normalizer.Normalize(body.GetRawText());

            using (Serilog.Context.LogContext.PushProperty("Source", normalized.Source))
            using (Serilog.Context.LogContext.PushProperty("ResourceName", normalized.ResourceName))
            using (Serilog.Context.LogContext.PushProperty("SourceEventId", normalized.SourceEventId))
            {
                await repository.SaveAsync(normalized);
            }
        }

        return TypedResults.Accepted("/webhooks/events");
    }
}
