using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFoodBox.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddLidState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsLidOpen",
                table: "FoodBoxes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LidOpenedAt",
                table: "FoodBoxes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "FoodBoxes",
                keyColumn: "Id",
                keyValue: new Guid("22222222-2222-2222-2222-222222222222"),
                columns: new[] { "IsLidOpen", "LidOpenedAt" },
                values: new object[] { false, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsLidOpen",
                table: "FoodBoxes");

            migrationBuilder.DropColumn(
                name: "LidOpenedAt",
                table: "FoodBoxes");
        }
    }
}
