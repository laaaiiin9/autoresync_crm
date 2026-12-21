using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Services.Api;
#if NET
using AutoResync.Services.Local;
#endif
using AutoResync.Services.Session;

namespace AutoResync.Services.Sync
{
    public sealed class SyncRunResult
    {
        public bool Succeeded { get; set; }
        public int ReplayedCount { get; set; }
        public int RemainingCount { get; set; }
        public int CloudChangesPulled { get; set; }
        public string Message { get; set; }
    }

    public sealed class SyncPushSummaryResponse
    {
        public int AcceptedCount { get; set; }
        public int DuplicateCount { get; set; }
        public int ConflictCount { get; set; }
        public int FailedCount { get; set; }
        public DateTime ServerTimestampUtc { get; set; }
        public List<SyncPushEventResult> Results { get; set; } = new List<SyncPushEventResult>();
    }

    public sealed class SyncPushEventResult
    {
        public Guid EventId { get; set; }
        public string Status { get; set; }
        public string Message { get; set; }
    }

    public sealed class SyncPullSummaryResponse
    {
        public DateTime ServerTimestampUtc { get; set; }
        public int TotalChanges { get; set; }
        public List<CustomerSyncRecord> CustomerChanges { get; set; } = new List<CustomerSyncRecord>();
        public List<VehicleSyncRecord> VehicleChanges { get; set; } = new List<VehicleSyncRecord>();
        public List<RepairJobSyncRecord> RepairJobChanges { get; set; } = new List<RepairJobSyncRecord>();
    }

    public sealed class CustomerSyncRecord
    {
        public Guid SyncId { get; set; }
        public int BranchId { get; set; }
        public string CustomerCode { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string ContactNumber { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public sealed class VehicleSyncRecord
    {
        public Guid SyncId { get; set; }
        public int CustomerId { get; set; }
        public Guid CustomerSyncId { get; set; }
        public string PlateNumber { get; set; }
        public string Make { get; set; }
        public string Model { get; set; }
        public int Year { get; set; }
        public string VehicleType { get; set; }
        public string Color { get; set; }
        public string Vin { get; set; }
        public int? Mileage { get; set; }
        public bool IsActive { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public sealed class RepairJobSyncRecord
    {
        public Guid SyncId { get; set; }
        public int BranchId { get; set; }
        public Guid CustomerSyncId { get; set; }
        public Guid VehicleSyncId { get; set; }
        public string JobNumber { get; set; }
        public string ReportedIssue { get; set; }
        public string InspectionNotes { get; set; }
        public string Status { get; set; }
        public decimal EstimatedCost { get; set; }
        public decimal TotalCost { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }
    }

    /// <summary>
    /// Coordinates offline-first connectivity detection, outbox replay, cloud push/pull checkpoints,
    /// and a 1-click Simulate Offline toggle for live local testing and demos.
    /// </summary>
    public sealed class CloudSyncManager
    {
        private readonly ApiClient _apiClient;
        private readonly SemaphoreSlim _syncGate = new SemaphoreSlim(1, 1);

        public static CloudSyncManager Current { get; private set; }

        public bool SimulateOffline { get; set; }
        public bool IsOnline { get; private set; } = true;
        public bool IsSyncing { get; private set; }
        public DateTime? LastSyncedAtUtc { get; private set; }
        public string LastStatusText { get; private set; } = "Online";
        public string LastError { get; private set; }

        public event Action SyncStateChanged;
        public event Action OutboxEnqueued;

        public CloudSyncManager(ApiClient apiClient)
        {
            _apiClient = apiClient;
            Current = this;
        }

        public int PendingCount
        {
            get
            {
                int count = OfflineOutboxStore.LoadPending(UserSession.TenantId).Count;
#if NET
                count += LocalEfOutboxStore.GetPendingCount();
#endif
                return count;
            }
        }

        public void NotifyOutboxChanged()
        {
            int pending = PendingCount;
            if (SimulateOffline || !IsOnline)
            {
                LastStatusText = pending > 0
                    ? string.Format("Offline - {0} pending change(s)", pending)
                    : "Offline mode";
            }
            else if (pending > 0)
            {
                LastStatusText = string.Format("Pending - {0} change(s) queued", pending);
            }
            SyncStateChanged?.Invoke();
            if (pending > 0 && !SimulateOffline)
            {
                OutboxEnqueued?.Invoke();
            }
        }

        public async Task<bool> CheckHealthAsync(CancellationToken ct = default)
        {
            if (SimulateOffline)
            {
                IsOnline = false;
                NotifyOutboxChanged();
                return false;
            }

            try
            {
                if (UserSession.IsPlatformUser)
                {
                    using (HttpResponseMessage resp = await _apiClient.GetRawHealthAsync(ct))
                    {
                        IsOnline = resp.IsSuccessStatusCode;
                    }
                }
                else
                {
                    // For tenant users, touch the tenant's cloud database through
                    // the API so an unreachable cloud DB is reported as offline
                    // instead of a falsely healthy API process.
                    string statusUrl = "api/sync/status?nodeId="
                        + Uri.EscapeDataString(Environment.MachineName);
                    using (HttpResponseMessage resp = await _apiClient.GetAsync(statusUrl, ct))
                    {
                        IsOnline = resp.IsSuccessStatusCode;
                    }
                }
            }
            catch
            {
                IsOnline = false;
            }

            if (!IsOnline)
            {
                NotifyOutboxChanged();
                return false;
            }

            int pending = PendingCount;
            if (!string.IsNullOrWhiteSpace(LastError))
            {
                LastStatusText = pending > 0
                    ? string.Format("Online - {0} pending sync (last sync failed)", pending)
                    : "Online - previous sync failed";
            }
            else if (pending == 0)
            {
                LastStatusText = LastSyncedAtUtc.HasValue
                    ? string.Format("Synced ({0:HH:mm})", LastSyncedAtUtc.Value.ToLocalTime())
                    : "Online & synced";
            }
            else
            {
                LastStatusText = string.Format("Online - {0} pending sync", pending);
            }

            SyncStateChanged?.Invoke();
            return IsOnline;
        }

        public Task<SyncRunResult> SyncNowAsync(CancellationToken ct = default)
            => SyncNowAsync(ct, manualTrigger: true);

        public async Task<SyncRunResult> SyncNowAsync(CancellationToken ct, bool manualTrigger)
        {
            if (SimulateOffline)
            {
                IsOnline = false;
                NotifyOutboxChanged();
                return new SyncRunResult
                {
                    Succeeded = false,
                    RemainingCount = PendingCount,
                    Message = "Offline simulation is enabled. Turn it off to sync with the server."
                };
            }

            if (!await _syncGate.WaitAsync(0, ct))
            {
                return new SyncRunResult { Succeeded = false, RemainingCount = PendingCount, Message = "Sync is already running." };
            }

            IsSyncing = true;
            LastError = null;
            LastStatusText = "Syncing...";
            SyncStateChanged?.Invoke();

            try
            {
                bool healthy = await CheckHealthAsync(ct);
                if (!healthy)
                {
                    const string offlineMessage = "Cloud database or server is unreachable. Queued changes remain safely stored locally.";
                    LastError = offlineMessage;
#if NET
                    await LocalSyncStateStore.SaveFailureAsync(offlineMessage, ct);
#endif
                    LastStatusText = "Offline - sync unavailable";
                    return new SyncRunResult
                    {
                        Succeeded = false,
                        RemainingCount = PendingCount,
                        Message = offlineMessage
                    };
                }

                int? tenantId = UserSession.TenantId;
                List<PendingSyncMutation> legacyPending = OfflineOutboxStore.LoadPending(tenantId);
#if NET
                List<PendingSyncMutation> efPending = await LocalEfOutboxStore.LoadPendingAsync(ct, ignoreBackoff: manualTrigger);
#else
                List<PendingSyncMutation> efPending = new List<PendingSyncMutation>();
#endif
                var legacyRemaining = new List<PendingSyncMutation>();
                var legacyEnvelopeItems = new List<PendingSyncMutation>();
                var syncedEvents = new List<object>();
                var efEventIds = new HashSet<Guid>();
                int replayed = 0;

                foreach (PendingSyncMutation item in legacyPending)
                {
                    ct.ThrowIfCancellationRequested();

                    if (string.IsNullOrWhiteSpace(item.RelativeUrl))
                    {
                        legacyEnvelopeItems.Add(item);
                        syncedEvents.Add(BuildSyncEnvelope(item, string.Empty));
                        continue;
                    }

                    try
                    {
                        await _apiClient.ReplayRawAsync(item.HttpMethod, item.RelativeUrl, item.PayloadJson, ct);
                        replayed++;
                        syncedEvents.Add(BuildSyncEnvelope(item, item.RelativeUrl));
                    }
                    catch (HttpRequestException)
                    {
                        IsOnline = false;
                        item.RetryCount++;
                        item.LastError = "Connection lost during sync.";
                        legacyRemaining.Add(item);
                    }
                    catch (Exception ex)
                    {
                        item.RetryCount++;
                        item.LastError = ex.Message;
                        legacyRemaining.Add(item);
                    }
                }

#if NET
                foreach (PendingSyncMutation item in efPending)
                {
                    efEventIds.Add(item.EventId);
                    syncedEvents.Add(BuildSyncEnvelope(item, string.Empty));
                }
#endif
                OfflineOutboxStore.SavePending(tenantId, legacyRemaining);

                var efAcceptedIds = new List<Guid>();
                string pushError = null;
                int pulled = 0;
                bool pullSucceeded = false;
                DateTime? checkpoint = LastSyncedAtUtc;
#if NET
                checkpoint = await LocalSyncStateStore.GetPullCheckpointAsync(ct) ?? checkpoint;
#endif

                if (UserSession.IsPlatformUser)
                {
                    pullSucceeded = true;
                    LastSyncedAtUtc = DateTime.UtcNow;
                }
                else if (!IsOnline)
                {
                    pushError = "Connection lost during synchronization.";
                }
                else
                {
                    if (syncedEvents.Count > 0)
                    {
                        var results = new List<SyncPushEventResult>();
                        var resultById = new Dictionary<Guid, SyncPushEventResult>();
                        var perEventErrors = new Dictionary<Guid, string>();
                        bool connectionLost = false;

                        foreach (object singleEvent in syncedEvents)
                        {
                            Guid evId = Guid.Empty;
                            var idProp = singleEvent.GetType().GetProperty("EventId");
                            if (idProp != null && idProp.GetValue(singleEvent) is Guid g) evId = g;

                            try
                            {
                                SyncPushSummaryResponse pushResponse = await _apiClient.PostJsonAsync<object, SyncPushSummaryResponse>(
                                    "api/sync/push",
                                    new { NodeIdentifier = Environment.MachineName, Events = new[] { singleEvent } },
                                    ct);

                                if (pushResponse?.Results != null)
                                {
                                    foreach (SyncPushEventResult r in pushResponse.Results)
                                    {
                                        results.Add(r);
                                        if (r.EventId != Guid.Empty && !resultById.ContainsKey(r.EventId))
                                            resultById[r.EventId] = r;
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                string msg = "Push failed: " + ex.Message;
                                if (evId != Guid.Empty) perEventErrors[evId] = msg;
                                pushError = msg;
                                if (ex is HttpRequestException)
                                {
                                    IsOnline = false;
                                    connectionLost = true;
                                    break;
                                }
                            }
                        }

                        var acceptedIds = results
                            .Where(x => IsAcceptedPushStatus(x.Status))
                            .Select(x => x.EventId)
                            .Distinct()
                            .ToList();
                        var acceptedSet = new HashSet<Guid>(acceptedIds);

                        if (legacyEnvelopeItems.Count > 0)
                        {
                            legacyRemaining.AddRange(
                                legacyEnvelopeItems.Where(x => !acceptedSet.Contains(x.EventId)));
                        }

#if NET
                        efAcceptedIds = acceptedIds.Where(efEventIds.Contains).ToList();
                        if (efAcceptedIds.Count > 0)
                            await LocalEfOutboxStore.MarkSyncedAsync(efAcceptedIds, ct);
                        replayed += efAcceptedIds.Count;

                        var efFailures = new List<(Guid EventId, string Error)>();
                        foreach (PendingSyncMutation item in efPending)
                        {
                            if (acceptedSet.Contains(item.EventId))
                                continue;

                            string error;
                            if (perEventErrors.TryGetValue(item.EventId, out string exErr))
                                error = exErr;
                            else if (resultById.TryGetValue(item.EventId, out SyncPushEventResult result))
                                error = string.IsNullOrWhiteSpace(result.Message)
                                    ? "Cloud sync status: " + (result.Status ?? "Unknown") + "."
                                    : result.Message;
                            else if (connectionLost)
                                error = pushError ?? "Connection lost during synchronization.";
                            else
                                error = "Cloud did not return a result for this change.";

                            efFailures.Add((item.EventId, error));
                        }

                        if (efFailures.Count > 0)
                            await LocalEfOutboxStore.RecordFailuresAsync(efFailures, ct);
#endif

                        int rejected = results.Count(x => !IsAcceptedPushStatus(x.Status));
                        if (rejected > 0 && string.IsNullOrWhiteSpace(pushError))
                            pushError = string.Format("{0} queued change(s) were rejected or conflicted by the cloud.", rejected);
                    }

                    try
                    {
                        string sinceParam = checkpoint.HasValue
                            ? "&sinceUtc=" + Uri.EscapeDataString(checkpoint.Value.ToString("O"))
                            : string.Empty;
                        SyncPullSummaryResponse pullResp = await _apiClient.GetJsonAsync<SyncPullSummaryResponse>(
                            "api/sync/pull?nodeId=" + Uri.EscapeDataString(Environment.MachineName) + sinceParam,
                            ct);

                        if (pullResp == null)
                            throw new InvalidOperationException("Cloud pull returned an empty response.");

                        bool applied = true;
#if NET
                        bool hasAnyPullChanges =
                            (pullResp.CustomerChanges?.Count ?? 0) > 0
                            || (pullResp.VehicleChanges?.Count ?? 0) > 0
                            || (pullResp.RepairJobChanges?.Count ?? 0) > 0;
                        if (hasAnyPullChanges)
                        {
                            await LocalDatabaseBootstrapper.SyncBranchesAsync(_apiClient, ct);
                        }

                        if (pullResp.CustomerChanges?.Count > 0)
                        {
                            applied &= await LocalCustomerStore.ApplyCloudChangesAsync(
                                pullResp.CustomerChanges, ct);
                        }
                        if (pullResp.VehicleChanges?.Count > 0)
                        {
                            applied &= await LocalVehicleStore.ApplyCloudChangesAsync(
                                pullResp.VehicleChanges, ct);
                        }
                        if (pullResp.RepairJobChanges?.Count > 0)
                        {
                            applied &= await LocalRepairJobStore.ApplyCloudChangesAsync(
                                pullResp.RepairJobChanges, ct);
                        }
#endif
                        if (!applied)
                            throw new InvalidOperationException("Cloud changes could not be applied to the local database.");

                        pulled = pullResp.TotalChanges;
                        DateTime serverCheckpoint = pullResp.ServerTimestampUtc == default
                            ? DateTime.UtcNow
                            : pullResp.ServerTimestampUtc;
                        LastSyncedAtUtc = serverCheckpoint;
#if NET
                        await LocalSyncStateStore.SaveSuccessAsync(serverCheckpoint, ct);
#endif
                        pullSucceeded = true;
                    }
                    catch (Exception ex)
                    {
                        if (ex is HttpRequestException)
                            IsOnline = false;
                        pushError = string.IsNullOrWhiteSpace(pushError)
                            ? "Pull failed: " + ex.Message
                            : pushError + " Pull failed: " + ex.Message;
                    }
                }

                int remainingCount = legacyRemaining.Count
                    + efPending.Count(x => !efAcceptedIds.Contains(x.EventId));

                if (!pullSucceeded && string.IsNullOrWhiteSpace(pushError))
                    pushError = "Cloud pull failed.";

                if (remainingCount > 0 && string.IsNullOrWhiteSpace(pushError))
                    pushError = string.Format("{0} change(s) are still pending cloud sync.", remainingCount);

                bool succeeded = pullSucceeded
                    && remainingCount == 0
                    && string.IsNullOrWhiteSpace(pushError);

                if (!succeeded)
                {
                    LastError = pushError ?? "Cloud sync failed.";
#if NET
                    await LocalSyncStateStore.SaveFailureAsync(LastError, ct);
#endif
                }

                if (!pullSucceeded)
                {
                    LastStatusText = string.IsNullOrWhiteSpace(LastError)
                        ? "Sync failed"
                        : "Sync failed - " + LastError;
                    return new SyncRunResult
                    {
                        Succeeded = false,
                        ReplayedCount = replayed,
                        RemainingCount = remainingCount,
                        CloudChangesPulled = pulled,
                        Message = FirstNonEmpty(LastError, "Cloud sync failed. Queued changes remain stored locally.")
                    };
                }

                if (remainingCount == 0 && string.IsNullOrWhiteSpace(pushError))
                {
                    LastStatusText = string.Format("Synced ({0:HH:mm})", LastSyncedAtUtc.Value.ToLocalTime());
                }
                else if (remainingCount > 0)
                {
                    LastStatusText = string.Format("Partial sync - {0} pending", remainingCount);
                }
                else
                {
                    LastStatusText = "Sync completed with warnings";
                }

                return new SyncRunResult
                {
                    Succeeded = succeeded,
                    ReplayedCount = replayed,
                    RemainingCount = remainingCount,
                    CloudChangesPulled = pulled,
                    Message = succeeded
                        ? string.Format("Cloud sync complete ({0} pushed, {1} cloud updates checked).", replayed, pulled)
                        : string.Format("Synced {0} change(s); {1} item(s) still pending. {2}",
                            replayed, remainingCount, LastError ?? string.Empty).Trim()
                };
            }
            finally
            {
                IsSyncing = false;
                _syncGate.Release();
                SyncStateChanged?.Invoke();
            }
        }

        private static object BuildSyncEnvelope(PendingSyncMutation item, string endpoint)
        {
            return new
            {
                EventId = item.EventId,
                EntityName = item.EntityName,
                EntitySyncId = item.EntitySyncId,
                Operation = item.Operation,
                Endpoint = endpoint ?? string.Empty,
                HttpMethod = item.HttpMethod,
                PayloadJson = item.PayloadJson,
                OccurredAtUtc = item.OccurredAtUtc
            };
        }

        private static bool IsAcceptedPushStatus(string status)
        {
            return string.Equals(status, "Synced", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Duplicate", StringComparison.OrdinalIgnoreCase);
        }

        private static string FirstNonEmpty(params string[] values)
        {
            foreach (string value in values)
            {
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }

            return null;
        }
    }
}
