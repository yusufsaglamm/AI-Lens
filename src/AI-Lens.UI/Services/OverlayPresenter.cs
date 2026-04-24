using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using AILens.Core.Capture;
using AILens.UI.ViewModels;
using AILens.UI.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AILens.UI.Services;

/// <summary>
/// Default <see cref="IOverlayPresenter"/>. Marshals onto the WPF UI thread,
/// constructs an <see cref="OverlayWindow"/> + a fresh
/// <see cref="OverlayViewModel"/>, and sizes the window to span every
/// attached monitor (the virtual screen).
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
            // Only one overlay at a time — close any previous if the user
            // mashes the hotkey before completing a selection.
            CloseActiveCore();

            var window = new OverlayWindow(viewModel);
            window.Closed += (_, _) =>
            {
                if (_activeWindow == window) _activeWindow = null;
            };

            // Span the entire virtual screen (all monitors). WPF's
            // Maximized state only covers the monitor that owns the window,
            // which would leave secondary monitors uncovered. So we
            // compute the virtual-screen bounds in DIPs and set them
            // explicitly.
            ApplyVirtualScreenBounds(window);

            _activeWindow = window;
            window.Show();
            window.Activate();
            _logger.LogDebug("Overlay window shown at {L},{T} ({W}x{H} DIP).",
                window.Left, window.Top, window.Width, window.Height);
        });
    }

    public OverlayViewModel ShowFor(BitmapSource capturedImage, ScreenRegion sourceRegion)
    {
        ArgumentNullException.ThrowIfNull(capturedImage);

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

    /// <summary>
    /// Sets <see cref="Window.Left"/> / <see cref="Window.Top"/> /
    /// <see cref="Window.Width"/> / <see cref="Window.Height"/> so the
    /// window spans every monitor. <see cref="SystemParameters.VirtualScreen*"/>
    /// returns DIPs which is exactly what WPF Window properties expect, so
    /// no per-monitor DPI conversion is needed here even on mixed-DPI
    /// setups (Per-Monitor V2 is enabled at app startup).
    /// </summary>
    private static void ApplyVirtualScreenBounds(Window window)
    {
        var left = SystemParameters.VirtualScreenLeft;
        var top = SystemParameters.VirtualScreenTop;
        var width = SystemParameters.VirtualScreenWidth;
        var height = SystemParameters.VirtualScreenHeight;

        // Defensive fallback: if WPF reports zero (RDP / odd virtualised
        // sessions), fall back to the primary work area so we still cover
        // *something* rather than rendering a 0x0 invisible window.
        if (width <= 0 || height <= 0)
        {
            left = 0;
            top = 0;
            width = SystemParameters.PrimaryScreenWidth;
            height = SystemParameters.PrimaryScreenHeight;
        }

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = left;
        window.Top = top;
        window.Width = width;
        window.Height = height;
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
