using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces.Repositories;

namespace MaintenanceAutomation.Application.Features.ServiceOrders.Queries;

public record GetServiceOrdersQuery(DateTime? From, DateTime? To) : IRequest<IEnumerable<ServiceOrderDto>>;

public class GetServiceOrdersQueryHandler : IRequestHandler<GetServiceOrdersQuery, IEnumerable<ServiceOrderDto>>
{
    private readonly IServiceOrderRepository _repo;
    public GetServiceOrdersQueryHandler(IServiceOrderRepository repo) { _repo = repo; }

    public async Task<IEnumerable<ServiceOrderDto>> Handle(GetServiceOrdersQuery request, CancellationToken cancellationToken)
    {
        var orders = await _repo.GetAsync(request.From, request.To, cancellationToken);
        return orders.Select(o => new ServiceOrderDto
        {
            Id = o.Id,
            CustomerId = o.CustomerId,
            CustomerName = o.Customer?.FullName ?? "",
            DeviceId = o.DeviceId,
            DeviceModel = o.Device?.Model ?? "",
            JobDate = o.JobDate,
            PersonnelCost = o.PersonnelCost,
            ChargedServiceFee = o.ChargedServiceFee,
            ExtraCostsTotal = o.CostItems.Sum(x => x.Amount),
            ProfitLoss = o.ProfitLoss,
            Notes = o.Notes,
            CostItems = o.CostItems.Select(ci => new ServiceOrderCostItemDto
            {
                Id = ci.Id, Description = ci.Description, Amount = ci.Amount
            }).ToList(),
            MaintenanceRecordId = o.MaintenanceRecordId
        });
    }
}

public record GetMonthlyProfitQuery(int Year, int Month) : IRequest<MonthlyProfitReportDto>;

public class GetMonthlyProfitQueryHandler : IRequestHandler<GetMonthlyProfitQuery, MonthlyProfitReportDto>
{
    private readonly IMaintenanceRecordRepository _repo;
    private readonly MaintenanceAutomation.Application.Interfaces.ICurrentUserService _currentUser;
    public GetMonthlyProfitQueryHandler(IMaintenanceRecordRepository repo, MaintenanceAutomation.Application.Interfaces.ICurrentUserService currentUser) { _repo = repo; _currentUser = currentUser; }

    public async Task<MonthlyProfitReportDto> Handle(GetMonthlyProfitQuery request, CancellationToken cancellationToken)
    {
        var records = await _repo.GetByMonthAsync(request.Year, request.Month, cancellationToken);
        var list = records.ToList();

        var breakdown = new List<ShopOwnerProfitDto>();
        if (_currentUser.Role == Domain.Enums.UserRole.Admin)
        {
            var ownersGroup = list
                .Where(x => x.Device?.Customer != null && x.Device.Customer.OwnerUserId != null)
                .GroupBy(x => new { Id = x.Device.Customer.OwnerUserId.Value, Name = x.Device.Customer.OwnerUser?.FullName ?? "Bilinmiyor" });

            breakdown = ownersGroup.Select(g => new ShopOwnerProfitDto
            {
                OwnerUserId = g.Key.Id,
                OwnerName = g.Key.Name,
                Revenue = g.Sum(x => x.ChargedServiceFee ?? 0m),
                Profit = g.Sum(x => (x.ChargedServiceFee ?? 0m) - (x.PersonnelCost ?? 0m) - (x.CostItems?.Sum(ci => ci.Amount) ?? 0m))
            }).ToList();
        }

        return new MonthlyProfitReportDto
        {
            Year = request.Year,
            Month = request.Month,
            TotalRevenue = list.Sum(r => r.ChargedServiceFee ?? 0m),
            TotalPersonnelCost = list.Sum(r => r.PersonnelCost ?? 0m),
            TotalExtraCosts = list.Sum(r => r.CostItems?.Sum(ci => ci.Amount) ?? 0m),
            OrderCount = list.Count,
            Breakdown = breakdown
        };
    }
}
