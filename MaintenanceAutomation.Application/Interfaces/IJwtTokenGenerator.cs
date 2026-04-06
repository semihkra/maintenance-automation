using MaintenanceAutomation.Domain.Entities;

namespace MaintenanceAutomation.Application.Interfaces;

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) Generate(AppUser user);
}
