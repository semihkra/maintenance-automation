using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Features.MaintenanceTasks.Queries;

public record GetMaintenanceTasksQuery(
    MaintenanceStatus? StatusFilter = null,
    Guid? DeviceId = null
) : IRequest<IEnumerable<MaintenanceTaskDto>>;

public class GetMaintenanceTasksHandler : IRequestHandler<GetMaintenanceTasksQuery, IEnumerable<MaintenanceTaskDto>>
{
    private readonly IMaintenanceRecordRepository _repo;
    private readonly ICurrentUserService _currentUser;

    public GetMaintenanceTasksHandler(IMaintenanceRecordRepository repo, ICurrentUserService currentUser)
    { _repo = repo; _currentUser = currentUser; }

    public async Task<IEnumerable<MaintenanceTaskDto>> Handle(GetMaintenanceTasksQuery req, CancellationToken ct)
    {
        Guid? technicianFilter = _currentUser.Role == UserRole.Technician
            ? _currentUser.UserId
            : null;

        Guid? createdByFilter = null;
        if (_currentUser.Role == UserRole.ShopOwner)
            createdByFilter = _currentUser.UserId;

        var records = await _repo.GetTasksAsync(req.StatusFilter, req.DeviceId, technicianFilter, ct);

        if (_currentUser.Role == UserRole.ShopOwner)
        {
            records = records.Where(r =>
                r.CreatedByUserId == _currentUser.UserId ||
                (r.AssignedTechnician != null && r.AssignedTechnician.OwnerUserId == _currentUser.UserId));
        }

        return records.Select(r => new MaintenanceTaskDto
        {
            Id = r.Id,
            DeviceId = r.DeviceId,
            DeviceModel = r.Device?.Model ?? "",
            CustomerName = r.Device?.Customer?.FullName ?? "",
            DeviceCategory = r.Device?.Category,
            Status = r.Status,
            Type = r.Type,
            PlannedDate = r.PlannedDate,
            CompletedDate = r.CompletedDate,
            MaintenanceDate = r.MaintenanceDate,
            Description = r.Description,
            AssignedTechnicianUserId = r.AssignedTechnicianUserId,
            AssignedTechnicianName = r.AssignedTechnician?.FullName,
            CreatedByUserId = r.CreatedByUserId,
            CreatedByUserName = r.CreatedByUser?.FullName,
            PersonnelCost = r.PersonnelCost,
            ChargedServiceFee = r.ChargedServiceFee,
            ExtraCostsTotal = r.ExtraCostsTotal,
            ProfitLoss = r.ProfitLoss,
            HasBilling = r.PersonnelCost.HasValue || r.ChargedServiceFee.HasValue || r.ExtraCostsTotal > 0,
            NextDueDateAfterThis = r.NextDueDateAfterThis
        });
    }
}

public record GetMaintenanceTaskDetailQuery(Guid Id) : IRequest<MaintenanceTaskDto>;

public class GetMaintenanceTaskDetailHandler : IRequestHandler<GetMaintenanceTaskDetailQuery, MaintenanceTaskDto>
{
    private readonly IMaintenanceRecordRepository _repo;
    private readonly ICurrentUserService _currentUser;

    public GetMaintenanceTaskDetailHandler(IMaintenanceRecordRepository repo, ICurrentUserService currentUser)
    { _repo = repo; _currentUser = currentUser; }

    public async Task<MaintenanceTaskDto> Handle(GetMaintenanceTaskDetailQuery req, CancellationToken ct)
    {
        var r = await _repo.GetByIdWithNavigationsAsync(req.Id, ct)
            ?? throw new KeyNotFoundException("Bakım kaydı bulunamadı.");

        if (_currentUser.Role == UserRole.Technician && r.AssignedTechnicianUserId != _currentUser.UserId)
            throw new UnauthorizedAccessException("Bu göreve erişim yetkiniz yok.");

        if (_currentUser.Role == UserRole.ShopOwner &&
            r.CreatedByUserId != _currentUser.UserId &&
            (r.AssignedTechnician == null || r.AssignedTechnician.OwnerUserId != _currentUser.UserId))
            throw new UnauthorizedAccessException("Bu göreve erişim yetkiniz yok.");

        return new MaintenanceTaskDto
        {
            Id = r.Id,
            DeviceId = r.DeviceId,
            DeviceModel = r.Device?.Model ?? "",
            CustomerName = r.Device?.Customer?.FullName ?? "",
            DeviceCategory = r.Device?.Category,
            Status = r.Status,
            Type = r.Type,
            PlannedDate = r.PlannedDate,
            CompletedDate = r.CompletedDate,
            MaintenanceDate = r.MaintenanceDate,
            Description = r.Description,
            AssignedTechnicianUserId = r.AssignedTechnicianUserId,
            AssignedTechnicianName = r.AssignedTechnician?.FullName,
            CreatedByUserId = r.CreatedByUserId,
            CreatedByUserName = r.CreatedByUser?.FullName,
            PersonnelCost = r.PersonnelCost,
            ChargedServiceFee = r.ChargedServiceFee,
            ExtraCostsTotal = r.ExtraCostsTotal,
            ProfitLoss = r.ProfitLoss,
            HasBilling = r.PersonnelCost.HasValue || r.ChargedServiceFee.HasValue || r.ExtraCostsTotal > 0,
            NextDueDateAfterThis = r.NextDueDateAfterThis
        };
    }
}
