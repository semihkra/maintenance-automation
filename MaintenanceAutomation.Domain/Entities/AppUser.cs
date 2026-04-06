using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Domain.Entities;

public class AppUser : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Technician;
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; } = false;

    public DeviceCategory? Expertise { get; set; }

    public Guid? OwnerUserId { get; set; }
    public AppUser? OwnerUser { get; set; }
}
