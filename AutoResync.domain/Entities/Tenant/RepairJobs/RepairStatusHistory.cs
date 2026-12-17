using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.RepairJobs;

public class RepairStatusHistory : BaseEntity
{
    public int RepairJobId { get; set; }
    public RepairJobStatus PreviousStatus { get; set; }
    public RepairJobStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string? Remarks { get; set; }

    public RepairJob RepairJob { get; set; } = null!;
}
