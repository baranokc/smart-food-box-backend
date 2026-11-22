using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFoodBox.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddConsumptionAndWasteLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConsumptionHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BoxId = table.Column<Guid>(type: "uuid", nullable: false),
                    FoodItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    FoodName = table.Column<string>(type: "text", nullable: false),
                    ConsumedQuantity = table.Column<double>(type: "double precision", nullable: false),
                    QuantityUnit = table.Column<string>(type: "text", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumptionHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsumptionHistories_FoodBoxes_BoxId",
                        column: x => x.BoxId,
                        principalTable: "FoodBoxes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ConsumptionHistories_FoodItems_FoodItemId",
                        column: x => x.FoodItemId,
                        principalTable: "FoodItems",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FoodWasteLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BoxId = table.Column<Guid>(type: "uuid", nullable: false),
                    FoodItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    FoodName = table.Column<string>(type: "text", nullable: false),
                    WastedQuantity = table.Column<double>(type: "double precision", nullable: false),
                    QuantityUnit = table.Column<string>(type: "text", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    LoggedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FoodWasteLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FoodWasteLogs_FoodBoxes_BoxId",
                        column: x => x.BoxId,
                        principalTable: "FoodBoxes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FoodWasteLogs_FoodItems_FoodItemId",
                        column: x => x.FoodItemId,
                        principalTable: "FoodItems",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConsumptionHistories_BoxId",
                table: "ConsumptionHistories",
                column: "BoxId");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumptionHistories_FoodItemId",
                table: "ConsumptionHistories",
                column: "FoodItemId");

            migrationBuilder.CreateIndex(
                name: "IX_FoodWasteLogs_BoxId",
                table: "FoodWasteLogs",
                column: "BoxId");

            migrationBuilder.CreateIndex(
                name: "IX_FoodWasteLogs_FoodItemId",
                table: "FoodWasteLogs",
                column: "FoodItemId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsumptionHistories");

            migrationBuilder.DropTable(
                name: "FoodWasteLogs");
        }
    }
}
