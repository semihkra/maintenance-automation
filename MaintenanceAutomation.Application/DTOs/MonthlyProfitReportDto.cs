namespace MaintenanceAutomation.Application.DTOs;

public class MonthlyProfitReportDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalPersonnelCost { get; set; }
    public decimal TotalExtraCosts { get; set; }
    public decimal TotalCost => TotalPersonnelCost + TotalExtraCosts;
    public decimal NetProfitLoss => TotalRevenue - TotalCost;
    public int OrderCount { get; set; }
    public List<ShopOwnerProfitDto> Breakdown { get; set; } = new();
}
