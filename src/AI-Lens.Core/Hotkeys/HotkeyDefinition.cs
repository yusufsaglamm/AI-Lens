using System.Windows.Input;

namespace AILens.Core.Hotkeys;

/// <summary>
/// Immutable descriptor for a global hotkey combination
/// (modifier keys + main key). Decoupled from any specific hotkey library
/// so the rest of the codebase does not depend on NHotkey types.
/// </summary>
public sealed record HotkeyDefinition(ModifierKeys Modifiers, Key Key)
{
    /// <summary>The default trigger for AI-Lens: <c>Alt + Space</c>.</summary>
    public static HotkeyDefinition AltSpace { get; } =
        new(ModifierKeys.Alt, Key.Space);

    public override string ToString() => $"{Modifiers}+{Key}";
}
