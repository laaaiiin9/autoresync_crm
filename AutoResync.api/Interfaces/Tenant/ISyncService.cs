using AutoResync.api.DTOs.Tenant;

namespace AutoResync.api.Interfaces.Tenant;

public interface ISyncService
{
    Task<SyncStatusSummaryDto> GetStatusAsync(string nodeIdentifier, CancellationToken ct = default);
    Task<SyncPushResponseDto> PushAsync(SyncPushRequestDto request, CancellationToken ct = default);
    Task<SyncPullResponseDto> PullAsync(string nodeIdentifier, DateTime? sinceUtc, CancellationToken ct = default);
    Task<List<SyncConflictDto>> GetConflictsAsync(bool includeResolved, CancellationToken ct = default);
    Task<SyncConflictDto> ResolveConflictAsync(int conflictId, ResolveSyncConflictRequestDto request, CancellationToken ct = default);
}
