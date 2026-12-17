using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AutoResync.ApiClients;
using AutoResync.Resources;
using AutoResync.Services.Api;
using AutoResync.Services.Errors;
using AutoResync.Services.Session;
using AutoResync.Services.Sync;
using AutoResync.Views.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace AutoResync
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the AutoResync desktop application.
        /// Registers global crash handlers, configures DI, and manages Sign In -> MainForm -> Sign Out cycling.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnUiThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

#if NET
            ApplicationConfiguration.Initialize();
#else
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
#endif
            AutoResync.Themes.Theme.LoadPreference();

            var services = new ServiceCollection();
            services.AddSingleton<ApiClient>();
            services.AddSingleton<CloudSyncManager>();
            services.AddSingleton<AuthApiClient>();
            services.AddSingleton<TenantsApiClient>();
            services.AddSingleton<PlatformUsersApiClient>();
            services.AddTransient<LoginForm>();
            services.AddTransient<MainForm>();

            using (ServiceProvider provider = services.BuildServiceProvider())
            {
                while (true)
                {
                    using (LoginForm loginForm = provider.GetRequiredService<LoginForm>())
                    {
                        if (loginForm.ShowDialog() != DialogResult.OK || !UserSession.IsAuthenticated)
                        {
                            break;
                        }
                    }

                    using (MainForm mainForm = provider.GetRequiredService<MainForm>())
                    {
                        Application.Run(mainForm);
                        if (!mainForm.DidLogout)
                        {
                            break;
                        }
                    }
                }
            }
        }

        private static void OnUiThreadException(object sender, ThreadExceptionEventArgs e)
        {
            string traceId = UserMessageService.NewClientTraceId();
            UserMessageService.LogException(e.Exception, "Application.ThreadException", traceId);
            string msg = string.Format(Messages.Error_ReferenceFormat, Messages.Error_Unexpected, traceId);
            UserMessageService.ShowActionDialog(Form.ActiveForm, "Unexpected Problem", msg, Messages.Button_Continue, isError: true);
        }

        private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception ?? new Exception("Unknown fatal error.");
            string traceId = UserMessageService.NewClientTraceId();
            UserMessageService.LogException(ex, "AppDomain.UnhandledException", traceId);
            string msg = string.Format(Messages.Error_ReferenceFormat, Messages.Error_Unexpected, traceId);
            UserMessageService.ShowActionDialog(null, "Application Error", msg, Messages.Button_CloseApp, isError: true);
        }

        private static void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            string traceId = UserMessageService.NewClientTraceId();
            UserMessageService.LogException(e.Exception, "TaskScheduler.UnobservedTaskException", traceId);
            e.SetObserved();
        }
    }
}
