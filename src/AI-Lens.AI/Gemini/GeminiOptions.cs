using System;

namespace AILens.AI.Gemini;

/// <summary>
/// Strongly-typed configuration for the Google Gemini Vision client.
/// Bound from the <c>Gemini</c> section of <c>appsettings.json</c>
/// (or, in development, from <c>dotnet user-secrets</c>).
/// </summary>
public sealed class GeminiOptions
{
    /// <summary>The configuration section name in <c>appsettings.json</c>.</summary>
    public const string SectionName = "Gemini";

    /// <summary>
    /// Google AI Studio API key. Never check this into source control —
    /// load from user-secrets in dev (<c>dotnet user-secrets set "Gemini:ApiKey" "..."</c>),
    /// from the in-app Settings window, or from environment / secret store in production.
    /// Get a key at <see href="https://aistudio.google.com/app/apikey"/>.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Vision-capable Gemini model. <c>gemini-2.5-flash</c> is the
    /// price-performance sweet spot and the default; <c>gemini-2.5-pro</c>
    /// for higher-quality OCR / reasoning, <c>gemini-2.5-flash-lite</c>
    /// for cheap/fast. The 1.5 family was retired in 2025 and Google now
    /// returns <c>404 model not found</c> for new projects requesting it.
    /// </summary>
    public string Model { get; set; } = "gemini-2.5-flash";

    /// <summary>
    /// Generative Language API base URL. Override for proxying or for
    /// future-version pinning (e.g. <c>v1</c> instead of <c>v1beta</c>).
    /// </summary>
    public Uri BaseUrl { get; set; } = new("https://generativelanguage.googleapis.com/v1beta/");

    /// <summary>Default cap on response length (tokens). UI requests can override per-call.</summary>
    public int MaxOutputTokens { get; set; } = 1024;

    /// <summary>HTTP timeout for a single Vision call.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Sampling temperature. 0.0 = deterministic, 1.0 = creative.
    /// We default to 0.2 because OCR / "read this text" benefits from
    /// faithful low-variance output.
    /// </summary>
    public double Temperature { get; set; } = 0.2;
}
