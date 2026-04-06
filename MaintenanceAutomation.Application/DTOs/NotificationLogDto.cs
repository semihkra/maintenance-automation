using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.DTOs;

public class NotificationLogDto
{
    public Guid Id { get; set; }
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string? OwnerName { get; set; }
    public Guid DeviceId { get; set; }
    public string DeviceModel { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public DateTime SentAt { get; set; }
    public NotificationStatus Status { get; set; }
    public string? ErrorMessage { get; set; }
}
