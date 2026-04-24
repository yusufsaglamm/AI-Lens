using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using AILens.Core.Interop;

namespace AILens.Core.Capture;

/// <summary>
/// GDI-based primary-screen capture using <see cref="Graphics.CopyFromScreen"/>
/// (which internally calls <c>BitBlt</c>). Works on every Windows version
/// AI-Lens targets and is fast enough for hotkey-driven, on-demand captures.
/// </summary>
/// <remarks>
/// <para>
/// For continuous capture (video, 60+ FPS) prefer the Windows.Graphics.Capture
/// (DWM) backend; this GDI path is intentionally simple and stateless.
/// </para>
/// <para>
/// The returned <see cref="BitmapSource"/> is frozen, making it safe to pass
/// across threads (e.g. from a background capture thread to the UI thread).
/// </para>
/// </remarks>
public sealed class GdiScreenCaptureService : IScreenCaptureService
{
    public BitmapSource CaptureVirtualScreen(out ScreenRegion region)
    {
        // Virtual screen = bounding rect across ALL attached monitors.
        // X / Y can be negative when secondary monitors are positioned to
        // the left of / above the primary one. Per-Monitor DPI Awareness V2
        // (set at app startup) guarantees these values are physical pixels.
        var x = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
        var y = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
        var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
        var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);

        // Some virtualised / RDP environments return zero virtual-screen
        // metrics; fall back to the primary monitor in that case.
        if (width <= 0 || height <= 0)
        {
            width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
            height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);
            x = y = 0;
        }

        if (width <= 0 || height <= 0)
        {
            throw new InvalidOperationException(
                $"Virtual screen reported invalid dimensions ({width}x{height}).");
        }

        region = new ScreenRegion(x, y, width, height);

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            // Source coordinates are in virtual-screen space (can be negative);
            // destination is always 0,0 because we want pixel(0,0) of the
            // bitmap to map to the top-left of the virtual screen.
            graphics.CopyFromScreen(
                sourceX: x,
                sourceY: y,
                destinationX: 0,
                destinationY: 0,
                blockRegionSize: new Size(width, height),
                copyPixelOperation: CopyPixelOperation.SourceCopy);
        }

        return ToFrozenBitmapSource(bitmap);
    }

    /// <summary>
    /// Converts a GDI <see cref="Bitmap"/> into a frozen WPF <see cref="BitmapSource"/>.
    /// Uses <see cref="Imaging.CreateBitmapSourceFromHBitmap"/> (zero-copy when
    /// possible) and explicitly releases the unmanaged HBITMAP afterwards.
    /// </summary>
    private static BitmapSource ToFrozenBitmapSource(Bitmap bitmap)
    {
        var hBitmap = bitmap.GetHbitmap();
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(
                bitmapHandle: hBitmap,
                palette: IntPtr.Zero,
                sourceRect: Int32Rect.Empty,
                sizeOptions: BitmapSizeOptions.FromEmptyOptions());

            // Freezing makes the BitmapSource immutable and cross-thread safe,
            // so we can hand it to the UI thread without marshalling.
            source.Freeze();
            return source;
        }
        finally
        {
            // GetHbitmap returns a fresh GDI handle that the caller owns.
            // Not releasing it leaks a GDI object on every capture.
            NativeMethods.DeleteObject(hBitmap);
        }
    }
}
