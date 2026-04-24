using System.Windows.Media.Imaging;
using AILens.Core.Capture;
using AILens.UI.ViewModels;

namespace AILens.UI.Services;

/// <summary>
/// Abstraction over "show the overlay window". Lets <see cref="MainWindowViewModel"/>
/// stay completely free of WPF <c>Window</c> types so it can be unit-tested.
/// The concrete implementation (<see cref="OverlayPresenter"/>) is the only
/// place that knows how to instantiate the View.
/// </summary>
public interface IOverlayPresenter
{
    /// <summary>
    /// Creates the overlay window, hands it the supplied <see cref="OverlayViewModel"/>,
    /// and shows it. Returns immediately (does not block the UI thread).
    /// </summary>
    void Show(OverlayViewModel viewModel);

    /// <summary>
    /// Convenience helper — builds a fresh <see cref="OverlayViewModel"/>,
    /// initialises it with the captured image and displays the overlay.
    /// </summary>
    OverlayViewModel ShowFor(BitmapSource capturedImage, ScreenRegion sourceRegion);

    /// <summary>Closes the active overlay if one is showing; no-op otherwise.</summary>
    void CloseActive();
}
