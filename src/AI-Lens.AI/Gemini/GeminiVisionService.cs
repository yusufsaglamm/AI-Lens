using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AILens.AI.Gemini.Dtos;
using AILens.Core.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AILens.AI.Gemini;

/// <summary>
/// <see cref="IVisionService"/> backed by Google's Generative Language API
/// (Gemini 1.5 / 2.x), <c>:generateContent</c> endpoint, with multi-modal
/// (text + inline image) input.
/// </summary>
/// <remarks>
/// <para>
/// The image is sent as a base64-encoded <c>inline_data</c> part on the
/// user turn. We talk to the REST endpoint directly via
/// <see cref="IHttpClientFactory"/> rather than depending on a third-party
/// SDK — the wire format is stable and a hand-rolled client keeps the
/// dependency surface small.
/// </para>
/// <para>
/// HTTP concerns are delegated to the named client <c>"Gemini"</c>
/// registered in <see cref="Extensions.ServiceCollectionExtensions.AddGeminiVision"/>.
/// </para>
/// </remarks>
public sealed class GeminiVisionService : IVisionService
{
    /// <summary>Named <see cref="HttpClient"/> registration consumed by this service.</summary>
    public const string HttpClientName = "Gemini";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptionsMonitor<GeminiOptions> _optionsMonitor;
    private readonly ILogger<GeminiVisionService> _logger;

    public GeminiVisionService(
        IHttpClientFactory httpClientFactory,
        IOptionsMonitor<GeminiOptions> optionsMonitor,
        ILogger<GeminiVisionService>? logger = null)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _optionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
        _logger = logger ?? NullLogger<GeminiVisionService>.Instance;
    }

    public async Task<VisionResult> AnalyzeAsync(
        VisionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ImageBytes.IsEmpty)
            throw new ArgumentException("ImageBytes cannot be empty.", nameof(request));

        // Pull the latest options snapshot so a settings-window save takes
        // effect on the very next call (no app restart required).
        var options = _optionsMonitor.CurrentValue;
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            throw new InvalidOperationException(
                "Gemini:ApiKey is not configured. Set it in the settings window, "
                + "via dotnet user-secrets, or as an environment variable.");

        var base64 = Convert.ToBase64String(request.ImageBytes.Span);
        var userPrompt = string.IsNullOrWhiteSpace(request.UserPrompt)
            ? PromptTemplates.DefaultUserPrompt
            : request.UserPrompt!;
        // Honour per-action system prompt overrides (set by ActionPrompts.For).
        // Falling back to the generic AI-Lens system prompt keeps every
        // existing call site that doesn't pick an OverlayAction working.
        var systemPrompt = string.IsNullOrWhiteSpace(request.SystemPromptOverride)
            ? PromptTemplates.SystemPrompt
            : request.SystemPromptOverride!;

        var payload = new GenerateContentRequest
        {
            SystemInstruction = new Dtos.Content
            {
                Parts = new[] { Part.Of(systemPrompt) },
            },
            Contents = new[]
            {
                new Dtos.Content
                {
                    Role = "user",
                    Parts = new[]
                    {
                        Part.Of(userPrompt),
                        Part.OfImage(request.MimeType, base64),
                    },
                },
            },
            GenerationConfig = new GenerationConfig
            {
                Temperature = options.Temperature,
                MaxOutputTokens = request.MaxOutputTokens ?? options.MaxOutputTokens,
            },
        };

        var http = _httpClientFactory.CreateClient(HttpClientName);

        // Gemini auth = ?key=API_KEY query parameter. Built per request from
        // the latest options snapshot so a settings-window save (key rotation)
        // takes effect without rebuilding the HttpClient handler cache.
        var path = $"models/{Uri.EscapeDataString(options.Model)}:generateContent"
            + $"?key={Uri.EscapeDataString(options.ApiKey)}";

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = JsonContent.Create(payload, options: SerializerOptions),
        };

        using var httpResponse = await http
            .SendAsync(httpRequest, cancellationToken)
            .ConfigureAwait(false);

        if (!httpResponse.IsSuccessStatusCode)
        {
            await ThrowGeminiErrorAsync(httpResponse, cancellationToken).ConfigureAwait(false);
        }

        var response = await httpResponse.Content
            .ReadFromJsonAsync<GenerateContentResponse>(SerializerOptions, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("Gemini returned an empty body.");

        // Surface safety blocks as a clear error rather than an empty result.
        if (response.PromptFeedback?.BlockReason is { } blockReason
            && response.Candidates is not { Count: > 0 })
        {
            throw new HttpRequestException(
                $"Gemini blocked the prompt (reason: {blockReason}).");
        }

        var candidate = response.Candidates is { Count: > 0 } ? response.Candidates[0] : null;
        var text = ExtractText(candidate);

        if (candidate?.FinishReason is "MAX_TOKENS")
        {
            _logger.LogWarning(
                "Gemini response was truncated by maxOutputTokens (model={Model}).",
                response.ModelVersion);
        }

        return new VisionResult(
            Text: text,
            Model: response.ModelVersion ?? options.Model,
            FinishReason: candidate?.FinishReason,
            InputTokens: response.UsageMetadata?.PromptTokenCount,
            OutputTokens: response.UsageMetadata?.CandidatesTokenCount);
    }

    /// <summary>
    /// Concatenates the text of all parts of the candidate's content into a
    /// single trimmed string. In practice Gemini emits a single text part,
    /// but the schema permits multiple, so handle both.
    /// </summary>
    private static string ExtractText(Candidate? candidate)
    {
        if (candidate?.Content?.Parts is not { Count: > 0 } parts)
            return string.Empty;

        if (parts.Count == 1)
            return parts[0].Text?.Trim() ?? string.Empty;

        var sb = new System.Text.StringBuilder();
        foreach (var part in parts)
        {
            if (!string.IsNullOrEmpty(part.Text))
                sb.Append(part.Text);
        }
        return sb.ToString().Trim();
    }

    private async Task ThrowGeminiErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        string? message = null;

        try
        {
            var error = await response.Content
                .ReadFromJsonAsync<GeminiErrorResponse>(SerializerOptions, cancellationToken)
                .ConfigureAwait(false);
            message = error?.Error?.Message;
        }
        catch (JsonException)
        {
            // Body wasn't JSON — fall through to the generic message.
        }

        message ??= await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogError("Gemini request failed: {Status} {Message}", status, message);

        throw new HttpRequestException(
            $"Gemini request failed ({status}): {message}", inner: null, response.StatusCode);
    }
}
