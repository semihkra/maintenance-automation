using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Interfaces;

public interface INotificationSender
{
    Task SendAsync(string recipient, string subject, string body, NotificationType type, CancellationToken cancellationToken = default);
}
