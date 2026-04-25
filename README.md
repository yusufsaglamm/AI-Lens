# AI-Lens Desktop

> A background Windows app triggered by **Alt + Space** that captures the screen, displays it on a transparent overlay, and lets you select any region to analyze with AI.

[![.NET](https://img.shields.io/badge/.NET-8.0--windows-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-0078D4)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/)
[![MVVM](https://img.shields.io/badge/Pattern-MVVM-success)](https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/)

---

## Features

- **Global Hotkey** — `Alt + Space` captures the screen instantly.
- **Region Selection** — Drag to select any area with a rubber-band rectangle.
- **Floating Action Menu** — Four context-aware buttons appear after selection:
  - **Summarize** — Bullet-point summary of the selected region.
  - **Explain Code** — Language detection + walkthrough of code or terminal output.
  - **Translate** — Translates visible text to Turkish.
  - **Copy as Text** — OCR extraction copied straight to clipboard.
- **Context-Aware Prompts** — Each action sends a tailored system + user prompt to Gemini.
- **Modern Result Panel** — Acrylic-like styling (gradient border, drop shadow, large corner radius), always on top.
- **System Tray** — Runs headless; right-click for Settings / Exit.
- **Settings UI** — API key input, model selection, "Start with Windows" toggle.
- **Self-Contained Publish** — Single `.exe`, no SDK required on the target machine.
- **Multi-Monitor Support** — Captures across the full virtual screen.

---

## Architecture

```
AI-Lens.sln
└── src/
    ├── AI-Lens.Core   (net8.0-windows)
    │     Hotkey · Capture · P/Invoke · OverlayAction · ActionPrompts
    │
    ├── AI-Lens.UI     (WPF App)
    │     App · OverlayWindow · MainWindowViewModel · OverlayViewModel
    │
    └── AI-Lens.AI     (net8.0-windows)
          GeminiVisionService · GeminiOptions · DTOs
```

Dependencies flow one way: **UI → Core ← AI**. Core declares interfaces only; concrete implementations live in the AI layer and are wired via DI.

---

## Quick Start

### Requirements

- **Windows 10 1903+** or **Windows 11**
- **.NET 8 SDK** — [download](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Git** — `winget install --id Git.Git -e --source winget` (restart the terminal afterwards)

### Build & Run

```powershell
git clone https://github.com/yusufsaglamm/AI-Lens.git
cd AI-Lens
dotnet run --project src/AI-Lens.UI
```

### API Key Setup

1. Get a free key from [Google AI Studio](https://aistudio.google.com/app/apikey).
2. Right-click the tray icon → **Settings** → paste the key → **Save**.

> Default model is `gemini-2.5-flash`. The retired `gemini-1.5-*` models return `404`; pick a current one from the Settings dropdown if your saved settings reference one.

---

## Publish (Standalone .exe)

```powershell
dotnet publish src/AI-Lens.UI/AI-Lens.UI.csproj -c Release -p:PublishProfile=win-x64
```

Output: `src/AI-Lens.UI/bin/Release/net8.0-windows/win-x64/publish/AI-Lens.exe` (~150 MB, compressed, ReadyToRun).

The publish profile includes an optional code-signing step. Pass `-p:SigningCertificatePath=...` and `-p:SigningCertificatePassword=...` to sign with an EV certificate; omit them and signing is silently skipped.

### Smart App Control (SAC)

Windows 11 SAC blocks unsigned executables that lack reputation. Self-signed certificates and manifest tweaks do **not** bypass it. Two workarounds:

1. **Use `dotnet run`** (recommended for development) — the Microsoft-signed `dotnet.exe` host is trusted by SAC.
2. **Sign with an EV certificate** (for distribution) — scaffolding is in `Properties/PublishProfiles/win-x64.pubxml`.

> Disabling SAC is irreversible without a Windows reinstall.

---

## Design Decisions

| Decision | Rationale |
|---|---|
| Three layers + Dependency Inversion | UI and AI provider are independently swappable |
| `CommunityToolkit.Mvvm` | Source-generator based, zero boilerplate, Microsoft-backed |
| `OverlayAction` enum + `ActionPrompts` | Prompts centralized in Core; adding a new action is a one-file change |
| `VisionRequest.SystemPromptOverride` | Per-action system prompt; falls back to the default when `null` |
| WPF effects instead of DWM Acrylic | Real DWM Acrylic conflicts with `AllowsTransparency=True` |
| `ShutdownMode=OnExplicitShutdown` | Only tray → Exit terminates the app; closing the overlay does not |
| Per-Monitor DPI V2 | Prevents blurry captures on HiDPI displays |

---

## Roadmap

| # | Scope | Status |
|---|---|---|
| 1–4 | Core + UI + AI + Tray & Settings | ✅ |
| 5–6 | Inline result panel + multi-monitor | ✅ |
| 7–8 | Self-contained publish + autostart | ✅ |
| 9–10 | Action menu + context-aware prompts + modern panel | ✅ |
| 11 | SAC docs + signtool scaffold | ✅ |
| 12 | EV code-signing | 🤔 |
| 13 | Offline OCR fallback (Tesseract) | 🤔 |
| 14 | Secondary AI provider (OpenAI / Azure) | 🤔 |

---

## License

TBD.
