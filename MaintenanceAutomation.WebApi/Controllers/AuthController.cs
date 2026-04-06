using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MaintenanceAutomation.Application.Features.Auth.Commands;

namespace MaintenanceAutomation.WebApi.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    public AuthController(IMediator mediator) => _mediator = mediator;

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new LoginCommand(request.Email, request.Password), ct);
        return Ok(result);
    }

    [HttpPost("token")]
    public async Task<IActionResult> GetToken([FromBody] LegacyLoginRequest request, CancellationToken ct)
    {
        var result = await _mediator.Send(new LoginCommand(request.Username, request.Password), ct);
        return Ok(new
        {
            token = result.Token,
            role = result.Role,
            userId = result.UserId,
            fullName = result.FullName,
            expertise = result.Expertise,
            expiresAt = result.ExpiresAt
        });
    }
}

public record LoginRequest(string Email, string Password);
public record LegacyLoginRequest(string Username, string Password);
