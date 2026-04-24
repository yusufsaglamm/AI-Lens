using System;
using System.Windows;
using System.Windows.Input;
using AILens.UI.ViewModels;

namespace AILens.UI.Views;

/// <summary>
/// Code-behind is intentionally minimal: it only translates raw input events
/// (mouse drag, key presses) into method calls on <see cref="OverlayViewModel"/>.
/// All state and decisions live in the VM. This is the orthodox MVVM stance —
/// pure UI input handling that contains zero business logic is acceptable in
/// code-behind, since wrapping every <c>MouseMove</c> in an attached behavior
/// adds more friction than it removes.
/// </summary>
public partial class OverlayWindow : Window
{
    private OverlayViewModel? _vm;

    public OverlayWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => HookViewModel();
    }

    private void HookViewModel()
    {
        // Detach previous VM events to avoid leaks when DataContext changes.
        if (_vm is not null)
        {
            _vm.SelectionCompleted -= OnSelectionCompleted;
            _vm.SelectionCancelled -= OnSelectionCancelled;
        }

        _vm = DataContext as OverlayViewModel;
        if (_vm is null) return;

        _vm.SelectionCompleted += OnSelectionCompleted;
        _vm.SelectionCancelled += OnSelectionCancelled;
    }

    private void OnSelectionCompleted(object? sender, RegionSelectedEventArgs e)
        => Close();

    private void OnSelectionCancelled(object? sender, EventArgs e)
        => Close();

    // ---- input handlers (pure forwarding to the VM) ---------------------

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (_vm is null) return;

        if (e.Key == Key.Escape)
        {
            _vm.Cancel();
            e.Handled = true;
        }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_vm is null) return;
        CaptureMouse();
        _vm.BeginSelection(e.GetPosition(RootGrid));
    }

    private void Window_MouseMove(object sender, MouseEventArgs e)
    {
        if (_vm is null) return;
        if (e.LeftButton != MouseButtonState.Pressed) return;
        _vm.UpdateSelection(e.GetPosition(RootGrid));
    }

    private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_vm is null) return;
        ReleaseMouseCapture();
        _vm.CompleteSelection();
    }

    private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_vm is null) return;
        // Right-click is a quick-cancel without reaching for ESC.
        _vm.Cancel();
        e.Handled = true;
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        // If the user clicks away (e.g. Win+D, Alt+Tab), treat it as cancel —
        // the overlay would otherwise linger invisibly on top of other windows.
        _vm?.Cancel();
    }
}
