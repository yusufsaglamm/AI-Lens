using System;
using AILens.Core;
using AILens.Core.Capture;
using AILens.Core.Hotkeys;
using AILens.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AILens.UI.ViewModels;

/// <summary>
/// Application-level orchestrator. Sits between
/// <see cref="HotkeyScreenCaptureService"/> (Core) and the UI:
/// when the global hotkey fires and a screenshot arrives via
/// <see cref="HotkeyScreenCaptureService.ScreenCaptured"/>, this VM asks
/// <see cref="IOverlayPresenter"/> to show the overlay window.
/// It also exposes commands for starting/stopping the hotkey listener and
/// for triggering a capture manually (e.g. from a tray-icon menu).
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly HotkeyScreenCaptureService _coordinator;
    private readonly IOverlayPresenter _overlayPresenter;
    private readonly ILogger<MainWindowViewModel> _logger;
    private bool _disposed;

    [ObservableProperty]
    private bool _isListening;

    [ObservableProperty]
    private string _statusText = "Hazır.";

    [ObservableProperty]
    private string _hotkeyDisplay = HotkeyDefinition.AltSpace.ToString();

    [ObservableProperty]
    private DateTimeOffset? _lastCaptureAt;

    [ObservableProperty]
    private string? _lastError;

    public MainWindowViewModel(
        HotkeyScreenCaptureService coordinator,
        IOverlayPresenter overlayPresenter,
        ILogger<MainWindowViewModel>? logger = null)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _overlayPresenter = overlayPresenter ?? throw new ArgumentNullException(nameof(overlayPresenter));
        _logger = logger ?? NullLogger<MainWindowViewModel>.Instance;

        // Subscribe immediately — we want to be listening before Start() is called
        // so the very first hotkey press is handled.
        _coordinator.ScreenCaptured += OnScreenCaptured;
        _coordinator.CaptureFailed += OnCaptureFailed;
    }

    /// <summary>Registers the global hotkey and starts listening.</summary>
    [RelayCommand]
    public void StartListening()
    {
        if (IsListening) return;
        try
        {
            _coordinator.Start();
            HotkeyDisplay = _coordinator.CurrentHotkey?.ToString() ?? HotkeyDisplay;
            IsListening = true;
            StatusText = $"Dinleniyor: {HotkeyDisplay}";
            LastError = null;
            _logger.LogInformation("Hotkey listener started ({Hotkey}).", HotkeyDisplay);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            StatusText = "Hotkey kaydedilemedi.";
            _logger.LogError(ex, "Failed to start hotkey listener.");
        }
    }

    /// <summary>Unregisters the hotkey.</summary>
    [RelayCommand]
    public void StopListening()
    {
        if (!IsListening) return;
        _coordinator.Stop();
        IsListening = false;
        StatusText = "Durduruldu.";
        _logger.LogInformation("Hotkey listener stopped.");
    }

    /// <summary>Replaces the hotkey while running. Wired to the Settings UI.</summary>
    [RelayCommand]
    public void ChangeHotkey(HotkeyDefinition hotkey)
    {
        ArgumentNullException.ThrowIfNull(hotkey);
        try
        {
            _coordinator.ChangeHotkey(hotkey);
            HotkeyDisplay = hotkey.ToString();
            IsListening = true;
            StatusText = $"Dinleniyor: {HotkeyDisplay}";
            LastError = null;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            _logger.LogError(ex, "Failed to change hotkey to {Hotkey}.", hotkey);
        }
    }

    /// <summary>Manual trigger — equivalent to pressing the hotkey.</summary>
    [RelayCommand]
    public void TriggerCaptureNow() => _coordinator.TriggerCapture();

    // ---- Core event handlers --------------------------------------------

    private void OnScreenCaptured(object? sender, ScreenCapturedEventArgs e)
    {
        _logger.LogDebug("Screen captured ({Region}) — opening overlay.", e.Region);
        LastCaptureAt = e.CapturedAt;
        StatusText = $"Yakalandı: {e.Region.Width}x{e.Region.Height}";

        // Presenter marshals onto the UI thread itself; no Dispatcher.Invoke here.
        var vm = _overlayPresenter.ShowFor(e.Image, e.Region);

        // Bridge selection completion back into the app — for now we just log,
        // but later this is where we'd hand the cropped region to the AI layer.
        vm.SelectionCompleted += (_, args) =>
        {
            _logger.LogInformation(
                "Region selected: window={Window}, source={Source}.",
                args.WindowSelection, args.SourceRegion);
            StatusText = $"Seçildi: {args.WindowSelection.Width:F0}x{args.WindowSelection.Height:F0}";
            // Next step (AI-Lens.AI): send the cropped image to IVisionService.
        };
    }

    private void OnCaptureFailed(object? sender, ScreenCaptureFailedEventArgs e)
    {
        LastError = e.Exception.Message;
        StatusText = "Yakalama başarısız.";
        _logger.LogWarning(e.Exception, "Screen capture failed.");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _coordinator.ScreenCaptured -= OnScreenCaptured;
        _coordinator.CaptureFailed -= OnCaptureFailed;
        _disposed = true;
    }
}
