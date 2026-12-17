using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.RepairJobs;

public class RepairJobService : SyncableEntity
{
    public int RepairJobId { get; set; }
    public string ServiceCategory { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    public RepairJob RepairJob { get; set; } = null!;
}
