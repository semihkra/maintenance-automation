using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Features.Devices.Commands;
using MaintenanceAutomation.Application.Interfaces.Repositories;

namespace MaintenanceAutomation.Application.Features.Devices.Queries;

public record GetDevicesQuery(Guid? CustomerId) : IRequest<IEnumerable<DeviceDto>>;

public class GetDevicesQueryHandler : IRequestHandler<GetDevicesQuery, IEnumerable<DeviceDto>>
{
    private readonly IDeviceRepository _repo;
    public GetDevicesQueryHandler(IDeviceRepository repo) { _repo = repo; }

    public async Task<IEnumerable<DeviceDto>> Handle(GetDevicesQuery request, CancellationToken ct)
    {
        var devices = await _repo.GetAllAsync(request.CustomerId, ct);
        return devices.Select(d => DeviceMapper.ToDto(d, d.Customer?.FullName ?? ""));
    }
}

public record GetDeviceByIdQuery(Guid Id) : IRequest<DeviceDto>;

public class GetDeviceByIdQueryHandler : IRequestHandler<GetDeviceByIdQuery, DeviceDto>
{
    private readonly IDeviceRepository _repo;
    public GetDeviceByIdQueryHandler(IDeviceRepository repo) { _repo = repo; }

    public async Task<DeviceDto> Handle(GetDeviceByIdQuery request, CancellationToken ct)
    {
        var d = await _repo.GetByIdAsync(request.Id, ct)
            ?? throw new KeyNotFoundException($"Device {request.Id} not found.");
        return DeviceMapper.ToDto(d, d.Customer?.FullName ?? "");
    }
}
