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
    public List<CustomerSyncRecordDto> CustomerChanges { get; set; } = new();
    public List<VehicleSyncRecordDto> VehicleChanges { get; set; } = new();
    public List<RepairJobSyncRecordDto> RepairJobChanges { get; set; } = new();
    public int TotalChanges => BranchesUpdated + CustomersUpdated + VehiclesUpdated + RepairJobsUpdated + PaymentsUpdated;
}

public sealed class CustomerSyncRecordDto
{
    public Guid SyncId { get; set; }
    public int BranchId { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string ContactNumber { get; set; } = string.Empty;
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class VehicleSyncRecordDto
{
    public Guid SyncId { get; set; }
    public int CustomerId { get; set; }
    public Guid CustomerSyncId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Make { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public string VehicleType { get; set; } = string.Empty;
    public string? Color { get; set; }
    public string? Vin { get; set; }
    public int? Mileage { get; set; }
    public bool IsActive { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed class RepairJobSyncRecordDto
{
    public Guid SyncId { get; set; }
    public int BranchId { get; set; }
    public Guid CustomerSyncId { get; set; }
    public Guid VehicleSyncId { get; set; }
    public string JobNumber { get; set; } = string.Empty;
    public string ReportedIssue { get; set; } = string.Empty;
    public string? InspectionNotes { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal EstimatedCost { get; set; }
    public decimal TotalCost { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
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
