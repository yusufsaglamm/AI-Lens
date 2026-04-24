using System;
using System.Windows;
using System.Windows.Input;
using AILens.UI.ViewModels;

namespace AILens.UI.Views;

/// <summary>
/// Code-behind for the transparent fullscreen overlay window.
/// All "real" logic lives in <see cref="OverlayViewModel"/>; this class only
/// translates raw input gestures into VM method calls and observes a single
/// VM event (<see cref="OverlayViewModel.OverlayDismissed"/>) to close itself.
///
/// Crucially we do NOT close the window when a selection completes — the AI
/// result panel is rendered inside this overlay, so the window stays open
/// until the user explicitly dismisses it (ESC / right-click / loss of focus
/// while no result is on screen).
/// </summary>
public partial class OverlayWindow : Window
{
    private readonly OverlayViewModel _vm;

    public OverlayWindow(OverlayViewModel vm)
    {
        ArgumentNullException.ThrowIfNull(vm);
        _vm = vm;
        InitializeComponent();
        DataContext = vm;

        _vm.OverlayDismissed += OnOverlayDismissed;

        Loaded += (_, _) =>
        {
            // Make sure the overlay actually has keyboard focus so ESC works
            // even if it stole focus from another foreground window.
            Activate();
            Focus();
        };

        Closed += (_, _) =>
        {
            _vm.OverlayDismissed -= OnOverlayDismissed;
        };
    }

    private void OnOverlayDismissed(object? sender, EventArgs e) => Close();

    // --- Mouse: rubber-band selection ----------------------------------

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        // While the result panel is visible, ignore stray clicks so the user
        // can scroll inside it / hit Kopyala without accidentally starting
        // a new selection.
        if (_vm.IsResultVisible) return;

        CaptureMouse();
        _vm.BeginSelection(e.GetPosition(this));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_vm.IsSelecting)
            _vm.UpdateSelection(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (IsMouseCaptured) ReleaseMouseCapture();
        _vm.CompleteSelection();
    }

    // --- Keyboard / right-click / focus loss --------------------------

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            _vm.Cancel();
            e.Handled = true;
        }
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonDown(e);
        _vm.Cancel();
        e.Handled = true;
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        // If a result is currently shown, don't auto-dismiss on deactivation —
        // the user might have alt-tabbed to copy the answer. Only close if no
        // selection has been made yet.
        if (!_vm.IsResultVisible)
            _vm.Cancel();
    }
}
