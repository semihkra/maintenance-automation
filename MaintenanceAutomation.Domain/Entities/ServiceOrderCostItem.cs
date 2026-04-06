namespace MaintenanceAutomation.Domain.Entities;

public class ServiceOrderCostItem : BaseEntity
{
    public Guid ServiceOrderId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }

    public ServiceOrder ServiceOrder { get; set; } = null!;
}
