using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AILens.AI.Gemini.Dtos;

/// <summary>
/// Wire-format request for
/// <c>POST /v1beta/models/{model}:generateContent</c>.
/// Mirrors the subset of the Gemini schema AI-Lens actually uses
/// (one user turn, multi-modal text + inline image).
/// </summary>
internal sealed class GenerateContentRequest
{
    [JsonPropertyName("contents")]
    public required IReadOnlyList<Content> Contents { get; init; }

    /// <summary>
    /// System-level role/instructions. Gemini accepts a separate
    /// <c>systemInstruction</c> field rather than embedding it as a turn.
    /// </summary>
    [JsonPropertyName("systemInstruction")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Content? SystemInstruction { get; init; }

    [JsonPropertyName("generationConfig")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GenerationConfig? GenerationConfig { get; init; }
}

/// <summary>
/// One conversational turn (or the system instruction). Contains an
/// ordered list of <see cref="Part"/>s — text and/or inline image data.
/// </summary>
internal sealed class Content
{
    /// <summary>One of <c>user</c> or <c>model</c>. Omitted for system instructions.</summary>
    [JsonPropertyName("role")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Role { get; init; }

    [JsonPropertyName("parts")]
    public required IReadOnlyList<Part> Parts { get; init; }
}

/// <summary>
/// One part of a content turn. Either <see cref="Text"/> OR
/// <see cref="InlineData"/> is populated, never both — Gemini treats the
/// part as the first non-null payload it sees.
/// </summary>
internal sealed class Part
{
    [JsonPropertyName("text")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; init; }

    [JsonPropertyName("inline_data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InlineData? InlineData { get; init; }

    public static Part Of(string text) => new() { Text = text };

    public static Part OfImage(string mimeType, string base64)
        => new() { InlineData = new InlineData { MimeType = mimeType, Data = base64 } };
}

/// <summary>
/// Inline (base64-encoded) binary payload. Gemini also supports
/// uploaded-file URIs but inline keeps the wire format self-contained.
/// </summary>
internal sealed class InlineData
{
    [JsonPropertyName("mime_type")]
    public required string MimeType { get; init; }

    /// <summary>Raw base64 — no <c>data:</c> URL prefix.</summary>
    [JsonPropertyName("data")]
    public required string Data { get; init; }
}

internal sealed class GenerationConfig
{
    [JsonPropertyName("temperature")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Temperature { get; init; }

    [JsonPropertyName("maxOutputTokens")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxOutputTokens { get; init; }
}
