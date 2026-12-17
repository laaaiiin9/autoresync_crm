using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Synchronization;

public class SyncConflict : BaseEntity
{
    public Guid EventId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid EntitySyncId { get; set; }
    public string LocalPayloadJson { get; set; } = string.Empty;
    public string CloudPayloadJson { get; set; } = string.Empty;
    public string ConflictReason { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public string? ResolutionStrategy { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int? ResolvedByUserId { get; set; }
}
