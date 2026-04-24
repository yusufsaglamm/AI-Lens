using System;
using System.Windows;
using AILens.Core;
using AILens.Core.Extensions;
using AILens.UI.Services;
using AILens.UI.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AILens.UI;

/// <summary>
/// Composition root: builds the DI container, starts the hotkey listener and
/// keeps a single <see cref="MainWindowViewModel"/> alive for the lifetime
/// of the process. The app runs headless (no main window) — the overlay
/// pops up on demand and is dismissed back to the tray.
/// </summary>
public partial class App : Application
{
    private IHost? _host;
    private MainWindowViewModel? _mainViewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 1. Per-Monitor DPI Awareness V2 — must be set before any window /
        //    capture happens, otherwise HiDPI captures come out blurry.
        ServiceCollectionExtensions.EnablePerMonitorDpiAwareness();

        // 2. Build the host (DI + Logging + Configuration).
        _host = Host.CreateDefaultBuilder()
            .ConfigureLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Information);
                logging.AddDebug();
            })
            .ConfigureServices(services =>
            {
                // AI-Lens.Core: hotkey + capture + coordinator (singletons).
                services.AddAiLensCore();

                // AI-Lens.UI: presenter is a singleton (only one overlay at a time);
                // OverlayViewModel is transient so each capture gets a fresh VM.
                services.AddSingleton<IOverlayPresenter, OverlayPresenter>();
                services.AddTransient<OverlayViewModel>();
                services.AddSingleton<MainWindowViewModel>();

                // AI-Lens.AI registrations would slot in here later, e.g.:
                //   services.AddOpenAiVision(opts => Configuration.Bind("OpenAI", opts));
            })
            .Build();

        // 3. Resolve the orchestrator and start listening for the hotkey.
        _mainViewModel = _host.Services.GetRequiredService<MainWindowViewModel>();
        _mainViewModel.StartListening();

        // 4. (Tray icon would be created here so the user has a way to quit
        //    the headless app. See Hardcodet.NotifyIcon.Wpf in README.)
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try
        {
            _mainViewModel?.StopListening();
            _mainViewModel?.Dispose();

            // Disposing the host disposes the singleton coordinator, which
            // in turn unregisters the global hotkey — important, otherwise
            // the OS keeps the registration until process death.
            _host?.Dispose();
        }
        finally
        {
            base.OnExit(e);
        }
    }
}
