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
    public BitmapSource CapturePrimaryScreen(out ScreenRegion region)
    {
        // Read primary monitor size in physical pixels via Win32 — avoids a
        // dependency on System.Windows.Forms.Screen and stays correct under
        // Per-Monitor DPI Awareness V2 (set at app startup).
        var width = NativeMethods.GetSystemMetrics(NativeMethods.SM_CXSCREEN);
        var height = NativeMethods.GetSystemMetrics(NativeMethods.SM_CYSCREEN);

        if (width <= 0 || height <= 0)
        {
            throw new InvalidOperationException(
                $"Primary screen reported invalid dimensions ({width}x{height}).");
        }

        region = new ScreenRegion(0, 0, width, height);

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(
                sourceX: 0,
                sourceY: 0,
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
