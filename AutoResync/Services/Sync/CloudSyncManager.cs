using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AutoResync.Services.Api;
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
    }

    public sealed class SyncPullSummaryResponse
    {
        public DateTime ServerTimestampUtc { get; set; }
        public int TotalChanges { get; set; }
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

        public event Action SyncStateChanged;

        public CloudSyncManager(ApiClient apiClient)
        {
            _apiClient = apiClient;
            Current = this;
        }

        public int PendingCount
        {
            get { return OfflineOutboxStore.LoadPending(UserSession.TenantId).Count; }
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
            SyncStateChanged?.Invoke();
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
                HttpResponseMessage resp = await _apiClient.GetRawHealthAsync(ct);
                IsOnline = resp.IsSuccessStatusCode;
            }
            catch
            {
                IsOnline = false;
            }

            if (IsOnline && PendingCount == 0)
            {
                LastStatusText = LastSyncedAtUtc.HasValue
                    ? string.Format("Synced ({0:HH:mm})", LastSyncedAtUtc.Value.ToLocalTime())
                    : "Online & synced";
            }
            else if (IsOnline)
            {
                LastStatusText = string.Format("Online - {0} pending sync", PendingCount);
            }
            else
            {
                NotifyOutboxChanged();
                return false;
            }

            SyncStateChanged?.Invoke();
            return IsOnline;
        }

        public async Task<SyncRunResult> SyncNowAsync(CancellationToken ct = default)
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
            LastStatusText = "Syncing...";
            SyncStateChanged?.Invoke();

            try
            {
                bool healthy = await CheckHealthAsync(ct);
                if (!healthy)
                {
                    return new SyncRunResult
                    {
                        Succeeded = false,
                        RemainingCount = PendingCount,
                        Message = "Server is unreachable. Queued changes remain safely stored locally."
                    };
                }

                int? tenantId = UserSession.TenantId;
                List<PendingSyncMutation> pending = OfflineOutboxStore.LoadPending(tenantId);
                var remaining = new List<PendingSyncMutation>();
                var syncedEvents = new List<object>();
                int replayed = 0;

                foreach (PendingSyncMutation item in pending)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        await _apiClient.ReplayRawAsync(item.HttpMethod, item.RelativeUrl, item.PayloadJson, ct);
                        replayed++;
                        syncedEvents.Add(new
                        {
                            EventId = item.EventId,
                            EntityName = item.EntityName,
                            EntitySyncId = item.EntitySyncId,
                            Operation = item.Operation,
                            Endpoint = item.RelativeUrl,
                            HttpMethod = item.HttpMethod,
                            PayloadJson = item.PayloadJson,
                            OccurredAtUtc = item.OccurredAtUtc
                        });
                    }
                    catch (HttpRequestException)
                    {
                        IsOnline = false;
                        item.RetryCount++;
                        item.LastError = "Connection lost during sync.";
                        remaining.Add(item);
                    }
                    catch (Exception ex)
                    {
                        item.RetryCount++;
                        item.LastError = ex.Message;
                        remaining.Add(item);
                    }
                }

                OfflineOutboxStore.SavePending(tenantId, remaining);

                int pulled = 0;
                if (!UserSession.IsPlatformUser && IsOnline)
                {
                    try
                    {
                        if (syncedEvents.Count > 0)
                        {
                            await _apiClient.PostJsonAsync<object, SyncPushSummaryResponse>(
                                "api/sync/push",
                                new { NodeIdentifier = Environment.MachineName, Events = syncedEvents },
                                ct);
                        }

                        string sinceParam = LastSyncedAtUtc.HasValue
                            ? "&sinceUtc=" + Uri.EscapeDataString(LastSyncedAtUtc.Value.ToString("O"))
                            : string.Empty;
                        SyncPullSummaryResponse pullResp = await _apiClient.GetJsonAsync<SyncPullSummaryResponse>(
                            "api/sync/pull?nodeId=" + Uri.EscapeDataString(Environment.MachineName) + sinceParam,
                            ct);
                        if (pullResp != null) pulled = pullResp.TotalChanges;
                    }
                    catch
                    {
                        // Non-fatal if tenant sync metadata endpoint is unavailable
                    }
                }

                LastSyncedAtUtc = DateTime.UtcNow;
                LastStatusText = remaining.Count == 0
                    ? string.Format("Synced ({0:HH:mm})", LastSyncedAtUtc.Value.ToLocalTime())
                    : string.Format("Partial sync - {0} pending", remaining.Count);

                return new SyncRunResult
                {
                    Succeeded = remaining.Count == 0,
                    ReplayedCount = replayed,
                    RemainingCount = remaining.Count,
                    CloudChangesPulled = pulled,
                    Message = remaining.Count == 0
                        ? string.Format("Cloud sync complete ({0} pushed, {1} cloud updates checked).", replayed, pulled)
                        : string.Format("Synced {0} change(s); {1} item(s) still pending.", replayed, remaining.Count)
                };
            }
            finally
            {
                IsSyncing = false;
                SyncStateChanged?.Invoke();
            }
        }
    }
}
