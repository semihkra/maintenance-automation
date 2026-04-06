using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.DTOs;

public class AppUserDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? OwnerUserId { get; set; }
    public string? OwnerUserName { get; set; }
    public DeviceCategory? Expertise { get; set; }
}

public class LoginResultDto
{
    public string Token { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DeviceCategory? Expertise { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public class MaintenanceTaskDto
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public string DeviceModel { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DeviceCategory? DeviceCategory { get; set; }
    public MaintenanceStatus Status { get; set; }
    public MaintenanceRecordType Type { get; set; }
    public DateTime? PlannedDate { get; set; }
    public DateTime? CompletedDate { get; set; }
    public DateTime MaintenanceDate { get; set; }
    public string? Description { get; set; }

    public Guid? AssignedTechnicianUserId { get; set; }
    public string? AssignedTechnicianName { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public string? CreatedByUserName { get; set; }

    public decimal? PersonnelCost { get; set; }
    public decimal? ChargedServiceFee { get; set; }
    public decimal ExtraCostsTotal { get; set; }
    public decimal? ProfitLoss { get; set; }
    public bool HasBilling { get; set; }

    public DateTime? NextDueDateAfterThis { get; set; }
}
