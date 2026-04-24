using System.Threading;
using System.Threading.Tasks;

namespace AILens.Core.Abstractions;

/// <summary>
/// Library-agnostic contract for "send an image to a vision-capable AI and
/// get back text". <c>AI-Lens.AI</c> hosts concrete implementations
/// (OpenAI, Google Vision, …) which the UI's composition root binds via DI.
/// </summary>
public interface IVisionService
{
    /// <summary>
    /// Analyses the supplied image and returns the model's textual response.
    /// </summary>
    /// <param name="request">Image bytes + optional prompt override.</param>
    /// <param name="cancellationToken">Cancellation propagated to the HTTP call.</param>
    Task<VisionResult> AnalyzeAsync(
        VisionRequest request,
        CancellationToken cancellationToken = default);
}
