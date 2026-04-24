using System.Windows.Media.Imaging;

namespace AILens.Core.Capture;

/// <summary>
/// Captures pixels from the screen and returns them in a WPF-friendly format.
/// Implementations must return a <see cref="BitmapSource.IsFrozen"/>=true result
/// so consumers can pass it freely between threads.
/// </summary>
public interface IScreenCaptureService
{
    /// <summary>
    /// Captures the entire virtual screen — the bounding rectangle that spans
    /// every attached monitor — at full physical resolution. <see cref="ScreenRegion.X"/>
    /// and <see cref="ScreenRegion.Y"/> may be negative when secondary monitors
    /// are positioned to the left of / above the primary monitor.
    /// </summary>
    /// <param name="region">Bounds (in physical pixels) of the captured area.</param>
    /// <returns>A frozen <see cref="BitmapSource"/> containing the screen pixels.</returns>
    BitmapSource CaptureVirtualScreen(out ScreenRegion region);
}
