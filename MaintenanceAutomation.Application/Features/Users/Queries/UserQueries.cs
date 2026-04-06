using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Features.Users.Queries;

public record GetUsersQuery(UserRole? RoleFilter = null) : IRequest<IEnumerable<AppUserDto>>;

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, IEnumerable<AppUserDto>>
{
    private readonly IAppUserRepository _repo;
    private readonly ICurrentUserService _currentUser;

    public GetUsersQueryHandler(IAppUserRepository repo, ICurrentUserService currentUser)
    {
        _repo = repo;
        _currentUser = currentUser;
    }

    public async Task<IEnumerable<AppUserDto>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        IEnumerable<Domain.Entities.AppUser> users;

        if (_currentUser.Role == UserRole.Admin)
        {
            users = await _repo.GetAllAsync(ct);
        }
        else if (_currentUser.Role == UserRole.ShopOwner)
        {
            var allUsers = await _repo.GetAllAsync(ct);
            users = allUsers.Where(u =>
                u.Id == _currentUser.UserId ||
                (u.Role == UserRole.Technician && u.OwnerUserId == _currentUser.UserId));
        }
        else
        {
            var self = await _repo.GetByIdAsync(_currentUser.UserId, ct);
            users = self != null ? new[] { self } : Array.Empty<Domain.Entities.AppUser>();
        }

        if (request.RoleFilter.HasValue)
            users = users.Where(u => u.Role == request.RoleFilter.Value);

        return users.Select(u => new AppUserDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email,
            Role = u.Role,
            IsActive = u.IsActive,
            CreatedAt = u.CreatedAt,
            OwnerUserId = u.OwnerUserId,
            OwnerUserName = u.OwnerUser?.FullName,
            Expertise = u.Expertise
        });
    }
}

public record GetUserDetailQuery(Guid UserId) : IRequest<AppUserDto>;

public class GetUserDetailQueryHandler : IRequestHandler<GetUserDetailQuery, AppUserDto>
{
    private readonly IAppUserRepository _repo;

    public GetUserDetailQueryHandler(IAppUserRepository repo)
    {
        _repo = repo;
    }

    public async Task<AppUserDto> Handle(GetUserDetailQuery request, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(request.UserId, ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        string? ownerName = null;
        if (user.OwnerUserId.HasValue)
        {
            var owner = await _repo.GetByIdAsync(user.OwnerUserId.Value, ct);
            ownerName = owner?.FullName;
        }

        return new AppUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            OwnerUserId = user.OwnerUserId,
            OwnerUserName = ownerName,
            Expertise = user.Expertise
        };
    }
}
