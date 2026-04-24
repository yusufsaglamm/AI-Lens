using System;
using System.Windows;
using System.Windows.Input;
using AILens.UI.ViewModels;

namespace AILens.UI.Views;

/// <summary>
/// Code-behind for <c>SettingsWindow</c>. Two responsibilities only:
/// <list type="bullet">
///   <item>Bridge the <see cref="System.Windows.Controls.PasswordBox"/> (which
///         intentionally cannot be data-bound for security reasons) to the
///         <see cref="SettingsViewModel.ApiKey"/> string property.</item>
///   <item>Capture the next key combination when the user clicks
///         "Yeniden ata" and forward it to
///         <see cref="SettingsViewModel.CaptureHotkey"/>.</item>
/// </list>
/// All real logic lives in the VM.
/// </summary>
public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _vm;

    public SettingsWindow(SettingsViewModel vm)
    {
        ArgumentNullException.ThrowIfNull(vm);
        _vm = vm;
        InitializeComponent();
        DataContext = vm;

        _vm.SaveCompleted += (_, _) => Close();

        Loaded += (_, _) =>
        {
            // PasswordBox doesn't support binding the password property
            // (Microsoft's stance: Password should never live in a heap-string
            // for longer than necessary). Pre-populate it from the VM here
            // and read it back in OnSaveClick.
            ApiKeyBox.Password = _vm.ApiKey ?? string.Empty;
        };

        // Listen for raw keypresses so the user can re-bind the hotkey.
        // We hook PreviewKeyDown so the keystroke doesn't accidentally trigger
        // a default WPF action (e.g. focus traversal on Tab).
        PreviewKeyDown += OnPreviewKeyDown;
    }

    /// <summary>
    /// Pulls the current PasswordBox content into the VM, then runs the VM's
    /// <see cref="SettingsViewModel.SaveCommand"/>. Doing it from code-behind
    /// avoids the PasswordBox-binding security concern.
    /// </summary>
    private void OnSaveClick(object sender, RoutedEventArgs e)
    {
        _vm.ApiKey = ApiKeyBox.Password;
        if (_vm.SaveCommand.CanExecute(null))
            _vm.SaveCommand.Execute(null);
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_vm.IsCapturingHotkey) return;

        // Wait until a non-modifier key arrives — otherwise pressing just
        // "Ctrl" on its own would register as the hotkey.
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (IsModifierKey(key)) return;

        var modifiers = Keyboard.Modifiers;
        if (modifiers == ModifierKeys.None)
        {
            // Hotkey without modifiers is rejected — Win32 RegisterHotKey
            // would let it through but it would conflict with normal typing.
            return;
        }

        _vm.CaptureHotkey(modifiers.ToString(), key.ToString());
        e.Handled = true;
    }

    private static bool IsModifierKey(Key k) =>
        k is Key.LeftCtrl or Key.RightCtrl
          or Key.LeftAlt or Key.RightAlt
          or Key.LeftShift or Key.RightShift
          or Key.LWin or Key.RWin
          or Key.System;
}
