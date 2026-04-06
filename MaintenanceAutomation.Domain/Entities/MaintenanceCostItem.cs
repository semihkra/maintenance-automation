namespace MaintenanceAutomation.Domain.Entities;

public class MaintenanceCostItem : BaseEntity
{
    public Guid MaintenanceRecordId { get; set; }
    public string Description { get; set; } = string.Empty;
    
    private decimal _amount;
    public decimal Amount 
    { 
        get => _amount; 
        set 
        {
            if (value < 0) throw new ArgumentException("Amount cannot be negative.");
            _amount = value;
        }
    }

    public MaintenanceRecord MaintenanceRecord { get; set; } = null!;
}
