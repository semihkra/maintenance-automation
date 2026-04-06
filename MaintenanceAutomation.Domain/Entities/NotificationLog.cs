using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Domain.Entities;

public class NotificationLog : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Guid DeviceId { get; set; }
    public NotificationType Type { get; set; }
    public DateTime SentAt { get; set; }
    public NotificationStatus Status { get; set; }
    public string? ErrorMessage { get; set; }

    public DateTime? TargetDueDate { get; set; }

    public Customer Customer { get; set; } = null!;
    public Device Device { get; set; } = null!;
}
