namespace MaintenanceAutomation.Application.Interfaces;

public interface ICurrentCompanyProvider
{
    Guid? CompanyId { get; }
}
