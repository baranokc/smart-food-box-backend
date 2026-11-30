using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SmartFoodBox.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddBiologicalThresholdsAndTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "AccumulatedShelfLifeLossHours",
                table: "FoodItems",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "AlarmExposureHours",
                table: "FoodItems",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "DefaultShelfLifeDays",
                table: "FoodCategories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "HighRhAlarmTrigger",
                table: "FoodCategories",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "HourlyLossMultiplier",
                table: "FoodCategories",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "LowRhAlarmTrigger",
                table: "FoodCategories",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "MaxSafeRh",
                table: "FoodCategories",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "MaxSafeTemp",
                table: "FoodCategories",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "MinSafeRh",
                table: "FoodCategories",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "MinSafeTemp",
                table: "FoodCategories",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "SpoilageBufferHours",
                table: "FoodCategories",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "TempAlarmTrigger",
                table: "FoodCategories",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.UpdateData(
                table: "FoodCategories",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555551"),
                columns: new[] { "DefaultShelfLifeDays", "Description", "HighRhAlarmTrigger", "HourlyLossMultiplier", "LowRhAlarmTrigger", "MaxSafeRh", "MaxSafeTemp", "MinSafeRh", "MinSafeTemp", "Name", "SpoilageBufferHours", "TempAlarmTrigger" },
                values: new object[] { 7, "Target: Pseudomonas fluorescens (Cold-active LipA lipase)", 88.0, 3.0, null, 85.0, 4.0, 80.0, 1.0, "Dairy Products", 8, 4.5 });

            migrationBuilder.InsertData(
                table: "FoodCategories",
                columns: new[] { "Id", "DefaultShelfLifeDays", "Description", "HighRhAlarmTrigger", "HourlyLossMultiplier", "IsActive", "LowRhAlarmTrigger", "MaxSafeRh", "MaxSafeTemp", "MinSafeRh", "MinSafeTemp", "Name", "SpoilageBufferHours", "TempAlarmTrigger" },
                values: new object[,]
                {
                    { new Guid("55555555-5555-5555-5555-555555555552"), 4, "Target: Pseudomonas fluorescens (AprX protease / LipA lipase)", 92.0, 3.5, true, null, 90.0, 2.0, 85.0, 0.0, "Meat, Poultry & Fish", 6, 4.0 },
                    { new Guid("55555555-5555-5555-5555-555555555553"), 7, "Target: Pectobacterium carotovorum / Botrytis", 95.0, 2.5, true, 83.0, 95.0, 6.0, 85.0, 2.0, "Fresh Fruits & Vegetables", 12, 7.0 },
                    { new Guid("55555555-5555-5555-5555-555555555554"), 180, "Target: Aspergillus flavus / Penicillium (Spore germination)", 65.0, 2.0, true, null, 65.0, 15.0, 50.0, 0.0, "Grains, Rice & Seeds (Dry)", 48, 20.0 },
                    { new Guid("55555555-5555-5555-5555-555555555555"), 3, "Target: Bacillus cereus / Staphylococcus aureus", 92.0, 3.5, true, null, 90.0, 4.0, 80.0, 0.0, "Cooked Leftovers", 4, 5.0 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "FoodCategories",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555552"));

            migrationBuilder.DeleteData(
                table: "FoodCategories",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555553"));

            migrationBuilder.DeleteData(
                table: "FoodCategories",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555554"));

            migrationBuilder.DeleteData(
                table: "FoodCategories",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555555"));

            migrationBuilder.DropColumn(
                name: "AccumulatedShelfLifeLossHours",
                table: "FoodItems");

            migrationBuilder.DropColumn(
                name: "AlarmExposureHours",
                table: "FoodItems");

            migrationBuilder.DropColumn(
                name: "DefaultShelfLifeDays",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "HighRhAlarmTrigger",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "HourlyLossMultiplier",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "LowRhAlarmTrigger",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "MaxSafeRh",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "MaxSafeTemp",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "MinSafeRh",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "MinSafeTemp",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "SpoilageBufferHours",
                table: "FoodCategories");

            migrationBuilder.DropColumn(
                name: "TempAlarmTrigger",
                table: "FoodCategories");

            migrationBuilder.UpdateData(
                table: "FoodCategories",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555551"),
                columns: new[] { "Description", "Name" },
                values: new object[] { "Perishable items requiring cold chain storage", "Dairy & Breakfast" });
        }
    }
}
