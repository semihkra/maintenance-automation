using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceAutomation.Application.Features.ServiceOrders.Commands;
using MaintenanceAutomation.Application.Features.ServiceOrders.Queries;

namespace MaintenanceAutomation.WebApi.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class ServiceOrdersController : ControllerBase
{
    private readonly IMediator _mediator;
    public ServiceOrdersController(IMediator mediator) { _mediator = mediator; }

    [HttpPost("service-orders")]
    public async Task<IActionResult> Create([FromBody] CreateServiceOrderCommand cmd, CancellationToken ct)
        => Ok(await _mediator.Send(cmd, ct));

    [HttpGet("service-orders")]
    public async Task<IActionResult> GetAll([FromQuery] DateTime? from, [FromQuery] DateTime? to, CancellationToken ct)
        => Ok(await _mediator.Send(new GetServiceOrdersQuery(from, to), ct));

    [HttpGet("reports/monthly-profit")]
    public async Task<IActionResult> MonthlyProfit([FromQuery] int year, [FromQuery] int month, CancellationToken ct)
    {
        if (year == 0 || month == 0) return BadRequest("year and month are required.");
        return Ok(await _mediator.Send(new GetMonthlyProfitQuery(year, month), ct));
    }
}
