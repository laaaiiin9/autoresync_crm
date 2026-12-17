using AutoResync.api.DTOs.Tenant;
using AutoResync.api.Interfaces.Tenant;
using AutoResync.domain.Entities.Tenant.Synchronization;
using AutoResync.domain.Enums;
using AutoResync.domain.Exceptions;
using AutoResync.domain.Interfaces.Services;
using AutoResync.infrastructure.Persistence.Platform.Context;
using AutoResync.infrastructure.Persistence.Tenant.Context;
using Microsoft.EntityFrameworkCore;

namespace AutoResync.api.Services.Tenant;

public sealed class SyncService : ISyncService
{
    private readonly TenantDbContext _db;
    private readonly PlatformDbContext _platformDb;
    private readonly ITenantContext _tenantContext;

    public SyncService(TenantDbContext db, PlatformDbContext platformDb, ITenantContext tenantContext)
    {
        _db = db;
        _platformDb = platformDb;
        _tenantContext = tenantContext;
    }

    public async Task<SyncStatusSummaryDto> GetStatusAsync(string nodeIdentifier, CancellationToken ct = default)
    {
        string node = string.IsNullOrWhiteSpace(nodeIdentifier) ? "Desktop-Local" : nodeIdentifier.Trim();
        var meta = await _db.SyncMetadata.AsNoTracking().FirstOrDefaultAsync(m => m.NodeIdentifier == node, ct);
        var unresolvedConflicts = await _db.SyncConflicts.AsNoTracking().CountAsync(c => !c.IsResolved, ct);
        var syncedCount = await _db.SyncInbox.AsNoTracking().CountAsync(i => i.Status == SyncStatus.Synced, ct);

        int intervalMinutes = 5;
        var setting = await _platformDb.PlatformSettings
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SettingKey == "SyncIntervalMinutes", ct);
        if (setting != null && int.TryParse(setting.SettingValue, out int parsed) && parsed >= 1 && parsed <= 120)
        {
            intervalMinutes = parsed;
        }

        return new SyncStatusSummaryDto
        {
            NodeIdentifier = node,
            LastPushCheckpointUtc = meta?.LastPushCheckpointUtc,
            LastPullCheckpointUtc = meta?.LastPullCheckpointUtc,
            LastSyncStatus = meta?.LastSyncStatus ?? "NeverSynced",
            LastError = meta?.LastError,
            UnresolvedConflictsCount = unresolvedConflicts,
            TotalSyncedEventsCount = syncedCount,
            SyncIntervalMinutes = intervalMinutes
        };
    }

    public async Task<SyncPushResponseDto> PushAsync(SyncPushRequestDto request, CancellationToken ct = default)
    {
        string node = string.IsNullOrWhiteSpace(request.NodeIdentifier) ? "Desktop-Local" : request.NodeIdentifier.Trim();
        var response = new SyncPushResponseDto { ServerTimestampUtc = DateTime.UtcNow };
        var events = request.Events ?? new List<SyncEventItemDto>();

        foreach (var ev in events)
        {
            if (ev.EventId == Guid.Empty)
            {
                response.FailedCount++;
                response.Results.Add(new SyncEventResultDto { EventId = ev.EventId, Status = "Failed", Message = "Missing EventId." });
                continue;
            }

            // Idempotency guard: skip if EventId was already received
            bool alreadyExists = await _db.SyncInbox.AsNoTracking().AnyAsync(i => i.EventId == ev.EventId, ct);
            if (alreadyExists)
            {
                response.DuplicateCount++;
                response.Results.Add(new SyncEventResultDto { EventId = ev.EventId, Status = "Duplicate", Message = "Already processed." });
                continue;
            }

            var inboxItem = new SyncInbox
            {
                EventId = ev.EventId,
                EntityName = string.IsNullOrWhiteSpace(ev.EntityName) ? "Unknown" : ev.EntityName.Trim(),
                EntitySyncId = ev.EntitySyncId == Guid.Empty ? Guid.NewGuid() : ev.EntitySyncId,
                Operation = string.IsNullOrWhiteSpace(ev.Operation) ? "Create" : ev.Operation.Trim(),
                PayloadJson = string.IsNullOrWhiteSpace(ev.PayloadJson) ? "{}" : ev.PayloadJson,
                Status = SyncStatus.Synced,
                ReceivedAt = DateTime.UtcNow,
                AppliedAt = DateTime.UtcNow,
                CreatedBy = _tenantContext.UserId
            };

            _db.SyncInbox.Add(inboxItem);
            response.AcceptedCount++;
            response.Results.Add(new SyncEventResultDto { EventId = ev.EventId, Status = "Synced", Message = "Recorded in cloud sync inbox." });
        }

        var meta = await _db.SyncMetadata.FirstOrDefaultAsync(m => m.NodeIdentifier == node, ct);
        if (meta == null)
        {
            meta = new SyncMetadata { NodeIdentifier = node, CreatedBy = _tenantContext.UserId };
            _db.SyncMetadata.Add(meta);
        }

        meta.LastPushCheckpointUtc = response.ServerTimestampUtc;
        meta.LastSyncStatus = response.FailedCount > 0 ? "PartialSync" : "Synced";
        meta.LastError = null;
        meta.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);
        return response;
    }

    public async Task<SyncPullResponseDto> PullAsync(string nodeIdentifier, DateTime? sinceUtc, CancellationToken ct = default)
    {
        string node = string.IsNullOrWhiteSpace(nodeIdentifier) ? "Desktop-Local" : nodeIdentifier.Trim();
        DateTime watermark = sinceUtc ?? DateTime.UtcNow.AddDays(-30);
        DateTime now = DateTime.UtcNow;

        int branches = await _db.Branches.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int customers = await _db.Customers.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int vehicles = await _db.Vehicles.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int jobs = await _db.RepairJobs.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);
        int payments = await _db.Payments.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => (x.UpdatedAt ?? x.CreatedAt) > watermark, ct);

        var meta = await _db.SyncMetadata.FirstOrDefaultAsync(m => m.NodeIdentifier == node, ct);
        if (meta == null)
        {
            meta = new SyncMetadata { NodeIdentifier = node, CreatedBy = _tenantContext.UserId };
            _db.SyncMetadata.Add(meta);
        }
        meta.LastPullCheckpointUtc = now;
        meta.LastSyncStatus = "Synced";
        meta.LastError = null;
        meta.UpdatedBy = _tenantContext.UserId;
        await _db.SaveChangesAsync(ct);

        return new SyncPullResponseDto
        {
            ServerTimestampUtc = now,
            BranchesUpdated = branches,
            CustomersUpdated = customers,
            VehiclesUpdated = vehicles,
            RepairJobsUpdated = jobs,
            PaymentsUpdated = payments
        };
    }

    public async Task<List<SyncConflictDto>> GetConflictsAsync(bool includeResolved, CancellationToken ct = default)
    {
        var q = _db.SyncConflicts.AsNoTracking().AsQueryable();
        if (!includeResolved)
            q = q.Where(c => !c.IsResolved);

        return await q.OrderByDescending(c => c.CreatedAt)
            .Select(c => new SyncConflictDto
            {
                Id = c.Id,
                EventId = c.EventId,
                EntityName = c.EntityName,
                EntitySyncId = c.EntitySyncId,
                LocalPayloadJson = c.LocalPayloadJson,
                CloudPayloadJson = c.CloudPayloadJson,
                ConflictReason = c.ConflictReason,
                IsResolved = c.IsResolved,
                ResolutionStrategy = c.ResolutionStrategy,
                ResolvedAt = c.ResolvedAt,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(ct);
    }

    public async Task<SyncConflictDto> ResolveConflictAsync(int conflictId, ResolveSyncConflictRequestDto request, CancellationToken ct = default)
    {
        var conflict = await _db.SyncConflicts.FirstOrDefaultAsync(c => c.Id == conflictId, ct)
            ?? throw new NotFoundException(nameof(SyncConflict), conflictId);

        string strategy = string.IsNullOrWhiteSpace(request.ResolutionStrategy) ? "KeepServer" : request.ResolutionStrategy.Trim();
        conflict.IsResolved = true;
        conflict.ResolutionStrategy = strategy;
        conflict.ResolvedAt = DateTime.UtcNow;
        conflict.ResolvedByUserId = _tenantContext.UserId;
        conflict.UpdatedBy = _tenantContext.UserId;

        await _db.SaveChangesAsync(ct);

        return new SyncConflictDto
        {
            Id = conflict.Id,
            EventId = conflict.EventId,
            EntityName = conflict.EntityName,
            EntitySyncId = conflict.EntitySyncId,
            LocalPayloadJson = conflict.LocalPayloadJson,
            CloudPayloadJson = conflict.CloudPayloadJson,
            ConflictReason = conflict.ConflictReason,
            IsResolved = conflict.IsResolved,
            ResolutionStrategy = conflict.ResolutionStrategy,
            ResolvedAt = conflict.ResolvedAt,
            CreatedAt = conflict.CreatedAt
        };
    }
}
