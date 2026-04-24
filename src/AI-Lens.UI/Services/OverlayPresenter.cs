using System;
using System.Windows;
using System.Windows.Media.Imaging;
using AILens.Core.Capture;
using AILens.UI.ViewModels;
using AILens.UI.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AILens.UI.Services;

/// <summary>
/// Default <see cref="IOverlayPresenter"/>. Marshals onto the WPF UI thread
/// (so it can be safely called from the hotkey/capture pipeline, which may
/// run on a background thread), constructs an <see cref="OverlayWindow"/>
/// and a fresh <see cref="OverlayViewModel"/>, and wires them together.
/// </summary>
public sealed class OverlayPresenter : IOverlayPresenter
{
    private readonly IServiceProvider _services;
    private readonly ILogger<OverlayPresenter> _logger;
    private OverlayWindow? _activeWindow;

    public OverlayPresenter(
        IServiceProvider services,
        ILogger<OverlayPresenter>? logger = null)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _logger = logger ?? NullLogger<OverlayPresenter>.Instance;
    }

    public void Show(OverlayViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        RunOnUi(() =>
        {
            // Only one overlay at a time — close the previous if the user
            // mashes the hotkey before completing a selection.
            CloseActiveCore();

            // OverlayWindow's constructor takes the VM (so the
            // OverlayDismissed handler is wired before Show() can fire it).
            var window = new OverlayWindow(viewModel);
            window.Closed += (_, _) =>
            {
                if (_activeWindow == window) _activeWindow = null;
            };

            _activeWindow = window;
            window.Show();
            window.Activate();
            _logger.LogDebug("Overlay window shown.");
        });
    }

    public OverlayViewModel ShowFor(BitmapSource capturedImage, ScreenRegion sourceRegion)
    {
        ArgumentNullException.ThrowIfNull(capturedImage);

        // Resolve a fresh VM from the container so any future dependencies
        // (e.g. an analysis service injected into the VM) come pre-wired.
        var vm = _services.GetRequiredService<OverlayViewModel>();
        vm.Initialize(capturedImage, sourceRegion);
        Show(vm);
        return vm;
    }

    public void CloseActive() => RunOnUi(CloseActiveCore);

    private void CloseActiveCore()
    {
        if (_activeWindow is null) return;
        try { _activeWindow.Close(); }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to close active overlay window.");
        }
        _activeWindow = null;
    }

    private static void RunOnUi(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher
            ?? throw new InvalidOperationException(
                "No WPF Application is running — OverlayPresenter requires a UI dispatcher.");

        if (dispatcher.CheckAccess()) action();
        else dispatcher.Invoke(action);
    }
}
