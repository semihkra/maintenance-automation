using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;

namespace MaintenanceAutomation.Application.Features.Customers.Queries;

public record GetCustomersQuery(string? Search) : IRequest<IEnumerable<CustomerDto>>;

public class GetCustomersQueryHandler : IRequestHandler<GetCustomersQuery, IEnumerable<CustomerDto>>
{
    private readonly ICustomerRepository _repo;
    private readonly IEncryptionService _enc;

    public GetCustomersQueryHandler(ICustomerRepository repo, IEncryptionService enc)
    {
        _repo = repo; _enc = enc;
    }

    public async Task<IEnumerable<CustomerDto>> Handle(GetCustomersQuery request, CancellationToken cancellationToken)
    {
        var customers = await _repo.GetAllAsync(request.Search, cancellationToken);
        return customers.Select(c => new CustomerDto
        {
            Id = c.Id,
            FullName = c.FullName,
            CompanyName = c.CompanyName,
            Phone = TryDecrypt(c.PhoneEncrypted),
            Email = TryDecrypt(c.EmailEncrypted),
            Address = c.Address,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        });
    }

    private string TryDecrypt(string val)
    {
        try { return _enc.Decrypt(val); } catch { return "***"; }
    }
}

public record GetCustomerByIdQuery(Guid Id) : IRequest<CustomerDto>;

public class GetCustomerByIdQueryHandler : IRequestHandler<GetCustomerByIdQuery, CustomerDto>
{
    private readonly ICustomerRepository _repo;
    private readonly IEncryptionService _enc;

    public GetCustomerByIdQueryHandler(ICustomerRepository repo, IEncryptionService enc)
    {
        _repo = repo; _enc = enc;
    }

    public async Task<CustomerDto> Handle(GetCustomerByIdQuery request, CancellationToken cancellationToken)
    {
        var c = await _repo.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {request.Id} not found.");

        return new CustomerDto
        {
            Id = c.Id,
            FullName = c.FullName,
            CompanyName = c.CompanyName,
            Phone = TryDecrypt(c.PhoneEncrypted),
            Email = TryDecrypt(c.EmailEncrypted),
            Address = c.Address,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            UpdatedAt = c.UpdatedAt
        };
    }

    private string TryDecrypt(string val)
    {
        try { return _enc.Decrypt(val); } catch { return "***"; }
    }
}
