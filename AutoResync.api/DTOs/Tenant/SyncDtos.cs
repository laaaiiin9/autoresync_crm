namespace AutoResync.api.DTOs.Tenant;

public sealed class SyncEventItemDto
{
    public Guid EventId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid EntitySyncId { get; set; }
    public string Operation { get; set; } = "Create";
    public string Endpoint { get; set; } = string.Empty;
    public string HttpMethod { get; set; } = "POST";
    public string PayloadJson { get; set; } = "{}";
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class SyncPushRequestDto
{
    public string NodeIdentifier { get; set; } = "Desktop-Local";
    public List<SyncEventItemDto> Events { get; set; } = new();
}

public sealed class SyncEventResultDto
{
    public Guid EventId { get; set; }
    public string Status { get; set; } = "Synced";
    public string? Message { get; set; }
}

public sealed class SyncPushResponseDto
{
    public int AcceptedCount { get; set; }
    public int DuplicateCount { get; set; }
    public int ConflictCount { get; set; }
    public int FailedCount { get; set; }
    public DateTime ServerTimestampUtc { get; set; } = DateTime.UtcNow;
    public List<SyncEventResultDto> Results { get; set; } = new();
}

public sealed class SyncPullResponseDto
{
    public DateTime ServerTimestampUtc { get; set; } = DateTime.UtcNow;
    public int BranchesUpdated { get; set; }
    public int CustomersUpdated { get; set; }
    public int VehiclesUpdated { get; set; }
    public int RepairJobsUpdated { get; set; }
    public int PaymentsUpdated { get; set; }
    public int TotalChanges => BranchesUpdated + CustomersUpdated + VehiclesUpdated + RepairJobsUpdated + PaymentsUpdated;
}

public sealed class SyncStatusSummaryDto
{
    public string NodeIdentifier { get; set; } = string.Empty;
    public DateTime? LastPushCheckpointUtc { get; set; }
    public DateTime? LastPullCheckpointUtc { get; set; }
    public string LastSyncStatus { get; set; } = "NeverSynced";
    public string? LastError { get; set; }
    public int UnresolvedConflictsCount { get; set; }
    public int TotalSyncedEventsCount { get; set; }
    public int SyncIntervalMinutes { get; set; } = 5;
}

public sealed class SyncConflictDto
{
    public int Id { get; set; }
    public Guid EventId { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public Guid EntitySyncId { get; set; }
    public string LocalPayloadJson { get; set; } = string.Empty;
    public string CloudPayloadJson { get; set; } = string.Empty;
    public string ConflictReason { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public string? ResolutionStrategy { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class ResolveSyncConflictRequestDto
{
    public string ResolutionStrategy { get; set; } = "KeepServer"; // KeepServer | KeepLocal
}
