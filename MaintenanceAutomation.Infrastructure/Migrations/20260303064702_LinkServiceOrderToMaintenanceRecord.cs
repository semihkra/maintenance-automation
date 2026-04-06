using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaintenanceAutomation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkServiceOrderToMaintenanceRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MaintenanceRecordId",
                table: "ServiceOrders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOrders_MaintenanceRecordId",
                table: "ServiceOrders",
                column: "MaintenanceRecordId",
                unique: true,
                filter: "[MaintenanceRecordId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_ServiceOrders_MaintenanceRecords_MaintenanceRecordId",
                table: "ServiceOrders",
                column: "MaintenanceRecordId",
                principalTable: "MaintenanceRecords",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServiceOrders_MaintenanceRecords_MaintenanceRecordId",
                table: "ServiceOrders");

            migrationBuilder.DropIndex(
                name: "IX_ServiceOrders_MaintenanceRecordId",
                table: "ServiceOrders");

            migrationBuilder.DropColumn(
                name: "MaintenanceRecordId",
                table: "ServiceOrders");
        }
    }
}
