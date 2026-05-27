using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MetricsHub.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "normalized_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_event_id = table.Column<string>(type: "text", nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    resource_name = table.Column<string>(type: "text", nullable: false),
                    region = table.Column<string>(type: "text", nullable: true),
                    environment = table.Column<string>(type: "text", nullable: true),
                    severity = table.Column<string>(type: "text", nullable: true),
                    correlation_id = table.Column<string>(type: "text", nullable: true),
                    raw_metrics = table.Column<string>(type: "jsonb", nullable: true),
                    rule_name = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_normalized_events", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_normalized_events_correlation_id",
                table: "normalized_events",
                column: "correlation_id");

            migrationBuilder.CreateIndex(
                name: "ix_normalized_events_occurred_at_desc",
                table: "normalized_events",
                column: "occurred_at",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ix_normalized_events_resource_name",
                table: "normalized_events",
                column: "resource_name");

            migrationBuilder.CreateIndex(
                name: "ix_normalized_events_source",
                table: "normalized_events",
                column: "source");

            migrationBuilder.CreateIndex(
                name: "ix_normalized_events_source_event_id_source",
                table: "normalized_events",
                columns: new[] { "source_event_id", "source" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "normalized_events");
        }
    }
}
