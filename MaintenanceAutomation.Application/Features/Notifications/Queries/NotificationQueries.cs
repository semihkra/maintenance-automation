using MediatR;
using MaintenanceAutomation.Application.DTOs;
using MaintenanceAutomation.Application.Interfaces.Repositories;

namespace MaintenanceAutomation.Application.Features.Notifications.Queries;

public record GetNotificationLogsQuery(DateTime? From, DateTime? To, Guid? OwnerUserId = null) : IRequest<IEnumerable<NotificationLogDto>>;

public class GetNotificationLogsQueryHandler : IRequestHandler<GetNotificationLogsQuery, IEnumerable<NotificationLogDto>>
{
    private readonly INotificationLogRepository _repo;
    public GetNotificationLogsQueryHandler(INotificationLogRepository repo) { _repo = repo; }

    public async Task<IEnumerable<NotificationLogDto>> Handle(GetNotificationLogsQuery request, CancellationToken cancellationToken)
    {
        var logs = await _repo.GetAsync(request.From, request.To, request.OwnerUserId, cancellationToken);
        return logs.Select(l => new NotificationLogDto
        {
            Id = l.Id,
            CustomerId = l.CustomerId,
            CustomerName = l.Customer?.FullName ?? "",
            OwnerName = l.Customer?.OwnerUser?.FullName,
            DeviceId = l.DeviceId,
            DeviceModel = l.Device?.Model ?? "",
            Type = l.Type,
            SentAt = l.SentAt,
            Status = l.Status,
            ErrorMessage = l.ErrorMessage
        });
    }
}
