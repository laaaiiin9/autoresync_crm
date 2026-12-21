using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Controls.Common;
using AutoResync.Controls.Shared;
using AutoResync.Helpers.Dialogs;
using AutoResync.Services.Api;
using AutoResync.Services.Errors;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
#if NET
using AutoResync.Services.Local;
#endif
using AutoResync.Themes;
using AutoResync.Views.Platform.AuditLogs;
using AutoResync.Views.Platform.Dashboard;
using AutoResync.Views.Platform.PlatformUsers;
using AutoResync.Views.Platform.Subscriptions;
using AutoResync.Views.Platform.Tenants;
using AutoResync.Views.Platform.Terms;
using AutoResync.Views.Tenant.AuditLogs;
using AutoResync.Views.Tenant.Branches;
using AutoResync.Views.Tenant.Customers;
using AutoResync.Views.Tenant.Dashboard;
using AutoResync.Views.Tenant.Employees;
using AutoResync.Views.Tenant.Equipment;
using AutoResync.Views.Tenant.Feedback;
using AutoResync.Views.Tenant.Inquiries;
using AutoResync.Views.Tenant.Loyalty;
using AutoResync.Views.Tenant.Payments;
using AutoResync.Views.Tenant.RepairJobs;
using AutoResync.Views.Tenant.Reports;
using AutoResync.Views.Tenant.Subscription;
using AutoResync.Views.Tenant.Vehicles;

namespace AutoResync.Views.Auth
{
    public partial class MainForm : BaseForm
    {
        private readonly ApiClient _apiClient;
        private readonly AuthApiClient _authApiClient;
        private readonly CloudSyncManager _syncManager;
        private readonly BusyStatusBarControl _busyBar;
        private readonly Panel _syncBar;
        private readonly Label _lblSyncStatus;
        private readonly CheckBox _chkSimulateOffline;
        private readonly Button _btnSyncMonitor;
        private readonly Button _btnSyncNow;
        private readonly System.Windows.Forms.Timer _syncTimer;
        private BackgroundSyncWorker _backgroundSyncWorker;
        private string _activeModuleKey;

        public bool DidLogout { get; private set; }

        public MainForm()
        {
            InitializeComponent();
            DoubleBuffered = true;
            KeyPreview = true;
            MinimumSize = new Size(1200, 720);
            _busyBar = new BusyStatusBarControl();

            // Cloud Sync footer bar hidden per UI preference (offline caching & sync run silently in background)
            _syncBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                BackColor = Theme.Surface,
                Padding = new Padding(16, 4, 16, 4),
                Visible = false
            };
            _syncBar.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawLine(pen, 0, 0, _syncBar.Width, 0);
            };

            _lblSyncStatus = new Label
            {
                Dock = DockStyle.Fill,
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.Success,
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "\u25CF  Cloud Sync: Online"
            };

            _btnSyncNow = new Button
            {
                Name = "btnSyncNow",
                Text = "Sync Now",
                Dock = DockStyle.Right,
                Width = 96
            };
            ThemeManager.StyleButton(_btnSyncNow);
            _btnSyncNow.Click += async (s, e) => await HandleSyncNowAsync();

            var syncSpacer = new Panel { Dock = DockStyle.Right, Width = 12 };

            _chkSimulateOffline = new CheckBox
            {
                Text = "Simulate Offline",
                AutoSize = true,
                Dock = DockStyle.Right,
                Font = Theme.CaptionFont,
                ForeColor = Theme.TextSecondary,
                Padding = new Padding(0, 4, 0, 0),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _chkSimulateOffline.CheckedChanged += async (s, e) =>
            {
                if (_syncManager == null) return;
                _syncManager.SimulateOffline = _chkSimulateOffline.Checked;
                if (_chkSimulateOffline.Checked)
                {
                    _syncManager.NotifyOutboxChanged();
                    ShowToast("Offline simulation enabled. New changes will queue locally.", ToastLevel.Warning);
                }
                else
                {
                    await HandleSyncNowAsync();
                }
            };

            _btnSyncMonitor = new Button
            {
                Name = "btnSyncMonitor",
                Text = "Sync Monitor",
                Dock = DockStyle.Right,
                Width = 108
            };
            ThemeManager.StyleButton(_btnSyncMonitor);
            _btnSyncMonitor.Click += (s, e) =>
            {
                using (var dlg = new Controls.Modals.SyncMonitorModal(_syncManager))
                {
                    dlg.ShowDialog(this);
                }
                UpdateSyncBarUi();
            };

            var monitorSpacer = new Panel { Dock = DockStyle.Right, Width = 8 };

            _syncBar.Controls.Add(_lblSyncStatus);
            _syncBar.Controls.Add(_chkSimulateOffline);
            _syncBar.Controls.Add(syncSpacer);
            _syncBar.Controls.Add(_btnSyncMonitor);
            _syncBar.Controls.Add(monitorSpacer);
            _syncBar.Controls.Add(_btnSyncNow);

            Controls.Add(_busyBar);
            Controls.Add(_syncBar);

            _syncTimer = new System.Windows.Forms.Timer { Interval = 60000 };
            _syncTimer.Tick += async (s, e) => await BackgroundSyncTickAsync();

            KeyDown += MainForm_KeyDown;
            FormClosed += (s, e) =>
            {
                _syncTimer.Stop();
                _syncTimer.Dispose();
                if (_backgroundSyncWorker != null)
                {
                    _backgroundSyncWorker.Dispose();
                    _backgroundSyncWorker = null;
                }
                if (_syncManager != null) _syncManager.SyncStateChanged -= UpdateSyncBarUi;
            };
        }

        public MainForm(ApiClient apiClient, AuthApiClient authApiClient, CloudSyncManager syncManager) : this()
        {
            _apiClient = apiClient;
            _authApiClient = authApiClient;
            _syncManager = syncManager;
            if (_syncManager != null)
            {
                _syncManager.SyncStateChanged += UpdateSyncBarUi;
            }

            Text = UserSession.IsPlatformUser
                ? "AutoResync - Platform Administration"
                : string.Format("AutoResync - {0}", UserSession.CompanyName ?? "Automotive Repair CRM");

            // The footer remains hidden for platform administrators. Tenant
            // users can see connection state and trigger a manual sync.
            _syncBar.Visible = !UserSession.IsPlatformUser;

            sidebarControl.NavigationSelected += SidebarControl_NavigationSelected;
            sidebarControl.LogoutRequested += HandleLogout;
            topHeaderControl.LogoutRequested += HandleLogout;
            topHeaderControl.Visible = false;
            UpdateSyncBarUi();
            if (!UserSession.IsPlatformUser && _syncManager != null)
            {
                _backgroundSyncWorker = new BackgroundSyncWorker(_syncManager);
                _backgroundSyncWorker.SyncCompleted += res =>
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke(new Action(async () =>
                        {
                            if (res.ReplayedCount > 0)
                                ShowToast(res.Message, ToastLevel.Success);
                            await RefreshActivePageAsync();
                        }));
                    }
                };
                _backgroundSyncWorker.Start();
            }
        }

        private void UpdateSyncBarUi()
        {
            if (_syncManager == null || IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateSyncBarUi));
                return;
            }

            int pending = _syncManager.PendingCount;
            if (_syncManager.IsSyncing)
            {
                _lblSyncStatus.ForeColor = Theme.TealDeep;
                _lblSyncStatus.Text = "\u21BB  Cloud Sync: Syncing...";
                _btnSyncNow.Enabled = false;
            }
            else if (_syncManager.SimulateOffline || !_syncManager.IsOnline)
            {
                _lblSyncStatus.ForeColor = Theme.Warning;
                _lblSyncStatus.Text = pending > 0
                    ? string.Format("\u25CF  Offline Mode - {0} pending change(s) queued locally", pending)
                    : "\u25CF  Offline Mode - Working from local cache";
                _btnSyncNow.Enabled = !_syncManager.SimulateOffline;
            }
            else if (!string.IsNullOrWhiteSpace(_syncManager.LastError))
            {
                _lblSyncStatus.ForeColor = Theme.Warning;
                _lblSyncStatus.Text = "\u25CF  Sync error: " + Truncate(_syncManager.LastError, 110);
                _btnSyncNow.Enabled = true;
            }
            else if (pending > 0)
            {
                _lblSyncStatus.ForeColor = Theme.TealDeep;
                _lblSyncStatus.Text = string.Format("\u25CF  Online - {0} pending change(s) ready to sync", pending);
                _btnSyncNow.Enabled = true;
            }
            else
            {
                _lblSyncStatus.ForeColor = Theme.Success;
                _lblSyncStatus.Text = "\u25CF  Cloud Sync: " + _syncManager.LastStatusText;
                _btnSyncNow.Enabled = true;
            }
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
                return value;
            return value.Substring(0, maxLength - 3) + "...";
        }

        private async Task HandleSyncNowAsync()
        {
            if (_syncManager == null) return;
            SyncRunResult res = await _syncManager.SyncNowAsync();
            ShowToast(res.Message, res.Succeeded ? ToastLevel.Success : ToastLevel.Warning);
            if (res.ReplayedCount > 0 || res.CloudChangesPulled > 0)
            {
                await RefreshActivePageAsync();
            }
        }

        private async Task BackgroundSyncTickAsync()
        {
            if (_syncManager == null || _syncManager.IsSyncing || _syncManager.SimulateOffline) return;
            bool online = await _syncManager.CheckHealthAsync();
            if (!online) return;

            // Pull even when the outbox is empty so changes made on another
            // device or through the cloud API reach the local database.
            SyncRunResult res = await _syncManager.SyncNowAsync();
            if (res.ReplayedCount > 0 || res.CloudChangesPulled > 0)
            {
                if (res.ReplayedCount > 0)
                    ShowToast(res.Message, ToastLevel.Success);
                await RefreshActivePageAsync();
            }
        }

        public void ShowToast(string message, ToastLevel level = ToastLevel.Info)
        {
            toastBannerControl.ShowToast(message, level);
        }

        private Panel _pnlLoadingOverlay;
        private Label _lblLoadingStatus;

        private void ShowStartupLoadingOverlay(string initialMessage)
        {
            if (_pnlLoadingOverlay != null && !_pnlLoadingOverlay.IsDisposed)
            {
                UpdateStartupLoadingStatus(initialMessage);
                _pnlLoadingOverlay.Visible = true;
                _pnlLoadingOverlay.BringToFront();
                return;
            }

            _pnlLoadingOverlay = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(245, 247, 250)
            };

            var card = new Panel
            {
                Size = new Size(440, 210),
                BackColor = Color.White,
                Padding = new Padding(26, 22, 26, 22)
            };
            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(Theme.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                using (var bar = new SolidBrush(Color.FromArgb(21, 25, 43)))
                    e.Graphics.FillRectangle(bar, 0, 0, card.Width, 5);
            };

            var lblBrand = new Label
            {
                Text = "AutoResync",
                Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold),
                ForeColor = Theme.Navy,
                AutoSize = true,
                Location = new Point(26, 24)
            };

            string welcome = string.IsNullOrWhiteSpace(UserSession.FullName)
                ? "Setting up your workspace..."
                : "Welcome back, " + UserSession.FullName;
            var lblWelcome = new Label
            {
                Text = welcome,
                Font = Theme.BodyFont,
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(26, 56)
            };

            var progress = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 28,
                Location = new Point(26, 98),
                Size = new Size(388, 12)
            };

            _lblLoadingStatus = new Label
            {
                Text = initialMessage ?? "Preparing your workspace...",
                Font = Theme.CaptionBoldFont,
                ForeColor = Theme.TealDeep,
                AutoSize = false,
                Location = new Point(26, 124),
                Size = new Size(388, 44)
            };

            var lblHint = new Label
            {
                Text = "Synchronizing local database for fast offline-ready access.",
                Font = Theme.CaptionFont,
                ForeColor = Theme.TextSecondary,
                AutoSize = true,
                Location = new Point(26, 174)
            };

            card.Controls.Add(lblBrand);
            card.Controls.Add(lblWelcome);
            card.Controls.Add(progress);
            card.Controls.Add(_lblLoadingStatus);
            card.Controls.Add(lblHint);

            _pnlLoadingOverlay.Controls.Add(card);
            Action centerCard = () =>
            {
                if (card.IsDisposed || _pnlLoadingOverlay.IsDisposed) return;
                card.Left = Math.Max(16, (_pnlLoadingOverlay.ClientSize.Width - card.Width) / 2);
                card.Top = Math.Max(16, (_pnlLoadingOverlay.ClientSize.Height - card.Height) / 2);
            };
            _pnlLoadingOverlay.Resize += (s, e) => centerCard();

            Controls.Add(_pnlLoadingOverlay);
            _pnlLoadingOverlay.BringToFront();
            centerCard();
            Application.DoEvents();
        }

        private void UpdateStartupLoadingStatus(string message)
        {
            if (_lblLoadingStatus == null || _lblLoadingStatus.IsDisposed || string.IsNullOrWhiteSpace(message)) return;
            if (InvokeRequired)
            {
                BeginInvoke((Action)(() =>
                {
                    if (_lblLoadingStatus != null && !_lblLoadingStatus.IsDisposed)
                        _lblLoadingStatus.Text = message;
                }));
                return;
            }
            _lblLoadingStatus.Text = message;
        }

        private void HideStartupLoadingOverlay()
        {
            if (_pnlLoadingOverlay == null || _pnlLoadingOverlay.IsDisposed) return;
            Controls.Remove(_pnlLoadingOverlay);
            _pnlLoadingOverlay.Dispose();
            _pnlLoadingOverlay = null;
            _lblLoadingStatus = null;
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            ThemeManager.ApplyTheme(this);

            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode || _apiClient == null)
            {
                return;
            }

            ShowStartupLoadingOverlay("Preparing your workspace...");

            try
            {
#if NET
                if (!UserSession.IsPlatformUser)
                {
                    await LocalDatabaseBootstrapper.InitializeAsync(
                        _apiClient,
                        default,
                        msg => UpdateStartupLoadingStatus(msg));
                }
#endif
                UpdateStartupLoadingStatus("Loading your dashboard and modules...");
                await InitializeNavigationAsync();
            }
            finally
            {
                HideStartupLoadingOverlay();
            }

#if NET
            if (!UserSession.IsPlatformUser && _syncManager != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await _syncManager.CheckHealthAsync();
                        if (_syncManager.IsOnline)
                        {
                            SyncRunResult res = await _syncManager.SyncNowAsync();
                            if ((res.ReplayedCount > 0 || res.CloudChangesPulled > 0) && !IsDisposed)
                            {
                                BeginInvoke((Action)(async () => await RefreshActivePageAsync()));
                            }
                        }
                    }
                    catch { }
                });
            }
#endif
        }

        private async void SidebarControl_NavigationSelected(string key)
        {
            await NavigateToAsync(key);
        }

        private async Task InitializeNavigationAsync()
        {
            if (!UserSession.IsPlatformUser && UserSession.RequiresTermsAcceptance && UserSession.PendingTerms != null)
            {
                using (var termsModal = new TermsAcceptanceForm(_authApiClient, UserSession.PendingTerms))
                {
                    ThemeManager.ApplyTheme(termsModal);
                    if (termsModal.ShowDialog(this) != DialogResult.OK)
                    {
                        HandleLogout();
                        return;
                    }
                }
            }

            topHeaderControl.RefreshUserProfile();
            sidebarControl.RefreshUserProfile();

            List<NavItemDefinition> navItems = BuildAuthorizedNavigation();
            sidebarControl.SetNavigationItems(navItems);

            if (navItems.Count > 0)
            {
                string defaultKey = navItems[0].Key;
                sidebarControl.SetActiveKey(defaultKey);
                await NavigateToAsync(defaultKey);
            }
        }

        private async void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5 && !string.IsNullOrWhiteSpace(_activeModuleKey))
            {
                e.SuppressKeyPress = true;
                await RefreshActivePageAsync();
            }
        }

        private async Task RefreshActivePageAsync()
        {
            if (pnlContentHost.Controls.Count == 0) return;
            Control current = pnlContentHost.Controls[0];
            _busyBar.BeginOperation("Refreshing data...", cancellable: true);
            try
            {
                if (current is IModuleView moduleView)
                    await moduleView.RefreshDataAsync();
                else if (current is BaseModulePage legacyPage)
                    await legacyPage.RefreshDataAsync();
            }
            catch (OperationCanceledException)
            {
                ShowToast("Request cancelled.", ToastLevel.Info);
            }
            catch (Exception ex)
            {
                ShowToast(UserMessageService.FormatUserMessage(ex), ToastLevel.Error);
            }
            finally
            {
                _busyBar.EndOperation();
            }
        }

        private async Task NavigateToAsync(string moduleKey)
        {
            _activeModuleKey = moduleKey;
            Control page = CreatePageForModule(moduleKey);

            pnlContentHost.SuspendLayout();
            try
            {
                foreach (Control existing in pnlContentHost.Controls.OfType<Control>().ToList())
                {
                    pnlContentHost.Controls.Remove(existing);
                    existing.Dispose();
                }

                page.Dock = DockStyle.Fill;
                ThemeManager.ApplyTheme(page);
                pnlContentHost.Controls.Add(page);
            }
            finally
            {
                pnlContentHost.ResumeLayout(true);
            }

            CancellationToken ct = _busyBar.BeginOperation("Loading " + moduleKey + "...", cancellable: true);
            try
            {
                ct.ThrowIfCancellationRequested();
                if (page is IModuleView moduleView)
                {
                    await moduleView.RefreshDataAsync();
                }
                else if (page is BaseModulePage legacyPage)
                {
                    await legacyPage.RefreshDataAsync();
                }
            }
            catch (OperationCanceledException)
            {
                ShowToast("Loading cancelled.", ToastLevel.Info);
            }
            catch (Exception ex)
            {
                ShowToast(UserMessageService.FormatUserMessage(ex), ToastLevel.Error);
            }
            finally
            {
                _busyBar.EndOperation();
            }
        }

        private Control CreatePageForModule(string moduleKey)
        {
            switch (moduleKey)
            {
                case "PlatformOverview":
                    return new PlatformDashboardPage(_apiClient);
                case "Companies":
                    return new TenantListView(new TenantsApiClient(_apiClient), ShowToast);
                case "PlatformUsers":
                    return new PlatformUserListView(new PlatformUsersApiClient(_apiClient), ShowToast);
                case "SubscriptionPlans":
                    return new SubscriptionPlansPage(_apiClient, ShowToast);
                case "Subscriptions":
                    return new SubscriptionsPage(_apiClient, ShowToast);
                case "TermsAndConditions":
                    return new TermsPage(_apiClient, ShowToast);
                case "PlatformSettings":
                    return new PlatformSettingsPage(_apiClient, ShowToast);
                case "AuditLogs":
                    return new AuditLogsPage(_apiClient, ShowToast);

                case "Overview":
                    return new TenantDashboardPage(_apiClient, ShowToast);
                case "Branches":
                    return new BranchesPage(_apiClient, ShowToast);
                case "Employees":
                    return new EmployeesPage(_apiClient, ShowToast);
                case "Customers":
                    return new CustomersPage(_apiClient, ShowToast);
                case "Vehicles":
                    return new VehiclesPage(_apiClient, ShowToast);
                case "Inquiries":
                    return new InquiriesPage(_apiClient, ShowToast);
                case "RepairJobs":
                    return new RepairJobsPage(_apiClient, ShowToast);
                case "Equipment":
                    return new EquipmentPage(_apiClient, ShowToast);
                case "Payments":
                    return new PaymentsPage(_apiClient, ShowToast);
                case "Feedback":
                    return new FeedbackPage(_apiClient, ShowToast, false);
                case "Complaints":
                    return new FeedbackPage(_apiClient, ShowToast, true);
                case "Loyalty":
                    if (UserSession.IsStarterPlan)
                        return new PlaceholderModulePage("Retention & Loyalty", "Not included in the Starter Plan.", "Upgrade to Professional or Enterprise to unlock Customer Retention, Loyalty Programs, and Promo Discounts.");
                    return new RetentionPage(_apiClient, ShowToast);
                case "Reports":
                    return new ReportsPage(_apiClient, ShowToast);
                case "TenantAuditLogs":
                    return new TenantAuditLogsPage(_apiClient, ShowToast);
                case "MySubscription":
                    return new MySubscriptionPage(_apiClient, ShowToast);
                default:
                    return new PlaceholderModulePage(moduleKey, "Module workspace.", "Ready for implementation.");
            }
        }

        /// <summary>
        /// Uses scalable Segoe MDL2 / Fluent Icon glyphs (DPI-independent, crisp on both net48 & net10).
        /// </summary>
        private static List<NavItemDefinition> BuildAuthorizedNavigation()
        {
            var catalog = new List<NavItemDefinition>
            {
                new NavItemDefinition { Key = "PlatformOverview", Label = "Dashboard", Icon = "\uE80F" },
                new NavItemDefinition { Key = "Companies", Label = "Companies", Icon = "\uE731" },
                new NavItemDefinition { Key = "PlatformUsers", Label = "Platform Users", Icon = "\uE77B" },
                new NavItemDefinition { Key = "SubscriptionPlans", Label = "Subscription Plans", Icon = "\uE8C7" },
                new NavItemDefinition { Key = "Subscriptions", Label = "Subscriptions", Icon = "\uE734" },
                new NavItemDefinition { Key = "TermsAndConditions", Label = "Terms & Conditions", Icon = "\uE8A5" },
                new NavItemDefinition { Key = "PlatformSettings", Label = "Platform Settings", Icon = "\uE713" },
                new NavItemDefinition { Key = "AuditLogs", Label = "Audit Logs", Icon = "\uE81C" },

                new NavItemDefinition { Key = "Overview", Label = "Dashboard", Icon = "\uE80F" },
                new NavItemDefinition { Key = "Branches", Label = "Branches", Icon = "\uE707" },
                new NavItemDefinition { Key = "Employees", Label = "Employees", Icon = "\uE716" },
                new NavItemDefinition { Key = "Customers", Label = "Customers", Icon = "\uE77B" },
                new NavItemDefinition { Key = "Vehicles", Label = "Vehicles", Icon = "\uE804" },
                new NavItemDefinition { Key = "Inquiries", Label = "Inquiries", Icon = "\uE715" },
                new NavItemDefinition { Key = "RepairJobs", Label = "Repair Jobs", Icon = "\uE90F" },
                new NavItemDefinition { Key = "Equipment", Label = "Equipment", Icon = "\uE7B8" },
                new NavItemDefinition { Key = "Payments", Label = "Payments", Icon = "\uE8C7" },
                new NavItemDefinition { Key = "Feedback", Label = "Feedback", Icon = "\uE8BD" },
                new NavItemDefinition { Key = "Complaints", Label = "Complaints", Icon = "\uE7BA" },
                new NavItemDefinition { Key = "Loyalty", Label = "Retention", Icon = "\uE734" },
                new NavItemDefinition { Key = "Reports", Label = "Reports", Icon = "\uE9F9" },
                new NavItemDefinition { Key = "TenantAuditLogs", Label = "Audit Logs", Icon = "\uE81C" },
                new NavItemDefinition { Key = "MySubscription", Label = "My Subscription", Icon = "\uE8C7" }
            };

            var allowed = new HashSet<string>(
                UserSession.AuthorizedNavigationModules ?? new List<string>(),
                StringComparer.OrdinalIgnoreCase);

            if (UserSession.IsStarterPlan)
            {
                allowed.Remove("Loyalty");
            }

            return catalog.Where(item => allowed.Contains(item.Key)).ToList();
        }

        private void HandleLogout()
        {
            DidLogout = true;
            _authApiClient?.Logout();
            Close();
        }
    }
}
