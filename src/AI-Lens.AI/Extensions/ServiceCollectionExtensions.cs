using System;
using AILens.AI.Gemini;
using AILens.Core.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AILens.AI.Extensions;

/// <summary>
/// DI helpers for wiring the AI provider implementations into the host.
/// Each provider is registered through its own extension so the UI can
/// pick exactly the ones it needs.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Google Gemini Vision client. Reads <see cref="GeminiOptions"/>
    /// from the supplied configuration section (default: <c>Gemini</c>) and
    /// configures a named <see cref="System.Net.Http.HttpClient"/> with the
    /// correct base URL and timeout. The API key is attached per-request
    /// (as a <c>?key=</c> query parameter) by <see cref="GeminiVisionService"/>
    /// from the latest <see cref="IOptionsMonitor{T}"/> snapshot, so a key
    /// rotation through the Settings window takes effect immediately.
    /// </summary>
    public static IServiceCollection AddGeminiVision(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = GeminiOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<GeminiOptions>()
            .Bind(configuration.GetSection(sectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "Gemini:Model must be set.")
            .Validate(o => o.BaseUrl is not null, "Gemini:BaseUrl must be set.");

        services
            .AddHttpClient(GeminiVisionService.HttpClientName, (sp, http) =>
            {
                // BaseAddress + Timeout are pinned at handler-creation time;
                // the API key is intentionally NOT baked here so a settings
                // change takes effect without rebuilding the HttpClient
                // handler cache. GeminiVisionService attaches ?key=... per
                // request from IOptionsMonitor.CurrentValue.
                var opt = sp.GetRequiredService<IOptions<GeminiOptions>>().Value;
                http.BaseAddress = opt.BaseUrl;
                http.Timeout = opt.RequestTimeout;
                http.DefaultRequestHeaders.UserAgent.ParseAdd("AI-Lens/0.1");
            });

        services.AddSingleton<IVisionService, GeminiVisionService>();
        return services;
    }
}
