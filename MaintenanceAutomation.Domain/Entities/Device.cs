using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Domain.Entities;

public class Device : BaseEntity
{
    public Guid CustomerId { get; set; }
    public DeviceCategory Category { get; set; } = DeviceCategory.Elevator;

    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime InstallDate { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public int MaintenanceIntervalDays { get; set; } = 365;
    public DateTime? NextMaintenanceDueDate { get; set; }
    public string? Notes { get; set; }
    public bool IsDeleted { get; set; } = false;

    public Customer Customer { get; set; } = null!;
    public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();
    public ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();

    public ElevatorDetail? ElevatorDetail { get; set; }
    public BoilerDetail? BoilerDetail { get; set; }
    public WaterPurifierDetail? WaterPurifierDetail { get; set; }

    public void CalculateNextDueDate()
    {
        var baseDate = LastMaintenanceDate ?? InstallDate;
        NextMaintenanceDueDate = baseDate.AddDays(MaintenanceIntervalDays);
    }
}
