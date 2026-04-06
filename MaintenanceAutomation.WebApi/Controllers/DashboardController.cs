using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceAutomation.Application.Features.Dashboard.Queries;

namespace MaintenanceAutomation.WebApi.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = "FinanceAccess")]
public class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;
    public DashboardController(IMediator mediator) => _mediator = mediator;

    [HttpGet("summary")]
    public async Task<IActionResult> Summary(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        return Ok(await _mediator.Send(
            new GetDashboardSummaryQuery(year ?? now.Year, month ?? now.Month), ct));
    }
}
