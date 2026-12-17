using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Equipment;

public class EquipmentMaintenance : BaseEntity
{
    public int EquipmentId { get; set; }
    public string MaintenanceType { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Cost { get; set; }
    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
    public DateTime? NextScheduledDate { get; set; }

    public Equipment Equipment { get; set; } = null!;
}
