using MaintenanceAutomation.Domain.Enums;

namespace MaintenanceAutomation.Domain.Entities;

public class MaintenanceRecord : BaseEntity
{
    public Guid DeviceId { get; set; }

    public MaintenanceRecordType Type { get; set; } = MaintenanceRecordType.PreventiveMaintenance;

    public DateTime? PlannedDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public DateTime MaintenanceDate { get; set; }

    public string? Description { get; set; }
    public Guid? MarkedAsDoneByUserId { get; set; }

    public DateTime? NextDueDateAfterThis { get; set; }

    public int? MaintenanceIntervalInDays { get; set; }

    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Planned;
    public Guid? CreatedByUserId { get; set; }
    public Guid? AssignedTechnicianUserId { get; set; }
    
    public bool IsTaskCleared { get; set; } = false;

    private decimal? _personnelCost;
    public decimal? PersonnelCost
    {
        get => _personnelCost;
        set
        {
            if (value < 0) throw new ArgumentException("Personnel cost cannot be negative.");
            _personnelCost = value;
            EnsureValidTypeForBilling();
        }
    }

    private decimal? _chargedServiceFee;
    public decimal? ChargedServiceFee
    {
        get => _chargedServiceFee;
        set
        {
            if (value < 0) throw new ArgumentException("Charged service fee cannot be negative.");
            _chargedServiceFee = value;
            EnsureValidTypeForBilling();
        }
    }

    public decimal ExtraCostsTotal => CostItems?.Sum(x => x.Amount) ?? 0m;
    
    public decimal? ProfitLoss => 
        ChargedServiceFee.HasValue
            ? ChargedServiceFee.Value - (PersonnelCost ?? 0m) - ExtraCostsTotal
            : null;

    private void EnsureValidTypeForBilling()
    {
        if (!Enum.IsDefined(typeof(MaintenanceRecordType), Type) || (int)Type == 0)
        {
            Type = MaintenanceRecordType.PreventiveMaintenance;
        }
    }

    public bool IsDelayed =>
        CompletedDate.HasValue && PlannedDate.HasValue
            ? CompletedDate.Value.Date > PlannedDate.Value.Date
            : PlannedDate.HasValue && DateTime.UtcNow.Date > PlannedDate.Value.Date;

    public void AssignTechnician(Guid technicianUserId)
    {
        if (Status == MaintenanceStatus.Completed)
            throw new InvalidOperationException("Cannot assign a technician to a completed task.");
        if (Status == MaintenanceStatus.Cancelled)
            throw new InvalidOperationException("Cannot assign a technician to a cancelled task.");

        AssignedTechnicianUserId = technicianUserId;
        Status = MaintenanceStatus.Assigned;
    }

    public void Complete(Guid completingUserId, DateTime maintenanceDate, string? description,
        MaintenanceRecordType type, MaintenanceStatus finalStatus = MaintenanceStatus.Completed)
    {
        if (Status == MaintenanceStatus.Cancelled)
            throw new InvalidOperationException("Cannot complete a cancelled task.");
        if (Status == MaintenanceStatus.Completed || Status == MaintenanceStatus.Incomplete)
            throw new InvalidOperationException("Task is already finalised.");
        if (Status == MaintenanceStatus.Assigned && AssignedTechnicianUserId != completingUserId)
            throw new InvalidOperationException("Only the assigned technician can complete this task.");

        Status = finalStatus;
        CompletedDate = maintenanceDate;
        MaintenanceDate = maintenanceDate;
        MarkedAsDoneByUserId = completingUserId;
        Description = description;
        Type = type;
    }

    public void Cancel()
    {
        if (Status == MaintenanceStatus.Completed)
            throw new InvalidOperationException("Cannot cancel a completed task.");
        Status = MaintenanceStatus.Cancelled;
    }

    public Device Device { get; set; } = null!;
    public AppUser? CreatedByUser { get; set; }
    public AppUser? AssignedTechnician { get; set; }
    
    public ICollection<MaintenanceCostItem> CostItems { get; set; } = new List<MaintenanceCostItem>();

    public ServiceOrder? ServiceOrder { get; set; }
}
