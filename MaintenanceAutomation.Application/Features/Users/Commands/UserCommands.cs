using FluentValidation;
using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;
using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.Features.Users.Commands;

public record CreateUserCommand(
    string FullName,
    string Email,
    string Password,
    UserRole Role,
    Guid? OwnerUserId = null,
    DeviceCategory? Expertise = null
) : IRequest<AppUserDto>;

public class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(6);
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, AppUserDto>
{
    private readonly IAppUserRepository _repo;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public CreateUserCommandHandler(IAppUserRepository repo, IPasswordHasher hasher,
        ICurrentUserService currentUser, IUnitOfWork uow)
    {
        _repo = repo;
        _hasher = hasher;
        _currentUser = currentUser;
        _uow = uow;
    }

    public async Task<AppUserDto> Handle(CreateUserCommand req, CancellationToken ct)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var existing = await _repo.GetByEmailAsync(email, ct);
        if (existing is not null)
            throw new InvalidOperationException("Bu e-posta adresi zaten kayıtlı.");

        if (_currentUser.Role == UserRole.ShopOwner && req.Role != UserRole.Technician)
            throw new UnauthorizedAccessException("İşletme sahipleri sadece Teknisyen rolünde kullanıcı oluşturabilir.");

        Guid? ownerUserId = null;
        DeviceCategory? expertise = req.Expertise;

        if (req.Role == UserRole.Technician)
        {
            if (_currentUser.Role == UserRole.ShopOwner)
            {
                ownerUserId = _currentUser.UserId;
                var owner = await _repo.GetByIdAsync(ownerUserId.Value, ct);
                expertise = owner?.Expertise;
            }
            else if (_currentUser.Role == UserRole.Admin)
            {
                ownerUserId = req.OwnerUserId
                    ?? throw new InvalidOperationException("Teknisyen oluşturmak için bir işletme sahibi seçilmelidir.");

                var owner = await _repo.GetByIdAsync(ownerUserId.Value, ct)
                    ?? throw new KeyNotFoundException("Belirtilen işletme sahibi bulunamadı.");

                if (owner.Role != UserRole.ShopOwner)
                    throw new InvalidOperationException("OwnerUserId bir İşletme Sahibi kullanıcısına ait olmalıdır.");

                expertise = owner.Expertise;
            }
        }
        else if (req.Role == UserRole.ShopOwner)
        {
            if (expertise == null)
                throw new InvalidOperationException("İşletme sahibi oluştururken Uzmanlık Alanı seçilmelidir.");
        }

        var user = new AppUser
        {
            FullName = req.FullName.Trim(),
            Email = email,
            PasswordHash = _hasher.Hash(req.Password),
            Role = req.Role,
            IsActive = true,
            OwnerUserId = ownerUserId,
            Expertise = expertise
        };

        await _repo.AddAsync(user, ct);
        await _uow.SaveChangesAsync(ct);

        return new AppUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            OwnerUserId = user.OwnerUserId,
            Expertise = user.Expertise
        };
    }
}

public record ToggleUserActiveCommand(Guid UserId) : IRequest<AppUserDto>;

public class ToggleUserActiveCommandHandler : IRequestHandler<ToggleUserActiveCommand, AppUserDto>
{
    private readonly IAppUserRepository _repo;
    private readonly IUnitOfWork _uow;

    public ToggleUserActiveCommandHandler(IAppUserRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task<AppUserDto> Handle(ToggleUserActiveCommand req, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(req.UserId, ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        user.IsActive = !user.IsActive;
        _repo.Update(user);
        await _uow.SaveChangesAsync(ct);

        return new AppUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            OwnerUserId = user.OwnerUserId
        };
    }
}

public record UpdateUserCommand(
    Guid UserId,
    string FullName,
    string Email,
    UserRole Role,
    Guid? OwnerUserId = null,
    DeviceCategory? Expertise = null
) : IRequest<AppUserDto>;

public class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Role).IsInEnum();
    }
}

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, AppUserDto>
{
    private readonly IAppUserRepository _repo;
    private readonly IUnitOfWork _uow;

    public UpdateUserCommandHandler(IAppUserRepository repo, IUnitOfWork uow)
    {
        _repo = repo;
        _uow = uow;
    }

    public async Task<AppUserDto> Handle(UpdateUserCommand req, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(req.UserId, ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        var newEmail = req.Email.Trim().ToLowerInvariant();
        if (newEmail != user.Email)
        {
            var existing = await _repo.GetByEmailAsync(newEmail, ct);
            if (existing is not null)
                throw new InvalidOperationException("Bu e-posta adresi zaten kayıtlı.");
        }

        user.FullName = req.FullName.Trim();
        user.Email = newEmail;
        user.Role = req.Role;
        user.Expertise = req.Expertise;

        if (req.Role == UserRole.Technician)
        {
            if (req.OwnerUserId.HasValue)
            {
                var owner = await _repo.GetByIdAsync(req.OwnerUserId.Value, ct)
                    ?? throw new KeyNotFoundException("Belirtilen işletme sahibi bulunamadı.");
                if (owner.Role != UserRole.ShopOwner)
                    throw new InvalidOperationException("OwnerUserId bir İşletme Sahibi kullanıcısına ait olmalıdır.");
                user.OwnerUserId = req.OwnerUserId;
            }
            else if (user.OwnerUserId == null)
            {
                throw new InvalidOperationException("Teknisyen rolü için bir işletme sahibi gereklidir.");
            }
            if (user.OwnerUserId.HasValue)
            {
                var owner = await _repo.GetByIdAsync(user.OwnerUserId.Value, ct);
                if (owner != null) user.Expertise = owner.Expertise;
            }
        }
        else if (req.Role == UserRole.ShopOwner)
        {
            if (user.Expertise == null)
                throw new InvalidOperationException("İşletme sahibi için Uzmanlık Alanı seçilmelidir.");
        }
        else
        {
            user.OwnerUserId = null;
        }

        _repo.Update(user);
        await _uow.SaveChangesAsync(ct);

        return new AppUserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            OwnerUserId = user.OwnerUserId,
            Expertise = user.Expertise
        };
    }
}

public record UpdateUserPasswordCommand(Guid UserId, string NewPassword) : IRequest<bool>;

public class UpdateUserPasswordCommandValidator : AbstractValidator<UpdateUserPasswordCommand>
{
    public UpdateUserPasswordCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty().MinimumLength(6);
    }
}

public class UpdateUserPasswordCommandHandler : IRequestHandler<UpdateUserPasswordCommand, bool>
{
    private readonly IAppUserRepository _repo;
    private readonly IPasswordHasher _hasher;
    private readonly IUnitOfWork _uow;

    public UpdateUserPasswordCommandHandler(IAppUserRepository repo, IPasswordHasher hasher, IUnitOfWork uow)
    {
        _repo = repo;
        _hasher = hasher;
        _uow = uow;
    }

    public async Task<bool> Handle(UpdateUserPasswordCommand req, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(req.UserId, ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        user.PasswordHash = _hasher.Hash(req.NewPassword);
        _repo.Update(user);
        await _uow.SaveChangesAsync(ct);
        return true;
    }
}

public record DeleteAppUserCommand(Guid UserId) : IRequest<bool>;

public class DeleteAppUserCommandHandler : IRequestHandler<DeleteAppUserCommand, bool>
{
    private readonly IAppUserRepository _repo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IDeviceRepository _deviceRepo;
    private readonly IMaintenanceRecordRepository _recordRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _uow;

    public DeleteAppUserCommandHandler(
        IAppUserRepository repo, 
        ICustomerRepository customerRepo,
        IDeviceRepository deviceRepo,
        IMaintenanceRecordRepository recordRepo,
        ICurrentUserService currentUser, 
        IUnitOfWork uow)
    {
        _repo = repo;
        _customerRepo = customerRepo;
        _deviceRepo = deviceRepo;
        _recordRepo = recordRepo;
        _currentUser = currentUser;
        _uow = uow;
    }

    public async Task<bool> Handle(DeleteAppUserCommand req, CancellationToken ct)
    {
        var user = await _repo.GetByIdAsync(req.UserId, ct)
            ?? throw new KeyNotFoundException("Kullanıcı bulunamadı.");

        if (_currentUser.Role == UserRole.ShopOwner)
        {
            if (user.Role != UserRole.Technician || user.OwnerUserId != _currentUser.UserId)
                throw new UnauthorizedAccessException("Sadece kendi teknisyenlerinizi silebilirsiniz.");
        }

        user.IsDeleted = true;
        user.IsActive = false;
        user.Email = $"deleted-{Guid.NewGuid():N}@deleted.local";
        user.FullName = $"[Silindi] {user.FullName}";
        _repo.Update(user);

        if (user.Role == UserRole.ShopOwner)
        {
            var technicians = await _repo.GetTechniciansByOwnerAsync(user.Id, ct);
            foreach (var tech in technicians)
            {
                tech.IsDeleted = true;
                tech.IsActive = false;
                tech.Email = $"deleted-{Guid.NewGuid():N}@deleted.local";
                tech.FullName = $"[Silindi] {tech.FullName}";
                _repo.Update(tech);
            }

            var customers = await _customerRepo.GetAllAsync(null, ct);
            var shopCustomers = customers.Where(c => c.OwnerUserId == user.Id).ToList();
            
            foreach (var c in shopCustomers)
            {
                c.IsDeleted = true;
                c.IsActive = false;
                c.FullName = $"[Silindi] {c.FullName}";
                c.EmailEncrypted = "deleted";
                c.PhoneEncrypted = "deleted";
                _customerRepo.Update(c);

                var devices = await _deviceRepo.GetAllAsync(c.Id, ct);
                foreach (var d in devices)
                {
                    d.IsDeleted = true;
                    _deviceRepo.Update(d);

                    var tasks = await _recordRepo.GetTasksAsync(null, d.Id, null, ct);
                    foreach (var t in tasks)
                    {
                        if (t.Status == MaintenanceStatus.Planned || t.Status == MaintenanceStatus.Assigned)
                        {
                            t.Status = MaintenanceStatus.Cancelled;
                            _recordRepo.Update(t);
                        }
                    }
                }
            }
        }

        await _uow.SaveChangesAsync(ct);
        return true;
    }
}
