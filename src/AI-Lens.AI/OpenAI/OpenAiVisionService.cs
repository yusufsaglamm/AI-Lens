using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AILens.AI.OpenAI.Dtos;
using AILens.Core.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AILens.AI.OpenAI;

/// <summary>
/// <see cref="IVisionService"/> backed by OpenAI's Chat Completions endpoint
/// with a vision-capable model (<c>gpt-4o</c> / <c>gpt-4o-mini</c>).
/// </summary>
/// <remarks>
/// <para>
/// The image is sent as a base64 <c>data:</c> URL in the user message. We use
/// Chat Completions (not Responses API) for broader model compatibility.
/// </para>
/// <para>
/// HTTP concerns are delegated to <see cref="IHttpClientFactory"/> via the
/// named client <c>"OpenAI"</c> registered in
/// <see cref="Extensions.ServiceCollectionExtensions.AddOpenAiVision"/>.
/// </para>
/// </remarks>
public sealed class OpenAiVisionService : IVisionService
{
    /// <summary>Named <see cref="HttpClient"/> registration consumed by this service.</summary>
    public const string HttpClientName = "OpenAI";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IOptionsMonitor<OpenAiOptions> _optionsMonitor;
    private readonly ILogger<OpenAiVisionService> _logger;

    public OpenAiVisionService(
        IHttpClientFactory httpClientFactory,
        IOptionsMonitor<OpenAiOptions> optionsMonitor,
        ILogger<OpenAiVisionService>? logger = null)
    {
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _optionsMonitor = optionsMonitor ?? throw new ArgumentNullException(nameof(optionsMonitor));
        _logger = logger ?? NullLogger<OpenAiVisionService>.Instance;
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
                "OpenAI:ApiKey is not configured. Set it in the settings window, "
                + "via dotnet user-secrets, or as an environment variable.");

        var dataUrl = ToDataUrl(request.ImageBytes.Span, request.MimeType);
        var userPrompt = string.IsNullOrWhiteSpace(request.UserPrompt)
            ? PromptTemplates.DefaultUserPrompt
            : request.UserPrompt!;

        var payload = new ChatCompletionRequest
        {
            Model = options.Model,
            MaxTokens = request.MaxOutputTokens ?? options.MaxOutputTokens,
            Temperature = 0.2, // low temperature — we want OCR fidelity, not creativity
            Messages = new[]
            {
                new ChatMessage
                {
                    Role = "system",
                    Content = PromptTemplates.SystemPrompt,
                },
                new ChatMessage
                {
                    Role = "user",
                    Content = new[]
                    {
                        ContentPart.Of(userPrompt),
                        ContentPart.Of(new ImageUrlPayload
                        {
                            Url = dataUrl,
                            Detail = options.ImageDetail,
                        }),
                    },
                },
            },
        };

        var http = _httpClientFactory.CreateClient(HttpClientName);

        // Build the request manually so we can attach a per-request bearer
        // token from the latest options snapshot. (Baking it into the
        // HttpClient at registration time would freeze the API key at startup.)
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "chat/completions")
        {
            Content = JsonContent.Create(payload, options: SerializerOptions),
        };
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.ApiKey);

        using var httpResponse = await http
            .SendAsync(httpRequest, cancellationToken)
            .ConfigureAwait(false);

        if (!httpResponse.IsSuccessStatusCode)
        {
            await ThrowOpenAiErrorAsync(httpResponse, cancellationToken).ConfigureAwait(false);
        }

        var response = await httpResponse.Content
            .ReadFromJsonAsync<ChatCompletionResponse>(SerializerOptions, cancellationToken)
            .ConfigureAwait(false)
            ?? throw new InvalidOperationException("OpenAI returned an empty body.");

        var choice = response.Choices is { Count: > 0 } ? response.Choices[0] : null;
        var text = choice?.Message?.Content?.Trim() ?? string.Empty;

        if (choice?.FinishReason == "length")
        {
            _logger.LogWarning(
                "OpenAI response was truncated by max_tokens (model={Model}).", response.Model);
        }

        return new VisionResult(
            Text: text,
            Model: response.Model ?? options.Model,
            FinishReason: choice?.FinishReason,
            InputTokens: response.Usage?.PromptTokens,
            OutputTokens: response.Usage?.CompletionTokens);
    }

    /// <summary>
    /// Encodes the image as a base64 data URL.
    /// We use <see cref="Convert.ToBase64String(ReadOnlySpan{byte})"/> to avoid
    /// allocating an intermediate <c>byte[]</c> when the caller passed a span.
    /// </summary>
    private static string ToDataUrl(ReadOnlySpan<byte> bytes, string mimeType)
    {
        var base64 = Convert.ToBase64String(bytes);
        return $"data:{mimeType};base64,{base64}";
    }

    private async Task ThrowOpenAiErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        string? message = null;

        try
        {
            var error = await response.Content
                .ReadFromJsonAsync<OpenAiErrorResponse>(SerializerOptions, cancellationToken)
                .ConfigureAwait(false);
            message = error?.Error?.Message;
        }
        catch (JsonException)
        {
            // Body wasn't JSON — fall through to the generic message.
        }

        message ??= await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogError("OpenAI request failed: {Status} {Message}", status, message);

        throw new HttpRequestException(
            $"OpenAI request failed ({status}): {message}", inner: null, response.StatusCode);
    }
}
