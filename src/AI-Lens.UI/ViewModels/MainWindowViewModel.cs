using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using AILens.Core;
using AILens.Core.Abstractions;
using AILens.Core.Capture;
using AILens.Core.Hotkeys;
using AILens.UI.Services;
using AILens.UI.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AILens.UI.ViewModels;

/// <summary>
/// Top-level orchestrator. Subscribes to <see cref="HotkeyScreenCaptureService"/>
/// events, asks the <see cref="IOverlayPresenter"/> to show the overlay,
/// then — when the user finishes a selection — crops the screenshot and
/// hands it to <see cref="IVisionService"/>. Reacts to live
/// <see cref="HotkeyOptions"/> changes via <see cref="IOptionsMonitor{T}"/>
/// so the settings window can rebind the hotkey at runtime.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly HotkeyScreenCaptureService _coordinator;
    private readonly IOverlayPresenter _presenter;
    private readonly IVisionService _visionService;
    private readonly IServiceProvider _services;
    private readonly IOptionsMonitor<HotkeyOptions> _hotkeyMonitor;
    private readonly ILogger<MainWindowViewModel> _logger;
    private readonly IDisposable? _hotkeyChangeSubscription;

    private CancellationTokenSource? _activeAnalysis;
    private bool _disposed;

    [ObservableProperty] private bool _isListening;
    [ObservableProperty] private string _statusText = "Hazır.";
    [ObservableProperty] private string _hotkeyDisplay = "Alt+Space";
    [ObservableProperty] private DateTimeOffset? _lastCaptureAt;
    [ObservableProperty] private string? _lastError;

    public MainWindowViewModel(
        HotkeyScreenCaptureService coordinator,
        IOverlayPresenter presenter,
        IVisionService visionService,
        IServiceProvider services,
        IOptionsMonitor<HotkeyOptions> hotkeyMonitor,
        ILogger<MainWindowViewModel>? logger = null)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        _visionService = visionService ?? throw new ArgumentNullException(nameof(visionService));
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _hotkeyMonitor = hotkeyMonitor ?? throw new ArgumentNullException(nameof(hotkeyMonitor));
        _logger = logger ?? NullLogger<MainWindowViewModel>.Instance;

        _coordinator.ScreenCaptured += OnScreenCaptured;
        _coordinator.CaptureFailed += OnCaptureFailed;

        // React to settings-window saves: rebind the global hotkey live.
        _hotkeyChangeSubscription = _hotkeyMonitor.OnChange(OnHotkeyOptionsChanged);

        // Initial display value.
        HotkeyDisplay = _hotkeyMonitor.CurrentValue.ToDisplayString();
    }

    // ---- Hotkey lifecycle commands ------------------------------------

    [RelayCommand]
    public void StartListening()
    {
        try
        {
            var initial = _hotkeyMonitor.CurrentValue.ToDefinition();
            _coordinator.Start(initial);
            HotkeyDisplay = _hotkeyMonitor.CurrentValue.ToDisplayString();
            IsListening = true;
            LastError = null;
            StatusText = $"{HotkeyDisplay} dinleniyor.";
        }
        catch (Exception ex)
        {
            IsListening = false;
            LastError = ex.Message;
            StatusText = "Hotkey kaydı başarısız.";
            _logger.LogError(ex, "Failed to start hotkey listener.");
        }
    }

    [RelayCommand]
    public void StopListening()
    {
        try
        {
            _coordinator.Stop();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Stop listener raised.");
        }
        finally
        {
            IsListening = false;
            StatusText = "Durduruldu.";
        }
    }

    /// <summary>Manual capture trigger — used by the tray menu / left-click.</summary>
    [RelayCommand]
    public void TriggerCaptureNow() => _coordinator.TriggerCapture();

    /// <summary>Opens the settings window (resolved fresh per call so each open is clean).</summary>
    [RelayCommand]
    public void ShowSettings()
    {
        try
        {
            // Marshal to UI thread — tray menu invocations can come on the
            // tray's own thread depending on how Hardcodet dispatches.
            var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
            dispatcher.Invoke(() =>
            {
                using var scope = _services.CreateScope();
                var settings = scope.ServiceProvider.GetRequiredService<SettingsWindow>();
                settings.ShowDialog();
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ShowSettings failed.");
            LastError = ex.Message;
        }
    }

    private void OnHotkeyOptionsChanged(HotkeyOptions newValue, string? _)
    {
        // IOptionsMonitor.OnChange can fire on a thread-pool thread; marshal
        // to the UI dispatcher because hotkey re-registration must happen on
        // the same thread that owns the message pump.
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;

        dispatcher.Invoke(() =>
        {
            try
            {
                var def = newValue.ToDefinition();
                if (_coordinator.CurrentHotkey is { } current
                    && current.Modifiers == def.Modifiers
                    && current.Key == def.Key)
                {
                    return; // No change.
                }

                _coordinator.ChangeHotkey(def);
                HotkeyDisplay = newValue.ToDisplayString();
                LastError = null;
                StatusText = $"{HotkeyDisplay} dinleniyor.";
                _logger.LogInformation("Hotkey rebound to {Hotkey}.", HotkeyDisplay);
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                StatusText = "Hotkey değiştirilemedi.";
                _logger.LogError(ex, "Hotkey rebind failed.");
            }
        });
    }

    // ---- Capture → Overlay → AI flow ---------------------------------

    private void OnScreenCaptured(object? sender, ScreenCapturedEventArgs e)
    {
        LastCaptureAt = e.CapturedAt;
        LastError = null;

        var vm = _presenter.ShowFor(e.Image, e.Region);

        // Wire selection→AI. Subscribe just for this overlay instance so the
        // singleton presenter doesn't keep handlers alive across captures.
        EventHandler<RegionSelectedEventArgs>? handler = null;
        handler = async (_, args) =>
        {
            vm.SelectionCompleted -= handler!;
            await AnalyzeSelectionAsync(vm, e.Image, args).ConfigureAwait(false);
        };
        vm.SelectionCompleted += handler;
    }

    private void OnCaptureFailed(object? sender, ScreenCaptureFailedEventArgs e)
    {
        LastError = e.Exception.Message;
        StatusText = "Yakalama başarısız.";
        _logger.LogError(e.Exception, "Screen capture failed.");
    }

    /// <summary>
    /// Crops the screenshot to the user's selection, encodes it as PNG and
    /// calls the vision service. Result is pushed back into the same
    /// <see cref="OverlayViewModel"/> so the result panel renders inline.
    /// </summary>
    private async Task AnalyzeSelectionAsync(
        OverlayViewModel vm,
        System.Windows.Media.Imaging.BitmapSource fullImage,
        RegionSelectedEventArgs args)
    {
        // Cancel any in-flight analysis from a previous capture.
        _activeAnalysis?.Cancel();
        _activeAnalysis = new CancellationTokenSource();
        var ct = _activeAnalysis.Token;

        var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        var windowSize = ResolveWindowSize(args.WindowSelection);

        await dispatcher.InvokeAsync(() => vm.ShowAnalyzing(windowSize));

        try
        {
            // 1. Map window-DIP selection → source-pixel selection.
            var pixelRegion = args.WindowSelection.ToSourcePixels(windowSize, args.SourceRegion);

            // 2. Crop + encode on the dispatcher (BitmapSource ops are
            //    safest there even when the source is frozen).
            byte[] pngBytes = await dispatcher.InvokeAsync(
                () => ImageCropper.CropAndEncodePng(fullImage, pixelRegion));

            // 3. Call the AI service off the UI thread.
            var result = await _visionService
                .AnalyzeAsync(VisionRequest.ForImage(pngBytes), ct)
                .ConfigureAwait(false);

            ct.ThrowIfCancellationRequested();

            await dispatcher.InvokeAsync(() => vm.ShowResult(result.Text, windowSize));

            StatusText = $"Yanıt alındı ({result.Model}, {result.OutputTokens ?? 0} token).";
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Analysis cancelled.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Vision API call failed.");
            await dispatcher.InvokeAsync(() => vm.ShowError(
                $"AI çağrısı başarısız: {ex.Message}", windowSize));
            LastError = ex.Message;
            StatusText = "AI çağrısı başarısız.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error analysing selection.");
            await dispatcher.InvokeAsync(() => vm.ShowError(
                $"Beklenmeyen hata: {ex.Message}", windowSize));
            LastError = ex.Message;
            StatusText = "Hata oluştu.";
        }
    }

    /// <summary>
    /// Resolves the active overlay window's render size so we can map
    /// window-DIP selections to source pixels and position the result panel.
    /// </summary>
    private static Size ResolveWindowSize(Rect windowSelection)
    {
        if (Application.Current?.Windows is { } windows)
        {
            foreach (Window w in windows)
            {
                if (w.IsActive && w.ActualWidth > 0 && w.ActualHeight > 0)
                    return new Size(w.ActualWidth, w.ActualHeight);
            }
        }

        // Fallback: use the virtual screen size (spans all monitors).
        return new Size(
            Math.Max(SystemParameters.VirtualScreenWidth, windowSelection.Right),
            Math.Max(SystemParameters.VirtualScreenHeight, windowSelection.Bottom));
    }

    // ---- Cleanup ------------------------------------------------------

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _hotkeyChangeSubscription?.Dispose();
        _coordinator.ScreenCaptured -= OnScreenCaptured;
        _coordinator.CaptureFailed -= OnCaptureFailed;

        _activeAnalysis?.Cancel();
        _activeAnalysis?.Dispose();
    }
}
