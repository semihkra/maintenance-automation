using MediatR;
using MaintenanceAutomation.Application.DTOs;

namespace MaintenanceAutomation.Application.Features.Dashboard.Queries;

public sealed record GetDashboardSummaryQuery(int Year, int Month) : IRequest<DashboardSummaryDto>;
