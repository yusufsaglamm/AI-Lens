using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using AILens.Core.Capture;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AILens.UI.ViewModels;

/// <summary>
/// View model for <c>OverlayWindow</c>. Owns the captured screenshot and the
/// rubber-band selection state. The View pushes raw mouse coordinates here
/// through <see cref="BeginSelection"/>, <see cref="UpdateSelection"/> and
/// <see cref="CompleteSelection"/>; the VM normalises them and decides when
/// the overlay should close by raising <see cref="SelectionCompleted"/> or
/// <see cref="SelectionCancelled"/>.
/// </summary>
public sealed partial class OverlayViewModel : ObservableObject
{
    /// <summary>The full screenshot shown as the overlay's background.</summary>
    [ObservableProperty]
    private BitmapSource? _capturedImage;

    /// <summary>Source-space bounds of <see cref="CapturedImage"/> (physical pixels).</summary>
    [ObservableProperty]
    private ScreenRegion _sourceRegion;

    [ObservableProperty]
    private bool _isSelecting;

    [ObservableProperty]
    private double _selectionX;

    [ObservableProperty]
    private double _selectionY;

    [ObservableProperty]
    private double _selectionWidth;

    [ObservableProperty]
    private double _selectionHeight;

    /// <summary>User-facing hint shown at the top of the overlay.</summary>
    [ObservableProperty]
    private string _hintText = "Bir alan seçmek için sürükle  •  ESC: iptal";

    private Point _selectionStart;

    /// <summary>Raised when the user finishes a selection (mouse-up after drag).</summary>
    public event EventHandler<RegionSelectedEventArgs>? SelectionCompleted;

    /// <summary>Raised when the user dismisses the overlay (ESC or right-click).</summary>
    public event EventHandler? SelectionCancelled;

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
    }

    /// <summary>Begin a rubber-band drag at the given window-space point.</summary>
    public void BeginSelection(Point start)
    {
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

        // Allow dragging in any direction by normalising start/current.
        SelectionX = Math.Min(_selectionStart.X, current.X);
        SelectionY = Math.Min(_selectionStart.Y, current.Y);
        SelectionWidth = Math.Abs(current.X - _selectionStart.X);
        SelectionHeight = Math.Abs(current.Y - _selectionStart.Y);
    }

    /// <summary>
    /// Commit the current selection. Tiny drags (treated as accidental clicks)
    /// are discarded — only meaningful regions raise <see cref="SelectionCompleted"/>.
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
        SelectionCompleted?.Invoke(this, new RegionSelectedEventArgs(windowRect, SourceRegion));
    }

    /// <summary>Bound to ESC / right-click — discards the overlay.</summary>
    [RelayCommand]
    public void Cancel()
    {
        ResetSelection();
        SelectionCancelled?.Invoke(this, EventArgs.Empty);
    }

    private void ResetSelection()
    {
        IsSelecting = false;
        SelectionX = SelectionY = SelectionWidth = SelectionHeight = 0;
        _selectionStart = default;
    }
}

/// <summary>
/// Payload of <see cref="OverlayViewModel.SelectionCompleted"/>.
/// Carries the user's selection in window (DIP) coordinates plus the source
/// region of the underlying screenshot, so consumers can map back to pixels
/// (e.g. <c>imageX = windowX * (sourceRegion.Width / windowWidth)</c>).
/// </summary>
public sealed class RegionSelectedEventArgs : EventArgs
{
    public RegionSelectedEventArgs(Rect windowSelection, ScreenRegion sourceRegion)
    {
        WindowSelection = windowSelection;
        SourceRegion = sourceRegion;
    }

    public Rect WindowSelection { get; }
    public ScreenRegion SourceRegion { get; }
}

/// <summary>
/// Maps a selection in window-space (DIPs) to source-image pixel space.
/// Lives here (not on <c>RegionSelectedEventArgs</c>) because the mapping
/// needs the View's <c>ActualWidth/ActualHeight</c>, which only the View knows.
/// </summary>
public static class SelectionMappingExtensions
{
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
            X: (int)Math.Round(windowSelection.X * sx) + sourceRegion.X,
            Y: (int)Math.Round(windowSelection.Y * sy) + sourceRegion.Y,
            Width: (int)Math.Round(windowSelection.Width * sx),
            Height: (int)Math.Round(windowSelection.Height * sy));
    }
}
