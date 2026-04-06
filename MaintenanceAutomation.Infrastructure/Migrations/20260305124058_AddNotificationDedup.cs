using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaintenanceAutomation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationDedup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_DeviceId",
                table: "NotificationLogs");

            migrationBuilder.AddColumn<DateTime>(
                name: "TargetDueDate",
                table: "NotificationLogs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_DeviceId_Type_TargetDueDate",
                table: "NotificationLogs",
                columns: new[] { "DeviceId", "Type", "TargetDueDate" },
                unique: true,
                filter: "[TargetDueDate] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_DeviceId_Type_TargetDueDate",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "TargetDueDate",
                table: "NotificationLogs");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_DeviceId",
                table: "NotificationLogs",
                column: "DeviceId");
        }
    }
}
