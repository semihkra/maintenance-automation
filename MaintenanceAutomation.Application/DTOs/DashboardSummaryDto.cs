namespace MaintenanceAutomation.Application.DTOs;

public sealed record DashboardSummaryDto
{
    public int TotalCustomers { get; init; }
    public int TotalDevices { get; init; }
    public int UpcomingMaintenances { get; init; }   
    public int OverdueMaintenances { get; init; }
    public decimal MonthlyRevenue { get; init; }
    public decimal MonthlyProfit { get; init; }
    public List<ShopOwnerProfitDto> Breakdown { get; init; } = new();
}

public sealed record ShopOwnerProfitDto
{
    public Guid OwnerUserId { get; init; }
    public string OwnerName { get; init; } = string.Empty;
    public decimal Revenue { get; init; }
    public decimal Profit { get; init; }
}
