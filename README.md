# AI-Lens

A lightweight Windows desktop tool that brings AI-powered visual analysis to any region of your screen. Press a hotkey, drag-select a region, pick an action, and get an instant response from Google Gemini.

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D4)](https://www.microsoft.com/windows)
[![License](https://img.shields.io/badge/License-TBD-lightgrey)](#license)

## Features

- **Global hotkey** — `Alt + Space` to capture the screen at any time.
- **Region selection** — Drag a rubber-band rectangle over any area.
- **Floating action menu** with four context-aware actions:
  - **Summarize** the selected region.
  - **Explain code** in screenshots of code or terminal output.
  - **Translate** visible text to Turkish.
  - **Copy as text** — OCR result straight to the clipboard.
- **Modern result panel** — Acrylic-style, always on top.
- **System tray** — Headless background app with Settings and Exit.
- **Multi-monitor** and **HiDPI** support.

## Installation

### Prerequisites

- Windows 10 1903+ or Windows 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A free [Google AI Studio](https://aistudio.google.com/app/apikey) API key

### From Source

```powershell
git clone https://github.com/yusufsaglamm/AI-Lens.git
cd AI-Lens
dotnet run --project src/AI-Lens.UI
```

## Usage

1. Right-click the tray icon → **Settings** → paste your Gemini API key → **Save**.
2. Press `Alt + Space` anywhere in Windows.
3. Drag to select a region of the screen.
4. Choose one of the four actions from the floating menu.

Press `Esc` or right-click to cancel a selection.

## Configuration

Settings are stored at `%APPDATA%\AI-Lens\settings.json`:

| Setting | Description |
|---|---|
| `Gemini:ApiKey` | Google AI Studio API key |
| `Gemini:Model` | Model name (default `gemini-2.5-flash`) |
| `StartWithWindows` | Add or remove the HKCU autostart entry |

## Build for Distribution

```powershell
dotnet publish src/AI-Lens.UI/AI-Lens.UI.csproj -c Release -p:PublishProfile=win-x64
```

Produces a self-contained, single-file `AI-Lens.exe` (~150 MB). Optional code signing via `-p:SigningCertificatePath=...`.

> **Note on Smart App Control:** Windows 11 SAC blocks unsigned binaries that lack reputation. For local development, prefer `dotnet run`; for distribution, sign with an EV certificate.

## Architecture

Three-layer solution with one-way dependencies (`UI → Core ← AI`):

- **AI-Lens.Core** — hotkey, capture, P/Invoke, abstractions (`IVisionService`, `OverlayAction`, `ActionPrompts`).
- **AI-Lens.UI** — WPF app, MVVM, transparent overlay, tray icon, settings.
- **AI-Lens.AI** — Google Gemini Vision client.

## License 

TBD.
