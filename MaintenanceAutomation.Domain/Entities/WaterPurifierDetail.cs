namespace MaintenanceAutomation.Domain.Entities;

public class WaterPurifierDetail
{
    public Guid DeviceId { get; set; }

    public int? FilterChangeIntervalDays { get; set; }

    public DateTime? LastFilterChangeDate { get; set; }

    public DateTime? NextFilterChangeDueDate { get; set; }

    public Device Device { get; set; } = null!;

    public void CalculateNextFilterDueDate()
    {
        if (LastFilterChangeDate.HasValue && FilterChangeIntervalDays.HasValue && FilterChangeIntervalDays.Value > 0)
            NextFilterChangeDueDate = LastFilterChangeDate.Value.AddDays(FilterChangeIntervalDays.Value);
        else
            NextFilterChangeDueDate = null;
    }
}
