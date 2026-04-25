using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace AILens.UI.Configuration;

/// <summary>
/// Toggles "start AI-Lens automatically when Windows starts" by writing a
/// per-user run-key under
/// <c>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</c>.
/// </summary>
/// <remarks>
/// <para>
/// Per-user (HKCU) is used on purpose: HKLM would require admin elevation
/// to write, which the tray app doesn't have. HKCU also means the Windows
/// boot sequence skips this entry when a different user logs in, which is
/// the expected user-facing behaviour.
/// </para>
/// <para>
/// The value stored is the absolute path to the currently running
/// executable, surrounded with double quotes so paths containing spaces
/// (e.g. <c>C:\Program Files\…</c>) survive Windows' run-key parser.
/// </para>
/// </remarks>
public sealed class AutoStartService
{
    /// <summary>Subkey that Windows reads on user login.</summary>
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>Value name written under the run key. Must match across reads/writes.</summary>
    private const string ValueName = "AI-Lens";

    /// <summary>
    /// Returns true when the current executable is registered to start
    /// with Windows for the current user (regardless of which path is
    /// stored — a stale path from an old install still counts as "on").
    /// </summary>
    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        var value = key?.GetValue(ValueName) as string;
        return !string.IsNullOrWhiteSpace(value);
    }

    /// <summary>
    /// Adds (or refreshes) the run-key entry pointing at the currently
    /// running executable. Idempotent — calling twice is a no-op the
    /// second time around.
    /// </summary>
    public void Enable()
    {
        var executablePath = ResolveCurrentExecutablePath();

        // CreateSubKey opens-or-creates with write access — exactly what we
        // want, since the Run key always exists on Windows but we still
        // need write permission to set our value.
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException(
                $"Could not open HKCU\\{RunKeyPath} for writing.");

        // Quote the path so spaces in directory names don't truncate the
        // command line when Windows hands it to CreateProcess.
        key.SetValue(ValueName, $"\"{executablePath}\"", RegistryValueKind.String);
    }

    /// <summary>
    /// Removes the run-key entry. Safe to call when the entry does not
    /// exist — does nothing in that case.
    /// </summary>
    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        if (key is null) return;

        // throwOnMissingValue=false: avoid an exception when the user
        // clicks "off" twice in a row, or when the entry was never set.
        key.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    /// <summary>
    /// Convenience wrapper that maps a boolean intent (from the Settings
    /// checkbox) to <see cref="Enable"/> / <see cref="Disable"/>.
    /// </summary>
    public void Apply(bool shouldStartWithWindows)
    {
        if (shouldStartWithWindows) Enable();
        else Disable();
    }

    /// <summary>
    /// Picks the path Windows should launch on login. <see cref="Process.MainModule"/>
    /// returns the .exe even when the app was started via <c>dotnet run</c>
    /// (in which case the path lives under the build output, which is fine
    /// for dev — production users will be running a published .exe directly).
    /// Falls back to <see cref="Environment.ProcessPath"/> on rare hosts
    /// where MainModule isn't accessible.
    /// </summary>
    private static string ResolveCurrentExecutablePath()
    {
        try
        {
            var mainModule = Process.GetCurrentProcess().MainModule;
            if (mainModule?.FileName is { Length: > 0 } fileName)
                return fileName;
        }
        catch
        {
            // Fall through to the env-var fallback below.
        }

        var fromEnv = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(fromEnv) && File.Exists(fromEnv))
            return fromEnv!;

        throw new InvalidOperationException(
            "Could not resolve the path to the currently running AI-Lens executable.");
    }
}
