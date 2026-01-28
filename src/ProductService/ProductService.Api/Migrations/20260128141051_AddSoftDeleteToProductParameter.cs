using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ProductService.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSoftDeleteToProductParameter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_parameters_ProductId_Name",
                schema: "product",
                table: "parameters");

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAtUtc",
                schema: "product",
                table: "parameters",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_parameters_DeletedAtUtc",
                schema: "product",
                table: "parameters",
                column: "DeletedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_parameters_DeletedAtUtc",
                schema: "product",
                table: "parameters");

            migrationBuilder.DropColumn(
                name: "DeletedAtUtc",
                schema: "product",
                table: "parameters");

            migrationBuilder.CreateIndex(
                name: "IX_parameters_ProductId_Name",
                schema: "product",
                table: "parameters",
                columns: new[] { "ProductId", "Name" },
                unique: true);
        }
    }
}
