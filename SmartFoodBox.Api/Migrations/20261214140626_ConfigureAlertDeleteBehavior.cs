using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFoodBox.Api.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureAlertDeleteBehavior : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AlertRules_Sensors_SensorId",
                table: "AlertRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Alerts_AlertRules_AlertRuleId",
                table: "Alerts");

            migrationBuilder.DropForeignKey(
                name: "FK_Alerts_Sensors_SensorId",
                table: "Alerts");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Alerts_AlertId",
                table: "Notifications");

            migrationBuilder.AddForeignKey(
                name: "FK_AlertRules_Sensors_SensorId",
                table: "AlertRules",
                column: "SensorId",
                principalTable: "Sensors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Alerts_AlertRules_AlertRuleId",
                table: "Alerts",
                column: "AlertRuleId",
                principalTable: "AlertRules",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Alerts_Sensors_SensorId",
                table: "Alerts",
                column: "SensorId",
                principalTable: "Sensors",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Alerts_AlertId",
                table: "Notifications",
                column: "AlertId",
                principalTable: "Alerts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AlertRules_Sensors_SensorId",
                table: "AlertRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Alerts_AlertRules_AlertRuleId",
                table: "Alerts");

            migrationBuilder.DropForeignKey(
                name: "FK_Alerts_Sensors_SensorId",
                table: "Alerts");

            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_Alerts_AlertId",
                table: "Notifications");

            migrationBuilder.AddForeignKey(
                name: "FK_AlertRules_Sensors_SensorId",
                table: "AlertRules",
                column: "SensorId",
                principalTable: "Sensors",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Alerts_AlertRules_AlertRuleId",
                table: "Alerts",
                column: "AlertRuleId",
                principalTable: "AlertRules",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Alerts_Sensors_SensorId",
                table: "Alerts",
                column: "SensorId",
                principalTable: "Sensors",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Alerts_AlertId",
                table: "Notifications",
                column: "AlertId",
                principalTable: "Alerts",
                principalColumn: "Id");
        }
    }
}
