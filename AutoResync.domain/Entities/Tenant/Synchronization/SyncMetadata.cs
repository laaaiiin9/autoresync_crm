using AutoResync.domain.Common;

namespace AutoResync.domain.Entities.Tenant.Synchronization;

public class SyncMetadata : BaseEntity
{
    public string NodeIdentifier { get; set; } = string.Empty;
    public DateTime? LastPushCheckpointUtc { get; set; }
    public DateTime? LastPullCheckpointUtc { get; set; }
    public string LastSyncStatus { get; set; } = "NeverSynced";
    public string? LastError { get; set; }
}
