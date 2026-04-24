using System;
using System.Collections.ObjectModel;
using System.Windows.Input;
using AILens.AI.OpenAI;
using AILens.Core.Hotkeys;
using AILens.UI.Configuration;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Options;

namespace AILens.UI.ViewModels;

/// <summary>
/// Backs <c>SettingsWindow</c>. Exposes editable copies of the user-facing
/// settings (API key, model, hotkey) and a single <see cref="SaveCommand"/>
/// that persists them via <see cref="UserSettingsService"/>. The host's
/// <c>IOptionsMonitor</c> picks up the file change and propagates the new
/// values to the rest of the app — no restart required.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly UserSettingsService _userSettings;
    private readonly IOptionsMonitor<OpenAiOptions> _openAiMonitor;
    private readonly IOptionsMonitor<HotkeyOptions> _hotkeyMonitor;

    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private string _model = "gpt-4o-mini";
    [ObservableProperty] private string _imageDetail = "auto";
    [ObservableProperty] private int _maxOutputTokens = 1024;

    [ObservableProperty] private string _hotkeyModifiers = "Alt";
    [ObservableProperty] private string _hotkeyKey = "Space";
    [ObservableProperty] private string _hotkeyDisplay = "Alt+Space";
    [ObservableProperty] private bool _isCapturingHotkey;

    [ObservableProperty] private string? _statusMessage;
    [ObservableProperty] private bool _hasError;

    /// <summary>Allowed model dropdown values.</summary>
    public ObservableCollection<string> AvailableModels { get; } = new()
    {
        "gpt-4o-mini",
        "gpt-4o",
        "gpt-4.1-mini",
    };

    /// <summary>Allowed image-detail dropdown values.</summary>
    public ObservableCollection<string> AvailableImageDetails { get; } = new()
    {
        "auto",
        "low",
        "high",
    };

    /// <summary>
    /// Raised after a successful save so the host window can close itself.
    /// </summary>
    public event EventHandler? SaveCompleted;

    public SettingsViewModel(
        UserSettingsService userSettings,
        IOptionsMonitor<OpenAiOptions> openAiMonitor,
        IOptionsMonitor<HotkeyOptions> hotkeyMonitor)
    {
        _userSettings = userSettings ?? throw new ArgumentNullException(nameof(userSettings));
        _openAiMonitor = openAiMonitor ?? throw new ArgumentNullException(nameof(openAiMonitor));
        _hotkeyMonitor = hotkeyMonitor ?? throw new ArgumentNullException(nameof(hotkeyMonitor));

        LoadFromCurrentOptions();
    }

    /// <summary>Pulls the live <see cref="IOptionsMonitor{T}"/> snapshots into the editable fields.</summary>
    public void LoadFromCurrentOptions()
    {
        var ai = _openAiMonitor.CurrentValue;
        var hk = _hotkeyMonitor.CurrentValue;

        ApiKey = ai.ApiKey ?? string.Empty;
        Model = string.IsNullOrWhiteSpace(ai.Model) ? "gpt-4o-mini" : ai.Model;
        ImageDetail = string.IsNullOrWhiteSpace(ai.ImageDetail) ? "auto" : ai.ImageDetail;
        MaxOutputTokens = ai.MaxOutputTokens > 0 ? ai.MaxOutputTokens : 1024;

        HotkeyModifiers = hk.Modifiers ?? "Alt";
        HotkeyKey = hk.Key ?? "Space";
        HotkeyDisplay = hk.ToDisplayString();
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
            var openAi = new OpenAiOptions
            {
                ApiKey = ApiKey?.Trim() ?? string.Empty,
                Model = string.IsNullOrWhiteSpace(Model) ? "gpt-4o-mini" : Model,
                ImageDetail = string.IsNullOrWhiteSpace(ImageDetail) ? "auto" : ImageDetail,
                MaxOutputTokens = MaxOutputTokens > 0 ? MaxOutputTokens : 1024,
                BaseUrl = _openAiMonitor.CurrentValue.BaseUrl,
            };
            var hotkey = new HotkeyOptions
            {
                Modifiers = HotkeyModifiers,
                Key = HotkeyKey,
            };

            _userSettings.SaveOpenAiAndHotkey(openAi, hotkey);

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
