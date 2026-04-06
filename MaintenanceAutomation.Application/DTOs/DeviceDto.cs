using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.DTOs;

public class DeviceDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int Category { get; set; }
    public string Model { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public DateTime InstallDate { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public int MaintenanceIntervalDays { get; set; }
    public DateTime? NextMaintenanceDueDate { get; set; }
    public string? Notes { get; set; }

    public ElevatorDetailDto? ElevatorDetail { get; set; }
    public BoilerDetailDto? BoilerDetail { get; set; }
    public WaterPurifierDetailDto? WaterPurifierDetail { get; set; }
}

public class ElevatorDetailDto
{
    public int FloorCount { get; set; }
    public decimal CapacityKg { get; set; }
    public bool HasEmergencySystem { get; set; }
}

public class BoilerDetailDto
{
    public string? Brand { get; set; }
    public int FuelType { get; set; }
    public bool IsHermetic { get; set; }
}

public class WaterPurifierDetailDto
{
    public int? FilterChangeIntervalDays { get; set; }
    public DateTime? LastFilterChangeDate { get; set; }
    public DateTime? NextFilterChangeDueDate { get; set; }
}
