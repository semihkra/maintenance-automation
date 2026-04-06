using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceAutomation.Application.Features.Users.Commands;
using MaintenanceAutomation.Application.Features.Users.Queries;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.WebApi.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;
    public UsersController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [Authorize(Policy = "AdminOrShopOwner")]
    public async Task<IActionResult> GetAll([FromQuery] string? role, CancellationToken ct)
    {
        UserRole? roleFilter = null;
        if (!string.IsNullOrEmpty(role) && Enum.TryParse<UserRole>(role, true, out var parsed))
            roleFilter = parsed;
        return Ok(await _mediator.Send(new GetUsersQuery(roleFilter), ct));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetDetail(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetUserDetailQuery(id), ct));

    [HttpPost]
    [Authorize(Policy = "AdminOrShopOwner")]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new CreateUserCommand(req.FullName, req.Email, req.Password, req.Role, req.OwnerUserId, req.Expertise), ct);
        return Created($"/api/users/{result.Id}", result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateUserRequest req, CancellationToken ct)
    {
        var result = await _mediator.Send(
            new UpdateUserCommand(id, req.FullName, req.Email, req.Role, req.OwnerUserId, req.Expertise), ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}/password")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdatePassword(Guid id, [FromBody] UpdatePasswordRequest req, CancellationToken ct)
    {
        await _mediator.Send(new UpdateUserPasswordCommand(id, req.NewPassword), ct);
        return Ok(new { message = "Şifre güncellendi." });
    }

    [HttpPatch("{id:guid}/toggle-active")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new ToggleUserActiveCommand(id), ct));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOrShopOwner")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteAppUserCommand(id), ct);
        return NoContent();
    }
}

public record CreateUserRequest(
    string FullName,
    string Email,
    string Password,
    UserRole Role,
    Guid? OwnerUserId = null,
    DeviceCategory? Expertise = null
);

public record UpdateUserRequest(
    string FullName,
    string Email,
    UserRole Role,
    Guid? OwnerUserId = null,
    DeviceCategory? Expertise = null
);

public record UpdatePasswordRequest(string NewPassword);
