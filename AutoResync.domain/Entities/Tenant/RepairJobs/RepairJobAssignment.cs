using AutoResync.domain.Common;
using AutoResync.domain.Entities.Tenant.Employees;

namespace AutoResync.domain.Entities.Tenant.RepairJobs;

public class RepairJobAssignment : SyncableEntity
{
    public int RepairJobId { get; set; }
    public int MechanicEmployeeId { get; set; }
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UnassignedAt { get; set; }
    public bool IsCurrent { get; set; } = true;
    public string? Notes { get; set; }

    public RepairJob RepairJob { get; set; } = null!;
    public Employee MechanicEmployee { get; set; } = null!;
}
