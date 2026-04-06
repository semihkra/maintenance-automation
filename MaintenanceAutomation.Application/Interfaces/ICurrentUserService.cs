using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }
    string Email { get; }
    UserRole Role { get; }
    Guid? OwnerUserId { get; }
    DeviceCategory? Expertise { get; }
    bool IsAuthenticated { get; }
}
