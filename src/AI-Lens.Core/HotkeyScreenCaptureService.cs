using System;
using AILens.Core.Capture;
using AILens.Core.Hotkeys;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AILens.Core;

/// <summary>
/// Coordinator that wires a global hotkey to a screen-capture pipeline:
/// when the hotkey fires (default <see cref="HotkeyDefinition.AltSpace"/>),
/// the primary screen is captured and surfaced to the UI layer through
/// the <see cref="ScreenCaptured"/> event.
/// </summary>
/// <remarks>
/// This class is intentionally library-agnostic — it depends only on the
/// <see cref="IHotkeyService"/> and <see cref="IScreenCaptureService"/>
/// abstractions, so the implementation can be unit-tested by swapping in
/// fakes for both. The default registrations (<c>NHotkeyService</c> +
/// <c>GdiScreenCaptureService</c>) are wired up in
/// <see cref="Extensions.ServiceCollectionExtensions.AddAiLensCore"/>.
/// </remarks>
public sealed class HotkeyScreenCaptureService : IDisposable
{
    private const string HotkeyName = "AILens.Capture";

    private readonly IHotkeyService _hotkeys;
    private readonly IScreenCaptureService _capture;
    private readonly ILogger<HotkeyScreenCaptureService> _logger;

    private HotkeyDefinition? _registeredHotkey;
    private bool _started;
    private bool _disposed;

    public HotkeyScreenCaptureService(
        IHotkeyService hotkeys,
        IScreenCaptureService capture,
        ILogger<HotkeyScreenCaptureService>? logger = null)
    {
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _capture = capture ?? throw new ArgumentNullException(nameof(capture));
        _logger = logger ?? NullLogger<HotkeyScreenCaptureService>.Instance;
    }

    /// <summary>
    /// Raised on the UI thread after a successful capture. Subscribers receive
    /// a frozen <see cref="System.Windows.Media.Imaging.BitmapSource"/> that
    /// can be bound directly to an <c>Image</c> control.
    /// </summary>
    public event EventHandler<ScreenCapturedEventArgs>? ScreenCaptured;

    /// <summary>
    /// Raised when the hotkey fires but the capture itself fails (e.g. a
    /// secure desktop is in the foreground or GDI returns an error).
    /// </summary>
    public event EventHandler<ScreenCaptureFailedEventArgs>? CaptureFailed;

    /// <summary>The hotkey currently registered, or <c>null</c> before <see cref="Start"/>.</summary>
    public HotkeyDefinition? CurrentHotkey => _registeredHotkey;

    /// <summary>
    /// Registers the global hotkey and begins listening. Must be called on
    /// the WPF UI thread (NHotkey hooks the application message loop).
    /// </summary>
    /// <param name="hotkey">
    /// Hotkey to listen for, or <c>null</c> for the default Alt+Space.
    /// </param>
    public void Start(HotkeyDefinition? hotkey = null)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_started)
            throw new InvalidOperationException("Service is already started.");

        _registeredHotkey = hotkey ?? HotkeyDefinition.AltSpace;
        _hotkeys.Register(HotkeyName, _registeredHotkey, OnHotkeyPressed);
        _started = true;

        _logger.LogInformation(
            "HotkeyScreenCaptureService started with hotkey {Hotkey}.",
            _registeredHotkey);
    }

    /// <summary>
    /// Replaces the currently registered hotkey with a new one. Convenience
    /// wrapper used when the user changes the hotkey in the settings UI.
    /// </summary>
    public void ChangeHotkey(HotkeyDefinition hotkey)
    {
        ArgumentNullException.ThrowIfNull(hotkey);
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (_started) Stop();
        Start(hotkey);
    }

    /// <summary>Unregisters the hotkey and stops listening.</summary>
    public void Stop()
    {
        if (!_started) return;

        _hotkeys.Unregister(HotkeyName);
        _logger.LogInformation(
            "HotkeyScreenCaptureService stopped (was {Hotkey}).",
            _registeredHotkey);

        _registeredHotkey = null;
        _started = false;
    }

    /// <summary>
    /// Manual trigger — useful for testing the pipeline without simulating
    /// a real keypress, or for wiring a tray-icon menu item to the same flow.
    /// </summary>
    public void TriggerCapture() => OnHotkeyPressed();

    private void OnHotkeyPressed()
    {
        try
        {
            _logger.LogDebug("Hotkey fired — capturing primary screen.");

            var image = _capture.CapturePrimaryScreen(out var region);

            var args = new ScreenCapturedEventArgs(
                image, region, DateTimeOffset.UtcNow);

            ScreenCaptured?.Invoke(this, args);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Screen capture pipeline failed.");
            CaptureFailed?.Invoke(this, new ScreenCaptureFailedEventArgs(ex));
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        Stop();
        _disposed = true;
    }
}
