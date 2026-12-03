# XPen macOS — Migration Roadmap

> Repository: https://github.com/JH-Xiong/XPen-macOS  
> Branch: `macos-port`  
> Base: XPen v1.0.0 (XPen 2026 format)

---

## Architecture Overview

```
┌──────────────────────────────────────────────────────────────┐
│  XPen macOS  (Avalonia UI / .NET 9+)                         │
│                                                              │
│  ┌──────────────┐   ┌────────────────┐   ┌───────────────┐  │
│  │  Avalonia UI │   │   Controller   │   │  EventDB      │  │
│  │  (macOS)     │──▶│  (shared)      │──▶│  (shared)     │  │
│  └──────────────┘   └────────────────┘   └───────────────┘  │
│                              │                               │
│              ┌───────────────┴──────────────┐                │
│              ▼                              ▼                │
│       ┌─────────────┐              ┌──────────────┐          │
│       │  MapModel   │              │  IGraphics   │          │
│       │  (shared)   │              │  Target      │          │
│       └─────────────┘              └──────┬───────┘          │
│                                           │                  │
│                                    ┌──────▼───────┐          │
│                                    │  Skia backend│          │
│                                    │  (cross-plat)│          │
│                                    └──────────────┘          │
└──────────────────────────────────────────────────────────────┘
```

**Shared (no changes needed):**
- `MapModel/` — OCAD/OpenMapper parsing, symbol rendering
- `EventDB.cs` — course data model, undo/redo
- `Controller.cs` — command coordinator (UI-facing methods only need thin adapters)
- `Graphics2D-Shared/IGraphicsTarget.cs` — rendering abstraction
- `MapModel/Map_SkiaStd/` — Skia rendering backend

**Replace (macOS-specific):**
- All `System.Windows.Forms.*` and `System.Windows.*` references in `PurplePen/`
- GDI+ drawing calls → Avalonia `DrawingContext` or Skia canvas
- Win32 file dialogs, printing API, clipboard → Avalonia equivalents
- InlineTextEditorSession WinForms overlay → Avalonia overlay panel

---

## Phased Plan

### Phase 1 — Tech Validation (2–4 weeks)
**Goal**: prove the core rendering and data pipeline works on macOS.

- [ ] Create `src/XPenMac/` — Avalonia app project (`net9.0` only, no Windows TFMs)
- [ ] Reference `MapModel`, `Graphics2D-Shared`, `PurplePen` core (no WinForms)
- [ ] Implement `AvaloniaGraphicsTarget : IGraphicsTarget` using Skia via Avalonia
- [ ] Load a `.xpen`/`.ppen` file and render the map + course symbols in a window
- [ ] Confirm Skia glyph rendering for CJK characters (PDF fallback path)
- [ ] **Exit criterion**: map renders correctly; no Windows-only runtime dependencies

### Phase 2 — UI Framework Selection & Shell (2–3 weeks)
**Goal**: build the application window frame that macOS users expect.

- [ ] Main window layout: map canvas (zoomable/pannable), sidebar panel
- [ ] Menu bar (native macOS menu via Avalonia NativeMenu)
- [ ] File open/save dialogs (Avalonia `OpenFileDialog`/`SaveFileDialog`)
- [ ] Toolbar (course selector, zoom, print)
- [ ] Keyboard shortcuts matching XPen Windows (Cmd instead of Ctrl)
- [ ] HiDPI / Retina display support (Avalonia handles this automatically)

### Phase 3 — Minimum Viable Version (4–6 weeks)
**Goal**: feature-complete enough for a course setter to use day-to-day.

- [ ] Course creation and editing (add/move/delete controls)
- [ ] Control description sheet display
- [ ] Print and PDF export
- [ ] `.xpen` / `.ppen` load and save
- [ ] Undo/redo (powered by existing EventDB)
- [ ] Map import: OCAD 6–12, OpenMapper, PDF/bitmap template

### Phase 4 — XPen 2026 Feature Parity (6–8 weeks)
**Goal**: match the Windows release feature-for-feature.

- [ ] Inline text editing (InlineTextEditorSession → Avalonia overlay)
- [ ] Team race free controls
- [ ] Reorganize controls / unify description layout
- [ ] ISInOM 1703 indoor support
- [ ] Bitmap pyramid cache for large raster maps
- [ ] Auto-update check against GitHub Releases

### Phase 5 — Independent macOS Release
**Goal**: signed, notarized `.dmg` on GitHub Releases.

- [ ] macOS code signing (Apple Developer ID)
- [ ] Notarization via `xcrun notarytool`
- [ ] `.dmg` packaging (create-dmg or Avalonia publish)
- [ ] CI/CD: GitHub Actions build matrix (macOS-14 arm64 + macOS-13 x86_64)
- [ ] Localization: zh-CN, zh-TW, en (reuse existing string tables where possible)

---

## Project Structure (target)

```
pp-work/src/
├── MapModel/                  # unchanged — shared core
├── Graphics2D-Shared/         # unchanged — IGraphicsTarget + Skia
├── PurplePen/                 # Windows executable (unchanged)
├── XPenMac/                   # NEW — macOS Avalonia app
│   ├── XPenMac.csproj
│   ├── App.axaml
│   ├── MainWindow.axaml
│   ├── Rendering/
│   │   └── AvaloniaGraphicsTarget.cs
│   ├── ViewModels/
│   └── Views/
└── MACOS_ROADMAP.md           # this file
```

---

## Key Technical Decisions

| Concern | Decision | Rationale |
|---------|----------|-----------|
| UI framework | **Avalonia UI** (v11) | Native macOS rendering, .NET 9+, active community, used by JetBrains Rider/AvaloniaRider |
| Rendering backend | **Skia** (via Avalonia) | Already used in `Map_SkiaStd`; cross-platform, fast |
| .NET version | **net9.0** (macOS only TFM) | No `net48` / Windows-only APIs |
| File I/O | Reuse `EventDB` + XML serializer | Zero risk; already works on .NET Standard |
| Printing | Avalonia `PrintDialog` + PDF via SkiaSharp | macOS print system integration |
| Inline text | Avalonia `TextBox` overlay | Replaces WinForms floating panel |
| Packaging | `.app` bundle via `dotnet publish -r osx-arm64` | Standard .NET macOS publish |

---

## Development Environment (macOS)

```bash
# Prerequisites
brew install dotnet@9
# Install Avalonia templates
dotnet new install Avalonia.Templates

# Build XPenMac
dotnet build src/XPenMac/XPenMac.csproj -c Release

# Run
dotnet run --project src/XPenMac/XPenMac.csproj
```

Windows cross-compilation (for CI on this machine):
```powershell
dotnet publish src/XPenMac/XPenMac.csproj -r osx-arm64 -c Release --self-contained
```

---

## References

- [Avalonia UI docs](https://docs.avaloniaui.net/)
- [SkiaSharp on macOS](https://github.com/mono/SkiaSharp)
- [Purple Pen source](https://github.com/petergolde/PurplePen) (BSD 3-Clause)
- [XPen Windows source](https://github.com/JH-Xiong/XPen)
