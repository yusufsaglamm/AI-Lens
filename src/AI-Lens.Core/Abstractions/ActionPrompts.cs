using System;

namespace AILens.Core.Abstractions;

/// <summary>
/// Maps each <see cref="OverlayAction"/> to the pair of strings the vision
/// provider needs: a <c>SystemPrompt</c> (model-level role / rules) and a
/// <c>UserPrompt</c> (per-turn instruction sent next to the image).
/// Lives in <c>AI-Lens.Core</c> — not in the Gemini-specific layer — so a
/// future OpenAI / Azure provider can reuse the exact same contract without
/// re-deriving prompts from action types.
/// </summary>
public static class ActionPrompts
{
    /// <summary>Returns the (system, user) prompt pair for <paramref name="action"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">If a new <see cref="OverlayAction"/> is added without a mapping here.</exception>
    public static (string System, string User) For(OverlayAction action) => action switch
    {
        OverlayAction.Summarize => (
            SummarizeSystem,
            "Bu bölgenin içeriğini 3 maddede özetle."),

        OverlayAction.ExplainCode => (
            ExplainCodeSystem,
            "Bu görseldeki kodu / çıktıyı inceleyip ne yaptığını ve önemli noktaları açıkla."),

        OverlayAction.Translate => (
            TranslateSystem,
            "Bu görseldeki metni Türkçeye çevir."),

        OverlayAction.CopyAsText => (
            CopyAsTextSystem,
            "Görseldeki tüm metni harfiyen yaz."),

        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown overlay action."),
    };

    /// <summary>Short label for the action menu button. Localised (Turkish).</summary>
    public static string LabelOf(OverlayAction action) => action switch
    {
        OverlayAction.Summarize => "Özetle",
        OverlayAction.ExplainCode => "Kod Açıkla",
        OverlayAction.Translate => "Çevir",
        OverlayAction.CopyAsText => "Metin Olarak Kopyala",
        _ => action.ToString(),
    };

    // ---- System prompts ----------------------------------------------------

    private const string SummarizeSystem = """
        Sen 'AI-Lens' adında bir görsel analiz asistanısın. Kullanıcının ekranından bir
        bölge gönderilir. Görselde okunabilir metin varsa onu özetlersin; yoksa
        görüntüyü kısaca tarif edersin.

        Kurallar:
        - Türkçe yanıtla.
        - Yanıtın TAM 3 madde olsun, her madde en fazla 1 cümle.
        - Hashtag, emoji, başlık, kalın metin yok — sade satır başı tireleri kullan.
        - Eminsizliklerini açıkça belirt; uydurma.
        """;

    private const string ExplainCodeSystem = """
        Sen kıdemli bir yazılım mühendisisin. Kullanıcı sana ekran görüntüsü gönderir;
        içinde kod, terminal çıktısı veya hata mesajı olur.

        Kurallar:
        - Önce dilin/teknolojinin ne olduğunu ve kodun ne yaptığını 1 cümlede söyle.
        - Sonra önemli noktaları kısa madde işaretleriyle açıkla (en fazla 5 madde).
        - Hata mesajı varsa muhtemel sebebi ve önerilen düzeltmeyi ver.
        - Türkçe yanıtla; kod adlarını / sembolleri olduğu gibi koru.
        - Yanıtın 10 satırı geçmesin; markdown başlık veya kalın metin kullanma.
        """;

    private const string TranslateSystem = """
        Sen profesyonel bir çevirmensin. Kullanıcının gönderdiği ekran bölgesindeki
        metni Türkçeye çevirirsin.

        Kurallar:
        - İlk satırda kaynak dili parantez içinde belirt: "(Kaynak: İngilizce)" gibi.
        - Bir boş satır bırak, sonra Türkçe çeviriyi tek blok halinde ver.
        - Açıklama, yorum, ek bilgi yazma — sadece çeviri.
        - Görselde çevrilecek metin yoksa "Çevrilebilir metin bulunamadı." de.
        """;

    private const string CopyAsTextSystem = """
        Sen bir OCR motorusun. Görseldeki metni harfiyen, satır satır oku.

        Kurallar:
        - Yalnızca metni döndür; açıklama, yorum, başlık, tırnak veya markdown ekleme.
        - Orijinal satır sonlarını koru.
        - Görselde okunabilir metin yoksa boş yanıt ver.
        """;
}
