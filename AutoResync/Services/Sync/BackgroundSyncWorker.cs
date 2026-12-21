using System;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;

namespace AutoResync.Services.Sync
{
    /// <summary>
    /// Independent background synchronization worker that monitors network availability,
    /// wakes immediately on local outbox writes or internet reconnection, processes
    /// pending queues with exponential backoff, and shuts down gracefully.
    /// Compatible with both .NET 10 and .NET Framework 4.8.
    /// </summary>
    public sealed class BackgroundSyncWorker : IDisposable
    {
        private readonly CloudSyncManager _syncManager;
        private readonly SemaphoreSlim _wakeSignal = new SemaphoreSlim(0, 1);
        private readonly object _lifecycleLock = new object();
        private CancellationTokenSource _cts;
        private Task _workerTask;
        private int _consecutiveFailures;
        private bool _disposed;

        public bool IsRunning => _workerTask != null && !_workerTask.IsCompleted;
        public static bool IsNetworkInterfaceAvailable
        {
            get
            {
                try { return NetworkInterface.GetIsNetworkAvailable(); }
                catch { return false; }
            }
        }

        public event Action<SyncRunResult> SyncCompleted;

        public BackgroundSyncWorker(CloudSyncManager syncManager)
        {
            _syncManager = syncManager ?? throw new ArgumentNullException(nameof(syncManager));
        }

        public void Start()
        {
            lock (_lifecycleLock)
            {
                if (_disposed || IsRunning) return;
                _cts = new CancellationTokenSource();
                NetworkChange.NetworkAvailabilityChanged += OnNetworkAvailabilityChanged;
                _syncManager.OutboxEnqueued += TriggerImmediateSync;
                _workerTask = Task.Run(() => RunLoopAsync(_cts.Token));
            }
        }

        public void TriggerImmediateSync()
        {
            if (_disposed) return;
            try
            {
                if (_wakeSignal.CurrentCount == 0)
                    _wakeSignal.Release();
            }
            catch { }
        }

        public void Stop()
        {
            CancellationTokenSource toCancel;
            lock (_lifecycleLock)
            {
                NetworkChange.NetworkAvailabilityChanged -= OnNetworkAvailabilityChanged;
                _syncManager.OutboxEnqueued -= TriggerImmediateSync;
                toCancel = _cts;
                _cts = null;
            }

            if (toCancel != null)
            {
                try { toCancel.Cancel(); } catch { }
                TriggerImmediateSync();
                try { toCancel.Dispose(); } catch { }
            }
        }

        private void OnNetworkAvailabilityChanged(object sender, NetworkAvailabilityEventArgs e)
        {
            if (e != null && e.IsAvailable)
            {
                _consecutiveFailures = 0;
                TriggerImmediateSync();
            }
            else
            {
                _syncManager.NotifyOutboxChanged();
            }
        }

        private async Task RunLoopAsync(CancellationToken ct)
        {
            // Small initial delay so startup UI finishes rendering smoothly
            try { await Task.Delay(TimeSpan.FromSeconds(2), ct).ConfigureAwait(false); }
            catch (OperationCanceledException) { return; }

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (!_syncManager.SimulateOffline && IsNetworkInterfaceAvailable)
                    {
                        SyncRunResult res = await _syncManager.SyncNowAsync(ct, manualTrigger: false).ConfigureAwait(false);
                        if (res.Succeeded)
                        {
                            _consecutiveFailures = 0;
                            if (res.ReplayedCount > 0 || res.CloudChangesPulled > 0)
                            {
                                SyncCompleted?.Invoke(res);
                            }
                        }
                        else
                        {
                            _consecutiveFailures = Math.Min(_consecutiveFailures + 1, 6);
                        }
                    }
                    else
                    {
                        await _syncManager.CheckHealthAsync(ct).ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    _consecutiveFailures = Math.Min(_consecutiveFailures + 1, 6);
                }

                // Exponential backoff on repeated failures (15s -> 30s -> 60s -> 120s -> 240s max),
                // or 25s normal cadence when healthy. Wakes immediately on local write or network up.
                int delaySeconds = _consecutiveFailures > 0
                    ? Math.Min(240, 15 * (1 << Math.Min(_consecutiveFailures - 1, 4)))
                    : 25;

                try
                {
                    await _wakeSignal.WaitAsync(TimeSpan.FromSeconds(delaySeconds), ct).ConfigureAwait(false);
                    // Short debounce when woken by a local mutation so rapid edits batch cleanly
                    await Task.Delay(500, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            try { _wakeSignal.Dispose(); } catch { }
        }
    }
}
