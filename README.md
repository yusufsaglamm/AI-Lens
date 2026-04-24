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
    │     • Hotkey    : NHotkey.Wpf wrapper, IHotkeyService
    │     • Capture   : GDI tabanlı ekran yakalama, Bitmap → BitmapSource
    │     • Interop   : Tek dosyada toplanmış P/Invoke (DeleteObject, GetSystemMetrics, DPI)
    │     • Coordinator: HotkeyScreenCaptureService — ScreenCaptured event
    │
    ├── AI-Lens.UI     (WPF App — net8.0-windows)
    │     • App       : Generic Host + DI bootstrap, headless (tray-driven)
    │     • Views     : OverlayWindow (Topmost, Maximized, Transparent, Cursor=Cross)
    │     • ViewModels: MainWindowViewModel (orkestratör) + OverlayViewModel
    │     • Services  : IOverlayPresenter — VM ↔ Window decoupling
    │
    └── AI-Lens.AI     (Class Library — net8.0)
          • Şu an placeholder. Sonraki iterasyonda OpenAI / Google Vision
            implementasyonları eklenecek.
```

---

## Şu Anki Durum

Bu PR aşağıdakileri içerir:

- ✅ **Solution iskeleti:** `AI-Lens.sln`, üç csproj, `.gitignore`, app manifest (Per-Monitor DPI V2)
- ✅ **Core:** Global hotkey + ekran yakalama + `BitmapSource` dönüşümü + `ScreenCaptured` event'i
- ✅ **UI:** Şeffaf overlay penceresi, MVVM, rubber-band selection, ESC/sağ-tık ile iptal
- ⏳ **AI:** Placeholder (OpenAI/Google Vision entegrasyonu sıradaki PR'da)
- ⏳ **Tray icon, Settings UI, Single-instance Mutex:** Sıradaki iterasyonda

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
OverlayViewModel.SelectionCompleted  ──►  MainWindowViewModel
      │                                          │
      │                                          └── (Sıradaki adım: AI)
      ▼
[Window kendini kapatır]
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

---

## Yol Haritası

| Faz | Kapsam | Durum |
|---|---|---|
| 1 | Core: Hotkey + Capture + Coordinator | ✅ |
| 2 | UI: Overlay + MainWindowViewModel + MVVM bootstrap | ✅ |
| 3 | AI: `IVisionService` + OpenAI implementasyonu | ⏳ |
| 4 | Tray icon + Settings penceresi + Single-instance | ⏳ |
| 5 | Sonuç balonu (`ResultPopup`) — AI cevabını overlay üstünde göster | ⏳ |
| 6 | Offline OCR fallback (Tesseract) | 🤔 |
| 7 | Çoklu monitör desteği (`SM_*VIRTUALSCREEN`) | 🤔 |

---

## Lisans

TBD — proje sahibi tarafından eklenecek.
