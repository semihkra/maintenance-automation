using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MaintenanceAutomation.Infrastructure.Services;

public class MockNotificationSender : INotificationSender
{
    private readonly ILogger<MockNotificationSender> _logger;

    public MockNotificationSender(ILogger<MockNotificationSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string recipient, string subject, string body, NotificationType type, CancellationToken cancellationToken = default)
    {
        var channel = type == NotificationType.Email ? "EMAIL" : "SMS";
        _logger.LogInformation("[MOCK {Channel}] To: {Recipient} | Subject: {Subject} | Body: {Body}",
            channel, MaskRecipient(recipient), subject, body);
        return Task.CompletedTask;
    }

    private static string MaskRecipient(string recipient)
    {
        if (recipient.Length <= 4) return "****";
        return recipient[..3] + new string('*', recipient.Length - 4) + recipient[^1];
    }
}
