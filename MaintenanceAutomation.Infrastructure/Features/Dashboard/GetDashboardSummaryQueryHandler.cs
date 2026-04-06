using MediatR;
using Microsoft.EntityFrameworkCore;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Features.Dashboard.Queries;
using MaintenanceAutomation.Infrastructure.Persistence;

namespace MaintenanceAutomation.Infrastructure.Features.Dashboard;

internal sealed class GetDashboardSummaryQueryHandler
    : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryDto>
{
    private readonly AppDbContext _db;
    private readonly MaintenanceAutomation.Application.Interfaces.ICurrentUserService _currentUser;

    public GetDashboardSummaryQueryHandler(AppDbContext db, MaintenanceAutomation.Application.Interfaces.ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<DashboardSummaryDto> Handle(
        GetDashboardSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var now        = DateTime.UtcNow;
        var in7Days    = now.AddDays(7);
        var monthStart = new DateTime(request.Year, request.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var monthEnd   = monthStart.AddMonths(1);

        var totalCustomersTask = _db.Customers
            .CountAsync(cancellationToken);

        var totalDevicesTask = _db.Devices
            .CountAsync(cancellationToken);

        var upcomingTask = _db.Devices
            .CountAsync(d =>
                d.NextMaintenanceDueDate.HasValue &&
                d.NextMaintenanceDueDate.Value >= now &&
                d.NextMaintenanceDueDate.Value <= in7Days,
                cancellationToken);

        var overdueTask = _db.Devices
            .CountAsync(d =>
                d.NextMaintenanceDueDate.HasValue &&
                d.NextMaintenanceDueDate.Value < now,
                cancellationToken);

        var revenueTask = _db.MaintenanceRecords
            .Where(o => o.MaintenanceDate >= monthStart && o.MaintenanceDate < monthEnd && (o.Status == Domain.Enums.MaintenanceStatus.Completed || o.Status == Domain.Enums.MaintenanceStatus.Incomplete))
            .SumAsync(o => (decimal?)o.ChargedServiceFee, cancellationToken);

        var profitTask = _db.MaintenanceRecords
            .Where(o => o.MaintenanceDate >= monthStart && o.MaintenanceDate < monthEnd && (o.Status == Domain.Enums.MaintenanceStatus.Completed || o.Status == Domain.Enums.MaintenanceStatus.Incomplete))
            .SumAsync(o => (decimal?)(o.ChargedServiceFee - (o.PersonnelCost ?? 0) - o.ExtraCostsTotal), cancellationToken);

        await Task.WhenAll(
            totalCustomersTask, totalDevicesTask,
            upcomingTask, overdueTask,
            revenueTask, profitTask);

        var breakdown = new List<ShopOwnerProfitDto>();
        if (_currentUser.Role == Domain.Enums.UserRole.Admin)
        {
            var ownersData = await _db.MaintenanceRecords
                .Where(o => o.MaintenanceDate >= monthStart && o.MaintenanceDate < monthEnd && 
                            (o.Status == Domain.Enums.MaintenanceStatus.Completed || o.Status == Domain.Enums.MaintenanceStatus.Incomplete) &&
                            o.Device != null && o.Device.Customer != null && o.Device.Customer.OwnerUserId != null)
                .GroupBy(o => new { Id = o.Device.Customer.OwnerUserId.Value, Name = o.Device.Customer.OwnerUser.FullName })
                .Select(g => new ShopOwnerProfitDto
                {
                    OwnerUserId = g.Key.Id,
                    OwnerName = g.Key.Name,
                    Revenue = g.Sum(x => x.ChargedServiceFee ?? 0m),
                    Profit = g.Sum(x => (x.ChargedServiceFee ?? 0m) - (x.PersonnelCost ?? 0m) - x.ExtraCostsTotal)
                })
                .ToListAsync(cancellationToken);

            breakdown = ownersData;
        }

        return new DashboardSummaryDto
        {
            TotalCustomers       = totalCustomersTask.Result,
            TotalDevices         = totalDevicesTask.Result,
            UpcomingMaintenances = upcomingTask.Result,
            OverdueMaintenances  = overdueTask.Result,
            MonthlyRevenue       = revenueTask.Result ?? 0m,
            MonthlyProfit        = profitTask.Result  ?? 0m,
            Breakdown            = breakdown
        };
    }
}
