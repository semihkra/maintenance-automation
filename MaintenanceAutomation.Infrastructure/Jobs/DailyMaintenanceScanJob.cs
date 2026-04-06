using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MaintenanceAutomation.Infrastructure.Jobs;

public class DailyMaintenanceScanJob
{
    private readonly IDeviceRepository _deviceRepo;
    private readonly INotificationLogRepository _notificationLogRepo;
    private readonly INotificationSender _notificationSender;
    private readonly IEncryptionService _enc;
    private readonly IUnitOfWork _uow;
    private readonly IClock _clock;
    private readonly IConfiguration _config;
    private readonly ILogger<DailyMaintenanceScanJob> _logger;

    public DailyMaintenanceScanJob(
        IDeviceRepository deviceRepo,
        INotificationLogRepository notificationLogRepo,
        INotificationSender notificationSender,
        IEncryptionService enc,
        IUnitOfWork uow,
        IClock clock,
        IConfiguration config,
        ILogger<DailyMaintenanceScanJob> logger)
    {
        _deviceRepo = deviceRepo;
        _notificationLogRepo = notificationLogRepo;
        _notificationSender = notificationSender;
        _enc = enc;
        _uow = uow;
        _clock = clock;
        _config = config;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        var leadDays = _config.GetValue<int>("Notification:LeadDays", 7);
        var cutoffDate = _clock.UtcNow.Date.AddDays(leadDays);

        _logger.LogInformation("Daily maintenance scan started. Cutoff: {Cutoff}", cutoffDate);

        var dueDevices = await _deviceRepo.GetDueForMaintenanceAsync(cutoffDate);

        foreach (var device in dueDevices)
        {
            await NotifyCustomer(device);
        }

        _logger.LogInformation("Daily maintenance scan finished. Processed {Count} devices.", dueDevices.Count());
    }

    private async Task NotifyCustomer(Device device)
    {
        if (!device.NextMaintenanceDueDate.HasValue)
            return;

        var targetDueDate = device.NextMaintenanceDueDate.Value.Date;

        if (await _notificationLogRepo.ExistsAsync(device.Id, NotificationType.Email, targetDueDate))
        {
            _logger.LogDebug(
                "Skipping notification for device {DeviceId} — already notified for due date {DueDate}",
                device.Id, targetDueDate);
            return;
        }

        string? emailRecipient = null;
        try
        {
            emailRecipient = _enc.Decrypt(device.Customer.EmailEncrypted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to decrypt email for customer {CustomerId}", device.CustomerId);
            return;
        }

        var subject = $"Bakım Hatırlatması - {device.Model}";
        var body = $"Sayın {device.Customer.FullName},\n\n"
                 + $"{device.Model} (S/N: {device.SerialNumber}) cihazınızın bakım tarihi yaklaşıyor.\n"
                 + $"Planlanan bakım tarihi: {device.NextMaintenanceDueDate:dd.MM.yyyy}\n\n"
                 + "Lütfen servis randevunuzu ayarlayınız.";

        await SendAndLog(device, emailRecipient, subject, body, NotificationType.Email, targetDueDate);
    }

    private async Task SendAndLog(Device device, string recipient, string subject, string body, NotificationType type, DateTime targetDueDate)
    {
        var log = new NotificationLog
        {
            CustomerId = device.CustomerId,
            DeviceId = device.Id,
            Type = type,
            SentAt = _clock.UtcNow,
            TargetDueDate = targetDueDate
        };

        try
        {
            await _notificationSender.SendAsync(recipient, subject, body, type);
            log.Status = NotificationStatus.Success;
        }
        catch (Exception ex)
        {
            log.Status = NotificationStatus.Fail;
            log.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Failed to send {Type} notification for device {DeviceId}", type, device.Id);
        }

        await _notificationLogRepo.AddAsync(log);
        await _uow.SaveChangesAsync();
    }
}
