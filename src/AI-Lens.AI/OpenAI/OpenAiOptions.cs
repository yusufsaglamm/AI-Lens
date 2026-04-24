using System;

namespace AILens.AI.OpenAI;

/// <summary>
/// Strongly-typed configuration for the OpenAI Vision client.
/// Bound from the <c>OpenAI</c> section of <c>appsettings.json</c>
/// (or, in development, from <c>dotnet user-secrets</c>).
/// </summary>
public sealed class OpenAiOptions
{
    /// <summary>The configuration section name in <c>appsettings.json</c>.</summary>
    public const string SectionName = "OpenAI";

    /// <summary>
    /// Bearer token for the OpenAI API. Never check this into source control —
    /// load from user-secrets in dev (<c>dotnet user-secrets set "OpenAI:ApiKey" "sk-..."</c>)
    /// or from environment / secret store in production.
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Vision-capable model. <c>gpt-4o-mini</c> is the cheap default;
    /// upgrade to <c>gpt-4o</c> for higher-quality OCR / reasoning.
    /// </summary>
    public string Model { get; set; } = "gpt-4o-mini";

    /// <summary>OpenAI API base URL. Override when proxying through Azure or a gateway.</summary>
    public Uri BaseUrl { get; set; } = new("https://api.openai.com/v1/");

    /// <summary>Default cap on response length (tokens). UI requests can override per-call.</summary>
    public int MaxOutputTokens { get; set; } = 1024;

    /// <summary>HTTP timeout for a single Vision call.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Image-detail hint sent to OpenAI. <c>auto</c> lets the model decide;
    /// <c>high</c> consumes ~4× more tokens but reads small text reliably.
    /// </summary>
    public string ImageDetail { get; set; } = "auto";
}
