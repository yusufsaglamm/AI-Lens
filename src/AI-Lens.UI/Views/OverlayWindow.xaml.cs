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
    private bool _isClosing;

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

        // Track close state so OnKeyDown / OnDeactivated can no-op once the
        // window is already on its way down. Without this guard, ESC could
        // re-enter Cancel() during Close() teardown — every binding that
        // touches the disposed VM throws, which used to bubble up to the WPF
        // dispatcher and terminate the entire app.
        Closing += (_, _) => _isClosing = true;

        Closed += (_, _) =>
        {
            _vm.OverlayDismissed -= OnOverlayDismissed;
        };
    }

    /// <summary>
    /// Closes only this overlay window. Despite the window being the only
    /// visible UI element, the app keeps running because <c>App.xaml</c>
    /// sets <c>ShutdownMode=OnExplicitShutdown</c> and the tray icon owns
    /// the actual exit decision.
    /// </summary>
    private void OnOverlayDismissed(object? sender, EventArgs e)
    {
        if (_isClosing) return;
        Close();
    }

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
            // Mark Handled regardless so the keystroke never bubbles to a
            // parent or to the system. App.Current.Shutdown() is NEVER called
            // from here — only the tray-menu "Çıkış" item ends the process.
            e.Handled = true;
            if (_isClosing) return;
            _vm.Cancel();
        }
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonDown(e);
        e.Handled = true;
        if (_isClosing) return;
        _vm.Cancel();
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        if (_isClosing) return;
        // If a result is currently shown, don't auto-dismiss on deactivation —
        // the user might have alt-tabbed to copy the answer. Only close if no
        // selection has been made yet.
        if (!_vm.IsResultVisible)
            _vm.Cancel();
    }
}
