using System;
using System.Windows.Input;

namespace AILens.Core.Hotkeys;

/// <summary>
/// JSON-friendly representation of a global hotkey. Used as the bound type
/// for the <c>"Hotkey"</c> configuration section so the settings UI can
/// persist the user's choice and <c>IOptionsMonitor&lt;HotkeyOptions&gt;</c>
/// can fire change notifications when the file is updated.
/// </summary>
/// <remarks>
/// We don't bind <see cref="HotkeyDefinition"/> directly because
/// <see cref="ModifierKeys"/> and <see cref="Key"/> are flag/enum types that
/// don't serialise cleanly through plain <c>System.Text.Json</c> without
/// custom converters — and configuration binding doesn't run those.
/// Strings are simpler and roundtrip via <see cref="Enum.TryParse"/>.
/// </remarks>
public sealed class HotkeyOptions
{
    /// <summary>The configuration section name in <c>settings.json</c>.</summary>
    public const string SectionName = "Hotkey";

    /// <summary>
    /// Modifier keys formatted as a comma-separated <see cref="ModifierKeys"/>
    /// flag string, e.g. <c>"Alt"</c> or <c>"Control, Shift"</c>.
    /// </summary>
    public string Modifiers { get; set; } = "Alt";

    /// <summary>Main key, parsed against the <see cref="Key"/> enum (e.g. <c>"Space"</c>).</summary>
    public string Key { get; set; } = "Space";

    /// <summary>
    /// Parses the string fields into a strongly-typed
    /// <see cref="HotkeyDefinition"/>. Falls back to
    /// <see cref="HotkeyDefinition.AltSpace"/> when either field is unparsable —
    /// the alternative would be to crash the app on a malformed settings file.
    /// </summary>
    public HotkeyDefinition ToDefinition()
    {
        if (!Enum.TryParse<ModifierKeys>(Modifiers, ignoreCase: true, out var mods))
            mods = ModifierKeys.Alt;
        if (!Enum.TryParse<Key>(Key, ignoreCase: true, out var key))
            key = System.Windows.Input.Key.Space;

        return new HotkeyDefinition(mods, key);
    }

    /// <summary>Builds a string representation suitable for showing the user, e.g. <c>"Alt+Space"</c>.</summary>
    public string ToDisplayString()
    {
        var def = ToDefinition();
        return $"{def.Modifiers.ToString().Replace(", ", "+")}+{def.Key}";
    }

    /// <summary>Round-trips a <see cref="HotkeyDefinition"/> back into JSON-friendly fields.</summary>
    public static HotkeyOptions FromDefinition(HotkeyDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new HotkeyOptions
        {
            Modifiers = definition.Modifiers.ToString(),
            Key = definition.Key.ToString(),
        };
    }
}
