using System;

namespace AILens.Core.Hotkeys;

/// <summary>
/// Library-agnostic abstraction for registering global hotkeys.
/// The concrete implementation (e.g. <see cref="NHotkeyService"/>) hides
/// the specific hotkey library behind this interface so it can be
/// swapped without touching consumers.
/// </summary>
public interface IHotkeyService : IDisposable
{
    /// <summary>
    /// Registers (or replaces) a global hotkey under the given <paramref name="name"/>.
    /// </summary>
    /// <param name="name">Unique key used to update or unregister the hotkey later.</param>
    /// <param name="hotkey">Modifier + key combination.</param>
    /// <param name="callback">Invoked on the UI thread when the hotkey fires.</param>
    void Register(string name, HotkeyDefinition hotkey, Action callback);

    /// <summary>Unregisters a hotkey previously registered with <see cref="Register"/>.</summary>
    void Unregister(string name);
}
