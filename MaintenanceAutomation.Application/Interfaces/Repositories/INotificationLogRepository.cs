using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Interfaces.Repositories;

public interface INotificationLogRepository
{
    Task<IEnumerable<NotificationLog>> GetAsync(DateTime? from, DateTime? to, Guid? ownerUserId = null, CancellationToken ct = default);
    Task AddAsync(NotificationLog log, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid deviceId, NotificationType type, DateTime targetDueDate, CancellationToken ct = default);
}
