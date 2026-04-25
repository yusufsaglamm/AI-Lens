using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AILens.AI.Gemini.Dtos;

/// <summary>
/// Wire-format response from
/// <c>POST /v1beta/models/{model}:generateContent</c>.
/// Only the fields AI-Lens consumes are mapped; everything else is
/// ignored silently by <see cref="System.Text.Json"/>.
/// </summary>
internal sealed class GenerateContentResponse
{
    [JsonPropertyName("candidates")]
    public IReadOnlyList<Candidate>? Candidates { get; init; }

    [JsonPropertyName("usageMetadata")]
    public UsageMetadata? UsageMetadata { get; init; }

    [JsonPropertyName("modelVersion")]
    public string? ModelVersion { get; init; }

    [JsonPropertyName("promptFeedback")]
    public PromptFeedback? PromptFeedback { get; init; }
}

internal sealed class Candidate
{
    [JsonPropertyName("content")]
    public ResponseContent? Content { get; init; }

    /// <summary>One of <c>STOP</c>, <c>MAX_TOKENS</c>, <c>SAFETY</c>, <c>RECITATION</c>, <c>OTHER</c>.</summary>
    [JsonPropertyName("finishReason")]
    public string? FinishReason { get; init; }

    [JsonPropertyName("index")]
    public int Index { get; init; }
}

/// <summary>
/// Response-side mirror of <c>Content</c>. Lives as a separate type
/// because the request DTO already owns the <c>Content</c> name in the
/// same namespace, and Gemini returns a slightly different shape on the
/// way back (text-only parts, no inline image).
/// </summary>
internal sealed class ResponseContent
{
    [JsonPropertyName("role")]
    public string? Role { get; init; }

    [JsonPropertyName("parts")]
    public IReadOnlyList<ResponsePart>? Parts { get; init; }
}

/// <summary>Response-side mirror of <c>Part</c> — text only.</summary>
internal sealed class ResponsePart
{
    [JsonPropertyName("text")]
    public string? Text { get; init; }
}

internal sealed class UsageMetadata
{
    [JsonPropertyName("promptTokenCount")]
    public int PromptTokenCount { get; init; }

    [JsonPropertyName("candidatesTokenCount")]
    public int CandidatesTokenCount { get; init; }

    [JsonPropertyName("totalTokenCount")]
    public int TotalTokenCount { get; init; }
}

/// <summary>
/// Returned when a request was blocked by Gemini's safety filters before
/// any candidate was produced. Surfaced in error messages.
/// </summary>
internal sealed class PromptFeedback
{
    [JsonPropertyName("blockReason")]
    public string? BlockReason { get; init; }
}

/// <summary>Gemini error envelope (returned with HTTP 4xx / 5xx).</summary>
internal sealed class GeminiErrorResponse
{
    [JsonPropertyName("error")]
    public GeminiError? Error { get; init; }
}

internal sealed class GeminiError
{
    [JsonPropertyName("code")]
    public int Code { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }
}
