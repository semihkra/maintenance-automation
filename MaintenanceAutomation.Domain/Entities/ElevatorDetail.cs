namespace MaintenanceAutomation.Domain.Entities;

public class ElevatorDetail
{
    public Guid DeviceId { get; set; }

    public int FloorCount { get; set; }
    public decimal CapacityKg { get; set; }
    public bool HasEmergencySystem { get; set; }

    public Device Device { get; set; } = null!;
}
