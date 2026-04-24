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
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AILens.UI.ViewModels;

/// <summary>
/// Top-level orchestrator. Subscribes to <see cref="HotkeyScreenCaptureService"/>
/// events, asks the <see cref="IOverlayPresenter"/> to show the overlay,
/// then — when the user finishes a selection — crops the screenshot and
/// hands it to <see cref="IVisionService"/>. The AI's response is pushed back
/// into the active <see cref="OverlayViewModel"/> so the result panel renders.
/// </summary>
public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly HotkeyScreenCaptureService _coordinator;
    private readonly IOverlayPresenter _presenter;
    private readonly IVisionService _visionService;
    private readonly ILogger<MainWindowViewModel> _logger;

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
        ILogger<MainWindowViewModel>? logger = null)
    {
        _coordinator = coordinator ?? throw new ArgumentNullException(nameof(coordinator));
        _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
        _visionService = visionService ?? throw new ArgumentNullException(nameof(visionService));
        _logger = logger ?? NullLogger<MainWindowViewModel>.Instance;

        _coordinator.ScreenCaptured += OnScreenCaptured;
        _coordinator.CaptureFailed += OnCaptureFailed;
    }

    // ---- Hotkey lifecycle commands ------------------------------------

    [RelayCommand]
    public void StartListening()
    {
        try
        {
            _coordinator.Start();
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

    [RelayCommand]
    public void ChangeHotkey(HotkeyDefinition hotkey)
    {
        try
        {
            _coordinator.ChangeHotkey(hotkey);
            HotkeyDisplay = $"{hotkey.Modifiers}+{hotkey.Key}".Replace(", ", "+");
            StatusText = $"{HotkeyDisplay} dinleniyor.";
            LastError = null;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            StatusText = "Hotkey değiştirilemedi.";
            _logger.LogError(ex, "ChangeHotkey failed.");
        }
    }

    /// <summary>Manual capture trigger — useful for tray-menu "capture now".</summary>
    [RelayCommand]
    public void TriggerCaptureNow() => _coordinator.TriggerCapture();

    // ---- Capture → Overlay → AI flow ---------------------------------

    private void OnScreenCaptured(object? sender, ScreenCapturedEventArgs e)
    {
        LastCaptureAt = e.CapturedAt;
        LastError = null;

        // The overlay is shown synchronously on the UI thread; the presenter
        // handles the dispatcher marshalling internally.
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

        // The overlay window is the dispatcher we want to marshal back onto.
        var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        var windowSize = ResolveWindowSize(args.WindowSelection);

        // Show the "analyzing…" state immediately so the user gets feedback.
        await dispatcher.InvokeAsync(() => vm.ShowAnalyzing(windowSize));

        try
        {
            // 1. Map window-DIP selection → source-pixel selection.
            var pixelRegion = args.WindowSelection.ToSourcePixels(windowSize, args.SourceRegion);

            // 2. Crop + encode (must happen on UI thread because BitmapSource
            //    operations require dispatcher affinity for non-frozen sources;
            //    our source IS frozen so background thread would also be safe,
            //    but we marshal for consistency with WPF best practices).
            byte[] pngBytes = await dispatcher.InvokeAsync(
                () => ImageCropper.CropAndEncodePng(fullImage, pixelRegion));

            // 3. Call the AI service off the UI thread.
            var result = await _visionService
                .AnalyzeAsync(VisionRequest.ForImage(pngBytes), ct)
                .ConfigureAwait(false);

            ct.ThrowIfCancellationRequested();

            // 4. Push the answer back to the VM on the UI thread.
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
    /// Falls back to the primary screen's working area if no window is active.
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

        // Fallback: assume the selection itself was within a primary-monitor-sized
        // window. Better than zero (which would zero-out pixel mapping).
        return new Size(
            Math.Max(SystemParameters.PrimaryScreenWidth, windowSelection.Right),
            Math.Max(SystemParameters.PrimaryScreenHeight, windowSelection.Bottom));
    }

    // ---- Cleanup ------------------------------------------------------

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _coordinator.ScreenCaptured -= OnScreenCaptured;
        _coordinator.CaptureFailed -= OnCaptureFailed;

        _activeAnalysis?.Cancel();
        _activeAnalysis?.Dispose();
    }
}
