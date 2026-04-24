using System;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using AILens.UI.ViewModels;
using Hardcodet.Wpf.TaskbarNotification;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AILens.UI.TrayIcon;

/// <summary>
/// Owns the system-tray <see cref="TaskbarIcon"/>: builds it programmatically
/// (so we don't need a ResourceDictionary in App.xaml), wires its menu to
/// the <see cref="MainWindowViewModel"/>, and disposes it on app exit.
/// </summary>
/// <remarks>
/// Programmatic construction — instead of XAML — keeps tray ownership
/// inside this class. The composition root just calls
/// <see cref="Initialize"/> at startup and <see cref="Dispose"/> on exit.
/// </remarks>
public sealed class TrayIconHost : IDisposable
{
    private readonly IServiceProvider _services;
    private readonly MainWindowViewModel _mainViewModel;
    private readonly ILogger<TrayIconHost> _logger;

    private TaskbarIcon? _taskbarIcon;
    private bool _disposed;

    public TrayIconHost(
        IServiceProvider services,
        MainWindowViewModel mainViewModel,
        ILogger<TrayIconHost>? logger = null)
    {
        _services = services ?? throw new ArgumentNullException(nameof(services));
        _mainViewModel = mainViewModel ?? throw new ArgumentNullException(nameof(mainViewModel));
        _logger = logger ?? NullLogger<TrayIconHost>.Instance;
    }

    /// <summary>
    /// Creates and shows the tray icon. Must be called from the WPF UI thread
    /// after the host has been built.
    /// </summary>
    public void Initialize()
    {
        if (_taskbarIcon is not null) return;

        _taskbarIcon = new TaskbarIcon
        {
            ToolTipText = $"AI-Lens — {_mainViewModel.HotkeyDisplay}",
            IconSource = LoadIconSource(),
            ContextMenu = BuildContextMenu(),
        };

        // Left-click on the tray icon: same as the hotkey.
        _taskbarIcon.TrayLeftMouseUp += (_, _) =>
        {
            try { _mainViewModel.TriggerCaptureNow(); }
            catch (Exception ex) { _logger.LogWarning(ex, "Tray left-click capture failed."); }
        };

        // Reflect hotkey changes in the tooltip without rebuilding the icon.
        _mainViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.HotkeyDisplay))
                _taskbarIcon.ToolTipText = $"AI-Lens — {_mainViewModel.HotkeyDisplay}";
        };

        _logger.LogInformation("Tray icon initialised.");
    }

    private ContextMenu BuildContextMenu()
    {
        var captureItem = new MenuItem { Header = $"Yakala ({_mainViewModel.HotkeyDisplay})" };
        captureItem.Click += (_, _) =>
        {
            try { _mainViewModel.TriggerCaptureNow(); }
            catch (Exception ex) { _logger.LogWarning(ex, "Tray menu capture failed."); }
        };
        // Keep the capture menu's label in sync with the active hotkey.
        _mainViewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainWindowViewModel.HotkeyDisplay))
                captureItem.Header = $"Yakala ({_mainViewModel.HotkeyDisplay})";
        };

        var settingsItem = new MenuItem { Header = "Ayarlar…" };
        settingsItem.Click += (_, _) => _mainViewModel.ShowSettingsCommand.Execute(null);

        var exitItem = new MenuItem { Header = "Çıkış" };
        exitItem.Click += (_, _) => Application.Current.Shutdown();

        var menu = new ContextMenu();
        menu.Items.Add(captureItem);
        menu.Items.Add(settingsItem);
        menu.Items.Add(new Separator());
        menu.Items.Add(exitItem);
        return menu;
    }

    /// <summary>
    /// Resolves the embedded <c>Resources/AI-Lens.ico</c> as a
    /// <see cref="BitmapImage"/>. Hardcodet's <see cref="TaskbarIcon"/> accepts
    /// any <see cref="System.Windows.Media.ImageSource"/>, so we don't need a
    /// <see cref="System.Drawing.Icon"/> instance.
    /// </summary>
    private BitmapImage? LoadIconSource()
    {
        try
        {
            // Pack URI of the embedded resource. Build action is "Resource"
            // (set in the .csproj).
            var uri = new Uri(
                "pack://application:,,,/AI-Lens;component/Resources/AI-Lens.ico",
                UriKind.Absolute);
            return new BitmapImage(uri);
        }
        catch (IOException ex)
        {
            _logger.LogWarning(ex, "Tray icon resource missing — falling back to no icon.");
            return null;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _taskbarIcon?.Dispose();
        _taskbarIcon = null;
    }
}
