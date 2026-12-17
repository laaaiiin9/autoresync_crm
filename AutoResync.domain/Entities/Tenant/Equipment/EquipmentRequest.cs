using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Branches;
using AutoResync.domain.Entities.Tenant.Employees;
using AutoResync.domain.Entities.Tenant.RepairJobs;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.Equipment;

public class EquipmentRequest : SyncableEntity
{
    public int BranchId { get; set; }
    public int RequestedByEmployeeId { get; set; }
    public int? ApprovedByEmployeeId { get; set; }
    public int? RepairJobId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public EquipmentRequestStatus Status { get; set; } = EquipmentRequestStatus.Pending;
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
    public string? Purpose { get; set; }
    public string? ReviewRemarks { get; set; }

    public Branch Branch { get; set; } = null!;
    public Employee RequestedByEmployee { get; set; } = null!;
    public Employee? ApprovedByEmployee { get; set; }
    public RepairJob? RepairJob { get; set; }
    public ICollection<EquipmentRequestItem> Items { get; set; } = new List<EquipmentRequestItem>();
}
