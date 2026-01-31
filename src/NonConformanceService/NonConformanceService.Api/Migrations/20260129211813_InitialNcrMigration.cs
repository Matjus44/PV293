using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NonConformanceService.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialNcrMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ncr");

            migrationBuilder.CreateTable(
                name: "non_conformance_reports",
                schema: "ncr",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    inspection_id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    assigned_to = table.Column<string>(type: "text", nullable: true),
                    root_cause = table.Column<string>(type: "text", nullable: true),
                    root_cause_category = table.Column<string>(type: "text", nullable: true),
                    disposition = table.Column<string>(type: "text", nullable: true),
                    disposition_approved_by = table.Column<string>(type: "text", nullable: true),
                    disposition_approved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    re_inspection_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    closed_by = table.Column<string>(type: "text", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_non_conformance_reports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "corrective_actions",
                schema: "ncr",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    ncr_id = table.Column<Guid>(type: "uuid", nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    assigned_to = table.Column<string>(type: "text", nullable: false),
                    due_date = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_corrective_actions", x => x.id);
                    table.ForeignKey(
                        name: "FK_corrective_actions_non_conformance_reports_ncr_id",
                        column: x => x.ncr_id,
                        principalSchema: "ncr",
                        principalTable: "non_conformance_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_corrective_actions_ncr",
                schema: "ncr",
                table: "corrective_actions",
                column: "ncr_id");

            migrationBuilder.CreateIndex(
                name: "idx_ncr_inspection",
                schema: "ncr",
                table: "non_conformance_reports",
                column: "inspection_id");

            migrationBuilder.CreateIndex(
                name: "idx_ncr_product",
                schema: "ncr",
                table: "non_conformance_reports",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "idx_ncr_root_cause_category",
                schema: "ncr",
                table: "non_conformance_reports",
                column: "root_cause_category");

            migrationBuilder.CreateIndex(
                name: "idx_ncr_status",
                schema: "ncr",
                table: "non_conformance_reports",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "corrective_actions",
                schema: "ncr");

            migrationBuilder.DropTable(
                name: "non_conformance_reports",
                schema: "ncr");
        }
    }
}
