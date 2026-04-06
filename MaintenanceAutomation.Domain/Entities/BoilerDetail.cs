using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Domain.Entities;

public class BoilerDetail
{
    public Guid DeviceId { get; set; }

    public string? Brand { get; set; }
    public FuelType FuelType { get; set; } = FuelType.NaturalGas;
    public bool IsHermetic { get; set; }

    public Device Device { get; set; } = null!;
}
