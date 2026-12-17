using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.Equipment;

public class Equipment : SyncableEntity
{
    public int BranchId { get; set; }
    public string EquipmentCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? SerialNumber { get; set; }
    public string Condition { get; set; } = "Good";
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Available;
    public int TotalQuantity { get; set; } = 1;
    public int AvailableQuantity { get; set; } = 1;
    public DateTime? LastMaintenanceDate { get; set; }

    public Branch Branch { get; set; } = null!;
    public ICollection<EquipmentTransaction> Transactions { get; set; } = new List<EquipmentTransaction>();
    public ICollection<EquipmentMaintenance> MaintenanceHistory { get; set; } = new List<EquipmentMaintenance>();
}
