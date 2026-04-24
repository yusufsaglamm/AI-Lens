using System;
using System.Runtime.InteropServices;

namespace AILens.Core.Interop;

/// <summary>
/// Centralised P/Invoke surface for AI-Lens.Core.
/// Keeping all <c>[DllImport]</c> declarations in a single <c>internal</c> class
/// means the rest of the codebase never sees raw Win32 — any future migration
/// to <c>Microsoft.Windows.CsWin32</c> source generators is a one-file change.
/// </summary>
internal static class NativeMethods
{
    // -- gdi32.dll --------------------------------------------------------

    /// <summary>
    /// Releases the unmanaged GDI handle returned by <c>Bitmap.GetHbitmap()</c>.
    /// Failing to call this leaks a GDI handle on every screen capture.
    /// </summary>
    [DllImport("gdi32.dll", EntryPoint = "DeleteObject", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DeleteObject(IntPtr hObject);

    // -- user32.dll -------------------------------------------------------

    /// <summary>System metric values used with <see cref="GetSystemMetrics"/>.</summary>
    public const int SM_CXSCREEN = 0;
    public const int SM_CYSCREEN = 1;

    /// <summary>
    /// Virtual screen metrics — span across all attached monitors.
    /// X and Y are signed and can be negative when secondary monitors are
    /// positioned to the left of / above the primary monitor.
    /// </summary>
    public const int SM_XVIRTUALSCREEN = 76;
    public const int SM_YVIRTUALSCREEN = 77;
    public const int SM_CXVIRTUALSCREEN = 78;
    public const int SM_CYVIRTUALSCREEN = 79;

    /// <summary>
    /// Returns various system metrics. We use it to read the primary monitor's
    /// physical width/height (in pixels) without taking a dependency on
    /// <c>System.Windows.Forms</c>.
    /// </summary>
    [DllImport("user32.dll", SetLastError = true)]
    public static extern int GetSystemMetrics(int nIndex);

    /// <summary>
    /// Per-Monitor DPI Awareness V2. Setting this once at startup ensures that
    /// <see cref="GetSystemMetrics"/> and screen captures return physical pixels
    /// rather than DPI-scaled logical units on HiDPI displays.
    /// </summary>
    public static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new(-4);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool SetProcessDpiAwarenessContext(IntPtr value);
}
