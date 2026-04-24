namespace AILens.Core.Abstractions;

/// <summary>
/// Output of <see cref="IVisionService.AnalyzeAsync"/>.
/// </summary>
/// <param name="Text">The model's textual response. Always non-null; empty if the model returned nothing.</param>
/// <param name="Model">Identifier of the model that produced the response (for logging / display).</param>
/// <param name="FinishReason">
/// Why the model stopped — e.g. <c>stop</c>, <c>length</c>, <c>content_filter</c>.
/// Useful to detect truncated responses.
/// </param>
/// <param name="InputTokens">Tokens consumed by the prompt (image + text), or <c>null</c> if not reported.</param>
/// <param name="OutputTokens">Tokens generated for the response, or <c>null</c> if not reported.</param>
public sealed record VisionResult(
    string Text,
    string Model,
    string? FinishReason,
    int? InputTokens,
    int? OutputTokens);
