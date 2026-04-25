using System;

namespace AILens.Core.Abstractions;

/// <summary>
/// Input for <see cref="IVisionService.AnalyzeAsync"/>.
/// </summary>
/// <param name="ImageBytes">
/// Raw image payload. Must be a format the active vision provider accepts
/// (Gemini and OpenAI both accept PNG, JPEG, GIF, WEBP). AI-Lens encodes
/// screen captures as PNG.
/// </param>
/// <param name="MimeType">
/// MIME type of <paramref name="ImageBytes"/> — used when building the
/// inline image payload the vision API expects.
/// </param>
/// <param name="UserPrompt">
/// Optional override for the user-facing prompt. When <c>null</c> the
/// service uses its default analyse prompt.
/// </param>
/// <param name="SystemPromptOverride">
/// Optional override for the model's system instruction. When <c>null</c>
/// the service uses its built-in default. Set per <see cref="OverlayAction"/>
/// via <see cref="ActionPrompts"/> so each action can give the model a
/// different role (summariser, code reviewer, OCR, translator, …).
/// </param>
/// <param name="MaxOutputTokens">
/// Optional cap on the model's response length. <c>null</c> = service default.
/// </param>
public sealed record VisionRequest(
    ReadOnlyMemory<byte> ImageBytes,
    string MimeType = "image/png",
    string? UserPrompt = null,
    string? SystemPromptOverride = null,
    int? MaxOutputTokens = null)
{
    /// <summary>Convenience: produce a request that just analyses the image with the default prompt.</summary>
    public static VisionRequest ForImage(ReadOnlyMemory<byte> imageBytes, string mimeType = "image/png")
        => new(imageBytes, mimeType);

    /// <summary>
    /// Builds a request whose system + user prompts come from
    /// <see cref="ActionPrompts"/>. This is the entry point the UI layer uses
    /// when the user picks a button on the floating action menu.
    /// </summary>
    public static VisionRequest ForAction(
        ReadOnlyMemory<byte> imageBytes,
        OverlayAction action,
        string mimeType = "image/png",
        int? maxOutputTokens = null)
    {
        var (system, user) = ActionPrompts.For(action);
        return new VisionRequest(
            imageBytes,
            mimeType,
            UserPrompt: user,
            SystemPromptOverride: system,
            MaxOutputTokens: maxOutputTokens);
    }
}
