using MetricsHub.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MetricsHub.Infrastructure.Data;

public class NormalizedEventConfiguration : IEntityTypeConfiguration<NormalizedEvent>
{
    public void Configure(EntityTypeBuilder<NormalizedEvent> builder)
    {
        builder.ToTable("normalized_events");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id");

        builder.Property(e => e.SourceEventId)
            .HasColumnName("source_event_id")
            .IsRequired();

        builder.Property(e => e.Source)
            .HasColumnName("source")
            .HasConversion<string>()
            .IsRequired();

        builder.Property(e => e.OccurredAt)
            .HasColumnName("occurred_at")
            .IsRequired();

        builder.Property(e => e.ResourceName)
            .HasColumnName("resource_name")
            .IsRequired();

        builder.Property(e => e.Region)
            .HasColumnName("region");

        builder.Property(e => e.Environment)
            .HasColumnName("environment");

        builder.Property(e => e.Severity)
            .HasColumnName("severity")
            .HasConversion<string>();

        builder.Property(e => e.CorrelationId)
            .HasColumnName("correlation_id");

        builder.Property(e => e.RawMetrics)
            .HasColumnName("raw_metrics")
            .HasColumnType("jsonb");

        builder.Property(e => e.RuleName)
            .HasColumnName("rule_name");

        builder.Property(e => e.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        // UNIQUE (source_event_id, source) — idempotency
        builder.HasIndex(e => new { e.SourceEventId, e.Source })
            .IsUnique()
            .HasDatabaseName("ix_normalized_events_source_event_id_source");

        // INDEX (occurred_at DESC) — time-range filter
        builder.HasIndex(e => e.OccurredAt)
            .IsDescending()
            .HasDatabaseName("ix_normalized_events_occurred_at_desc");

        // INDEX (resource_name) — resource filter
        builder.HasIndex(e => e.ResourceName)
            .HasDatabaseName("ix_normalized_events_resource_name");

        // INDEX (source) — source filter
        builder.HasIndex(e => e.Source)
            .HasDatabaseName("ix_normalized_events_source");

        // INDEX (correlation_id) — correlation lookup
        builder.HasIndex(e => e.CorrelationId)
            .HasDatabaseName("ix_normalized_events_correlation_id");
    }
}
