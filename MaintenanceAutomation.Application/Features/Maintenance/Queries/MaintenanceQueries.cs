using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces.Repositories;

namespace MaintenanceAutomation.Application.Features.Maintenance.Queries;

public record GetMaintenanceRecordsQuery(
    Guid? CustomerId,
    Guid? DeviceId,
    DateTime? From,
    DateTime? To
) : IRequest<IEnumerable<MaintenanceRecordDto>>;

public class GetMaintenanceRecordsQueryHandler : IRequestHandler<GetMaintenanceRecordsQuery, IEnumerable<MaintenanceRecordDto>>
{
    private readonly IMaintenanceRecordRepository _repo;
    public GetMaintenanceRecordsQueryHandler(IMaintenanceRecordRepository repo) { _repo = repo; }

    public async Task<IEnumerable<MaintenanceRecordDto>> Handle(GetMaintenanceRecordsQuery request, CancellationToken cancellationToken)
    {
        var records = await _repo.GetAsync(request.CustomerId, request.DeviceId, request.From, request.To, cancellationToken);
        return records.Select(r => new MaintenanceRecordDto
        {
            Id = r.Id,
            DeviceId = r.DeviceId,
            DeviceModel = r.Device?.Model ?? "",
            CustomerName = r.Device?.Customer?.FullName ?? "",
            MaintenanceDate = r.MaintenanceDate,
            Description = r.Description,
            MarkedAsDoneByUserId = r.MarkedAsDoneByUserId,
            NextDueDateAfterThis = r.NextDueDateAfterThis,
            Type = r.Type,
            PersonnelCost = r.PersonnelCost,
            ChargedServiceFee = r.ChargedServiceFee,
            ExtraCostsTotal = r.ExtraCostsTotal,
            ProfitLoss = r.ProfitLoss,
            HasBilling = r.PersonnelCost.HasValue || r.ChargedServiceFee.HasValue || r.ExtraCostsTotal > 0
        });
    }
}
