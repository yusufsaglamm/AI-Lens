using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AILens.AI.OpenAI.Dtos;

/// <summary>
/// Wire-format response from <c>POST /v1/chat/completions</c>.
/// Only the fields AI-Lens consumes are mapped; everything else is ignored
/// silently by <see cref="System.Text.Json"/>.
/// </summary>
internal sealed class ChatCompletionResponse
{
    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("model")]
    public string? Model { get; init; }

    [JsonPropertyName("choices")]
    public IReadOnlyList<ChatChoice>? Choices { get; init; }

    [JsonPropertyName("usage")]
    public ChatUsage? Usage { get; init; }
}

internal sealed class ChatChoice
{
    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("message")]
    public ChatChoiceMessage? Message { get; init; }

    /// <summary>One of <c>stop</c>, <c>length</c>, <c>content_filter</c>, <c>tool_calls</c>.</summary>
    [JsonPropertyName("finish_reason")]
    public string? FinishReason { get; init; }
}

/// <summary>
/// The assistant's reply. Note that for non-streaming responses
/// <c>content</c> is always a plain string (no multi-modal output yet).
/// </summary>
internal sealed class ChatChoiceMessage
{
    [JsonPropertyName("role")]
    public string? Role { get; init; }

    [JsonPropertyName("content")]
    public string? Content { get; init; }
}

internal sealed class ChatUsage
{
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; init; }

    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; init; }

    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; init; }
}

/// <summary>OpenAI error envelope (returned with HTTP 4xx).</summary>
internal sealed class OpenAiErrorResponse
{
    [JsonPropertyName("error")]
    public OpenAiError? Error { get; init; }
}

internal sealed class OpenAiError
{
    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("type")]
    public string? Type { get; init; }

    [JsonPropertyName("code")]
    public string? Code { get; init; }
}
