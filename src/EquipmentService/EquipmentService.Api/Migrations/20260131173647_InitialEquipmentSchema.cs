using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentService.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialEquipmentSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "equipment");

            migrationBuilder.CreateTable(
                name: "equipment",
                schema: "equipment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    identifier = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    location = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "Operational"),
                    consecutive_failure_count = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    calibration_valid_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_decommissioned = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    decommissioned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_equipment", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "calibration_records",
                schema: "equipment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    calibrated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    calibrated_by = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    valid_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    certificate_reference = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_calibration_records", x => x.id);
                    table.ForeignKey(
                        name: "FK_calibration_records_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalSchema: "equipment",
                        principalTable: "equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "maintenance_events",
                schema: "equipment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    equipment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    performed_by = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    notes = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_maintenance_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_maintenance_events_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalSchema: "equipment",
                        principalTable: "equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_calibration_records_equipment_id",
                schema: "equipment",
                table: "calibration_records",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "IX_equipment_identifier",
                schema: "equipment",
                table: "equipment",
                column: "identifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_maintenance_events_equipment_id",
                schema: "equipment",
                table: "maintenance_events",
                column: "equipment_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "calibration_records",
                schema: "equipment");

            migrationBuilder.DropTable(
                name: "maintenance_events",
                schema: "equipment");

            migrationBuilder.DropTable(
                name: "equipment",
                schema: "equipment");
        }
    }
}
