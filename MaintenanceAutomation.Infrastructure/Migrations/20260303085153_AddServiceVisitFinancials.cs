using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaintenanceAutomation.Infrastructure.Migrations
{
    /// <summary>
    /// Empty migration — the schema changes (MaintenanceCostItems table, PersonnelCost,
    /// ChargedServiceFee, Type columns on MaintenanceRecords) were applied by a prior
    /// migration (AddMaintenanceBillingFields). This file is kept only for EF Core
    /// model-snapshot consistency. Do NOT delete.
    /// </summary>
    public partial class AddServiceVisitFinancials : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
