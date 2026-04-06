using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceAutomation.Application.Features.Maintenance.Commands;
using MaintenanceAutomation.Application.Features.Maintenance.Queries;
using MaintenanceAutomation.Application.Features.MaintenanceTasks.Commands;
using MaintenanceAutomation.Application.Features.MaintenanceTasks.Queries;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.WebApi.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class MaintenanceController : ControllerBase
{
    private readonly IMediator _mediator;
    public MaintenanceController(IMediator mediator) { _mediator = mediator; }

    [HttpPost("devices/{deviceId:guid}/mark-maintenance-done")]
    public async Task<IActionResult> MarkDone(Guid deviceId, [FromBody] MarkDoneRequest req, CancellationToken ct)
    {
        var cmd = new CompleteMaintenanceCommand(
            deviceId, req.MaintenanceDate, req.Description, null,
            Domain.Enums.MaintenanceRecordType.PreventiveMaintenance, null);
        return Ok(await _mediator.Send(cmd, ct));
    }

    [HttpPost("devices/{deviceId:guid}/complete-maintenance")]
    public async Task<IActionResult> Complete(Guid deviceId, [FromBody] CompleteMaintenanceRequest req, CancellationToken ct)
    {
        OptionalBillingPayload? bil = null;
        if (req.Billing != null)
        {
            if (req.Billing.PersonnelCost < 0)
                return BadRequest(new { message = "Personnel cost cannot be negative." });
            if (req.Billing.ChargedServiceFee < 0)
                return BadRequest(new { message = "Charged service fee cannot be negative." });
                
            var costItems = new List<CostItemInput>();
            foreach (var ci in req.Billing.CostItems ?? new())
            {
                if (ci.Amount < 0)
                    return BadRequest(new { message = $"Cost item '{ci.Description}' amount cannot be negative." });
                costItems.Add(new CostItemInput(ci.Description, ci.Amount));
            }

            bil = new OptionalBillingPayload(
                req.Billing.PersonnelCost,
                req.Billing.ChargedServiceFee,
                costItems
            );
        }
        var cmd = new CompleteMaintenanceCommand(deviceId, req.MaintenanceDate, req.Description, null, req.Type, bil);
        return Ok(await _mediator.Send(cmd, ct));
    }

    [HttpGet("maintenance")]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? customerId,
        [FromQuery] Guid? deviceId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken ct)
        => Ok(await _mediator.Send(new GetMaintenanceRecordsQuery(customerId, deviceId, from, to), ct));

    [HttpPost("tasks")]
    [Authorize(Policy = "AdminOrShopOwner")]
    public async Task<IActionResult> CreateTask([FromBody] CreateTaskRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(new CreateMaintenanceTaskCommand(
            req.DeviceId, req.PlannedDate, req.Description, req.Type), ct);
        return Created($"/api/tasks/{result.Id}", result);
    }

    [HttpPost("tasks/{id:guid}/assign")]
    [Authorize(Policy = "AdminOrShopOwner")]
    public async Task<IActionResult> AssignTechnician(Guid id, [FromBody] AssignTechnicianRequest req, CancellationToken ct)
        => Ok(await _mediator.Send(new AssignTechnicianCommand(id, req.TechnicianUserId), ct));

    [HttpPost("tasks/{id:guid}/complete")]
    public async Task<IActionResult> CompleteTask(Guid id, [FromBody] CompleteTaskRequest req, CancellationToken ct)
    {
        var costItems = req.CostItems?.Select(ci => new TaskCostItemInput(ci.Description, ci.Amount)).ToList();
        var result = await _mediator.Send(new CompleteAssignedMaintenanceCommand(
            id, req.MaintenanceDate, req.Description, req.Type,
            req.PersonnelCost, req.ChargedServiceFee, costItems, req.FinalStatus), ct);
        return Ok(result);
    }

    [HttpPost("tasks/clear-completed")]
    public async Task<IActionResult> ClearCompletedTasks(CancellationToken ct)
    {
        await _mediator.Send(new ClearCompletedTasksCommand(), ct);
        return Ok(new { message = "Tamamlanan görevler başarıyla temizlendi." });
    }

    [HttpPost("tasks/{id:guid}/cancel")]
    [Authorize(Policy = "AdminOrShopOwner")]
    public async Task<IActionResult> CancelTask(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new CancelMaintenanceTaskCommand(id), ct));

    [HttpGet("tasks")]
    public async Task<IActionResult> GetTasks(
        [FromQuery] MaintenanceStatus? status,
        [FromQuery] Guid? deviceId,
        CancellationToken ct)
        => Ok(await _mediator.Send(new GetMaintenanceTasksQuery(status, deviceId), ct));

    [HttpGet("tasks/{id:guid}")]
    public async Task<IActionResult> GetTaskDetail(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetMaintenanceTaskDetailQuery(id), ct));
}

public record MarkDoneRequest(DateTime MaintenanceDate, string? Description);

public record CompleteMaintenanceRequest(
    DateTime MaintenanceDate,
    string? Description,
    MaintenanceAutomation.Domain.Enums.MaintenanceRecordType Type,
    OptionalBillingRequest? Billing
);

public record OptionalBillingRequest(
    decimal PersonnelCost,
    decimal ChargedServiceFee,
    List<CostItemRequest>? CostItems
);

public record CostItemRequest(string Description, decimal Amount);

public record CreateTaskRequest(
    Guid DeviceId,
    DateTime? PlannedDate,
    string? Description,
    MaintenanceRecordType Type
);

public record AssignTechnicianRequest(Guid TechnicianUserId);

public record CompleteTaskRequest(
    DateTime MaintenanceDate,
    string? Description,
    MaintenanceRecordType Type,
    decimal? PersonnelCost,
    decimal? ChargedServiceFee,
    List<CostItemRequest>? CostItems,
    MaintenanceStatus FinalStatus = MaintenanceStatus.Completed
);
