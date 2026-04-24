using System;
using System.Windows.Media.Imaging;

namespace AILens.Core.Capture;

/// <summary>
/// Payload of <see cref="HotkeyScreenCaptureService.ScreenCaptured"/>.
/// Carries a frozen, cross-thread-safe <see cref="BitmapSource"/> that the
/// UI layer can bind directly to an <c>Image</c> control.
/// </summary>
public sealed class ScreenCapturedEventArgs : EventArgs
{
    public ScreenCapturedEventArgs(
        BitmapSource image,
        ScreenRegion region,
        DateTimeOffset capturedAt)
    {
        Image = image ?? throw new ArgumentNullException(nameof(image));
        Region = region;
        CapturedAt = capturedAt;
    }

    /// <summary>Captured screen image, already <see cref="System.Windows.Freezable.Freeze"/>d.</summary>
    public BitmapSource Image { get; }

    /// <summary>Bounds (in physical pixels) of the captured area.</summary>
    public ScreenRegion Region { get; }

    /// <summary>Wall-clock time at which the capture was taken.</summary>
    public DateTimeOffset CapturedAt { get; }
}

/// <summary>Payload for capture failures.</summary>
public sealed class ScreenCaptureFailedEventArgs : EventArgs
{
    public ScreenCaptureFailedEventArgs(Exception exception)
    {
        Exception = exception ?? throw new ArgumentNullException(nameof(exception));
    }

    public Exception Exception { get; }
}
