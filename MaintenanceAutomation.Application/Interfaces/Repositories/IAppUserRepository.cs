using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Interfaces.Repositories;

public interface IAppUserRepository
{
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<IEnumerable<AppUser>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<AppUser>> GetByRoleAsync(UserRole role, CancellationToken ct = default);
    Task<IEnumerable<AppUser>> GetTechniciansByOwnerAsync(Guid ownerUserId, CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
    void Update(AppUser user);
}
