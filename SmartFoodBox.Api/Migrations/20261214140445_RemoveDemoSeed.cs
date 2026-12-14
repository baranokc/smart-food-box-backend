using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SmartFoodBox.Api.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDemoSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Delete only the demo user in a single statement. The database cascades it to the
            // demo box (box-01) and its sensors, readings, rules, alerts and notifications.
            // Deleting the children one by one (as scaffolded) fails when alerts still reference
            // the demo rule or sensors, because those foreign keys use NO ACTION.
            migrationBuilder.DeleteData(
                table: "Users",
                keyColumn: "Id",
                keyValue: new Guid("11111111-1111-1111-1111-111111111111"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "CreatedAt", "Email", "FullName", "IsActive", "PasswordHash", "UpdatedAt", "UserName" },
                values: new object[] { new Guid("11111111-1111-1111-1111-111111111111"), new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "baran@smartfoodbox.local", "Suleyman Baran Okcuoglu", true, "demo_hash", new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "baran" });

            migrationBuilder.InsertData(
                table: "FoodBoxes",
                columns: new[] { "Id", "BatteryLevel", "ConnectionStatus", "CreatedAt", "DeviceCode", "FirmwareVersion", "IsActive", "IsLidOpen", "LastSeenAt", "LidOpenedAt", "MacAddress", "Name", "SerialNumber", "UserId" },
                values: new object[] { new Guid("22222222-2222-2222-2222-222222222222"), 100, "Offline", new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), "box-01", "1.0.0", true, false, null, null, "AA:BB:CC:DD:EE:01", "Main Kitchen Box", "SFB-2026-001", new Guid("11111111-1111-1111-1111-111111111111") });

            migrationBuilder.InsertData(
                table: "Sensors",
                columns: new[] { "Id", "BoxId", "CreatedAt", "IsActive", "LastCalibrationAt", "SensorType", "SerialNumber", "Unit" },
                values: new object[,]
                {
                    { new Guid("33333333-3333-3333-3333-333333333331"), new Guid("22222222-2222-2222-2222-222222222222"), new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, null, "Temperature", "TMP-01", "C" },
                    { new Guid("33333333-3333-3333-3333-333333333332"), new Guid("22222222-2222-2222-2222-222222222222"), new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, null, "Humidity", "HUM-01", "%" }
                });

            migrationBuilder.InsertData(
                table: "AlertRules",
                columns: new[] { "Id", "BoxId", "ComparisonOperator", "CreatedAt", "IsEnabled", "RuleType", "SensorId", "ThresholdValue" },
                values: new object[] { new Guid("44444444-4444-4444-4444-444444444441"), new Guid("22222222-2222-2222-2222-222222222222"), ">", new DateTime(2026, 11, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "TEMP_HIGH", new Guid("33333333-3333-3333-3333-333333333331"), 8.0 });
        }
    }
}
