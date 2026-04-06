using MaintenanceAutomation.Application.Interfaces;

namespace MaintenanceAutomation.Infrastructure.Services;

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
    public DateTime Now    => DateTime.Now;
}
