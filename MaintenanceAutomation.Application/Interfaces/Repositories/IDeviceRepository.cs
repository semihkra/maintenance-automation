using MaintenanceAutomation.Domain.Entities;

namespace MaintenanceAutomation.Application.Interfaces.Repositories;

public interface IDeviceRepository
{
    Task<Device?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<Device>> GetAllAsync(Guid? customerId, CancellationToken ct = default);
    Task<IEnumerable<Device>> GetDueForMaintenanceAsync(DateTime cutoffDate, CancellationToken ct = default);
    Task AddAsync(Device device, CancellationToken ct = default);
    void Update(Device device);
    void Delete(Device device);
}
