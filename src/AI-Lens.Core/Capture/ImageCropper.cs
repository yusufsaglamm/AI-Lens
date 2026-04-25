using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace AILens.Core.Capture;

/// <summary>
/// Helpers to crop a captured <see cref="BitmapSource"/> down to a user-selected
/// region and to encode it for transport over the wire (e.g. to an AI API).
/// All methods are <c>static</c> and side-effect-free.
/// </summary>
public static class ImageCropper
{
    /// <summary>
    /// Crops <paramref name="source"/> to the supplied pixel-space region.
    /// The result is a frozen <see cref="BitmapSource"/> sharing pixel buffers
    /// with the original where possible (<see cref="CroppedBitmap"/> is a
    /// view, not a copy — until you encode it).
    /// </summary>
    /// <param name="source">Full screen capture (must be frozen for cross-thread use).</param>
    /// <param name="regionInPixels">
    /// Crop bounds in <em>source pixel coordinates</em>. Use
    /// <c>SelectionMappingExtensions.ToSourcePixels</c> in the UI layer to
    /// convert from window-DIP rectangles.
    /// </param>
    public static BitmapSource Crop(BitmapSource source, ScreenRegion regionInPixels)
    {
        ArgumentNullException.ThrowIfNull(source);

        // Clamp to image bounds so a slightly out-of-range selection doesn't throw.
        var x = Math.Clamp(regionInPixels.X, 0, source.PixelWidth - 1);
        var y = Math.Clamp(regionInPixels.Y, 0, source.PixelHeight - 1);
        var w = Math.Clamp(regionInPixels.Width, 1, source.PixelWidth - x);
        var h = Math.Clamp(regionInPixels.Height, 1, source.PixelHeight - y);

        var cropped = new CroppedBitmap(source, new Int32Rect(x, y, w, h));
        cropped.Freeze();
        return cropped;
    }

    /// <summary>
    /// Encodes a <see cref="BitmapSource"/> to PNG bytes — the format we hand
    /// to the AI service. PNG is lossless and accepted by every vision
    /// provider AI-Lens currently supports (Gemini, OpenAI).
    /// </summary>
    public static byte[] EncodeToPng(BitmapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));

        using var ms = new MemoryStream();
        encoder.Save(ms);
        return ms.ToArray();
    }

    /// <summary>
    /// Convenience: crop and encode in one shot. Returns PNG bytes ready
    /// to be base64-encoded for inline upload to a vision API.
    /// </summary>
    public static byte[] CropAndEncodePng(BitmapSource source, ScreenRegion regionInPixels)
        => EncodeToPng(Crop(source, regionInPixels));
}
