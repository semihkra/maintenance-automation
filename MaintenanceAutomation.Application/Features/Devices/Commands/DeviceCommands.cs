using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Features.Devices.Commands;

public record CreateDeviceCommand(
    Guid CustomerId,
    string Model,
    string SerialNumber,
    DateTime InstallDate,
    int MaintenanceIntervalDays,
    string? Notes,
    DeviceCategory Category = DeviceCategory.Elevator,
    ElevatorDetailDto? ElevatorDetail = null,
    BoilerDetailDto? BoilerDetail = null,
    WaterPurifierDetailDto? WaterPurifierDetail = null
) : IRequest<DeviceDto>;

public class CreateDeviceCommandHandler : IRequestHandler<CreateDeviceCommand, DeviceDto>
{
    private readonly IDeviceRepository _repo;
    private readonly ICustomerRepository _customerRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public CreateDeviceCommandHandler(IDeviceRepository repo, ICustomerRepository customerRepo, ICurrentUserService currentUser, IUnitOfWork uow)
    {
        _repo = repo; _customerRepo = customerRepo; _currentUser = currentUser; _uow = uow;
    }

    public async Task<DeviceDto> Handle(CreateDeviceCommand req, CancellationToken ct)
    {
        var customer = await _customerRepo.GetByIdAsync(req.CustomerId, ct)
            ?? throw new KeyNotFoundException($"Customer {req.CustomerId} not found.");

        var category = req.Category;

        if (_currentUser.Role != UserRole.Admin)
        {
            if (!_currentUser.Expertise.HasValue)
                throw new InvalidOperationException("İşlem yapabilmek için bir uzmanlık alanınız (Cihaz Tipi) olmalıdır.");
            
            category = _currentUser.Expertise.Value;
        }

        if (category == DeviceCategory.Elevator && req.ElevatorDetail == null)
            throw new ArgumentException("ElevatorDetail is required for Elevator devices.");
        if (category == DeviceCategory.Boiler && req.BoilerDetail == null)
            throw new ArgumentException("BoilerDetail is required for Boiler devices.");

        var device = new Device
        {
            CustomerId              = req.CustomerId,
            Category                = category,
            Model                   = req.Model,
            SerialNumber            = req.SerialNumber,
            InstallDate             = req.InstallDate,
            MaintenanceIntervalDays = req.MaintenanceIntervalDays,
            Notes                   = req.Notes
        };
        device.CalculateNextDueDate();

        if (category == DeviceCategory.Elevator && req.ElevatorDetail is { } ed)
        {
            device.ElevatorDetail = new ElevatorDetail
            {
                FloorCount          = ed.FloorCount,
                CapacityKg          = ed.CapacityKg,
                HasEmergencySystem  = ed.HasEmergencySystem
            };
        }
        else if (category == DeviceCategory.Boiler && req.BoilerDetail is { } bd)
        {
            device.BoilerDetail = new BoilerDetail
            {
                Brand      = bd.Brand,
                FuelType   = (FuelType)bd.FuelType,
                IsHermetic = bd.IsHermetic
            };
        }
        else if (category == DeviceCategory.WaterPurifier)
        {
            var wpd = new WaterPurifierDetail();
            if (req.WaterPurifierDetail is { } wp)
            {
                wpd.FilterChangeIntervalDays = wp.FilterChangeIntervalDays;
                wpd.LastFilterChangeDate = wp.LastFilterChangeDate;
                wpd.CalculateNextFilterDueDate();
            }
            device.WaterPurifierDetail = wpd;
        }

        await _repo.AddAsync(device, ct);
        await _uow.SaveChangesAsync(ct);

        return DeviceMapper.ToDto(device, customer.FullName);
    }
}

public record UpdateDeviceCommand(
    Guid Id,
    string Model,
    string SerialNumber,
    DateTime InstallDate,
    int MaintenanceIntervalDays,
    string? Notes,
    ElevatorDetailDto? ElevatorDetail = null,
    BoilerDetailDto? BoilerDetail = null,
    WaterPurifierDetailDto? WaterPurifierDetail = null
) : IRequest<DeviceDto>;

public class UpdateDeviceCommandHandler : IRequestHandler<UpdateDeviceCommand, DeviceDto>
{
    private readonly IDeviceRepository _repo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public UpdateDeviceCommandHandler(IDeviceRepository repo, ICurrentUserService currentUser, IUnitOfWork uow) { _repo = repo; _currentUser = currentUser; _uow = uow; }

    public async Task<DeviceDto> Handle(UpdateDeviceCommand req, CancellationToken ct)
    {
        var d = await _repo.GetByIdAsync(req.Id, ct)
            ?? throw new KeyNotFoundException($"Device {req.Id} not found.");

        if (_currentUser.Role != UserRole.Admin)
        {
            if (d.Category != _currentUser.Expertise)
                throw new UnauthorizedAccessException("Sadece kendi uzmanlık alanınızdaki cihazları düzenleyebilirsiniz.");
        }

        d.Model                   = req.Model;
        d.SerialNumber            = req.SerialNumber;
        d.InstallDate             = req.InstallDate;
        d.MaintenanceIntervalDays = req.MaintenanceIntervalDays;
        d.Notes                   = req.Notes;
        d.UpdatedAt               = DateTime.UtcNow;
        d.CalculateNextDueDate();

        if (d.Category == DeviceCategory.Elevator && req.ElevatorDetail is { } ed)
        {
            if (d.ElevatorDetail == null)
                d.ElevatorDetail = new ElevatorDetail();
            d.ElevatorDetail.FloorCount         = ed.FloorCount;
            d.ElevatorDetail.CapacityKg         = ed.CapacityKg;
            d.ElevatorDetail.HasEmergencySystem = ed.HasEmergencySystem;
        }
        else if (d.Category == DeviceCategory.Boiler && req.BoilerDetail is { } bd)
        {
            if (d.BoilerDetail == null)
                d.BoilerDetail = new BoilerDetail();
            d.BoilerDetail.Brand      = bd.Brand;
            d.BoilerDetail.FuelType   = (FuelType)bd.FuelType;
            d.BoilerDetail.IsHermetic = bd.IsHermetic;
        }
        else if (d.Category == DeviceCategory.WaterPurifier && req.WaterPurifierDetail is { } wp)
        {
            if (d.WaterPurifierDetail == null)
                d.WaterPurifierDetail = new WaterPurifierDetail();
            d.WaterPurifierDetail.FilterChangeIntervalDays = wp.FilterChangeIntervalDays;
            d.WaterPurifierDetail.LastFilterChangeDate = wp.LastFilterChangeDate;
            d.WaterPurifierDetail.CalculateNextFilterDueDate();
        }

        _repo.Update(d);
        await _uow.SaveChangesAsync(ct);

        return DeviceMapper.ToDto(d, d.Customer?.FullName ?? "");
    }
}

public record DeleteDeviceCommand(Guid Id) : IRequest<bool>;

public class DeleteDeviceCommandHandler : IRequestHandler<DeleteDeviceCommand, bool>
{
    private readonly IDeviceRepository _repo;
    private readonly IUnitOfWork _uow;

    public DeleteDeviceCommandHandler(IDeviceRepository repo, IUnitOfWork uow) { _repo = repo; _uow = uow; }

    public async Task<bool> Handle(DeleteDeviceCommand req, CancellationToken ct)
    {
        var d = await _repo.GetByIdAsync(req.Id, ct)
            ?? throw new KeyNotFoundException($"Device {req.Id} not found.");
        _repo.Delete(d);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

internal static class DeviceMapper
{
    public static DeviceDto ToDto(Device d, string customerName) => new()
    {
        Id                      = d.Id,
        CustomerId              = d.CustomerId,
        CustomerName            = customerName,
        Category                = (int)d.Category,
        Model                   = d.Model,
        SerialNumber            = d.SerialNumber,
        InstallDate             = d.InstallDate,
        LastMaintenanceDate     = d.LastMaintenanceDate,
        MaintenanceIntervalDays = d.MaintenanceIntervalDays,
        NextMaintenanceDueDate  = d.NextMaintenanceDueDate,
        Notes                   = d.Notes,
        ElevatorDetail = d.ElevatorDetail == null ? null : new ElevatorDetailDto
        {
            FloorCount         = d.ElevatorDetail.FloorCount,
            CapacityKg         = d.ElevatorDetail.CapacityKg,
            HasEmergencySystem = d.ElevatorDetail.HasEmergencySystem
        },
        BoilerDetail = d.BoilerDetail == null ? null : new BoilerDetailDto
        {
            Brand      = d.BoilerDetail.Brand,
            FuelType   = (int)d.BoilerDetail.FuelType,
            IsHermetic = d.BoilerDetail.IsHermetic
        },
        WaterPurifierDetail = d.WaterPurifierDetail == null ? null : new WaterPurifierDetailDto
        {
            FilterChangeIntervalDays = d.WaterPurifierDetail.FilterChangeIntervalDays,
            LastFilterChangeDate     = d.WaterPurifierDetail.LastFilterChangeDate,
            NextFilterChangeDueDate  = d.WaterPurifierDetail.NextFilterChangeDueDate
        }
    };
}
