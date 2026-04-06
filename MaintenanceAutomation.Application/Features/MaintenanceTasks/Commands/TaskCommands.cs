using FluentValidation;
using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Features.MaintenanceTasks.Commands;

public record CreateMaintenanceTaskCommand(
    Guid DeviceId,
    DateTime? PlannedDate,
    string? Description,
    MaintenanceRecordType Type
) : IRequest<MaintenanceTaskDto>;

public class CreateMaintenanceTaskValidator : AbstractValidator<CreateMaintenanceTaskCommand>
{
    public CreateMaintenanceTaskValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
    }
}

public class CreateMaintenanceTaskHandler : IRequestHandler<CreateMaintenanceTaskCommand, MaintenanceTaskDto>
{
    private readonly IDeviceRepository _deviceRepo;
    private readonly IMaintenanceRecordRepository _mrRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public CreateMaintenanceTaskHandler(
        IDeviceRepository deviceRepo, IMaintenanceRecordRepository mrRepo,
        ICurrentUserService currentUser, IUnitOfWork uow)
    {
        _deviceRepo = deviceRepo; _mrRepo = mrRepo;
        _currentUser = currentUser; _uow = uow;
    }

    public async Task<MaintenanceTaskDto> Handle(CreateMaintenanceTaskCommand req, CancellationToken ct)
    {
        var device = await _deviceRepo.GetByIdAsync(req.DeviceId, ct)
            ?? throw new KeyNotFoundException($"Cihaz bulunamadı: {req.DeviceId}");

        var record = new MaintenanceRecord
        {
            DeviceId = req.DeviceId,
            PlannedDate = req.PlannedDate ?? DateTime.UtcNow,
            MaintenanceDate = req.PlannedDate ?? DateTime.UtcNow,
            Description = req.Description,
            Type = req.Type,
            Status = MaintenanceStatus.Planned,
            CreatedByUserId = _currentUser.UserId
        };

        await _mrRepo.AddAsync(record, ct);
        await _uow.SaveChangesAsync(ct);

        return new MaintenanceTaskDto
        {
            Id = record.Id,
            DeviceId = record.DeviceId,
            DeviceModel = device.Model,
            CustomerName = device.Customer?.FullName ?? "",
            DeviceCategory = device.Category,
            Status = record.Status,
            Type = record.Type,
            PlannedDate = record.PlannedDate,
            MaintenanceDate = record.MaintenanceDate,
            Description = record.Description,
            CreatedByUserId = record.CreatedByUserId
        };
    }
}

public record AssignTechnicianCommand(Guid MaintenanceRecordId, Guid TechnicianUserId) : IRequest<MaintenanceTaskDto>;

public class AssignTechnicianValidator : AbstractValidator<AssignTechnicianCommand>
{
    public AssignTechnicianValidator()
    {
        RuleFor(x => x.MaintenanceRecordId).NotEmpty();
        RuleFor(x => x.TechnicianUserId).NotEmpty();
    }
}

public class AssignTechnicianHandler : IRequestHandler<AssignTechnicianCommand, MaintenanceTaskDto>
{
    private readonly IMaintenanceRecordRepository _mrRepo;
    private readonly IAppUserRepository _userRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public AssignTechnicianHandler(IMaintenanceRecordRepository mrRepo, IAppUserRepository userRepo,
        ICurrentUserService currentUser, IUnitOfWork uow)
    {
        _mrRepo = mrRepo; _userRepo = userRepo;
        _currentUser = currentUser; _uow = uow;
    }

    public async Task<MaintenanceTaskDto> Handle(AssignTechnicianCommand req, CancellationToken ct)
    {
        var record = await _mrRepo.GetByIdWithNavigationsAsync(req.MaintenanceRecordId, ct)
            ?? throw new KeyNotFoundException("Bakım kaydı bulunamadı.");

        var technician = await _userRepo.GetByIdAsync(req.TechnicianUserId, ct)
            ?? throw new KeyNotFoundException("Teknisyen bulunamadı.");

        if (technician.Role != UserRole.Technician)
            throw new InvalidOperationException("Sadece teknisyen rolündeki kullanıcılar atanabilir.");

        if (!technician.IsActive)
            throw new InvalidOperationException("Aktif olmayan kullanıcı atanamaz.");

        if (_currentUser.Role == UserRole.ShopOwner && technician.OwnerUserId != _currentUser.UserId)
            throw new InvalidOperationException("Bu teknisyen size ait değil, atanamaz.");

        record.AssignTechnician(req.TechnicianUserId);
        _mrRepo.Update(record);
        await _uow.SaveChangesAsync(ct);

        return MapToDto(record, technician.FullName);
    }

    private static MaintenanceTaskDto MapToDto(MaintenanceRecord r, string? techName = null) => new()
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
        AssignedTechnicianName = techName ?? r.AssignedTechnician?.FullName,
        CreatedByUserId = r.CreatedByUserId,
        PersonnelCost = r.PersonnelCost,
        ChargedServiceFee = r.ChargedServiceFee,
        ExtraCostsTotal = r.ExtraCostsTotal,
        ProfitLoss = r.ProfitLoss,
        HasBilling = r.PersonnelCost.HasValue || r.ChargedServiceFee.HasValue || r.ExtraCostsTotal > 0,
        NextDueDateAfterThis = r.NextDueDateAfterThis
    };
}

public record CompleteAssignedMaintenanceCommand(
    Guid MaintenanceRecordId,
    DateTime MaintenanceDate,
    string? Description,
    MaintenanceRecordType Type,
    decimal? PersonnelCost,
    decimal? ChargedServiceFee,
    List<TaskCostItemInput>? CostItems,
    MaintenanceStatus FinalStatus = MaintenanceStatus.Completed
) : IRequest<MaintenanceTaskDto>;

public record TaskCostItemInput(string Description, decimal Amount);

public class CompleteAssignedMaintenanceValidator : AbstractValidator<CompleteAssignedMaintenanceCommand>
{
    public CompleteAssignedMaintenanceValidator()
    {
        RuleFor(x => x.MaintenanceRecordId).NotEmpty();
        RuleFor(x => x.MaintenanceDate).NotEmpty();
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.PersonnelCost).GreaterThanOrEqualTo(0).When(x => x.PersonnelCost.HasValue);
        RuleFor(x => x.ChargedServiceFee).GreaterThanOrEqualTo(0).When(x => x.ChargedServiceFee.HasValue);
        RuleForEach(x => x.CostItems).ChildRules(ci =>
        {
            ci.RuleFor(x => x.Description).NotEmpty();
            ci.RuleFor(x => x.Amount).GreaterThanOrEqualTo(0);
        }).When(x => x.CostItems != null);
    }
}

public class CompleteAssignedMaintenanceHandler : IRequestHandler<CompleteAssignedMaintenanceCommand, MaintenanceTaskDto>
{
    private readonly IMaintenanceRecordRepository _mrRepo;
    private readonly IDeviceRepository _deviceRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public CompleteAssignedMaintenanceHandler(
        IMaintenanceRecordRepository mrRepo, IDeviceRepository deviceRepo,
        ICurrentUserService currentUser, IUnitOfWork uow)
    {
        _mrRepo = mrRepo; _deviceRepo = deviceRepo;
        _currentUser = currentUser; _uow = uow;
    }

    public async Task<MaintenanceTaskDto> Handle(CompleteAssignedMaintenanceCommand req, CancellationToken ct)
    {
        var record = await _mrRepo.GetByIdWithNavigationsAsync(req.MaintenanceRecordId, ct)
            ?? throw new KeyNotFoundException("Bakım kaydı bulunamadı.");

        var isAdminOrShop = _currentUser.Role == UserRole.Admin || _currentUser.Role == UserRole.ShopOwner;
        if (!isAdminOrShop)
        {
            record.Complete(_currentUser.UserId, req.MaintenanceDate, req.Description, req.Type, req.FinalStatus);
        }
        else
        {
            if (record.Status == MaintenanceStatus.Cancelled)
                throw new InvalidOperationException("İptal edilmiş görev tamamlanamaz.");
            if (record.Status == MaintenanceStatus.Completed || record.Status == MaintenanceStatus.Incomplete)
                throw new InvalidOperationException("Görev zaten sonuçlandırılmış.");
            record.Status = req.FinalStatus;
            record.CompletedDate = req.MaintenanceDate;
            record.MaintenanceDate = req.MaintenanceDate;
            record.MarkedAsDoneByUserId = _currentUser.UserId;
            record.Description = req.Description;
            record.Type = req.Type;
        }

        if (req.PersonnelCost.HasValue) record.PersonnelCost = req.PersonnelCost;
        if (req.ChargedServiceFee.HasValue) record.ChargedServiceFee = req.ChargedServiceFee;

        if (req.CostItems is { Count: > 0 })
        {
            foreach (var ci in req.CostItems)
            {
                var newCi = new MaintenanceCostItem
                {
                    MaintenanceRecordId = record.Id,
                    Description = ci.Description,
                    Amount = ci.Amount
                };
                await _mrRepo.AddCostItemAsync(newCi, ct);
                record.CostItems.Add(newCi);
            }
        }

        if (req.Type == MaintenanceRecordType.PreventiveMaintenance || req.Type == MaintenanceRecordType.FilterChange)
        {
            var device = await _deviceRepo.GetByIdAsync(record.DeviceId, ct);
            if (device != null)
            {
                if (req.Type == MaintenanceRecordType.PreventiveMaintenance)
                {
                    device.LastMaintenanceDate = req.MaintenanceDate;
                    device.CalculateNextDueDate();
                    record.NextDueDateAfterThis = device.NextMaintenanceDueDate;
                }
                else if (req.Type == MaintenanceRecordType.FilterChange && device.WaterPurifierDetail != null)
                {
                    device.WaterPurifierDetail.LastFilterChangeDate = req.MaintenanceDate;
                    device.WaterPurifierDetail.CalculateNextFilterDueDate();
                    record.NextDueDateAfterThis = device.WaterPurifierDetail.NextFilterChangeDueDate;
                }

                device.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _uow.SaveChangesAsync(ct);

        return new MaintenanceTaskDto
        {
            Id = record.Id,
            DeviceId = record.DeviceId,
            DeviceModel = record.Device?.Model ?? "",
            CustomerName = record.Device?.Customer?.FullName ?? "",
            DeviceCategory = record.Device?.Category,
            Status = record.Status,
            Type = record.Type,
            PlannedDate = record.PlannedDate,
            CompletedDate = record.CompletedDate,
            MaintenanceDate = record.MaintenanceDate,
            Description = record.Description,
            AssignedTechnicianUserId = record.AssignedTechnicianUserId,
            AssignedTechnicianName = record.AssignedTechnician?.FullName,
            CreatedByUserId = record.CreatedByUserId,
            PersonnelCost = record.PersonnelCost,
            ChargedServiceFee = record.ChargedServiceFee,
            ExtraCostsTotal = record.ExtraCostsTotal,
            ProfitLoss = record.ProfitLoss,
            HasBilling = record.PersonnelCost.HasValue || record.ChargedServiceFee.HasValue || record.ExtraCostsTotal > 0,
            NextDueDateAfterThis = record.NextDueDateAfterThis
        };
    }
}

public record CancelMaintenanceTaskCommand(Guid MaintenanceRecordId) : IRequest<MaintenanceTaskDto>;

public class CancelMaintenanceTaskHandler : IRequestHandler<CancelMaintenanceTaskCommand, MaintenanceTaskDto>
{
    private readonly IMaintenanceRecordRepository _mrRepo;
    private readonly IUnitOfWork _uow;

    public CancelMaintenanceTaskHandler(IMaintenanceRecordRepository mrRepo, IUnitOfWork uow)
    { _mrRepo = mrRepo; _uow = uow; }

    public async Task<MaintenanceTaskDto> Handle(CancelMaintenanceTaskCommand req, CancellationToken ct)
    {
        var record = await _mrRepo.GetByIdWithNavigationsAsync(req.MaintenanceRecordId, ct)
            ?? throw new KeyNotFoundException("Bakım kaydı bulunamadı.");

        record.Cancel();
        _mrRepo.Update(record);
        await _uow.SaveChangesAsync(ct);

        return new MaintenanceTaskDto
        {
            Id = record.Id,
            DeviceId = record.DeviceId,
            DeviceModel = record.Device?.Model ?? "",
            CustomerName = record.Device?.Customer?.FullName ?? "",
            DeviceCategory = record.Device?.Category,
            Status = record.Status,
            Type = record.Type,
            PlannedDate = record.PlannedDate,
            MaintenanceDate = record.MaintenanceDate,
            Description = record.Description,
            AssignedTechnicianUserId = record.AssignedTechnicianUserId,
            AssignedTechnicianName = record.AssignedTechnician?.FullName,
            CreatedByUserId = record.CreatedByUserId
        };
    }
}

public record ClearCompletedTasksCommand() : IRequest<Unit>;

public class ClearCompletedTasksHandler : IRequestHandler<ClearCompletedTasksCommand, Unit>
{
    private readonly IMaintenanceRecordRepository _repo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public ClearCompletedTasksHandler(IMaintenanceRecordRepository repo, ICurrentUserService currentUser, IUnitOfWork uow)
    { _repo = repo; _currentUser = currentUser; _uow = uow; }

    public async Task<Unit> Handle(ClearCompletedTasksCommand req, CancellationToken ct)
    {
        Guid? technicianFilter = _currentUser.Role == UserRole.Technician ? _currentUser.UserId : null;

        var tasks = await _repo.GetTasksAsync(null, null, technicianFilter, ct);

        if (_currentUser.Role == UserRole.ShopOwner)
        {
            tasks = tasks.Where(r =>
                r.CreatedByUserId == _currentUser.UserId ||
                (r.AssignedTechnician != null && r.AssignedTechnician.OwnerUserId == _currentUser.UserId));
        }

        var completedTasks = tasks.Where(r => r.Status == MaintenanceStatus.Completed || r.Status == MaintenanceStatus.Incomplete).ToList();

        foreach (var task in completedTasks)
        {
            task.IsTaskCleared = true;
            _repo.Update(task);
        }

        await _uow.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
