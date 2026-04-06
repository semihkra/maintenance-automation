using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Application.DTOs;

public class MaintenanceRecordDto
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public string DeviceModel { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime MaintenanceDate { get; set; }
    public string? Description { get; set; }
    public Guid? MarkedAsDoneByUserId { get; set; }
    public DateTime? NextDueDateAfterThis { get; set; }

    public MaintenanceRecordType Type { get; set; }
    public decimal? PersonnelCost { get; set; }
    public decimal? ChargedServiceFee { get; set; }
    public decimal ExtraCostsTotal { get; set; }
    public decimal? ProfitLoss { get; set; }
    
    public bool HasBilling { get; set; }
}
