using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.Synchronization;

public class SyncOutbox : BaseEntity
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public int? TenantId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid EntitySyncId { get; set; }
    public string Operation { get; set; } = string.Empty; // Create, Update, SoftDelete, Restore
    public string PayloadJson { get; set; } = string.Empty;
    public SyncStatus Status { get; set; } = SyncStatus.Pending;
    public int RetryCount { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public string? LastError { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}
