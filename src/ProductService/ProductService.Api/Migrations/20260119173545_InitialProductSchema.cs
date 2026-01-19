using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductService.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialProductSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "product");

            migrationBuilder.CreateTable(
                name: "products",
                schema: "product",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeletedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_products", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "parameters",
                schema: "product",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DataType = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CurrentRuleVersionId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_parameters", x => x.Id);
                    table.ForeignKey(
                        name: "FK_parameters_products_ProductId",
                        column: x => x.ProductId,
                        principalSchema: "product",
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "quality_rule_versions",
                schema: "product",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParameterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    RuleType = table.Column<int>(type: "integer", nullable: false),
                    MinValue = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    MaxValue = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    ExpectedValue = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    Tolerance = table.Column<decimal>(type: "numeric(18,6)", nullable: true),
                    AllowedValues = table.Column<string>(type: "text", nullable: true),
                    ValidFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValidToUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_quality_rule_versions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_quality_rule_versions_parameters_ParameterId",
                        column: x => x.ParameterId,
                        principalSchema: "product",
                        principalTable: "parameters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_parameters_CurrentRuleVersionId",
                schema: "product",
                table: "parameters",
                column: "CurrentRuleVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_parameters_ProductId",
                schema: "product",
                table: "parameters",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_parameters_ProductId_Name",
                schema: "product",
                table: "parameters",
                columns: new[] { "ProductId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_Code",
                schema: "product",
                table: "products",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_DeletedAtUtc",
                schema: "product",
                table: "products",
                column: "DeletedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_quality_rule_versions_ParameterId",
                schema: "product",
                table: "quality_rule_versions",
                column: "ParameterId");

            migrationBuilder.CreateIndex(
                name: "IX_quality_rule_versions_ParameterId_Version",
                schema: "product",
                table: "quality_rule_versions",
                columns: new[] { "ParameterId", "Version" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_parameters_quality_rule_versions_CurrentRuleVersionId",
                schema: "product",
                table: "parameters",
                column: "CurrentRuleVersionId",
                principalSchema: "product",
                principalTable: "quality_rule_versions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_parameters_products_ProductId",
                schema: "product",
                table: "parameters");

            migrationBuilder.DropForeignKey(
                name: "FK_parameters_quality_rule_versions_CurrentRuleVersionId",
                schema: "product",
                table: "parameters");

            migrationBuilder.DropTable(
                name: "products",
                schema: "product");

            migrationBuilder.DropTable(
                name: "quality_rule_versions",
                schema: "product");

            migrationBuilder.DropTable(
                name: "parameters",
                schema: "product");
        }
    }
}
