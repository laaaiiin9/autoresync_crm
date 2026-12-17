namespace AutoResync.domain.Common;

/// <summary>
/// Base class for tenant operational entities that support both soft deletion
/// and offline-first synchronization.
/// </summary>
public abstract class SyncableEntity : SoftDeletableEntity, ISynchronizable
{
    public Guid SyncId { get; set; } = Guid.NewGuid();
    public DateTime? LastSyncedAt { get; set; }
}
