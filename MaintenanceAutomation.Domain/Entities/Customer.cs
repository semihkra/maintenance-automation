namespace MaintenanceAutomation.Domain.Entities;

public class Customer : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;

    public string PhoneEncrypted { get; set; } = string.Empty;
    public string EmailEncrypted { get; set; } = string.Empty;

    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; } = false;

    public Guid? CompanyId { get; set; }

    public Guid? OwnerUserId { get; set; }

    public Company? Company { get; set; }
    public AppUser? OwnerUser { get; set; }
    public ICollection<Device> Devices { get; set; } = new List<Device>();
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();
    public ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}
