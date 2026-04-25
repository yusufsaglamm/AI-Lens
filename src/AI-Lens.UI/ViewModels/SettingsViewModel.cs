using System;
using System.Collections.ObjectModel;
using AILens.AI.Gemini;
using AILens.Core.Hotkeys;
using AILens.UI.Configuration;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;

namespace AILens.UI.ViewModels;

/// <summary>
/// Backs <c>SettingsWindow</c>. Exposes editable copies of the user-facing
/// settings (API key, model, hotkey, autostart) and a single
/// <see cref="SaveCommand"/> that persists them via
/// <see cref="UserSettingsService"/> + <see cref="AutoStartService"/>.
/// The host's <c>IOptionsMonitor</c> picks up the JSON change and
/// propagates new option values to the rest of the app — no restart
/// required.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly UserSettingsService _userSettings;
    private readonly AutoStartService _autoStart;
    private readonly IOptionsMonitor<GeminiOptions> _geminiMonitor;
    private readonly IOptionsMonitor<HotkeyOptions> _hotkeyMonitor;

    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private string _model = "gemini-1.5-flash";
    [ObservableProperty] private int _maxOutputTokens = 1024;

    [ObservableProperty] private string _hotkeyModifiers = "Alt";
    [ObservableProperty] private string _hotkeyKey = "Space";
    [ObservableProperty] private string _hotkeyDisplay = "Alt+Space";
    [ObservableProperty] private bool _isCapturingHotkey;

    [ObservableProperty] private bool _startWithWindows;

    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private bool _hasError;

    /// <summary>Allowed model dropdown values. Editable so power users can paste any model name.</summary>
    public ObservableCollection<string> AvailableModels { get; } = new()
    {
        "gemini-1.5-flash",
        "gemini-1.5-flash-8b",
        "gemini-1.5-pro",
        "gemini-2.0-flash",
    };

    /// <summary>
    /// Raised after a successful save (or cancel) so the host window can close itself.
    /// </summary>
    public event EventHandler? SaveCompleted;

    public SettingsViewModel(
        UserSettingsService userSettings,
        AutoStartService autoStart,
        IOptionsMonitor<GeminiOptions> geminiMonitor,
        IOptionsMonitor<HotkeyOptions> hotkeyMonitor)
    {
        _userSettings = userSettings ?? throw new ArgumentNullException(nameof(userSettings));
        _autoStart = autoStart ?? throw new ArgumentNullException(nameof(autoStart));
        _geminiMonitor = geminiMonitor ?? throw new ArgumentNullException(nameof(geminiMonitor));
        _hotkeyMonitor = hotkeyMonitor ?? throw new ArgumentNullException(nameof(hotkeyMonitor));

        LoadFromCurrentOptions();
    }

    /// <summary>Pulls the live <see cref="IOptionsMonitor{T}"/> snapshots into the editable fields.</summary>
    public void LoadFromCurrentOptions()
    {
        var ai = _geminiMonitor.CurrentValue;
        var hk = _hotkeyMonitor.CurrentValue;

        ApiKey = ai.ApiKey ?? string.Empty;
        Model = string.IsNullOrWhiteSpace(ai.Model) ? "gemini-1.5-flash" : ai.Model;
        MaxOutputTokens = ai.MaxOutputTokens > 0 ? ai.MaxOutputTokens : 1024;

        HotkeyModifiers = hk.Modifiers ?? "Alt";
        HotkeyKey = hk.Key ?? "Space";
        HotkeyDisplay = hk.ToDisplayString();

        // Autostart state lives in the registry, not in the JSON config —
        // re-read each time the window opens so external Task Manager edits
        // are reflected.
        StartWithWindows = _autoStart.IsEnabled();
    }

    /// <summary>
    /// Called by the View when the user presses a key combination after
    /// clicking "Yeniden ata". Updates the in-flight hotkey fields without
    /// persisting anything yet — that happens on Save.
    /// </summary>
    public void CaptureHotkey(string modifiers, string key)
    {
        HotkeyModifiers = modifiers;
        HotkeyKey = key;
        HotkeyDisplay = new HotkeyOptions { Modifiers = modifiers, Key = key }.ToDisplayString();
        IsCapturingHotkey = false;
    }

    [RelayCommand]
    private void StartCaptureHotkey() => IsCapturingHotkey = true;

    [RelayCommand]
    private void Save()
    {
        try
        {
            var gemini = new GeminiOptions
            {
                ApiKey = ApiKey?.Trim() ?? string.Empty,
                Model = string.IsNullOrWhiteSpace(Model) ? "gemini-1.5-flash" : Model,
                MaxOutputTokens = MaxOutputTokens > 0 ? MaxOutputTokens : 1024,
                BaseUrl = _geminiMonitor.CurrentValue.BaseUrl,
                Temperature = _geminiMonitor.CurrentValue.Temperature,
                RequestTimeout = _geminiMonitor.CurrentValue.RequestTimeout,
            };
            var hotkey = new HotkeyOptions
            {
                Modifiers = HotkeyModifiers,
                Key = HotkeyKey,
            };

            _userSettings.SaveGeminiAndHotkey(gemini, hotkey);

            // Apply autostart AFTER persisting JSON so a registry-write
            // failure (rare, but possible under group-policy lockdowns)
            // doesn't roll back the user's other edits.
            _autoStart.Apply(StartWithWindows);

            HasError = false;
            StatusMessage = "Kaydedildi.";
            SaveCompleted?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            HasError = true;
            StatusMessage = $"Kaydedilemedi: {ex.Message}";
        }
    }

    [RelayCommand]
    private void Cancel() => SaveCompleted?.Invoke(this, EventArgs.Empty);
}
