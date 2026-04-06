using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaintenanceAutomation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CompositionRefactor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "CapacityKg",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "FloorCount",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "FuelType",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "HasEmergencySystem",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "IsHermetic",
                table: "Devices");

            migrationBuilder.AlterColumn<int>(
                name: "Category",
                table: "Devices",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateTable(
                name: "BoilerDetails",
                columns: table => new
                {
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Brand = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FuelType = table.Column<int>(type: "int", nullable: false),
                    IsHermetic = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoilerDetails", x => x.DeviceId);
                    table.ForeignKey(
                        name: "FK_BoilerDetails_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ElevatorDetails",
                columns: table => new
                {
                    DeviceId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FloorCount = table.Column<int>(type: "int", nullable: false),
                    CapacityKg = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    HasEmergencySystem = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElevatorDetails", x => x.DeviceId);
                    table.ForeignKey(
                        name: "FK_ElevatorDetails_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BoilerDetails");

            migrationBuilder.DropTable(
                name: "ElevatorDetails");

            migrationBuilder.AlterColumn<int>(
                name: "Category",
                table: "Devices",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "Devices",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CapacityKg",
                table: "Devices",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FloorCount",
                table: "Devices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FuelType",
                table: "Devices",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HasEmergencySystem",
                table: "Devices",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsHermetic",
                table: "Devices",
                type: "bit",
                nullable: true);
        }
    }
}
