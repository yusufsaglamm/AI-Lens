using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NHotkey;
using NHotkey.Wpf;

namespace AILens.Core.Hotkeys;

/// <summary>
/// <see cref="IHotkeyService"/> implementation backed by NHotkey.Wpf.
/// Wraps <see cref="HotkeyManager"/> so callers never see NHotkey types.
/// </summary>
/// <remarks>
/// NHotkey internally pumps WM_HOTKEY through the WPF message loop, so this
/// service must be constructed on a thread that owns a <see cref="System.Windows.Application"/>
/// (i.e. the UI thread). Registration must also happen after the WPF
/// <c>Application</c> has been instantiated.
/// </remarks>
public sealed class NHotkeyService : IHotkeyService
{
    private readonly Dictionary<string, Action> _callbacks =
        new(StringComparer.Ordinal);
    private readonly ILogger<NHotkeyService> _logger;
    private bool _disposed;

    public NHotkeyService(ILogger<NHotkeyService>? logger = null)
    {
        _logger = logger ?? NullLogger<NHotkeyService>.Instance;
    }

    public void Register(string name, HotkeyDefinition hotkey, Action callback)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(hotkey);
        ArgumentNullException.ThrowIfNull(callback);
        ObjectDisposedException.ThrowIf(_disposed, this);

        _callbacks[name] = callback;

        try
        {
            HotkeyManager.Current.AddOrReplace(
                name, hotkey.Key, hotkey.Modifiers, OnHotkeyPressed);
            _logger.LogInformation(
                "Registered global hotkey '{Name}' = {Hotkey}.", name, hotkey);
        }
        catch (HotkeyAlreadyRegisteredException ex)
        {
            // Another process already owns this combo (very common with Alt+Space).
            _callbacks.Remove(name);
            _logger.LogWarning(ex,
                "Hotkey {Hotkey} is already registered by another process.", hotkey);
            throw;
        }
    }

    public void Unregister(string name)
    {
        if (_disposed) return;
        if (_callbacks.Remove(name))
        {
            HotkeyManager.Current.Remove(name);
            _logger.LogInformation("Unregistered global hotkey '{Name}'.", name);
        }
    }

    private void OnHotkeyPressed(object? sender, HotkeyEventArgs e)
    {
        if (!_callbacks.TryGetValue(e.Name, out var callback))
            return;

        try
        {
            callback();
            e.Handled = true;
        }
        catch (Exception ex)
        {
            // Never let a callback exception bubble into NHotkey's message pump
            // — it would break further hotkey delivery for the whole app.
            _logger.LogError(ex, "Hotkey '{Name}' callback threw.", e.Name);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        foreach (var name in new List<string>(_callbacks.Keys))
        {
            try { HotkeyManager.Current.Remove(name); }
            catch { /* swallow on shutdown */ }
        }
        _callbacks.Clear();
        _disposed = true;
    }
}
