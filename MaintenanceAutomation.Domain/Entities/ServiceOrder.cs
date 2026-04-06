namespace MaintenanceAutomation.Domain.Entities;

public class ServiceOrder : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Guid DeviceId { get; set; }
    public DateTime JobDate { get; set; }
    public decimal PersonnelCost { get; set; }
    public decimal ChargedServiceFee { get; set; }
    public string? Notes { get; set; }

    public Guid? MaintenanceRecordId { get; set; }

    public decimal ProfitLoss =>
        ChargedServiceFee - (PersonnelCost + CostItems.Sum(x => x.Amount));

    public Customer Customer { get; set; } = null!;
    public Device Device { get; set; } = null!;
    public MaintenanceRecord? MaintenanceRecord { get; set; }
    public ICollection<ServiceOrderCostItem> CostItems { get; set; } = new List<ServiceOrderCostItem>();
}
