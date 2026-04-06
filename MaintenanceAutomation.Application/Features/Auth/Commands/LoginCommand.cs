using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;

namespace MaintenanceAutomation.Application.Features.Auth.Commands;

public record LoginCommand(string Email, string Password) : IRequest<LoginResultDto>;

public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResultDto>
{
    private readonly IAppUserRepository _userRepo;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtTokenGenerator _tokenGenerator;

    public LoginCommandHandler(IAppUserRepository userRepo, IPasswordHasher hasher, IJwtTokenGenerator tokenGenerator)
    {
        _userRepo = userRepo;
        _hasher = hasher;
        _tokenGenerator = tokenGenerator;
    }

    public async Task<LoginResultDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepo.GetByEmailAsync(request.Email.Trim().ToLowerInvariant(), cancellationToken)
            ?? throw new UnauthorizedAccessException("Geçersiz e-posta veya şifre.");

        if (!user.IsActive)
            throw new UnauthorizedAccessException("Hesap devre dışı bırakılmış.");

        if (!_hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Geçersiz e-posta veya şifre.");

        var (token, expiresAt) = _tokenGenerator.Generate(user);

        return new LoginResultDto
        {
            Token = token,
            Role = user.Role.ToString(),
            UserId = user.Id,
            FullName = user.FullName,
            Expertise = user.Expertise,
            ExpiresAt = expiresAt
        };
    }
}
