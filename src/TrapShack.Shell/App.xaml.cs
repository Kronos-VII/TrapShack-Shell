using System;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.DependencyInjection;
using TrapShack.Shell.Core;
using TrapShack.Shell.Core.Configuration;
using TrapShack.Shell.Core.ExternalPlugins.Environments;
using TrapShack.Shell.Core.Plugin;
using TrapShack.Shell.Core.Resource;
using TrapShack.Shell.Helper;
using TrapShack.Shell.Infrastructure;
using TrapShack.Shell.Infrastructure.Http;
using TrapShack.Shell.Infrastructure.Image;
using TrapShack.Shell.Infrastructure.Logger;
using TrapShack.Shell.Infrastructure.DialogJump;
using TrapShack.Shell.Infrastructure.Storage;
using TrapShack.Shell.Infrastructure.UserSettings;
using TrapShack.Shell.Plugin;
using TrapShack.Shell.SettingPages.ViewModels;
using TrapShack.Shell.ViewModel;
using Velopack;
using iNKORE.UI.WPF.Modern;
using iNKORE.UI.WPF.Modern.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.Threading;

namespace TrapShack.Shell
{
    public partial class App : IDisposable, ISingleInstanceApp
    {
        #region Public Properties

        public static IPublicAPI API { get; private set; }
        public static bool LoadingOrExiting => _mainWindow == null || _mainWindow.CanClose;

        #endregion

        #region Private Fields

        private static readonly string ClassName = nameof(App);

        private static bool _disposed;
        private static Settings _settings;
        private static MainWindow _mainWindow;
        private readonly MainViewModel _mainVM;
        private readonly Internationalization _internationalization;

        // To prevent two disposals running at the same time.
        private static readonly object _disposingLock = new();

        #endregion

        #region Constructor

        public App()
        {
            // Do not use bitmap cache since it can cause WPF second window freezing issue
            ShadowAssist.UseBitmapCache = false;

            // Initialize settings
            _settings.WMPInstalled = WindowsMediaPlayerHelper.IsWindowsMediaPlayerInstalled();

            // Configure the dependency injection container
            try
            {
                var services = new ServiceCollection()
                        .AddSingleton(_ => _settings)
                        .AddSingleton(sp => new Updater(sp.GetRequiredService<IPublicAPI>(), Constant.GitHub))
                        .AddSingleton<Portable>()
                        .AddSingleton<IAlphabet, PinyinAlphabet>()
                        .AddSingleton<StringMatcher>()
                        .AddSingleton<Internationalization>()
                        .AddSingleton<IPublicAPI, PublicAPIInstance>()
                        .AddSingleton<Theme>()
                        // Use one instance for main window view model because we only have one main window
                        .AddSingleton<MainViewModel>()
                        // Use one instance for welcome window view model & setting window view model because
                        // pages in welcome window & setting window need to share the same instance and
                        // these two view models do not need to be reset when creating new windows
                        .AddSingleton<WelcomeViewModel>()
                        .AddSingleton<SettingWindowViewModel>()
                        // Use transient instance for setting window page view models because
                        // pages in setting window need to be recreated when setting window is closed
                        .AddTransient<SettingsPaneAboutViewModel>()
                        .AddTransient<SettingsPaneGeneralViewModel>()
                        .AddTransient<SettingsPaneHotkeyViewModel>()
                        .AddTransient<SettingsPanePluginsViewModel>()
                        .AddTransient<SettingsPanePluginStoreViewModel>()
                        .AddTransient<SettingsPaneProxyViewModel>()
                        .AddTransient<SettingsPaneThemeViewModel>()
                        // Use transient instance for dialog view models because
                        // settings will change and we need to recreate them
                        .AddTransient<SelectBrowserViewModel>()
                        .AddTransient<SelectFileManagerViewModel>();
                Ioc.Default.ConfigureServices(services.BuildServiceProvider());
            }
            catch (Exception e)
            {
                ShowErrorMsgBoxAndFailFast("Cannot configure dependency injection container, please open new issue in TrapShack.Shell", e);
                return;
            }

            // Initialize the public API and Settings first
            try
            {
                API = Ioc.Default.GetRequiredService<IPublicAPI>();
                _settings.Initialize();
                _mainVM = Ioc.Default.GetRequiredService<MainViewModel>();
                _internationalization = Ioc.Default.GetRequiredService<Internationalization>();
            }
            catch (Exception e)
            {
                ShowErrorMsgBoxAndFailFast("Cannot initialize api and settings, please open new issue in TrapShack.Shell", e);
                return;
            }
        }

        #endregion

        #region Main

        [STAThread]
        public static void Main(string[] args)
        {
            AppRestart.WaitForPreviousInstance(args);

            // Runs the steps of the installer and applies a downloaded update
            if (Constant.IsInstalled)
                VelopackApp.Build().SetArgs(args).Run();

            // Initialize settings so that we can get language code
            try
            {
                var storage = new TrapShackShellJsonStorage<Settings>();
                _settings = storage.Load();
                _settings.SetStorage(storage);
            }
            catch (Exception e)
            {
                ShowErrorMsgBoxAndFailFast("Cannot load setting storage, please check local data directory", e);
                return;
            }

            // Initialize system language before changing culture info
            Internationalization.InitSystemLanguageCode();

            // Change culture info before application creation to localize WinForm windows
            if (_settings.Language != Constant.SystemLanguageCode)
            {
                Internationalization.ChangeCultureInfo(_settings.Language);
            }

            // Start the application as a single instance
            if (SingleInstance<App>.InitializeAsFirstInstance())
            {
                using var application = new App();
                application.InitializeComponent();
                application.Run();
            }
        }

        #endregion

        #region Fail Fast

        private static void ShowErrorMsgBoxAndFailFast(string message, Exception e)
        {
            // Firstly show users the message
            MessageBox.Show(e.ToString(), message, MessageBoxButton.OK, MessageBoxImage.Error);

            // TrapShack Shell cannot construct its App instance, so ensure TrapShack Shell crashes w/ the exception info.
            Environment.FailFast(message, e);
        }

        #endregion

        #region App Events

#pragma warning disable VSTHRD100 // Avoid async void methods

        private async void OnStartup(object sender, StartupEventArgs e)
        {
            await API.StopwatchLogInfoAsync(ClassName, "Startup cost", async () =>
            {
                // Because new message box api uses MessageBoxEx window,
                // if it is created and closed before main window is created, it will cause the application to exit.
                // So set to OnExplicitShutdown to prevent the application from shutting down before main window is created
                Current.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                // Setup log level before any logging is done
                Log.SetLogLevel(_settings.LogLevel);

                // Update dynamic resources base on settings
                Current.Resources["SettingWindowFont"] = new FontFamily(_settings.SettingWindowFont);
                Current.Resources["ContentControlThemeFontFamily"] = new FontFamily(_settings.SettingWindowFont);

                // Initialize notification system before any notification api is called
                Notification.Install();

                // Enable Win32 dark mode if the system is in dark mode before creating all windows
                Win32Helper.EnableWin32DarkMode(_settings.ColorScheme);

                // Apply colors before creating any window so that nothing changes color while it is visible
                ThemeManager.Current.ApplicationTheme = _settings.ColorScheme switch
                {
                    Constant.Light => ApplicationTheme.Light,
                    Constant.Dark => ApplicationTheme.Dark,
                    _ => null
                };
                AccentColor.Initialize(_settings.AccentColor);
                GraphicsCard.Use(_settings.UseGraphicsCard);

                // Initialize language before portable clean up since it needs translations
                await _internationalization.InitializeLanguageAsync();

                // Clean up after portability update
                Ioc.Default.GetRequiredService<Portable>().PreStartCleanUpAfterPortabilityUpdate();

                API.LogInfo(ClassName, "Begin TrapShack Shell startup ----------------------------------------------------");
                API.LogInfo(ClassName, $"Runtime info:{ErrorReporting.RuntimeInfo()}");

                RegisterAppDomainExceptions();
                RegisterDispatcherUnhandledException();
                RegisterTaskSchedulerUnhandledException();

                var imageLoaderTask = ImageLoader.InitializeAsync();

                Http.Proxy = _settings.Proxy;

                await imageLoaderTask;

                _mainWindow = new MainWindow();

                Current.MainWindow = _mainWindow;
                Current.MainWindow.Title = Constant.TrapShackShellFullName;

                // Initialize Dialog Jump before hotkey mapper since hotkey mapper will register its hotkey
                // Initialize Dialog Jump after main window is created so that it can access main window handle
                DialogJump.InitializeDialogJump();
                DialogJump.SetupDialogJump(_settings.EnableDialogJump);

                // Initialize hotkey mapper instantly after main window is created because
                // it will steal focus from main window which causes window hide
                HotKeyMapper.Initialize();

                // Initialize theme for main window
                Ioc.Default.GetRequiredService<Theme>().ChangeTheme();

                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

                RegisterExitEvents();

                AutoStartup();
                AutoUpdates();

                API.SaveAppAllSettings();
                API.LogInfo(ClassName, "End TrapShack Shell startup ------------------------------------------------------");

                _ = API.StopwatchLogInfoAsync(ClassName, "Startup cost", async () =>
                {
                    API.LogInfo(ClassName, "Begin plugin initialization ----------------------------------------------------");

                    AbstractPluginEnvironment.PreStartPluginExecutablePathUpdate(_settings);

                    PluginManager.LoadPlugins(_settings.PluginSettings);

                    await PluginManager.InitializePluginsAsync(_mainVM);

                    // Refresh the history results after plugins are initialized so that we can parse the absolute icon paths
                    _mainVM.RefreshLastOpenedHistoryResults();

                    // Refresh home page after plugins are initialized because users may open main window during plugin initialization
                    // And home page is created without full plugin list
                    if (_settings.ShowHomePage && _mainVM.QueryResultsSelected() && string.IsNullOrEmpty(_mainVM.QueryText))
                    {
                        _mainVM.QueryResults();
                    }

                    AutoPluginUpdates();

                    // Save all settings since we possibly update the plugin environment paths
                    API.SaveAppAllSettings();

                    API.LogInfo(ClassName, "End plugin initialization ------------------------------------------------------");

                    // Starting up leaves a lot of memory behind
                    Current.Dispatcher.Invoke(() =>
                    {
                        if (!_mainVM.MainWindowVisibilityStatus) BackgroundMode.EnterSoon();
                    });
                });
            });
        }

#pragma warning restore VSTHRD100 // Avoid async void methods

        /// <summary>
        /// Check startup only for Release
        /// </summary>
        [Conditional("RELEASE")]
        private static void AutoStartup()
        {
            // we try to enable auto-startup on first launch, or reenable if it was removed
            // but the user still has the setting set
            if (_settings.StartTrapShackShellOnSystemStartup)
            {
                try
                {
                    Helper.AutoStartup.CheckIsEnabled(_settings.UseLogonTaskForStartup);
                }
                catch (Exception e)
                {
                    // but if it fails (permissions, etc) then don't keep retrying
                    // this also gives the user a visual indication in the Settings widget
                    _settings.StartTrapShackShellOnSystemStartup = false;
                    API.ShowMsgError(Localize.setAutoStartFailed(), e.Message);
                }
            }
        }

        [Conditional("RELEASE")]
        private static void AutoUpdates()
        {
            _ = Task.Run(async () =>
            {
                if (!_settings.AutoUpdates || !Constant.HasGitHubRepository || !Constant.IsInstalled) return;

                // On startup, then every 5 hours
                var updater = Ioc.Default.GetRequiredService<Updater>();
                var timer = new PeriodicTimer(TimeSpan.FromHours(5));
                do
                {
                    await updater.CheckInBackgroundAsync();
                } while (await timer.WaitForNextTickAsync());
            });
        }

        [Conditional("RELEASE")]
        private static void AutoPluginUpdates()
        {
            _ = Task.Run(async () =>
            {
                if (_settings.AutoUpdatePlugins)
                {
                    // check plugin updates every 5 hour
                    var timer = new PeriodicTimer(TimeSpan.FromHours(5));
                    await PluginInstaller.CheckForPluginUpdatesAsync(async (plugins) =>
                    {
                        await Current.Dispatcher.InvokeAsync(async () =>
                        {
                            var pluginUpdateWindow = new PluginUpdateWindow(plugins);
                            if (pluginUpdateWindow.ShowDialog() is true)
                            {
                                await pluginUpdateWindow.UpdatePluginsAsync();
                            }
                        }).Task.Unwrap();
                    });

                    while (await timer.WaitForNextTickAsync())
                        // check updates on startup
                        await PluginInstaller.CheckForPluginUpdatesAsync(async (plugins) =>
                        {
                            await Current.Dispatcher.InvokeAsync(async () =>
                            {
                                var pluginUpdateWindow = new PluginUpdateWindow(plugins);
                                if (pluginUpdateWindow.ShowDialog() is true)
                                {
                                    await pluginUpdateWindow.UpdatePluginsAsync();
                                }
                            }).Task.Unwrap();
                        });
                }
            });
        }

        #endregion

        #region Register Events

        private void RegisterExitEvents()
        {
            AppDomain.CurrentDomain.ProcessExit += (s, e) =>
            {
                API.LogInfo(ClassName, "Process Exit");
                Dispose();
            };

            Current.Exit += (s, e) =>
            {
                API.LogInfo(ClassName, "Application Exit");
                Dispose();
            };

            Current.SessionEnding += (s, e) =>
            {
                API.LogInfo(ClassName, "Session Ending");
                Dispose();
            };
        }

        /// <summary>
        /// Let exception throw as normal is better for Debug
        /// </summary>
        [Conditional("RELEASE")]
        private void RegisterDispatcherUnhandledException()
        {
            DispatcherUnhandledException += ErrorReporting.DispatcherUnhandledException;
        }

        /// <summary>
        /// Let exception throw as normal is better for Debug
        /// </summary>
        [Conditional("RELEASE")]
        private static void RegisterAppDomainExceptions()
        {
            AppDomain.CurrentDomain.UnhandledException += ErrorReporting.UnhandledException;
        }

        /// <summary>
        /// Let exception throw as normal is better for Debug
        /// </summary>
        private static void RegisterTaskSchedulerUnhandledException()
        {
            TaskScheduler.UnobservedTaskException += ErrorReporting.TaskSchedulerUnobservedTaskException;
        }

        #endregion

        #region IDisposable

        protected virtual void Dispose(bool disposing)
        {
            // Prevent two disposes at the same time.
            lock (_disposingLock)
            {
                if (!disposing)
                {
                    return;
                }

                if (_disposed)
                {
                    return;
                }

                // If we call Environment.Exit(0), the application dispose will be called before _mainWindow.Close()
                // Accessing _mainWindow?.Dispatcher will cause the application stuck
                // So here we need to check it and just return so that we will not acees _mainWindow?.Dispatcher
                if (!_mainWindow.CanClose)
                {
                    return;
                }

                _disposed = true;
            }

            API.StopwatchLogInfo(ClassName, "Dispose cost", () =>
            {
                API.LogInfo(ClassName, "Begin TrapShack Shell dispose ----------------------------------------------------");

                if (disposing)
                {
                    // Dispose needs to be called on the main Windows thread,
                    // since some resources owned by the thread need to be disposed.
                    _mainWindow?.Dispatcher.Invoke(_mainWindow.Dispose);
                    _mainVM?.Dispose();
                    DialogJump.Dispose();
                    _internationalization.Dispose();
                }

                API.LogInfo(ClassName, "End TrapShack Shell dispose ----------------------------------------------------");
            });
        }

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        #endregion

        #region ISingleInstanceApp

        public void OnSecondAppStarted()
        {
            API.ShowMainWindow();
        }

        #endregion
    }
}
