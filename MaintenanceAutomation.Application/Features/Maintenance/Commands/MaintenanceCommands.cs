using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Features.Maintenance.Commands;

public record MarkMaintenanceDoneCommand(
    Guid DeviceId,
    DateTime MaintenanceDate,
    string? Description,
    Guid? UserId
) : IRequest<MaintenanceRecordDto>;

public class MarkMaintenanceDoneCommandHandler : IRequestHandler<MarkMaintenanceDoneCommand, MaintenanceRecordDto>
{
    private readonly IDeviceRepository _deviceRepo;
    private readonly IMaintenanceRecordRepository _maintenanceRepo;
    private readonly IUnitOfWork _uow;

    public MarkMaintenanceDoneCommandHandler(
        IDeviceRepository deviceRepo,
        IMaintenanceRecordRepository maintenanceRepo,
        IUnitOfWork uow)
    {
        _deviceRepo = deviceRepo;
        _maintenanceRepo = maintenanceRepo;
        _uow = uow;
    }

    public async Task<MaintenanceRecordDto> Handle(MarkMaintenanceDoneCommand request, CancellationToken cancellationToken)
    {
        var device = await _deviceRepo.GetByIdAsync(request.DeviceId, cancellationToken)
            ?? throw new KeyNotFoundException($"Device {request.DeviceId} not found.");

        device.LastMaintenanceDate = request.MaintenanceDate;
        device.UpdatedAt = DateTime.UtcNow;
        device.CalculateNextDueDate();
        _deviceRepo.Update(device);

        var record = new MaintenanceRecord
        {
            DeviceId = request.DeviceId,
            MaintenanceDate = request.MaintenanceDate,
            CompletedDate = request.MaintenanceDate,
            Description = request.Description,
            MarkedAsDoneByUserId = request.UserId,
            NextDueDateAfterThis = device.NextMaintenanceDueDate,
            Status = MaintenanceStatus.Completed
        };

        await _maintenanceRepo.AddAsync(record, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return new MaintenanceRecordDto
        {
            Id = record.Id,
            DeviceId = record.DeviceId,
            DeviceModel = device.Model,
            CustomerName = device.Customer?.FullName ?? "",
            MaintenanceDate = record.MaintenanceDate,
            Description = record.Description,
            MarkedAsDoneByUserId = record.MarkedAsDoneByUserId,
            NextDueDateAfterThis = record.NextDueDateAfterThis
        };
    }
}

public record OptionalBillingPayload(
    decimal PersonnelCost,
    decimal ChargedServiceFee,
    List<CostItemInput> CostItems
);

public record CostItemInput(string Description, decimal Amount);

public record CompleteMaintenanceCommand(
    Guid DeviceId,
    DateTime MaintenanceDate,
    string? Description,
    Guid? UserId,
    MaintenanceRecordType Type,
    OptionalBillingPayload? Billing
) : IRequest<CompleteMaintenanceResultDto>;

public class CompleteMaintenanceResultDto
{
    public Guid MaintenanceRecordId { get; set; }
    public string DeviceModel { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public DateTime MaintenanceDate { get; set; }
    public MaintenanceRecordType Type { get; set; }
    public string? Description { get; set; }
    public DateTime? NextDueDateAfterThis { get; set; }

    public bool HasBilling { get; set; }
    public decimal? ProfitLoss { get; set; }
}

public class CompleteMaintenanceCommandHandler : IRequestHandler<CompleteMaintenanceCommand, CompleteMaintenanceResultDto>
{
    private readonly IDeviceRepository _deviceRepo;
    private readonly IMaintenanceRecordRepository _maintenanceRepo;
    private readonly IUnitOfWork _uow;

    public CompleteMaintenanceCommandHandler(
        IDeviceRepository deviceRepo,
        IMaintenanceRecordRepository maintenanceRepo,
        IUnitOfWork uow)
    {
        _deviceRepo = deviceRepo;
        _maintenanceRepo = maintenanceRepo;
        _uow = uow;
    }

    public async Task<CompleteMaintenanceResultDto> Handle(CompleteMaintenanceCommand req, CancellationToken ct)
    {
        var device = await _deviceRepo.GetByIdAsync(req.DeviceId, ct)
            ?? throw new KeyNotFoundException($"Device {req.DeviceId} not found.");

        if (req.Type == MaintenanceRecordType.PreventiveMaintenance)
        {
            device.LastMaintenanceDate = req.MaintenanceDate;
            device.UpdatedAt = DateTime.UtcNow;
            device.CalculateNextDueDate();
            _deviceRepo.Update(device);
        }

        var record = new MaintenanceRecord
        {
            DeviceId = req.DeviceId,
            Type = req.Type,
            MaintenanceDate = req.MaintenanceDate,
            CompletedDate = req.MaintenanceDate,
            Description = req.Description,
            MarkedAsDoneByUserId = req.UserId,
            NextDueDateAfterThis = device.NextMaintenanceDueDate,
            Status = MaintenanceStatus.Completed,
            CostItems = new List<MaintenanceCostItem>()
        };

        if (req.Billing is { } bil)
        {
            record.PersonnelCost = bil.PersonnelCost;
            record.ChargedServiceFee = bil.ChargedServiceFee;
            
            foreach (var ci in bil.CostItems ?? new())
            {
                record.CostItems.Add(new MaintenanceCostItem
                {
                    Description = ci.Description,
                    Amount = ci.Amount
                });
            }
        }

        await _maintenanceRepo.AddAsync(record, ct);

        await _uow.SaveChangesAsync(ct);

        return new CompleteMaintenanceResultDto
        {
            MaintenanceRecordId = record.Id,
            DeviceModel = device.Model,
            CustomerName = device.Customer?.FullName ?? "",
            MaintenanceDate = record.MaintenanceDate,
            Type = record.Type,
            Description = record.Description,
            NextDueDateAfterThis = record.NextDueDateAfterThis,
            HasBilling = record.PersonnelCost.HasValue || record.ChargedServiceFee.HasValue || record.ExtraCostsTotal > 0,
            ProfitLoss = record.ProfitLoss
        };
    }
}
