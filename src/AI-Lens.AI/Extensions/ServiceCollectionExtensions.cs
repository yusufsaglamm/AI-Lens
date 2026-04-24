using System;
using AILens.AI.OpenAI;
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
    /// Registers the OpenAI Vision client. Reads <see cref="OpenAiOptions"/>
    /// from the supplied configuration section (default: <c>OpenAI</c>) and
    /// configures a named <see cref="System.Net.Http.HttpClient"/> with the
    /// correct base URL, bearer token and timeout.
    /// </summary>
    public static IServiceCollection AddOpenAiVision(
        this IServiceCollection services,
        IConfiguration configuration,
        string sectionName = OpenAiOptions.SectionName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<OpenAiOptions>()
            .Bind(configuration.GetSection(sectionName))
            .Validate(o => !string.IsNullOrWhiteSpace(o.Model), "OpenAI:Model must be set.")
            .Validate(o => o.BaseUrl is not null, "OpenAI:BaseUrl must be set.");

        services
            .AddHttpClient(OpenAiVisionService.HttpClientName, (sp, http) =>
            {
                // BaseAddress + Timeout are pinned at handler-creation time;
                // Authorization is intentionally NOT baked here so a settings
                // change to the API key takes effect without rebuilding the
                // HttpClient handler cache. OpenAiVisionService attaches the
                // bearer token per-request from IOptionsMonitor.CurrentValue.
                var opt = sp.GetRequiredService<IOptions<OpenAiOptions>>().Value;
                http.BaseAddress = opt.BaseUrl;
                http.Timeout = opt.RequestTimeout;
                http.DefaultRequestHeaders.UserAgent.ParseAdd("AI-Lens/0.1");
            });

        services.AddSingleton<IVisionService, OpenAiVisionService>();
        return services;
    }
}
