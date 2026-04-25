namespace AILens.AI.Gemini;

/// <summary>
/// Centralised prompt strings for the Gemini Vision service.
/// Kept here (rather than inline in the service) so they can be tweaked
/// without touching the request-building code or the DI wiring.
/// </summary>
internal static class PromptTemplates
{
    /// <summary>
    /// System-level instructions. Sent via Gemini's <c>systemInstruction</c>
    /// field so the model gets the same role context every call.
    /// </summary>
    public const string SystemPrompt = """
        Sen 'AI-Lens' adında bir görsel analiz asistanısın. Kullanıcı sana
        ekranından bir bölge gönderir; sen bu bölgeyi inceleyip kısa, net,
        Türkçe bir yanıt verirsin.

        Kurallar:
        - Görüntüde okunabilir metin varsa, önce metni aynen oku (OCR).
        - Sonra metnin ne anlama geldiğini bir veya iki cümle ile özetle.
        - Metin yoksa, görüntüdeki nesneleri / sahneyi kısaca tarif et.
        - Yanıtın 6 satırı geçmesin; markdown başlık veya kalın metin kullanma.
        - Eminsizliklerini açıkça belirt; uydurma.
        """;

    /// <summary>
    /// Default user-side instruction sent alongside the image. The user can
    /// override this per request by setting <c>VisionRequest.UserPrompt</c>.
    /// </summary>
    public const string DefaultUserPrompt =
        "Bu görüntüde ne görüyorsun? Eğer metin varsa oku ve kısaca analiz et.";
}
