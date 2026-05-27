using MetricsHub.Core.DTOs;
using MetricsHub.Core.Interfaces;
using MetricsHub.Core.Models;
using MetricsHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace MetricsHub.Infrastructure.Repositories;

public class EventRepository(AppDbContext context) : IEventRepository
{
    public async Task SaveAsync(NormalizedEvent normalizedEvent)
    {
        await context.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO normalized_events
                (id, source_event_id, source, occurred_at, resource_name, region,
                 environment, severity, correlation_id, raw_metrics, rule_name, created_at)
            VALUES
                ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, CAST({9} AS jsonb), {10}, {11})
            ON CONFLICT (source_event_id, source) DO NOTHING
            """,
            normalizedEvent.Id,
            normalizedEvent.SourceEventId,
            normalizedEvent.Source.ToString(),
            normalizedEvent.OccurredAt,
            normalizedEvent.ResourceName,
            (object?)normalizedEvent.Region,
            (object?)normalizedEvent.Environment,
            (object?)normalizedEvent.Severity?.ToString(),
            (object?)normalizedEvent.CorrelationId,
            (object?)normalizedEvent.RawMetrics,
            (object?)normalizedEvent.RuleName,
            normalizedEvent.CreatedAt);
    }

    public async Task<PagedResult<NormalizedEventDto>> QueryAsync(EventQueryParams queryParams)
    {
        var query = context.Events.AsNoTracking().AsQueryable();

        if (queryParams.From.HasValue)
            query = query.Where(e => e.OccurredAt >= queryParams.From.Value);

        if (queryParams.To.HasValue)
            query = query.Where(e => e.OccurredAt <= queryParams.To.Value);

        if (!string.IsNullOrWhiteSpace(queryParams.Source) &&
            Enum.TryParse<SourceSystem>(queryParams.Source, ignoreCase: true, out var sourceFilter))
            query = query.Where(e => e.Source == sourceFilter);

        if (!string.IsNullOrEmpty(queryParams.Resource))
            query = query.Where(e => EF.Functions.ILike(e.ResourceName, $"%{queryParams.Resource}%"));

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(e => e.OccurredAt)
            .Skip((queryParams.Page - 1) * queryParams.PageSize)
            .Take(queryParams.PageSize)
            .ToListAsync();

        var correlatedEvents = await ResolveCorrelatedEventsAsync(items);

        var data = items.Select(e => MapToDto(e, correlatedEvents)).ToList();

        return new PagedResult<NormalizedEventDto>(data, total, queryParams.Page, queryParams.PageSize);
    }

    private async Task<Dictionary<string, NormalizedEvent>> ResolveCorrelatedEventsAsync(
        IReadOnlyList<NormalizedEvent> items)
    {
        var correlationIds = items
            .Where(e => e.Source == SourceSystem.Sentry && e.CorrelationId != null)
            .Select(e => e.CorrelationId!)
            .Distinct()
            .ToList();

        if (correlationIds.Count == 0)
            return [];

        var pulseEvents = await context.Events
            .AsNoTracking()
            .Where(e => e.Source == SourceSystem.Pulse && correlationIds.Contains(e.SourceEventId))
            .ToListAsync();

        return pulseEvents.ToDictionary(e => e.SourceEventId);
    }

    private static NormalizedEventDto MapToDto(
        NormalizedEvent e,
        Dictionary<string, NormalizedEvent> correlatedEvents)
    {
        NormalizedEventDto? correlatedEvent = null;
        if (e.Source == SourceSystem.Sentry
            && e.CorrelationId != null
            && correlatedEvents.TryGetValue(e.CorrelationId, out var pulse))
        {
            correlatedEvent = MapToDto(pulse, []);
        }

        return new NormalizedEventDto(
            e.Id,
            e.SourceEventId,
            e.Source,
            e.OccurredAt,
            e.ResourceName,
            e.Region,
            e.Environment,
            e.Severity,
            e.CorrelationId,
            e.RawMetrics,
            e.RuleName,
            e.CreatedAt,
            correlatedEvent);
    }
}
