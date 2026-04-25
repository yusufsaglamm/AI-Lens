using System;
using System.IO;
using System.Reflection;
using System.Windows;
using AILens.AI.Extensions;
using AILens.Core;
using AILens.Core.Extensions;
using AILens.Core.Hotkeys;
using AILens.UI.Configuration;
using AILens.UI.Services;
using AILens.UI.TrayIcon;
using AILens.UI.ViewModels;
using AILens.UI.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AILens.UI;

/// <summary>
/// Composition root: builds the DI container, enforces single-instance,
/// boots the tray icon and starts listening for the global hotkey.
/// The app runs headless — there is no main window. The user opens
/// settings or quits via the tray menu.
/// </summary>
public partial class App : Application
{
    private SingleInstanceGuard? _singleInstanceGuard;
    private IHost? _host;
    private MainWindowViewModel? _mainViewModel;
    private TrayIconHost? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Belt-and-suspenders: even though App.xaml sets ShutdownMode there,
        // pin it in code as well. A future XAML edit (or a third-party library
        // that touches Application.Current.ShutdownMode) cannot silently
        // regress the "overlay closes -> app dies" bug.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        // Swallow any unhandled exception that bubbles up to the WPF
        // dispatcher. The default behaviour terminates the process, which is
        // exactly the failure mode we're guarding against (e.g. ESC closing
        // the overlay -> binding tear-down throws -> app exits). We mark the
        // exception Handled and keep the message pump alive; the tray icon
        // is still the only legitimate way to quit.
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        // 0. Refuse to start if another instance is already running. Show a
        //    quiet message box and exit before any DI / hotkey registration —
        //    otherwise we'd hit "Hotkey already registered" and confuse users.
        _singleInstanceGuard = new SingleInstanceGuard();
        if (!_singleInstanceGuard.IsFirstInstance)
        {
            MessageBox.Show(
                "AI-Lens zaten çalışıyor. Görev çubuğundaki simgeyi kullan.",
                "AI-Lens",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            _singleInstanceGuard.Dispose();
            _singleInstanceGuard = null;
            Shutdown();
            return;
        }

        // 1. Per-Monitor DPI Awareness V2 — set BEFORE any window or capture
        //    so HiDPI / multi-monitor setups don't produce blurry shots.
        //    Fully qualified because both AILens.Core.Extensions and
        //    AILens.AI.Extensions expose a ServiceCollectionExtensions class.
        AILens.Core.Extensions.ServiceCollectionExtensions.EnablePerMonitorDpiAwareness();

        // 2. Build the host (DI + Logging + Configuration).
        var userSettings = new UserSettingsService();

        _host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration((ctx, config) =>
            {
                // Defaults shipped next to the exe.
                config.SetBasePath(AppContext.BaseDirectory);
                config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
                config.AddJsonFile($"appsettings.{ctx.HostingEnvironment.EnvironmentName}.json",
                    optional: true, reloadOnChange: true);

                // Per-user overrides (%APPDATA%\AI-Lens\settings.json) — written
                // by the in-app Settings window. reloadOnChange: true ensures
                // IOptionsMonitor<T> fires when the user clicks Save.
                config.AddJsonFile(userSettings.FilePath, optional: true, reloadOnChange: true);

                config.AddEnvironmentVariables();
#if DEBUG
                config.AddUserSecrets(Assembly.GetExecutingAssembly(), optional: true);
#endif
            })
            .ConfigureLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Information);
                logging.AddDebug();
            })
            .ConfigureServices((ctx, services) =>
            {
                // Core: hotkey + capture + coordinator.
                services.AddAiLensCore();

                // Bind HotkeyOptions so the rest of the app can react to
                // settings-window changes via IOptionsMonitor<HotkeyOptions>.
                services
                    .AddOptions<HotkeyOptions>()
                    .Bind(ctx.Configuration.GetSection(HotkeyOptions.SectionName));

                // AI: Google Gemini Vision client.
                services.AddGeminiVision(ctx.Configuration);

                // UI services.
                services.AddSingleton(userSettings);
                services.AddSingleton<AutoStartService>();
                services.AddSingleton<IOverlayPresenter, OverlayPresenter>();
                services.AddTransient<OverlayViewModel>();
                services.AddSingleton<MainWindowViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<SettingsWindow>();
                services.AddSingleton<TrayIconHost>();
            })
            .Build();

        // 3. Resolve the orchestrator and start listening for the hotkey.
        _mainViewModel = _host.Services.GetRequiredService<MainWindowViewModel>();
        _mainViewModel.StartListening();

        // 4. Show the system tray icon (the only way to quit / open settings
        //    in this headless app).
        _tray = _host.Services.GetRequiredService<TrayIconHost>();
        _tray.Initialize();
    }

    /// <summary>
    /// Last-line-of-defence handler for any exception that escapes a UI-thread
    /// callback (event handlers, bindings, async continuations marshalled back
    /// onto the dispatcher). Logs through the host if it has been built, then
    /// marks the exception handled so WPF does not terminate the process.
    /// </summary>
    private void OnDispatcherUnhandledException(
        object sender,
        System.Windows.Threading.DispatcherUnhandledExceptionEventArgs args)
    {
        try
        {
            var logger = _host?.Services
                .GetService(typeof(ILoggerFactory)) as ILoggerFactory;
            logger?.CreateLogger<App>()
                .LogError(args.Exception, "Unhandled dispatcher exception (suppressed).");
        }
        catch
        {
            // The logger itself failed — never let the safety net throw.
        }

        args.Handled = true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _tray?.Dispose();
            _mainViewModel?.StopListening();
            _mainViewModel?.Dispose();

            // Disposing the host disposes the singleton coordinator, which in
            // turn unregisters the global hotkey at the OS level.
            _host?.Dispose();
            _singleInstanceGuard?.Dispose();
        }
        finally
        {
            base.OnExit(e);
        }
    }
}
