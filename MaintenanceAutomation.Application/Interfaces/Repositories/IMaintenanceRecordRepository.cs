using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Interfaces.Repositories;

public interface IMaintenanceRecordRepository
{
    Task<IEnumerable<MaintenanceRecord>> GetAsync(Guid? customerId, Guid? deviceId, DateTime? from, DateTime? to, CancellationToken ct = default);
    Task<IEnumerable<MaintenanceRecord>> GetByMonthAsync(int year, int month, CancellationToken ct = default);
    Task AddAsync(MaintenanceRecord record, CancellationToken ct = default);
    void Update(MaintenanceRecord record);
    Task<MaintenanceRecord?> GetByIdWithNavigationsAsync(Guid id, CancellationToken ct = default);
    Task<IEnumerable<MaintenanceRecord>> GetTasksAsync(MaintenanceStatus? status, Guid? deviceId, Guid? assignedTechnicianUserId, CancellationToken ct = default);
    Task AddCostItemAsync(MaintenanceCostItem item, CancellationToken ct = default);
}
