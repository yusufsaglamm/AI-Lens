# AI-Lens Desktop

> Arka planda çalışan, **Alt + Space** ile tetiklenen, ekranı yakalayıp şeffaf bir WPF overlay üstünde gösteren ve seçilen bölgeyi AI ile analiz etmeye hazırlayan Windows masaüstü uygulaması.

[![.NET](https://img.shields.io/badge/.NET-8.0--windows-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-0078D4)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![MVVM](https://img.shields.io/badge/Pattern-MVVM-success)](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/)

---

## Mimari

Üç katmanlı, soyutlama tabanlı yapı. Bağımlılık yönü tek yönlü: **UI → Core ← AI**. Core hiçbir AI sağlayıcısına bağımlı değil — sadece arayüzleri tanımlar, somut implementasyonlar AI katmanında olur ve UI Composition Root'unda DI ile birleştirilir.

```
AI-Lens.sln
└── src/
    ├── AI-Lens.Core   (Class Library — net8.0-windows + WPF)
    │     • Hotkey       : NHotkey.Wpf wrapper, IHotkeyService
    │     • Capture      : GDI tabanlı ekran yakalama, Bitmap → BitmapSource
    │     • Interop      : Tek dosyada toplanmış P/Invoke (DeleteObject, GetSystemMetrics, DPI)
    │     • Coordinator  : HotkeyScreenCaptureService — ScreenCaptured event
    │     • Abstractions : IVisionService, VisionRequest, OverlayAction, ActionPrompts
    │
    ├── AI-Lens.UI     (WPF App — net8.0-windows)
    │     • App       : Generic Host + DI bootstrap, headless (tray-driven)
    │     • Views     : OverlayWindow (Topmost, Maximized, Transparent, Cursor=Cross)
    │     • ViewModels: MainWindowViewModel (orkestratör) + OverlayViewModel
    │     • Services  : IOverlayPresenter — VM ↔ Window decoupling
    │
    └── AI-Lens.AI     (Class Library — net8.0-windows)
          • Vision   : Google Gemini (gemini-2.5-flash varsayılan), REST tabanlı
          • Options  : GeminiOptions (ApiKey, Model, BaseUrl, MaxOutputTokens, Temperature)
          • Extensions: AddGeminiVision(IConfiguration) — DI helper
```

---

## Şu Anki Durum

- ✅ **Solution iskeleti:** `AI-Lens.sln`, üç csproj, `.gitignore`, app manifest (Per-Monitor DPI V2)
- ✅ **Core:** Global hotkey + ekran yakalama + `BitmapSource` dönüşümü + `ScreenCaptured` event'i
- ✅ **UI:** Şeffaf overlay penceresi, MVVM, rubber-band selection, ESC/sağ-tık ile iptal
- ✅ **AI:** Google Gemini (`gemini-2.5-flash`) Vision client — base64 inline image + system prompt
- ✅ **Floating Action Menu:** Seçim sonrası 4 buton — *Özetle*, *Kod Açıkla*, *Çevir*, *Metin Olarak Kopyala*
- ✅ **Context-Aware Prompts:** Her butona özel `(SystemPrompt, UserPrompt)` çifti — `ActionPrompts.For(action)`
- ✅ **Modern Result Panel:** Acrylic-vari görünüm (gradient border + drop shadow), `Topmost`, büyük corner radius
- ✅ **Tray icon, Settings UI, Single-instance Mutex** — Hardcodet.NotifyIcon.Wpf
- ✅ **Self-contained, single-file win-x64 publish profile** — SDK gerektirmez
- ✅ **Windows ile başlat (autostart) seçeneği** — Ayarlar penceresinden, HKCU run-key
- ✅ **Smart App Control dokümantasyonu** + ileride imzalama için `signtool` placeholder
- ✅ **ESC sertleştirmesi:** Overlay kapanınca uygulama ölmüyor; sadece tray → Çıkış sonlandırır

---

## Akış

```
[Alt + Space]
      │
      ▼
HotkeyScreenCaptureService.ScreenCaptured  (Core)
      │
      ▼
MainWindowViewModel.OnScreenCaptured       (UI orkestratör)
      │
      ▼
IOverlayPresenter.ShowFor(image, region)
      │
      ├── DI'dan yeni OverlayViewModel al
      ├── vm.Initialize(image, region)
      ├── new OverlayWindow { DataContext = vm }
      └── window.Show()  (Topmost, Maximized, Transparent, Cursor=Cross)
      │
      ▼
[Kullanıcı sürükler]  ──►  rubber-band rect (kırmızı kesikli)
      │
      ▼
[Floating action menu] ──►  Özetle / Kod Açıkla / Çevir / Metin Olarak Kopyala
      │
      ▼
OverlayViewModel.ActionChosen  ──►  MainWindowViewModel
      │                                  │
      │                                  └── ActionPrompts.For(action) → Gemini
      ▼
Result panel (acrylic, Topmost)
```

ESC, sağ-tık, ya da pencerenin focus kaybetmesi (`Deactivated`) → seçim iptal, pencere kapanır.

---

## Lokal Geliştirme

### Ön Hazırlık (Git kurulu değilse)

> ℹ️ **Bilgisayarında Git yüklü değilse**, aşağıdaki komutu açtığın **PowerShell** veya **Komut İstemi (CMD)** penceresine yapıştırarak Git'i tek satırda kurabilirsin (Windows 10 1709+ ve 11'de `winget` hazır gelir):
>
> ```powershell
> winget install --id Git.Git -e --source winget
> ```
>
> Kurulum bittikten sonra **terminali kapatıp yeniden aç** — `PATH` güncellemesinin etkili olması için bu şart. Yeni terminalde `git --version` komutu sürüm numarası dönüyorsa hazırsın.
>
> `winget` komutu bulunamıyorsa Microsoft Store'dan **App Installer** uygulamasını güncelle (winget bunun parçası), ya da Git'i klasik şekilde [git-scm.com/download/win](https://git-scm.com/download/win) üzerinden indirip kur.

### Gereksinimler

- **Windows 10 1903+** veya **Windows 11** (WPF + Windows.Graphics.Capture için)
- **.NET 8 SDK** ([indir](https://dotnet.microsoft.com/download/dotnet/8.0))
- **Git** (yukarıdaki Ön Hazırlık adımı)
- **Visual Studio 2022 17.8+** ya da **Rider 2024.1+** (yalnızca WPF designer'ı kullanmak istersen — terminalden derlemek için gerekmez)

### Build & Çalıştır (geliştirme)

```powershell
git clone https://github.com/yusufsaglamm/AI-Lens.git
cd AI-Lens

dotnet restore
dotnet build

# Doğrudan UI projesini çalıştır
dotnet run --project src/AI-Lens.UI
```

> ⚠️ Bu solution **yalnızca Windows üzerinde** derlenir; `net8.0-windows` TFM ve WPF Linux/macOS'ta desteklenmez.

### Dağıtım (self-contained, single-file, win-x64)

`Properties/PublishProfiles/win-x64.pubxml` ile yayınlanır. .NET çalışma zamanı bundle'a gömülür, **SDK kurulu olmayan makinelerde** de tek `.exe` çalışır.

```powershell
dotnet publish src/AI-Lens.UI/AI-Lens.UI.csproj `
  -c Release `
  -p:PublishProfile=win-x64
```

Çıktı: `src/AI-Lens.UI/bin/Release/net8.0-windows/win-x64/publish/AI-Lens.exe` (~150 MB, sıkıştırılmış tek dosya, ReadyToRun precompiled).

| Ayar | Değer | Neden |
|---|---|---|
| `SelfContained` | `true` | .NET runtime bundle'a gömülür → hedef makinede SDK/runtime gerekmez |
| `PublishSingleFile` | `true` | Tek `.exe`, yan dosya yok |
| `IncludeNativeLibrariesForSelfExtract` | `true` | `System.Drawing.Common` vb. yerel kütüphaneler de bundle'a girer |
| `EnableCompressionInSingleFile` | `true` | ~%30 daha küçük binary; ilk açılışta küçük decompress maliyeti |
| `PublishReadyToRun` | `true` | Yönetilen IL'in win-x64 yerel koduna pre-JIT'i; ilk açılış hızlı |
| `PublishTrimmed` | **`false`** | WPF/MVVM source-generator + XAML reflection trimmer'a hayatta kalmaz; aksi halde uygulama runtime'da sessizce kırılır |

Dağıtırken: tek `AI-Lens.exe` kopyala — kullanıcı çift tıkladığında tray icon belirir, sağ tık → **Ayarlar** ile API key girer, bitti.

### Gemini API Key

Uygulama varsayılan olarak [Google AI Studio](https://aistudio.google.com/app/apikey) anahtarını ister (Gemini, ücretsiz quota mevcut). Anahtarı al, tepside sağ tık → **Ayarlar** → **Gemini API Key** alanına yapıştır → **Kaydet**. Anahtar `%APPDATA%\AI-Lens\settings.json` dosyasına yazılır; OpenAI'da olduğu gibi bir tarayıcı flow gerekmez. Geliştirici makinende `dotnet user-secrets set "Gemini:ApiKey" "..."` ile de ekleyebilirsin.

> ℹ️ **Model seçimi:** Varsayılan `gemini-2.5-flash`. `gemini-1.5-*` model ailesi 2025'te emekli edildi; eski settings.json dosyasında bu model varsa Gemini API `404 model not found` döner — Ayarlar → **Model** dropdown'undan güncel bir tane (2.5-flash, 2.5-flash-lite, 2.5-pro veya 2.0-flash) seç ve **Kaydet** de.

### Windows ile Başlat

Ayarlar → **Windows ile birlikte başlat** kutusunu işaretle → Kaydet. Arka planda `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` altına bir kayıt eklenir; sadece o kullanıcının oturumunda çalışır, yönetici hakkı gerektirmez. İşareti kaldırınca kayıt da silinir.

### Windows Smart App Control (SAC) Altında Çalıştırma

Windows 11'de **Smart App Control (SAC)** açıksa, henüz "reputation" kazanmamış imzasız bir `.exe` (örn. yerelde `dotnet publish` ile ürettiğin `AI-Lens.exe`) **çift tıkla başlatıldığında** sessizce engellenir:

> *"Akıllı Uygulama Denetimi, güvenli olmayabilecek bir uygulamayı engelledi — kimin yazdığını doğrulayamadığımız ve bilinen bir uygulama olmadığı için engellendi."*

Bu **SmartScreen değil** — daha sıkı bir mekanizma. SAC bir imza varlığını değil, Microsoft cloud'unun o binary için bildiği **itibarı** kontrol eder. Ne self-signed sertifika ne de manifest (`app.manifest`, `requestedExecutionLevel`, `trustInfo`) bunu atlatır; SmartScreen'deki "Yine de çalıştır" butonu da SAC'ta **yoktur**.

Dolayısıyla SAC açık bir makinede uygulamayı çalıştırmanın iki yolu var:

**1. (Önerilen — geliştirme/kişisel kullanım) `dotnet run` ile çalıştır**

```powershell
dotnet run --project src/AI-Lens.UI -c Release
```

SAC'ın hedefi tanınmayan bağımsız `.exe` dosyalarıdır; `dotnet run` host process olarak Microsoft imzalı `dotnet.exe`'yi başlatır ve uygulama assembly'leri bu süreç içinde yüklenir. Bu yol genellikle SAC bloğunu tetiklemez. Geliştirme sırasında en az invaziv yol budur.

**2. (Yayın için — ileride) Sertifika ile imzala**

Reel dağıtım için **EV (Extended Validation) code-signing sertifikası** gerekir (DigiCert, Sectigo, SSL.com). Standard cert'ler reputation biriktirme sürecinden geçer (haftalar sürebilir); EV cert'ler ilk gün geçer. Maliyet ~300-500 USD/yıl. Repo'da `signtool` adımı için altyapı `Properties/PublishProfiles/win-x64.pubxml` içinde hazır:

```powershell
dotnet publish src/AI-Lens.UI/AI-Lens.UI.csproj `
  -c Release -p:PublishProfile=win-x64 `
  -p:SigningCertificatePath=C:\path\AI-Lens.pfx `
  -p:SigningCertificatePassword=secret `
  -p:TimestampUrl=http://timestamp.digicert.com
```

`SigningCertificatePath` boş bırakıldığında imzalama adımı **sessizce skip edilir**, yayın akışını bozmaz. `.pfx` dosyaları `.gitignore`'da; repoya gömülmez.

> ⚠ SAC kapatılabilir (Windows Security → App & browser control → Smart App Control settings → Off) ama **bir kez kapatılırsa Windows yeniden kurulmadan tekrar açılamaz**. Kişisel makinende sorun değil; başkasının makinesinde önerme.

### Hotkey Çakışması

Alt + Space, Windows'ta aktif pencerenin sistem menüsünü açmak için ayrılmış kombinasyondur. Global hook bu kullanımı bastırır, ama bazı pencereler (UAC, secure desktop) hotkey'i hiç görmez. Çakışma durumunda `MainWindowViewModel.LastError` doldurulur ve kullanıcıya farklı bir kombinasyon önerilir.

---

## Tasarım Kararları (Özet)

| Karar | Gerekçe |
|---|---|
| 3 katman + Dependency Inversion | UI ve AI sağlayıcısı bağımsız değiştirilebilir; Core hiçbir somut bağımlılık taşımaz |
| `CommunityToolkit.Mvvm` (Prism/MVVMLight değil) | Source-generator tabanlı, boilerplate'siz, Microsoft destekli |
| `Microsoft.Extensions.Hosting` | DI + Configuration + Logging tek bootstrap |
| `NHotkey.Wpf` | Win32 `RegisterHotKey` üstüne temiz, command-friendly API |
| `try/finally` + `gdi32!DeleteObject` | `Bitmap.GetHbitmap()` her seferinde fresh GDI handle döner; bırakılmazsa leak |
| `BitmapSource.Freeze()` | Cross-thread güvenli — capture'ı arka thread'de yapsan bile UI'a serbestçe verilebilir |
| Per-Monitor DPI V2 (manifest + runtime) | Aksi halde HiDPI monitörlerde capture bulanık |
| Code-behind sadece input forwarding | Mouse/key event'leri VM metotlarına bağlanır, iş mantığı yok — ortodoks MVVM |
| `IOverlayPresenter` arayüzü | `MainWindowViewModel` hiçbir WPF `Window` tipi görmez → unit-test edilebilir |
| `ShutdownMode=OnExplicitShutdown` | Overlay kapanınca uygulama ölmesin; tray-driven kapatma |
| Tek `internal NativeMethods` class | `[DllImport]` çağrıları kodun geri kalanına sızmıyor; CsWin32'ye geçiş tek dosyada |
| `OverlayAction` enum + `ActionPrompts` (Core) | Prompt'lar AI sağlayıcısından bağımsız, tek noktada toplanmış — yeni bir buton/aksiyon eklemek tek dosyada değişiklik |
| `VisionRequest.SystemPromptOverride` | Aksiyona göre system prompt'u override edebilmek için; `null` ise default'a düşer |
| WPF native effects ≠ DWM Acrylic | `AllowsTransparency=True` overlay ile gerçek DWM acrylic uyumsuz; `BlurEffect`/`DropShadow`/gradient ile acrylic-vari görünüm sağlandı |

---

## Yol Haritası

| Faz | Kapsam | Durum |
|---|---|---|
| 1 | Core: Hotkey + Capture + Coordinator | ✅ |
| 2 | UI: Overlay + MainWindowViewModel + MVVM bootstrap | ✅ |
| 3 | AI: `IVisionService` + Gemini implementasyonu | ✅ |
| 4 | Tray icon + Settings penceresi + Single-instance | ✅ |
| 5 | Sonuç balonu (`ResultPopup`) — AI cevabını overlay üstünde göster | ✅ |
| 6 | Çoklu monitör desteği (`SM_*VIRTUALSCREEN`) | ✅ |
| 7 | Self-contained, single-file win-x64 publish | ✅ |
| 8 | Windows ile başlat (autostart) | ✅ |
| 9 | Floating action menu + context-aware prompts | ✅ |
| 10 | Modern (acrylic-vari) result panel + Topmost | ✅ |
| 11 | Smart App Control dokümantasyonu + signtool placeholder | ✅ |
| 12 | EV code-signing cert ile gerçek imzalama | 🤔 |
| 13 | Offline OCR fallback (Tesseract) | 🤔 |
| 14 | İkincil sağlayıcı: OpenAI veya Azure OpenAI fallback | 🤔 |

---

## Lisans

TBD — proje sahibi tarafından eklenecek.
