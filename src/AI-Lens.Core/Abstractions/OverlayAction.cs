namespace AILens.Core.Abstractions;

/// <summary>
/// The four user-driven analysis modes the overlay's floating action menu
/// surfaces after a region selection. Carried end-to-end through the
/// pipeline so each layer (UI, vision provider, prompt store) can branch
/// on intent without introducing a per-action dispatch in the orchestrator.
/// </summary>
public enum OverlayAction
{
    /// <summary>"Özetle" — short bullet-point summary of the selected region.</summary>
    Summarize,

    /// <summary>"Kod Açıkla" — engineering-flavoured walk-through of code, terminal output or error messages.</summary>
    ExplainCode,

    /// <summary>"Çevir" — translate readable text in the selection to Turkish.</summary>
    Translate,

    /// <summary>"Metin Olarak Kopyala" — OCR the selection and copy the verbatim text to the clipboard.</summary>
    CopyAsText,
}
