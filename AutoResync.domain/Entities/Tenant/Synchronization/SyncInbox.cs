using AutoResync.domain.Common;
using AutoResync.domain.Enums;

namespace AutoResync.domain.Entities.Tenant.Synchronization;

public class SyncInbox : BaseEntity
{
    public Guid EventId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid EntitySyncId { get; set; }
    public string Operation { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public SyncStatus Status { get; set; } = SyncStatus.Pending;
    public string? ErrorMessage { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AppliedAt { get; set; }
}
