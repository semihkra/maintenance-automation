using Microsoft.EntityFrameworkCore;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;
using MaintenanceAutomation.Infrastructure.Persistence;

namespace MaintenanceAutomation.Infrastructure.Persistence.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _db;
    public CustomerRepository(AppDbContext db) { _db = db; }

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Customers.FindAsync(new object[] { id }, ct);

    public async Task<IEnumerable<Customer>> GetAllAsync(string? search, CancellationToken ct = default)
    {
        var query = _db.Customers.Where(c => !c.IsDeleted).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(c => c.FullName.Contains(search) || c.CompanyName.Contains(search));
        return await query.OrderBy(c => c.FullName).ToListAsync(ct);
    }

    public async Task AddAsync(Customer customer, CancellationToken ct = default)
        => await _db.Customers.AddAsync(customer, ct);

    public void Update(Customer customer) => _db.Customers.Update(customer);
    public void Delete(Customer customer) => _db.Customers.Remove(customer);
}

public class DeviceRepository : IDeviceRepository
{
    private readonly AppDbContext _db;
    public DeviceRepository(AppDbContext db) { _db = db; }

    public async Task<Device?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Devices
            .Include(d => d.Customer)
            .Include(d => d.ElevatorDetail)
            .Include(d => d.BoilerDetail)
            .Include(d => d.WaterPurifierDetail)
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IEnumerable<Device>> GetAllAsync(Guid? customerId, CancellationToken ct = default)
    {
        var query = _db.Devices
            .Include(d => d.Customer)
            .Include(d => d.ElevatorDetail)
            .Include(d => d.BoilerDetail)
            .Include(d => d.WaterPurifierDetail)
            .Where(d => !d.IsDeleted)
            .AsQueryable();
        if (customerId.HasValue)
            query = query.Where(d => d.CustomerId == customerId.Value);
        return await query.OrderBy(d => d.NextMaintenanceDueDate).ToListAsync(ct);
    }

    public async Task<IEnumerable<Device>> GetDueForMaintenanceAsync(DateTime cutoffDate, CancellationToken ct = default)
        => await _db.Devices
            .Include(d => d.Customer)
            .Include(d => d.WaterPurifierDetail)
            .Where(d => !d.IsDeleted && d.NextMaintenanceDueDate.HasValue && d.NextMaintenanceDueDate.Value <= cutoffDate)
            .ToListAsync(ct);

    public async Task AddAsync(Device device, CancellationToken ct = default)
        => await _db.Devices.AddAsync(device, ct);

    public void Update(Device device) => _db.Devices.Update(device);
    public void Delete(Device device) => _db.Devices.Remove(device);
}

public class MaintenanceRecordRepository : IMaintenanceRecordRepository
{
    private readonly AppDbContext _db;
    public MaintenanceRecordRepository(AppDbContext db) { _db = db; }

    public async Task<IEnumerable<MaintenanceRecord>> GetAsync(Guid? customerId, Guid? deviceId, DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = _db.MaintenanceRecords
            .Include(r => r.Device).ThenInclude(d => d.Customer)
            .Include(r => r.CostItems)
            .Where(r => !r.IsTaskCleared && (r.Status == MaintenanceStatus.Completed || r.Status == MaintenanceStatus.Incomplete))
            .AsQueryable();
        if (deviceId.HasValue)
            query = query.Where(r => r.DeviceId == deviceId.Value);
        if (customerId.HasValue)
            query = query.Where(r => r.Device.CustomerId == customerId.Value);
        if (from.HasValue)
            query = query.Where(r => r.MaintenanceDate >= from.Value);
        if (to.HasValue)
            query = query.Where(r => r.MaintenanceDate <= to.Value);
        return await query.OrderByDescending(r => r.MaintenanceDate).ToListAsync(ct);
    }

    public async Task<IEnumerable<MaintenanceRecord>> GetByMonthAsync(int year, int month, CancellationToken ct = default)
        => await _db.MaintenanceRecords
            .Include(r => r.CostItems)
            .Include(r => r.Device).ThenInclude(d => d.Customer).ThenInclude(c => c.OwnerUser)
            .Where(r => r.CompletedDate.HasValue && r.CompletedDate.Value.Year == year && r.CompletedDate.Value.Month == month)
            .ToListAsync(ct);

    public async Task AddAsync(MaintenanceRecord record, CancellationToken ct = default)
        => await _db.MaintenanceRecords.AddAsync(record, ct);

    public void Update(MaintenanceRecord record)
        => _db.MaintenanceRecords.Update(record);

    public async Task<MaintenanceRecord?> GetByIdWithNavigationsAsync(Guid id, CancellationToken ct = default)
        => await _db.MaintenanceRecords
            .Include(r => r.Device).ThenInclude(d => d.Customer)
            .Include(r => r.CostItems)
            .Include(r => r.AssignedTechnician)
            .Include(r => r.CreatedByUser)
            .FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IEnumerable<MaintenanceRecord>> GetTasksAsync(
        MaintenanceStatus? status, Guid? deviceId, Guid? assignedTechnicianUserId, CancellationToken ct = default)
    {
        var query = _db.MaintenanceRecords
            .Include(r => r.Device).ThenInclude(d => d.Customer)
            .Include(r => r.CostItems)
            .Include(r => r.AssignedTechnician)
            .Include(r => r.CreatedByUser)
            .Where(r => !r.Device.IsDeleted && !r.IsTaskCleared)
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(r => r.Status == status.Value);
        if (deviceId.HasValue)
            query = query.Where(r => r.DeviceId == deviceId.Value);
        if (assignedTechnicianUserId.HasValue)
            query = query.Where(r => r.AssignedTechnicianUserId == assignedTechnicianUserId.Value);

        return await query.OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
    }

    public async Task AddCostItemAsync(MaintenanceCostItem item, CancellationToken ct = default)
        => await _db.MaintenanceCostItems.AddAsync(item, ct);
}

public class AppUserRepository : IAppUserRepository
{
    private readonly AppDbContext _db;
    public AppUserRepository(AppDbContext db) { _db = db; }

    public async Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.AppUsers
            .Include(u => u.OwnerUser)
            .FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<AppUser?> GetByEmailAsync(string email, CancellationToken ct = default)
        => await _db.AppUsers.FirstOrDefaultAsync(u => u.Email == email, ct);

    public async Task<IEnumerable<AppUser>> GetAllAsync(CancellationToken ct = default)
        => await _db.AppUsers
            .Include(u => u.OwnerUser)
            .Where(u => !u.IsDeleted)
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

    public async Task<IEnumerable<AppUser>> GetByRoleAsync(UserRole role, CancellationToken ct = default)
        => await _db.AppUsers
            .Include(u => u.OwnerUser)
            .Where(u => u.Role == role && !u.IsDeleted)
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

    public async Task<IEnumerable<AppUser>> GetTechniciansByOwnerAsync(Guid ownerUserId, CancellationToken ct = default)
        => await _db.AppUsers
            .Where(u => u.Role == UserRole.Technician && u.OwnerUserId == ownerUserId && !u.IsDeleted)
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

    public async Task AddAsync(AppUser user, CancellationToken ct = default)
        => await _db.AppUsers.AddAsync(user, ct);

    public void Update(AppUser user) => _db.AppUsers.Update(user);
}

public class ServiceOrderRepository : IServiceOrderRepository
{
    private readonly AppDbContext _db;
    public ServiceOrderRepository(AppDbContext db) { _db = db; }

    public async Task<ServiceOrder?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.ServiceOrders
            .Include(o => o.Customer)
            .Include(o => o.Device)
            .Include(o => o.CostItems)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IEnumerable<ServiceOrder>> GetAsync(DateTime? from, DateTime? to, CancellationToken ct = default)
    {
        var query = _db.ServiceOrders
            .Include(o => o.Customer)
            .Include(o => o.Device)
            .Include(o => o.CostItems)
            .AsQueryable();
        if (from.HasValue) query = query.Where(o => o.JobDate >= from.Value);
        if (to.HasValue) query = query.Where(o => o.JobDate <= to.Value);
        return await query.OrderByDescending(o => o.JobDate).ToListAsync(ct);
    }

    public async Task<IEnumerable<ServiceOrder>> GetByMonthAsync(int year, int month, CancellationToken ct = default)
        => await _db.ServiceOrders
            .Include(o => o.CostItems)
            .Include(o => o.Customer).ThenInclude(c => c.OwnerUser)
            .Where(o => o.JobDate.Year == year && o.JobDate.Month == month)
            .ToListAsync(ct);

    public async Task AddAsync(ServiceOrder order, CancellationToken ct = default)
        => await _db.ServiceOrders.AddAsync(order, ct);

    public void Update(ServiceOrder order) => _db.ServiceOrders.Update(order);
}

public class NotificationLogRepository : INotificationLogRepository
{
    private readonly AppDbContext _db;
    public NotificationLogRepository(AppDbContext db) { _db = db; }

    public async Task<IEnumerable<NotificationLog>> GetAsync(DateTime? from, DateTime? to, Guid? ownerUserId = null, CancellationToken ct = default)
    {
        var query = _db.NotificationLogs
            .Include(l => l.Customer).ThenInclude(c => c.OwnerUser)
            .Include(l => l.Device)
            .AsQueryable();
        if (from.HasValue) query = query.Where(l => l.SentAt >= from.Value);
        if (to.HasValue) query = query.Where(l => l.SentAt <= to.Value);
        if (ownerUserId.HasValue) query = query.Where(l => l.Customer.OwnerUserId == ownerUserId.Value);
        return await query.OrderByDescending(l => l.SentAt).ToListAsync(ct);
    }

    public async Task AddAsync(NotificationLog log, CancellationToken ct = default)
        => await _db.NotificationLogs.AddAsync(log, ct);

    public async Task<bool> ExistsAsync(Guid deviceId, NotificationType type, DateTime targetDueDate, CancellationToken ct = default)
        => await _db.NotificationLogs.AnyAsync(
            l => l.DeviceId == deviceId && l.Type == type &&
                 (l.TargetDueDate == targetDueDate ||
                  (l.TargetDueDate == null && l.SentAt.Date == targetDueDate.Date)), ct);
}
