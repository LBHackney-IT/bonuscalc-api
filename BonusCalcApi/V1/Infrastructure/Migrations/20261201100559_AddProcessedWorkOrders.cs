using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BonusCalcApi.V1.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProcessedWorkOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "processed_work_orders",
                columns: table => new
                {
                    work_order_id = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    operative_id = table.Column<string>(type: "character varying(6)", maxLength: 6, nullable: false),
                    last_event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    last_event_time = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_processed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_processed_work_orders", x => new { x.work_order_id, x.operative_id });
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "processed_work_orders");
        }
    }
}
