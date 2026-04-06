using System.Security.Claims;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace MaintenanceAutomation.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

    public Guid UserId
    {
        get
        {
            var id = User?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(id, out var guid) ? guid : Guid.Empty;
        }
    }

    public string Email => User?.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

    public UserRole Role
    {
        get
        {
            var role = User?.FindFirstValue(ClaimTypes.Role)
                    ?? User?.FindFirstValue("role");
            return Enum.TryParse<UserRole>(role, out var r) ? r : UserRole.Technician;
        }
    }

    public Guid? OwnerUserId
    {
        get
        {
            var id = User?.FindFirstValue("ownerUserId");
            return Guid.TryParse(id, out var guid) ? guid : null;
        }
    }

    public DeviceCategory? Expertise
    {
        get
        {
            var exp = User?.FindFirstValue("expertise");
            return Enum.TryParse<DeviceCategory>(exp, out var res) ? res : null;
        }
    }
}
