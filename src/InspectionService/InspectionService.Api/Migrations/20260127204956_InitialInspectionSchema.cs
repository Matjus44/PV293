using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InspectionService.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialInspectionSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "inspection");

            migrationBuilder.CreateTable(
                name: "cached_equipment_status",
                schema: "inspection",
                columns: table => new
                {
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    identifier = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    calibration_valid_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    synced_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cached_equipment_status", x => x.equipment_id);
                });

            migrationBuilder.CreateTable(
                name: "cached_quality_rules",
                schema: "inspection",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parameter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parameter_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    rule_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    rule_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    min_value = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    max_value = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    expected_value = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    tolerance = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    allowed_values = table.Column<string[]>(type: "text[]", nullable: true),
                    synced_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cached_quality_rules", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "inspections",
                schema: "inspection",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    product_id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "Pending"),
                    inspector = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inspections", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "measurements",
                schema: "inspection",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    inspection_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parameter_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parameter_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    measured_value = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    passed = table.Column<bool>(type: "boolean", nullable: true),
                    deviation_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_measurements", x => x.id);
                    table.ForeignKey(
                        name: "FK_measurements_inspections_inspection_id",
                        column: x => x.inspection_id,
                        principalSchema: "inspection",
                        principalTable: "inspections",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cached_quality_rules_product_id_parameter_id",
                schema: "inspection",
                table: "cached_quality_rules",
                columns: new[] { "product_id", "parameter_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inspections_created_at",
                schema: "inspection",
                table: "inspections",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "IX_inspections_equipment_id",
                schema: "inspection",
                table: "inspections",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "IX_inspections_product_id",
                schema: "inspection",
                table: "inspections",
                column: "product_id");

            migrationBuilder.CreateIndex(
                name: "IX_inspections_status",
                schema: "inspection",
                table: "inspections",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "IX_measurements_inspection_id",
                schema: "inspection",
                table: "measurements",
                column: "inspection_id");

            migrationBuilder.CreateIndex(
                name: "IX_measurements_parameter_id",
                schema: "inspection",
                table: "measurements",
                column: "parameter_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cached_equipment_status",
                schema: "inspection");

            migrationBuilder.DropTable(
                name: "cached_quality_rules",
                schema: "inspection");

            migrationBuilder.DropTable(
                name: "measurements",
                schema: "inspection");

            migrationBuilder.DropTable(
                name: "inspections",
                schema: "inspection");
        }
    }
}
