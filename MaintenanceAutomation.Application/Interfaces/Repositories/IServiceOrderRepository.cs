using MaintenanceAutomation.Domain.Entities;

namespace MaintenanceAutomation.Application.Interfaces.Repositories;

public interface IServiceOrderRepository
{
    Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<ServiceOrder>> GetAsync(DateTime? from, DateTime? to, CancellationToken ct = default);
    Task<IEnumerable<ServiceOrder>> GetByMonthAsync(int year, int month, CancellationToken ct = default);
    Task AddAsync(ServiceOrder order, CancellationToken ct = default);
    void Update(ServiceOrder order);
}
