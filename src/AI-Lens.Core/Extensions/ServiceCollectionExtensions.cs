using AILens.Core.Capture;
using AILens.Core.Hotkeys;
using AILens.Core.Interop;
using Microsoft.Extensions.DependencyInjection;

namespace AILens.Core.Extensions;

/// <summary>
/// DI helpers used by the UI project's composition root.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the default AI-Lens.Core services:
    /// <list type="bullet">
    ///   <item><see cref="IHotkeyService"/> → <see cref="NHotkeyService"/></item>
    ///   <item><see cref="IScreenCaptureService"/> → <see cref="GdiScreenCaptureService"/></item>
    ///   <item><see cref="HotkeyScreenCaptureService"/> coordinator (singleton)</item>
    /// </list>
    /// </summary>
    public static IServiceCollection AddAiLensCore(this IServiceCollection services)
    {
        services.AddSingleton<IHotkeyService, NHotkeyService>();
        services.AddSingleton<IScreenCaptureService, GdiScreenCaptureService>();
        services.AddSingleton<HotkeyScreenCaptureService>();
        return services;
    }

    /// <summary>
    /// Opts the process into Per-Monitor DPI Awareness V2 so that screen
    /// captures return physical pixels on HiDPI displays. Must be called
    /// once, very early in <c>App.OnStartup</c>, before any window is shown.
    /// </summary>
    public static void EnablePerMonitorDpiAwareness()
    {
        // Best-effort: ignored on Win10 versions older than 1607.
        NativeMethods.SetProcessDpiAwarenessContext(
            NativeMethods.DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);
    }
}
