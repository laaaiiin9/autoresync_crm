using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.RepairJobs;

public class RepairApproval : SyncableEntity
{
    public int RepairJobId { get; set; }
    public string RequestedWork { get; set; } = string.Empty;
    public decimal AdditionalCost { get; set; }
    public string ApprovalStatus { get; set; } = "Pending";
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAt { get; set; }
    public string? CustomerRemarks { get; set; }

    public RepairJob RepairJob { get; set; } = null!;
}
