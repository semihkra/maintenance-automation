using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces;
using MaintenanceAutomation.Application.Interfaces.Repositories;
using MaintenanceAutomation.Domain.Entities;

namespace MaintenanceAutomation.Application.Features.ServiceOrders.Commands;

public record CostItemRequest(string Description, decimal Amount);

public record CreateServiceOrderCommand(
    Guid CustomerId,
    Guid DeviceId,
    DateTime JobDate,
    decimal PersonnelCost,
    decimal ChargedServiceFee,
    string? Notes,
    List<CostItemRequest> CostItems
) : IRequest<ServiceOrderDto>;

public class CreateServiceOrderCommandHandler : IRequestHandler<CreateServiceOrderCommand, ServiceOrderDto>
{
    private readonly IServiceOrderRepository _repo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IDeviceRepository _deviceRepo;
    private readonly IUnitOfWork _uow;

    public CreateServiceOrderCommandHandler(
        IServiceOrderRepository repo,
        ICustomerRepository customerRepo,
        IDeviceRepository deviceRepo,
        IUnitOfWork uow)
    {
        _repo = repo; _customerRepo = customerRepo; _deviceRepo = deviceRepo; _uow = uow;
    }

    public async Task<ServiceOrderDto> Handle(CreateServiceOrderCommand request, CancellationToken cancellationToken)
    {
        var customer = await _customerRepo.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new KeyNotFoundException($"Customer {request.CustomerId} not found.");
        var device = await _deviceRepo.GetByIdAsync(request.DeviceId, cancellationToken)
            ?? throw new KeyNotFoundException($"Device {request.DeviceId} not found.");

        var order = new ServiceOrder
        {
            CustomerId = request.CustomerId,
            DeviceId = request.DeviceId,
            JobDate = request.JobDate,
            PersonnelCost = request.PersonnelCost,
            ChargedServiceFee = request.ChargedServiceFee,
            Notes = request.Notes,
            CostItems = request.CostItems.Select(ci => new ServiceOrderCostItem
            {
                Description = ci.Description,
                Amount = ci.Amount
            }).ToList()
        };

        await _repo.AddAsync(order, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return MapToDto(order, customer.FullName, device.Model);
    }

    static ServiceOrderDto MapToDto(ServiceOrder o, string customerName, string deviceModel) => new()
    {
        Id = o.Id,
        CustomerId = o.CustomerId,
        CustomerName = customerName,
        DeviceId = o.DeviceId,
        DeviceModel = deviceModel,
        JobDate = o.JobDate,
        PersonnelCost = o.PersonnelCost,
        ChargedServiceFee = o.ChargedServiceFee,
        ExtraCostsTotal = o.CostItems.Sum(x => x.Amount),
        ProfitLoss = o.ProfitLoss,
        Notes = o.Notes,
        CostItems = o.CostItems.Select(ci => new ServiceOrderCostItemDto
        {
            Id = ci.Id,
            Description = ci.Description,
            Amount = ci.Amount
        }).ToList()
    };
}
