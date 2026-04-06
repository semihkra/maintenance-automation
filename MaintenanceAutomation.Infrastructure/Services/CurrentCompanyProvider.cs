using System.Security.Claims;
using MaintenanceAutomation.Application.Interfaces;
using Microsoft.AspNetCore.Http;

namespace MaintenanceAutomation.Infrastructure.Services;

public sealed class CurrentCompanyProvider : ICurrentCompanyProvider
{
    public Guid? CompanyId { get; }

    public CurrentCompanyProvider(IHttpContextAccessor httpContextAccessor)
    {
        var claim = httpContextAccessor.HttpContext?.User
            .FindFirstValue("companyId");

        CompanyId = Guid.TryParse(claim, out var id) ? id : null;
    }
}
