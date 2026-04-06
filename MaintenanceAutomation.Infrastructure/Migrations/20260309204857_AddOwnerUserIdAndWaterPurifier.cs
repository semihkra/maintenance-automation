using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaintenanceAutomation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerUserIdAndWaterPurifier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerUserId",
                table: "AppUsers",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WaterPurifierDetails",
                columns: table => new
                {
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FilterChangeIntervalDays = table.Column<int>(type: "int", nullable: true),
                    LastFilterChangeDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NextFilterChangeDueDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WaterPurifierDetails", x => x.DeviceId);
                    table.ForeignKey(
                        name: "FK_WaterPurifierDetails_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_OwnerUserId",
                table: "AppUsers",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AppUsers_Role_OwnerUserId",
                table: "AppUsers",
                columns: new[] { "Role", "OwnerUserId" });

            migrationBuilder.AddForeignKey(
                name: "FK_AppUsers_AppUsers_OwnerUserId",
                table: "AppUsers",
                column: "OwnerUserId",
                principalTable: "AppUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AppUsers_AppUsers_OwnerUserId",
                table: "AppUsers");

            migrationBuilder.DropTable(
                name: "WaterPurifierDetails");

            migrationBuilder.DropIndex(
                name: "IX_AppUsers_OwnerUserId",
                table: "AppUsers");

            migrationBuilder.DropIndex(
                name: "IX_AppUsers_Role_OwnerUserId",
                table: "AppUsers");

            migrationBuilder.DropColumn(
                name: "OwnerUserId",
                table: "AppUsers");
        }
    }
}
