using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BonusCalcApi.V1.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFailedWorkOrderEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "failed_work_order_events",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    work_order_id = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    operative_id = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    failure_reason = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    error_message = table.Column<string>(type: "text", nullable: true),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sqs_message_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    message_group_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    message_body = table.Column<string>(type: "jsonb", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Pending"),
                    attempt_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    first_failed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_failed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    resolved_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_failed_work_order_events", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_failed_work_order_events_status",
                table: "failed_work_order_events",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_failed_work_order_events_work_order_id_operative_id",
                table: "failed_work_order_events",
                columns: new[] { "work_order_id", "operative_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "failed_work_order_events");
        }
    }
}
