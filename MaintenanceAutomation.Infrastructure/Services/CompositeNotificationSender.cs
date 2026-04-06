using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MaintenanceAutomation.Infrastructure.Services;

public sealed class CompositeNotificationSender : INotificationSender
{
    private readonly IEnumerable<INotificationSender> _senders;
    private readonly ILogger<CompositeNotificationSender> _logger;

    public CompositeNotificationSender(
        IEnumerable<INotificationSender> senders,
        ILogger<CompositeNotificationSender> logger)
    {
        _senders = senders;
        _logger = logger;
    }

    public async Task SendAsync(
        string recipient,
        string subject,
        string body,
        NotificationType type,
        CancellationToken cancellationToken = default)
    {
        foreach (var sender in _senders)
        {
            try
            {
                await sender.SendAsync(recipient, subject, body, type, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Notification sender {Sender} failed for recipient {Recipient}",
                    sender.GetType().Name, recipient);
            }
        }
    }
}
