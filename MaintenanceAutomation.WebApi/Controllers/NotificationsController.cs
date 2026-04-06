using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceAutomation.Application.Features.Notifications.Queries;
using MaintenanceAutomation.Infrastructure.Jobs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.WebApi.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly DailyMaintenanceScanJob _job;
    private readonly ICurrentUserService _currentUser;

    public NotificationsController(IMediator mediator, DailyMaintenanceScanJob job, ICurrentUserService currentUser)
    {
        _mediator = mediator;
        _job = job;
        _currentUser = currentUser;
    }

    [HttpGet("logs")]
    [Authorize(Roles = "Admin,ShopOwner,Technician")]
    public async Task<IActionResult> GetLogs([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
    {
        Guid? ownerUserId = _currentUser.Role switch
        {
            UserRole.Admin => null,
            UserRole.ShopOwner => _currentUser.UserId,
            UserRole.Technician => _currentUser.OwnerUserId,
            _ => null
        };
        return Ok(await _mediator.Send(new GetNotificationLogsQuery(from, to, ownerUserId), ct));
    }

    [HttpPost("trigger-scan")]
    [Authorize(Roles = "Admin,ShopOwner")]
    public async Task<IActionResult> TriggerScan(CancellationToken ct)
    {
        await _job.ExecuteAsync();
        return Ok(new { message = "Daily maintenance scan triggered successfully." });
    }
}
