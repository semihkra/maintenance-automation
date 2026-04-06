using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MaintenanceAutomation.Infrastructure.Services;

public sealed class SystemNotificationSender : INotificationSender
{
    private readonly ILogger<SystemNotificationSender> _logger;

    public SystemNotificationSender(ILogger<SystemNotificationSender> logger)
        => _logger = logger;

    public Task SendAsync(
        string recipient,
        string subject,
        string body,
        NotificationType type,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[SYSTEM] Recipient: {Recipient} | Subject: {Subject}",
            recipient, subject);

        return Task.CompletedTask;
    }
}
