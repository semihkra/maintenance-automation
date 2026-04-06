using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;

namespace MaintenanceAutomation.Application.Features.Customers.Commands;

public record CreateCustomerCommand(
    string FullName,
    string CompanyName,
    string Phone,
    string Email,
    string? Address
) : IRequest<CustomerDto>;

public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, CustomerDto>
{
    private readonly ICustomerRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEncryptionService _enc;
    private readonly ICurrentUserService _currentUserService;

    public CreateCustomerCommandHandler(ICustomerRepository repo, IUnitOfWork uow, IEncryptionService enc, ICurrentUserService currentUserService)
    {
        _repo = repo;
        _uow = uow;
        _enc = enc;
        _currentUserService = currentUserService;
    }

    public async Task<CustomerDto> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = new Customer
        {
            FullName = request.FullName,
            CompanyName = request.CompanyName,
            PhoneEncrypted = _enc.Encrypt(request.Phone),
            EmailEncrypted = _enc.Encrypt(request.Email),
            Address = request.Address,
            OwnerUserId = _currentUserService.Role == Domain.Enums.UserRole.Technician 
                ? _currentUserService.OwnerUserId 
                : (_currentUserService.Role == Domain.Enums.UserRole.ShopOwner ? _currentUserService.UserId : null)
        };

        await _repo.AddAsync(customer, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return MapToDto(customer, request.Phone, request.Email);
    }

    static CustomerDto MapToDto(Customer c, string phone, string email) => new()
    {
        Id = c.Id,
        FullName = c.FullName,
        CompanyName = c.CompanyName,
        Phone = phone,
        Email = email,
        Address = c.Address,
        IsActive = c.IsActive,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt
    };
}

public record UpdateCustomerCommand(
    Guid Id,
    string FullName,
    string CompanyName,
    string Phone,
    string Email,
    string? Address,
    bool IsActive
) : IRequest<CustomerDto>;

public class UpdateCustomerCommandHandler : IRequestHandler<UpdateCustomerCommand, CustomerDto>
{
    private readonly ICustomerRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly IEncryptionService _enc;

    public UpdateCustomerCommandHandler(ICustomerRepository repo, IUnitOfWork uow, IEncryptionService enc)
    {
        _repo = repo; _uow = uow; _enc = enc;
    }

    public async Task<CustomerDto> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await _repo.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {request.Id} not found.");

        customer.FullName = request.FullName;
        customer.CompanyName = request.CompanyName;
        customer.PhoneEncrypted = _enc.Encrypt(request.Phone);
        customer.EmailEncrypted = _enc.Encrypt(request.Email);
        customer.Address = request.Address;
        customer.IsActive = request.IsActive;
        customer.UpdatedAt = DateTime.UtcNow;

        _repo.Update(customer);
        await _uow.SaveChangesAsync(cancellationToken);

        return new CustomerDto
        {
            Id = customer.Id, FullName = customer.FullName, CompanyName = customer.CompanyName,
            Phone = request.Phone, Email = request.Email, Address = customer.Address,
            IsActive = customer.IsActive, CreatedAt = customer.CreatedAt, UpdatedAt = customer.UpdatedAt
        };
    }
}

public record DeleteCustomerCommand(Guid Id) : IRequest<bool>;

public class DeleteCustomerCommandHandler : IRequestHandler<DeleteCustomerCommand, bool>
{
    private readonly ICustomerRepository _repo;
    private readonly IDeviceRepository _deviceRepo;
    private readonly IMaintenanceRecordRepository _recordRepo;
    private readonly ICurrentUserService _currentUser;
    private readonly IEncryptionService _enc;
    private readonly IUnitOfWork _uow;

    public DeleteCustomerCommandHandler(
        ICustomerRepository repo,
        IDeviceRepository deviceRepo,
        IMaintenanceRecordRepository recordRepo,
        ICurrentUserService currentUser,
        IEncryptionService enc,
        IUnitOfWork uow)
    {
        _repo = repo;
        _deviceRepo = deviceRepo;
        _recordRepo = recordRepo;
        _currentUser = currentUser;
        _enc = enc;
        _uow = uow;
    }

    public async Task<bool> Handle(DeleteCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await _repo.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {request.Id} not found.");

        customer.IsDeleted = true;
        customer.IsActive = false;
        customer.FullName = $"[Silindi] {customer.FullName}";
        customer.EmailEncrypted = _enc.Encrypt(Guid.NewGuid().ToString("N"));
        customer.PhoneEncrypted = _enc.Encrypt(Guid.NewGuid().ToString("N"));

        _repo.Update(customer);

        var devices = await _deviceRepo.GetAllAsync(customer.Id, cancellationToken);
        foreach (var d in devices)
        {
            d.IsDeleted = true;
            _deviceRepo.Update(d);

            var tasks = await _recordRepo.GetTasksAsync(null, d.Id, null, cancellationToken);
            foreach (var t in tasks)
            {
                if (t.Status == MaintenanceAutomation.Domain.Enums.MaintenanceStatus.Planned ||
                    t.Status == MaintenanceAutomation.Domain.Enums.MaintenanceStatus.Assigned)
                {
                    t.Status = MaintenanceAutomation.Domain.Enums.MaintenanceStatus.Cancelled;
                    _recordRepo.Update(t);
                }
            }
        }

        await _uow.SaveChangesAsync(cancellationToken);
        return true;
    }
}
