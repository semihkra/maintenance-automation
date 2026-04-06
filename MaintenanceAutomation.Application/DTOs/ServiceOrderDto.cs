namespace MaintenanceAutomation.Application.DTOs;

public class ServiceOrderDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public Guid DeviceId { get; set; }
    public string DeviceModel { get; set; } = string.Empty;
    public DateTime JobDate { get; set; }
    public decimal PersonnelCost { get; set; }
    public decimal ChargedServiceFee { get; set; }
    public decimal ExtraCostsTotal { get; set; }
    public decimal ProfitLoss { get; set; }
    public string? Notes { get; set; }
    public List<ServiceOrderCostItemDto> CostItems { get; set; } = new();
    public Guid? MaintenanceRecordId { get; set; }
}

public class ServiceOrderCostItemDto
{
    public Guid Id { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
