namespace AutoResync.domain.Common;

/// <summary>
/// Contract for tenant entities synchronized between local SQL Server Express
/// and cloud tenant SQL Server databases using a stable GUID SyncId.
/// </summary>
public interface ISynchronizable
{
    Guid SyncId { get; set; }
    DateTime? LastSyncedAt { get; set; }
}
