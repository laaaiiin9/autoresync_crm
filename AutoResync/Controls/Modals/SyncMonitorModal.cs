using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.Controls.Common;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
using AutoResync.Themes;
#if NET
using AutoResync.Services.Local;
#endif

namespace AutoResync.Controls.Modals
{
    /// <summary>
    /// Synchronization Monitoring dialog displaying local-first health, queue metrics,
    /// and a live table of pending, synced, failed, and conflicted operations.
    /// </summary>
    public sealed class SyncMonitorModal : BaseDialog
    {
        private readonly CloudSyncManager _syncManager;
        private readonly Label _lblInternet;
        private readonly Label _lblLocalSql;
        private readonly Label _lblCloudApi;
        private readonly Label _lblActivity;
        private readonly Label _lblLastSync;
        private readonly Label _lblSynced;
        private readonly Label _lblPending;
        private readonly Label _lblFailed;
        private readonly Label _lblLastError;
        private readonly DataGridView _grid;

        public SyncMonitorModal(CloudSyncManager syncManager)
            : base(
                "Synchronization Monitor",
                "Sync Now",
                "Real-time local-first database health, sync queue activity, and error/conflict details.",
                820,
                640)
        {
            _syncManager = syncManager;
            CancelDialogButton.Text = "Close";

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            var grid = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 4,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 2, 0, 8)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28f));

            int r = 0;
            _lblInternet = AddMetricCell(grid, r, 0, "Internet:");
            _lblLocalSql = AddMetricCell(grid, r, 2, "Local SQL:");
            r++;
            _lblCloudApi = AddMetricCell(grid, r, 0, "Cloud API:");
            _lblActivity = AddMetricCell(grid, r, 2, "Activity:");
            r++;
            _lblLastSync = AddMetricCell(grid, r, 0, "Last Sync:");
            _lblSynced = AddMetricCell(grid, r, 2, "Total Synced:");
            r++;
            _lblPending = AddMetricCell(grid, r, 0, "Pending:");
            _lblFailed = AddMetricCell(grid, r, 2, "Failed / Conflicts:");
            r++;
            _lblLastError = AddMetricCell(grid, r, 0, "Last Message:");
            grid.SetColumnSpan(_lblLastError, 3);

            var lblSection = new Label
            {
                Text = "SYNC QUEUE & CONFLICTS  (Click any row to view full details)",
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 8, 0, 6)
            };

            _grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                Cursor = Cursors.Hand,
                Tag = "NoAutoRowModal"
            };
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Source", DataPropertyName = "Source", FillWeight = 16 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Entity", DataPropertyName = "EntityName", FillWeight = 22 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Operation", DataPropertyName = "Operation", FillWeight = 14 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", FillWeight = 14 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Retries", DataPropertyName = "RetryCount", FillWeight = 10 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Time", DataPropertyName = "OccurredAt", FillWeight = 24 });
            ThemeManager.StyleDataGridView(_grid);
            _grid.CellClick += Grid_CellClick;

            root.Controls.Add(grid, 0, 0);
            root.Controls.Add(lblSection, 0, 1);
            root.Controls.Add(_grid, 0, 2);

            BodyPanel.AutoScroll = false;
            BodyPanel.Controls.Add(root);
            Shown += async (s, e) => await RefreshMetricsAsync();
        }

        private static Label AddMetricCell(TableLayoutPanel grid, int row, int col, string caption)
        {
            while (grid.RowStyles.Count <= row)
                grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            grid.Controls.Add(new Label
            {
                Text = caption,
                Font = Theme.DialogLabelFont,
                ForeColor = Theme.DialogTextSecondary,
                AutoSize = true,
                Margin = new Padding(0, 4, 8, 4)
            }, col, row);

            var val = new Label
            {
                Text = "Checking...",
                Font = Theme.DialogInputFont,
                ForeColor = Theme.DialogTextPrimary,
                AutoSize = true,
                MaximumSize = new Size(460, 0),
                Margin = new Padding(0, 4, 12, 4)
            };
            grid.Controls.Add(val, col + 1, row);
            return val;
        }

        private async Task RefreshMetricsAsync()
        {
            bool netUp = BackgroundSyncWorker.IsNetworkInterfaceAvailable && !(_syncManager != null && _syncManager.SimulateOffline);
            _lblInternet.Text = netUp ? "Connected" : "Offline";
            _lblInternet.ForeColor = netUp ? Theme.Success : Theme.Danger;

            bool cloudUp = _syncManager != null && _syncManager.IsOnline && netUp;
            _lblCloudApi.Text = cloudUp ? "Reachable" : "Unavailable / Offline";
            _lblCloudApi.ForeColor = cloudUp ? Theme.Success : Theme.Warning;

            var legacyItems = OfflineOutboxStore.LoadPending(UserSession.TenantId);

#if NET
            LocalSyncQueueStats stats = await LocalEfOutboxStore.GetStatsAsync();
            _lblLocalSql.Text = stats.IsLocalDbConnected ? "Connected (Primary)" : "Unavailable";
            _lblLocalSql.ForeColor = stats.IsLocalDbConnected ? Theme.Success : Theme.Danger;

            int pendingTotal = stats.PendingCount + stats.InProgressCount + legacyItems.Count;
            _lblSynced.Text = stats.SyncedCount.ToString("N0");
            _lblPending.Text = pendingTotal.ToString("N0");
            _lblFailed.Text = string.Format("{0:N0} failed / {1:N0} conflict(s)", stats.FailedCount, stats.ConflictCount);
            _lblFailed.ForeColor = (stats.FailedCount > 0 || stats.ConflictCount > 0) ? Theme.Danger : Theme.DialogTextPrimary;

            DateTime? lastSync = stats.LastSyncedAtUtc ?? _syncManager?.LastSyncedAtUtc;
            _lblLastSync.Text = lastSync.HasValue ? lastSync.Value.ToLocalTime().ToString("MMM dd, yyyy HH:mm:ss") : "Never";

            string state;
            if (_syncManager != null && _syncManager.IsSyncing) state = "Processing";
            else if (!netUp || !cloudUp) state = "Offline";
            else if (stats.FailedCount > 0) state = "Failed";
            else if (pendingTotal > 0) state = "Pending";
            else state = "Synced";

            _lblActivity.Text = state;
            _lblActivity.ForeColor = state == "Synced" ? Theme.Success : (state == "Failed" || state == "Offline" ? Theme.Danger : Theme.Warning);
            _lblLastError.Text = string.IsNullOrWhiteSpace(stats.LastError)
                ? (_syncManager?.LastStatusText ?? "Healthy")
                : stats.LastError;

            var rows = await LocalEfOutboxStore.GetRecentQueueRowsAsync();
            foreach (var leg in legacyItems)
            {
                string legacySentence = string.Format(
                    "Queued a {0} request for {1} ({2}) on {3:MMMM dd, yyyy} at {3:hh:mm tt}. Currently pending cloud retry (Attempt #{4}).{5}",
                    leg.Operation,
                    leg.EntityName,
                    leg.RelativeUrl,
                    leg.OccurredAtUtc.ToLocalTime(),
                    leg.RetryCount,
                    string.IsNullOrWhiteSpace(leg.LastError) ? string.Empty : Environment.NewLine + Environment.NewLine + "Reason: " + leg.LastError);

                rows.Insert(0, new SyncQueueRowDto
                {
                    Source = "Legacy Queue",
                    EntityName = leg.EntityName,
                    Operation = leg.Operation,
                    Status = "Pending",
                    RetryCount = leg.RetryCount,
                    OccurredAt = leg.OccurredAtUtc.ToLocalTime().ToString("MMM dd, yyyy hh:mm tt"),
                    Details = legacySentence
                });
            }
            _grid.DataSource = null;
            _grid.DataSource = rows;
#else
            _lblLocalSql.Text = "API-Fallback Mode (.NET 4.8)";
            _lblSynced.Text = "-";
            _lblPending.Text = legacyItems.Count.ToString("N0");
            _lblFailed.Text = "0";
            _lblLastSync.Text = _syncManager != null && _syncManager.LastSyncedAtUtc.HasValue
                ? _syncManager.LastSyncedAtUtc.Value.ToLocalTime().ToString("MMM dd, yyyy HH:mm:ss")
                : "Never";
            _lblActivity.Text = _syncManager != null && _syncManager.IsSyncing ? "Processing" : (cloudUp ? "Synced" : "Offline");
            _lblLastError.Text = _syncManager?.LastStatusText ?? "Ready";
#endif
        }

        private void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _grid.Rows.Count) return;
            object item = _grid.Rows[e.RowIndex].DataBoundItem;
            if (item == null) return;

#if NET
            if (item is SyncQueueRowDto row)
            {
                using (var dlg = new SyncRowDetailDialog(
                    row.Source, row.EntityName, row.Operation, row.Status, row.RetryCount, row.OccurredAt, row.Details))
                {
                    dlg.ShowDialog(this);
                }
            }
#endif
        }

        private sealed class SyncRowDetailDialog : BaseDialog
        {
            public SyncRowDetailDialog(
                string source,
                string entityName,
                string operation,
                string status,
                int retryCount,
                string occurredAt,
                string details)
                : base(
                    "Sync Operation Details",
                    "Close",
                    string.Format("{0}  \u2022  {1} ({2})", source, entityName, operation),
                    640,
                    520)
            {
                CancelDialogButton.Visible = false;

                var root = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 1,
                    RowCount = 3,
                    BackColor = Color.Transparent
                };
                root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

                var meta = new TableLayoutPanel
                {
                    Dock = DockStyle.Top,
                    AutoSize = true,
                    ColumnCount = 4,
                    BackColor = Color.Transparent,
                    Padding = new Padding(0, 0, 0, 12)
                };
                meta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15f));
                meta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31f));
                meta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 21f));
                meta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33f));

                AddRow(meta, 0, "Source:", source, "Status:", status);
                AddRow(meta, 1, "Entity:", entityName, "Operation:", operation);
                AddRow(meta, 2, "Retries:", retryCount.ToString(), "Occurred At:", occurredAt);

                var lblDetails = new Label
                {
                    Text = "WHAT HAPPENED",
                    Font = Theme.CaptionBoldFont,
                    ForeColor = Theme.TextSecondary,
                    AutoSize = true,
                    Margin = new Padding(0, 8, 0, 8)
                };

                var detailsHost = new Panel
                {
                    Dock = DockStyle.Fill,
                    MinimumSize = new Size(0, 170),
                    BackColor = Color.FromArgb(248, 250, 252),
                    Padding = new Padding(12, 10, 12, 10),
                    BorderStyle = BorderStyle.FixedSingle
                };

                var txtDetails = new TextBox
                {
                    Dock = DockStyle.Fill,
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    WordWrap = true,
                    BackColor = Color.FromArgb(248, 250, 252),
                    ForeColor = Theme.DialogTextPrimary,
                    Font = Theme.DialogInputFont,
                    BorderStyle = BorderStyle.None,
                    Text = string.IsNullOrWhiteSpace(details)
                        ? string.Format("{0} operation on {1} ({2}) recorded at {3}.", operation, entityName, status, occurredAt)
                        : details
                };
                detailsHost.Controls.Add(txtDetails);

                root.Controls.Add(meta, 0, 0);
                root.Controls.Add(lblDetails, 0, 1);
                root.Controls.Add(detailsHost, 0, 2);

                BodyPanel.AutoScroll = false;
                BodyPanel.Controls.Add(root);
            }

            private static void AddRow(TableLayoutPanel t, int row, string l1, string v1, string l2, string v2)
            {
                t.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                t.Controls.Add(new Label { Text = l1, Font = Theme.DialogLabelFont, ForeColor = Theme.DialogTextSecondary, AutoSize = true, Margin = new Padding(0, 4, 6, 4) }, 0, row);
                t.Controls.Add(new Label { Text = v1 ?? "-", Font = Theme.DialogInputFont, ForeColor = Theme.DialogTextPrimary, AutoSize = true, Margin = new Padding(0, 4, 10, 4) }, 1, row);
                t.Controls.Add(new Label { Text = l2, Font = Theme.DialogLabelFont, ForeColor = Theme.DialogTextSecondary, AutoSize = true, Margin = new Padding(0, 4, 6, 4) }, 2, row);
                t.Controls.Add(new Label { Text = v2 ?? "-", Font = Theme.DialogInputFont, ForeColor = Theme.DialogTextPrimary, AutoSize = true, Margin = new Padding(0, 4, 0, 4) }, 3, row);
            }

            protected override Task<bool> OnSubmitAsync() => Task.FromResult(true);
        }

        protected override async Task<bool> OnSubmitAsync()
        {
            if (_syncManager != null)
            {
                await _syncManager.SyncNowAsync();
            }
            await RefreshMetricsAsync();
            return false;
        }
    }
}
