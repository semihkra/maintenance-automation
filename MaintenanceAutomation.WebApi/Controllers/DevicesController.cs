using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Features.Devices.Commands;
using MaintenanceAutomation.Application.Features.Devices.Queries;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.WebApi.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class DevicesController : ControllerBase
{
    private readonly IMediator _mediator;
    public DevicesController(IMediator mediator) { _mediator = mediator; }

    [HttpPost("customers/{customerId:guid}/devices")]
    public async Task<IActionResult> Create(Guid customerId, [FromBody] CreateDeviceRequest req, CancellationToken ct)
    {
        var cmd = new CreateDeviceCommand(
            customerId, req.Model, req.SerialNumber, req.InstallDate,
            req.MaintenanceIntervalDays, req.Notes,
            (DeviceCategory)(req.Category ?? 1),
            req.ElevatorDetail, req.BoilerDetail, req.WaterPurifierDetail);
        var result = await _mediator.Send(cmd, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("devices")]
    public async Task<IActionResult> GetAll([FromQuery] Guid? customerId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetDevicesQuery(customerId), ct));

    [HttpGet("devices/{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetDeviceByIdQuery(id), ct));

    [HttpPut("devices/{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateDeviceRequest req, CancellationToken ct)
    {
        var cmd = new UpdateDeviceCommand(
            id, req.Model, req.SerialNumber, req.InstallDate,
            req.MaintenanceIntervalDays, req.Notes,
            req.ElevatorDetail, req.BoilerDetail, req.WaterPurifierDetail);
        return Ok(await _mediator.Send(cmd, ct));
    }

    [HttpDelete("devices/{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteDeviceCommand(id), ct);
        return NoContent();
    }
}

public record CreateDeviceRequest(
    string Model,
    string SerialNumber,
    DateTime InstallDate,
    int MaintenanceIntervalDays,
    string? Notes,
    int? Category = 1,
    ElevatorDetailDto? ElevatorDetail = null,
    BoilerDetailDto? BoilerDetail = null,
    WaterPurifierDetailDto? WaterPurifierDetail = null);

public record UpdateDeviceRequest(
    string Model,
    string SerialNumber,
    DateTime InstallDate,
    int MaintenanceIntervalDays,
    string? Notes,
    ElevatorDetailDto? ElevatorDetail = null,
    BoilerDetailDto? BoilerDetail = null,
    WaterPurifierDetailDto? WaterPurifierDetail = null);
