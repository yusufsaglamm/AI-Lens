using System;
using System.Windows;
using System.Windows.Media.Imaging;
using AILens.Core.Abstractions;
using AILens.Core.Capture;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AILens.UI.ViewModels;

/// <summary>
/// View model for <c>OverlayWindow</c>. Owns three concerns:
/// <list type="bullet">
///   <item>The captured screenshot rendered as the overlay's background.</item>
///   <item>The rubber-band selection state (driven by raw mouse events the
///         View pushes through <see cref="BeginSelection"/> /
///         <see cref="UpdateSelection"/> / <see cref="CompleteSelection"/>).</item>
///   <item>The AI result panel — displayed inline next to the selection
///         once <see cref="ShowResult"/> or <see cref="ShowAnalyzing"/> is called.</item>
/// </list>
/// The View is event-driven: it reacts to <see cref="ActionChosen"/>
/// (to kick off the AI call) and <see cref="OverlayDismissed"/> (to close the window).
/// </summary>
public sealed partial class OverlayViewModel : ObservableObject
{
    // ---- Background screenshot -----------------------------------------

    [ObservableProperty] private BitmapSource? _capturedImage;
    [ObservableProperty] private ScreenRegion _sourceRegion;

    // ---- Selection rubber-band -----------------------------------------

    [ObservableProperty] private bool _isSelecting;
    [ObservableProperty] private double _selectionX;
    [ObservableProperty] private double _selectionY;
    [ObservableProperty] private double _selectionWidth;
    [ObservableProperty] private double _selectionHeight;

    // ---- Floating action menu ------------------------------------------

    [ObservableProperty] private bool _isActionMenuVisible;
    [ObservableProperty] private double _actionMenuX;
    [ObservableProperty] private double _actionMenuY;

    // ---- Result panel --------------------------------------------------

    [ObservableProperty] private bool _isResultVisible;
    [ObservableProperty] private bool _isAnalyzing;
    [ObservableProperty] private string _resultText = string.Empty;
    [ObservableProperty] private string? _resultErrorText;
    [ObservableProperty] private string _resultHeaderText = "Yanıt";
    [ObservableProperty] private double _resultPanelX;
    [ObservableProperty] private double _resultPanelY;
    [ObservableProperty] private string? _copyStatusText;

    [ObservableProperty]
    private string _hintText = "Bir alan seçmek için sürükle  •  ESC: kapat";

    /// <summary>Header label shown above the result text. Reads the action-driven
    /// <see cref="ResultHeaderText"/> while a result is on screen, falls back to
    /// "AI analiz ediyor…" while a request is in flight.</summary>
    public string HeaderStateText =>
        IsAnalyzing ? "AI analiz ediyor…" :
        IsResultVisible ? ResultHeaderText :
        string.Empty;

    /// <summary>True iff <see cref="ResultText"/> has content to render.</summary>
    public bool HasResultText => !string.IsNullOrEmpty(ResultText);

    /// <summary>True iff <see cref="ResultErrorText"/> has content to render.</summary>
    public bool HasResultError => !string.IsNullOrEmpty(ResultErrorText);

    /// <summary>True iff there is something useful to copy to the clipboard
    /// (the AI's textual answer — not the loading placeholder).</summary>
    public bool CanCopy => IsResultVisible && !IsAnalyzing && HasResultText;

    partial void OnResultTextChanged(string value)
    {
        OnPropertyChanged(nameof(HasResultText));
        OnPropertyChanged(nameof(CanCopy));
        CopyResultCommand.NotifyCanExecuteChanged();
    }

    partial void OnResultErrorTextChanged(string? value)
        => OnPropertyChanged(nameof(HasResultError));

    partial void OnIsAnalyzingChanged(bool value)
    {
        OnPropertyChanged(nameof(HeaderStateText));
        OnPropertyChanged(nameof(CanCopy));
        CopyResultCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsResultVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(HeaderStateText));
        OnPropertyChanged(nameof(CanCopy));
        CopyResultCommand.NotifyCanExecuteChanged();
    }

    partial void OnResultHeaderTextChanged(string value)
        => OnPropertyChanged(nameof(HeaderStateText));

    private Point _selectionStart;
    private Rect? _committedSelection;

    /// <summary>
    /// Raised when the user picks a button on the floating action menu. The
    /// orchestrator (<see cref="MainWindowViewModel"/>) crops the image and
    /// runs the chosen <see cref="OverlayAction"/> against the vision
    /// service. The overlay stays open to display the result (or the
    /// "kopyalandı" toast for <see cref="OverlayAction.CopyAsText"/>).
    /// </summary>
    public event EventHandler<ActionChosenEventArgs>? ActionChosen;

    /// <summary>
    /// Raised when the overlay should be dismissed (ESC, right-click, or
    /// after the user explicitly closes the result panel).
    /// </summary>
    public event EventHandler? OverlayDismissed;

    // ---- Lifecycle -----------------------------------------------------

    /// <summary>
    /// Initialises the VM with the screenshot to show and the source bounds
    /// (so consumers can later map a window-space selection back to source pixels).
    /// </summary>
    public void Initialize(BitmapSource image, ScreenRegion sourceRegion)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (!image.IsFrozen)
            throw new ArgumentException(
                "BitmapSource must be frozen for cross-thread safety.", nameof(image));

        CapturedImage = image;
        SourceRegion = sourceRegion;
        ResetSelection();
        ResetResult();
    }

    // ---- Selection input handling --------------------------------------

    /// <summary>Begin a rubber-band drag at the given window-space point.</summary>
    public void BeginSelection(Point start)
    {
        // Starting a new selection clears any previous result.
        ResetResult();

        _selectionStart = start;
        SelectionX = start.X;
        SelectionY = start.Y;
        SelectionWidth = 0;
        SelectionHeight = 0;
        IsSelecting = true;
    }

    /// <summary>Update the rubber-band as the mouse moves.</summary>
    public void UpdateSelection(Point current)
    {
        if (!IsSelecting) return;

        SelectionX = Math.Min(_selectionStart.X, current.X);
        SelectionY = Math.Min(_selectionStart.Y, current.Y);
        SelectionWidth = Math.Abs(current.X - _selectionStart.X);
        SelectionHeight = Math.Abs(current.Y - _selectionStart.Y);
    }

    /// <summary>
    /// Commit the current selection. Tiny drags (treated as accidental clicks)
    /// are discarded; meaningful regions surface the floating action menu so
    /// the user picks <see cref="OverlayAction"/> before any AI call goes out.
    /// The actual <see cref="ActionChosen"/> event is raised later from
    /// <see cref="ChooseActionCommand"/>.
    /// </summary>
    public void CompleteSelection()
    {
        if (!IsSelecting) return;
        IsSelecting = false;

        const double MinDragSize = 4.0;
        if (SelectionWidth < MinDragSize || SelectionHeight < MinDragSize)
        {
            ResetSelection();
            return;
        }

        var windowRect = new Rect(SelectionX, SelectionY, SelectionWidth, SelectionHeight);
        _committedSelection = windowRect;
        ShowActionMenu();
    }

    /// <summary>
    /// Invoked by each button on the floating action menu (bound through
    /// <see cref="CommunityToolkit.Mvvm.Input.RelayCommand"/>'s parameter
    /// dispatch). Validates that a selection is staged, hides the menu and
    /// fires <see cref="ActionChosen"/> so the orchestrator runs the AI flow.
    /// </summary>
    [RelayCommand]
    public void ChooseAction(OverlayAction action)
    {
        if (_committedSelection is not { } selection)
            return;

        IsActionMenuVisible = false;
        ActionChosen?.Invoke(this, new ActionChosenEventArgs(action, selection, SourceRegion));
    }

    /// <summary>Bound to ESC / right-click — dismisses the overlay.</summary>
    [RelayCommand]
    public void Cancel()
    {
        ResetSelection();
        ResetResult();
        OverlayDismissed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Copies the AI answer to the system clipboard.</summary>
    [RelayCommand(CanExecute = nameof(CanCopy))]
    private void CopyResult()
    {
        try
        {
            Clipboard.SetText(ResultText);
            CopyStatusText = "Kopyalandı.";
        }
        catch (Exception ex)
        {
            // Clipboard.SetText can throw COMException under remote desktop
            // / locked sessions — surface the failure but don't crash.
            CopyStatusText = $"Kopyalanamadı: {ex.Message}";
        }
    }

    // ---- Result panel API (driven by orchestrator) ---------------------

    /// <summary>
    /// Switch the result panel into "analyzing…" state next to the current
    /// selection. <paramref name="windowSize"/> is needed to position the
    /// panel without it overflowing the screen edge.
    /// </summary>
    public void ShowAnalyzing(Size windowSize, string analyzingText = "AI analiz ediyor…")
    {
        ResultText = analyzingText;
        ResultErrorText = null;
        CopyStatusText = null;
        IsAnalyzing = true;
        IsResultVisible = true;
        IsActionMenuVisible = false;
        UpdateResultPanelPosition(windowSize);
    }

    /// <summary>Show the AI's textual answer next to the selection.</summary>
    public void ShowResult(string text, Size windowSize, string? headerText = null)
    {
        ResultText = string.IsNullOrWhiteSpace(text)
            ? "(AI boş bir yanıt döndürdü.)"
            : text.Trim();
        ResultErrorText = null;
        CopyStatusText = null;
        ResultHeaderText = string.IsNullOrWhiteSpace(headerText) ? "Yanıt" : headerText!;
        IsAnalyzing = false;
        IsResultVisible = true;
        IsActionMenuVisible = false;
        UpdateResultPanelPosition(windowSize);
    }

    /// <summary>
    /// Specialised result state for <see cref="OverlayAction.CopyAsText"/>:
    /// the OCR'd text has already been written to the clipboard; the panel
    /// shows a confirmation plus a preview of what was copied so the user
    /// can verify before dismissing.
    /// </summary>
    public void ShowCopiedAsText(string copiedText, Size windowSize)
    {
        var preview = string.IsNullOrWhiteSpace(copiedText)
            ? "(Görselde okunabilir metin bulunamadı.)"
            : copiedText.Trim();

        ResultText = preview;
        ResultErrorText = null;
        ResultHeaderText = "Metin kopyalandı";
        CopyStatusText = string.IsNullOrWhiteSpace(copiedText)
            ? null
            : $"Panoya {copiedText.Trim().Length} karakter yazıldı.";
        IsAnalyzing = false;
        IsResultVisible = true;
        IsActionMenuVisible = false;
        UpdateResultPanelPosition(windowSize);
    }

    /// <summary>Show an error message in the result panel (red).</summary>
    public void ShowError(string message, Size windowSize)
    {
        ResultText = string.Empty;
        ResultErrorText = message;
        CopyStatusText = null;
        ResultHeaderText = "Hata";
        IsAnalyzing = false;
        IsResultVisible = true;
        IsActionMenuVisible = false;
        UpdateResultPanelPosition(windowSize);
    }

    // ---- Internals -----------------------------------------------------

    private void ResetSelection()
    {
        IsSelecting = false;
        SelectionX = SelectionY = SelectionWidth = SelectionHeight = 0;
        _selectionStart = default;
        _committedSelection = null;
        IsActionMenuVisible = false;
    }

    /// <summary>
    /// Positions the floating action menu just below-right of the current
    /// selection rectangle, flipping above / left when the screen edge would
    /// be crossed. Sized to the constants below so the VM doesn't need a
    /// reference to the View.
    /// </summary>
    private void ShowActionMenu()
    {
        const double MenuWidth = 360;
        const double MenuHeight = 56;
        const double Gap = 10;

        var screenWidth = Math.Max(SystemParameters.VirtualScreenWidth, SelectionX + SelectionWidth);
        var screenHeight = Math.Max(SystemParameters.VirtualScreenHeight, SelectionY + SelectionHeight);

        // Default: place under the selection, aligned to its left edge.
        var x = SelectionX;
        if (x + MenuWidth > screenWidth)
            x = SelectionX + SelectionWidth - MenuWidth;
        x = Math.Clamp(x, 8, Math.Max(8, screenWidth - MenuWidth - 8));

        var y = SelectionY + SelectionHeight + Gap;
        if (y + MenuHeight > screenHeight)
            y = SelectionY - MenuHeight - Gap; // flip above
        y = Math.Clamp(y, 8, Math.Max(8, screenHeight - MenuHeight - 8));

        ActionMenuX = x;
        ActionMenuY = y;
        IsActionMenuVisible = true;
    }

    private void ResetResult()
    {
        IsResultVisible = false;
        IsAnalyzing = false;
        ResultText = string.Empty;
        ResultErrorText = null;
        CopyStatusText = null;
    }

    /// <summary>
    /// Places the result panel just to the right of the current selection,
    /// flipping to the left side if the screen edge would be crossed.
    /// Vertically aligned with the selection's top edge but clamped to the
    /// visible window. Panel width / height are read from constants so the
    /// VM doesn't need to know the actual control dimensions.
    /// </summary>
    private void UpdateResultPanelPosition(Size windowSize)
    {
        const double PanelWidth = 360;
        const double PanelHeight = 260;
        const double Gap = 12;

        var x = SelectionX + SelectionWidth + Gap;
        if (x + PanelWidth > windowSize.Width)
            x = SelectionX - PanelWidth - Gap;

        x = Math.Clamp(x, 16, Math.Max(16, windowSize.Width - PanelWidth - 16));

        var y = SelectionY;
        y = Math.Clamp(y, 16, Math.Max(16, windowSize.Height - PanelHeight - 16));

        ResultPanelX = x;
        ResultPanelY = y;
    }
}

/// <summary>
/// Payload of <see cref="OverlayViewModel.ActionChosen"/>.
/// Carries the user-picked <see cref="OverlayAction"/>, the selection in
/// window (DIP) coordinates, and the source region of the underlying
/// screenshot — enough for the orchestrator to crop, dispatch the right
/// prompt and render the result without re-querying the VM.
/// </summary>
public sealed class ActionChosenEventArgs : EventArgs
{
    public ActionChosenEventArgs(OverlayAction action, Rect windowSelection, ScreenRegion sourceRegion)
    {
        Action = action;
        WindowSelection = windowSelection;
        SourceRegion = sourceRegion;
    }

    public OverlayAction Action { get; }
    public Rect WindowSelection { get; }
    public ScreenRegion SourceRegion { get; }
}

/// <summary>
/// Maps a selection in window-space (DIPs) to <em>bitmap-relative</em>
/// pixel coordinates (i.e. 0-based against the captured screenshot).
/// Lives here (not on <see cref="ActionChosenEventArgs"/>) because the
/// mapping needs the View's <c>ActualWidth/ActualHeight</c>, which only the
/// View knows.
/// </summary>
public static class SelectionMappingExtensions
{
    /// <summary>
    /// Converts a window-DIP selection into bitmap-relative pixel coordinates
    /// suitable for <see cref="AILens.Core.Capture.ImageCropper.Crop"/>.
    /// <para>
    /// The captured bitmap's pixel <c>(0,0)</c> always corresponds to the
    /// top-left of the virtual screen — even when
    /// <see cref="ScreenRegion.X"/> / <see cref="ScreenRegion.Y"/> are
    /// negative (e.g. a secondary monitor positioned to the left of the
    /// primary). So we deliberately do <strong>not</strong> add the
    /// virtual-screen origin here; the result is what the cropper expects.
    /// </para>
    /// </summary>
    public static ScreenRegion ToSourcePixels(
        this Rect windowSelection,
        Size windowSize,
        ScreenRegion sourceRegion)
    {
        if (windowSize.Width <= 0 || windowSize.Height <= 0)
            return default;

        var sx = sourceRegion.Width / windowSize.Width;
        var sy = sourceRegion.Height / windowSize.Height;

        return new ScreenRegion(
            X: (int)Math.Round(windowSelection.X * sx),
            Y: (int)Math.Round(windowSelection.Y * sy),
            Width: (int)Math.Round(windowSelection.Width * sx),
            Height: (int)Math.Round(windowSelection.Height * sy));
    }
}
