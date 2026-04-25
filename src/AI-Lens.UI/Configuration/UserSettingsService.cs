using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using AILens.AI.Gemini;
using AILens.Core.Hotkeys;

namespace AILens.UI.Configuration;

/// <summary>
/// Persists user-editable application settings to <c>%APPDATA%\AI-Lens\settings.json</c>.
/// The same file is loaded by the host's <see cref="Microsoft.Extensions.Configuration.IConfiguration"/>
/// pipeline at startup with <c>reloadOnChange: true</c>, so saving here
/// automatically fires <see cref="Microsoft.Extensions.Options.IOptionsMonitor{T}"/>
/// updates throughout the app.
/// </summary>
public sealed class UserSettingsService
{
    /// <summary>Sub-directory under <c>%APPDATA%</c> that hosts the settings file.</summary>
    public const string AppFolderName = "AI-Lens";

    /// <summary>The settings file we write to (and the host watches).</summary>
    public const string FileName = "settings.json";

    private static readonly JsonSerializerOptions WriterOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = null, // preserve PascalCase to match the typed options classes
    };

    /// <summary>
    /// Absolute path to the settings file. Created lazily on first save.
    /// </summary>
    public string FilePath { get; }

    public UserSettingsService(string? overridePath = null)
    {
        if (!string.IsNullOrWhiteSpace(overridePath))
        {
            FilePath = overridePath!;
            return;
        }

        var appData = Environment.GetFolderPath(
            Environment.SpecialFolder.ApplicationData,
            Environment.SpecialFolderOption.Create);
        var folder = Path.Combine(appData, AppFolderName);
        FilePath = Path.Combine(folder, FileName);
    }

    /// <summary>
    /// Loads existing settings (or an empty <see cref="JsonObject"/> if the
    /// file doesn't yet exist / is malformed). Callers can then read individual
    /// option groups via <see cref="JsonNode"/> indexing.
    /// </summary>
    public JsonObject LoadOrCreate()
    {
        if (!File.Exists(FilePath))
            return new JsonObject();

        try
        {
            var json = File.ReadAllText(FilePath);
            if (string.IsNullOrWhiteSpace(json)) return new JsonObject();
            return JsonNode.Parse(json) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            // Corrupt file — start fresh rather than crash the app.
            return new JsonObject();
        }
    }

    /// <summary>
    /// Atomically writes <paramref name="root"/> to <see cref="FilePath"/>.
    /// Uses a temp-file + rename so a crash mid-write can't leave the user
    /// with a half-written settings file (which would then be wiped by
    /// <see cref="LoadOrCreate"/> on next launch).
    /// </summary>
    public void Save(JsonObject root)
    {
        ArgumentNullException.ThrowIfNull(root);

        var dir = Path.GetDirectoryName(FilePath)!;
        Directory.CreateDirectory(dir);

        var tempPath = FilePath + ".tmp";
        File.WriteAllText(tempPath, root.ToJsonString(WriterOptions));

        // Move replaces atomically on Windows when both paths are on the
        // same volume (which they always are for files under %APPDATA%).
        if (File.Exists(FilePath))
            File.Replace(tempPath, FilePath, destinationBackupFileName: null);
        else
            File.Move(tempPath, FilePath);
    }

    /// <summary>
    /// Convenience: load, mutate the Gemini + Hotkey sub-objects, save.
    /// Other top-level keys (logging config, etc.) are preserved untouched.
    /// </summary>
    public void SaveGeminiAndHotkey(GeminiOptions gemini, HotkeyOptions hotkey)
    {
        ArgumentNullException.ThrowIfNull(gemini);
        ArgumentNullException.ThrowIfNull(hotkey);

        var root = LoadOrCreate();

        root[GeminiOptions.SectionName] = new JsonObject
        {
            ["ApiKey"] = gemini.ApiKey,
            ["Model"] = gemini.Model,
            ["BaseUrl"] = gemini.BaseUrl?.ToString() ?? "https://generativelanguage.googleapis.com/v1beta/",
            ["MaxOutputTokens"] = gemini.MaxOutputTokens,
            ["Temperature"] = gemini.Temperature,
        };

        root[HotkeyOptions.SectionName] = new JsonObject
        {
            ["Modifiers"] = hotkey.Modifiers,
            ["Key"] = hotkey.Key,
        };

        Save(root);
    }
}
