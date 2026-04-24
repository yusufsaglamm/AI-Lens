using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AILens.AI.OpenAI.Dtos;

/// <summary>
/// Wire-format request for <c>POST /v1/chat/completions</c>.
/// Mirrors the subset of the OpenAI Chat Completions schema we actually use
/// (vision-capable multi-modal messages). Property names are in camelCase
/// because the JSON serializer is configured with that policy.
/// </summary>
internal sealed class ChatCompletionRequest
{
    [JsonPropertyName("model")]
    public required string Model { get; init; }

    [JsonPropertyName("messages")]
    public required IReadOnlyList<ChatMessage> Messages { get; init; }

    [JsonPropertyName("max_tokens")]
    public int? MaxTokens { get; init; }

    /// <summary>0.0 = deterministic, 1.0 = creative. We pin a low value for OCR.</summary>
    [JsonPropertyName("temperature")]
    public double? Temperature { get; init; }
}

/// <summary>A single message in the conversation. Content is polymorphic.</summary>
internal sealed class ChatMessage
{
    [JsonPropertyName("role")]
    public required string Role { get; init; }

    /// <summary>
    /// Either a plain string (for system / assistant messages) or a list of
    /// <see cref="ContentPart"/>s (for multi-modal user messages with text + image).
    /// We use <see cref="object"/> + a <see cref="JsonConverter"/>-free custom
    /// serializer policy: the value is set to whichever shape is needed at the
    /// call site and <c>System.Text.Json</c> serialises it correctly.
    /// </summary>
    [JsonPropertyName("content")]
    public required object Content { get; init; }
}

/// <summary>
/// One part of a multi-modal user message. The <c>type</c> field is the
/// discriminator the OpenAI API uses; only one of the payload properties
/// is set per instance.
/// </summary>
internal sealed class ContentPart
{
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; init; }

    [JsonPropertyName("image_url")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ImageUrlPayload? ImageUrl { get; init; }

    public static ContentPart Of(string text)
        => new() { Type = "text", Text = text };

    public static ContentPart Of(ImageUrlPayload image)
        => new() { Type = "image_url", ImageUrl = image };
}

/// <summary>
/// Payload of a content part of type <c>image_url</c>. <c>Url</c> is either
/// a public HTTPS URL or a base64 data URL (<c>data:image/png;base64,...</c>).
/// </summary>
internal sealed class ImageUrlPayload
{
    [JsonPropertyName("url")]
    public required string Url { get; init; }

    /// <summary>One of <c>auto</c>, <c>low</c>, <c>high</c>.</summary>
    [JsonPropertyName("detail")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Detail { get; init; }
}
