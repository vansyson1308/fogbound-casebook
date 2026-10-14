# M0 — Bootstrap: report (2026-10-14)

**Status: DONE.** Every exit criterion in `docs/prompts/M0-bootstrap.md` §9 is met. The Design Bible's
M0 row also asks for "boots on Android + Windows": the Windows player boots, and the Android APK builds.
Booting on a physical Android device is an owner step (listed below).

## What exists

| Area | What | Where |
|---|---|---|
| Project | Unity 6000.3.25f1, URP 2D, bundle id `com.vansyson.fogbound`, IL2CPP (Android/iOS), .NET Standard 2.1, ARM64, min API 25, auto-rotation (portrait + landscape L/R), Linear, Force Text, Input System only | `UnityProject/ProjectSettings` |
| Assemblies | `Fogbound.Core` (no UnityEngine), `.Services`, `.Runtime`, `.Editor`, `.Tests.Core`, `.Tests.EditMode`, `.Tests.PlayMode`; `link.xml` keeps Core, Services, Newtonsoft | `Assets/_Fogbound/Scripts/*`, `Tests/*` |
| Core | Case model records + `CaseLoader` (cover-story author marks stripped for the model), `Variants` (FNV-1a), `UnlockGraph` (port of the Python BFS), `CaseValidator` (Python checks through Core), `SaveData`/`SaveCodec`/`SaveMigrations`, `SettingsRules`, `Palette`, `StringKeys`, `SuspectAsk`/`SuspectReply` | `Scripts/Core` |
| Services | Design Bible §5.4 interfaces; `Mock*` for all ten; `ServiceLocator` (only static mutable state); `SaveStore`; `DevConfig` | `Scripts/Services`, `Config/*.asset` |
| Runtime | `Bootstrapper` (services → save → locale → `app_open` → Title), `ScreenRouter`, `ScreenBase`, `GameContext`, `SafeArea`, `OrientationWatcher`, `FogboundTheme` + `ThemedText/Image`, `LocalizedText`, `TitleScreen`, `SettingsScreen` | `Scripts/Runtime`, `Scenes/Boot.unity`, `Prefabs/Screens` |
| Editor | Fogbound menu: Validate Cases, Sync Content, Art (reimport, atlases), Fonts (build/rebuild TMP assets), Localization (setup + import), Setup (config assets), Build (Boot + screens; Android/Windows/iOS players), Capture (M0 screens), Tests (run EditMode/PlayMode → `UnityProject/Logs/tests/*.txt`), Console clear | `Scripts/Editor` |
| Assets | Import rules (ASTC 6×6 scenes/chars/engravings, 4×4 others; atlased textures uncompressed), Sprite Atlas v2 (Evidence, Evidence_c02, Evidence_c03, UI), 7 TMP SDF fonts (Latin + VI pre-filled), Localization (en, vi→en fallback; tables `ui`, `c01_clockmaker`) | `Art/Atlases`, `Fonts/SDF`, `Localization` |
| Content | `content/strings/{en,vi}/ui.json` (23 UI keys; VI is a draft) | `content/strings` |

## Evidence

- **Console**: 0 errors, 0 warnings after compile, EditMode and PlayMode runs (Unity MCP `GetConsoleLogs`).
- **Tests** (Unity Test Runner via `Fogbound/Tests/*`):
  - `Fogbound.Tests.Core`: **58 passed / 0 failed** (loader round-trip of `c01_clockmaker.json`; `UnlockGraph` reaches every proof for A, B, C; FNV-1a vectors + 1,000-id golden assignment; save migration v1→v1 identity; validator parity; settings rules).
  - `Fogbound.Tests.EditMode`: **35 passed / 0 failed** (mock services, SaveStore corrupt-save backup, SafeArea/Orientation, theme, prefab structure incl. both layouts + SafeRoot, "no UI literals", import rules, atlas formats, font assets, Boot references, validator through Core).
  - `Fogbound.Tests.PlayMode`: **2 passed / 0 failed** (Boot → Title + `app_open{version,platform,lang}`; save written, Boot reloaded twice, read back byte-identical).
- **Validator**: `python tools/validate_cases.py --strings content/strings` → `1 file(s): 0 failure(s), 17 warning(s)` (16 placeholder hotspots — M1 — and "no vi string table" for c01). Core `CaseValidator` gives the identical 0 / 17.
- **Screenshots** (off-screen render at exact sizes, simulated notch 47/34 pt on 390×844):
  `docs/reports/M0/TitleScreen_portrait_390x844.jpg`, `TitleScreen_landscape_1920x1080.jpg`, `TitleScreen_portrait_360x640.jpg`, and the same three for `SettingsScreen_*`.
- **Builds**: Windows (Mono) 146 MB — launched, `Player.log` shows `[analytics] app_open version=1.0 platform=WindowsPlayer lang=en`, no exceptions. Android IL2CPP ARM64 APK 64 MB, `Build Finished, Result: Success`, 0 errors (21 min).
- **Commits**: `chore: bootstrap unity project`, `feat(core): case model + unlock graph`, `feat(services): interfaces + mocks`, `feat(runtime): boot + title`, `fix(build): keep pre-filled font atlases in player builds`.

## Decisions (also as `// DECISION:` comments)

1. Ugs*/Steam* services come in M3/M4; every profile falls back to the mocks (with a warning) so device builds boot.
2. `MockStorage` does synchronous file I/O behind completed tasks (tiny saves; no sync-context deadlocks in Editor tests).
3. Each screen layout owns a full-bleed background + its own `SafeRoot`, so art fills the notch while widgets stay in `Screen.safeArea`.
4. Title stubs (Continue, Cases, Morning Edition, Office) show "Coming soon" until M1/M3.
5. Scenes keep mipmaps (pan/zoom); all other art has none. Atlased textures import uncompressed; atlases compress per platform.
6. Evidence atlases are per case from the 256-px icons (one atlas for all cases would exceed 4096²).
7. Fonts: TMP atlases stay Dynamic (typed input never misses glyphs) but are pre-filled with Latin + Vietnamese and not cleared on build; 1024² at 44 pt.
8. **None of the bundled OFL faces contain Vietnamese** (fontTools: Baskerville lacks 68/102 VI letters, the others ~95); all fonts fall back to LiberationSans (OFL, TMP Essentials) until VI-capable serif faces are supplied.
9. SVG icon sources moved to `art_source/ui_svg/` (Unity's vector importer rejected `currentColor` and logged errors); PNG rasterisation comes with the screens that use them (M1).
10. Screens and the Boot scene are generated from C# (`M0ScreenBuilder`), never hand-edited YAML; screenshots are rendered off-screen by `ScreenCaptureTool`.
11. `ServiceLocator.Reset()` renamed `Uninstall()` — Unity treats `Reset` on a ScriptableObject as its editor callback.
12. Python tools force UTF-8 stdout (the Windows cp1252 console crashed `sync_content.py`).

## Known gaps

- `dotnet test tools/core.csproj` not run: the machine has the .NET 8 runtime but **no SDK**. The same 58 Core tests run green in Unity; owner can install the SDK (see STATUS).
- Vietnamese diacritics render in LiberationSans inside serif text (visible style mismatch) — needs VI-capable fonts (owner).
- Player builds carry `com.unity.ai.inference` (Sentis compute shaders ≈ 20 MB + DirectML.dll), `com.unity.pipeline` (exp) and `com.unity.microsoft.gdk`. They come from the pre-installed AI Assistant setup; removing them from player builds is needed for the ≤ 120 MB install budget — scheduled for M4 (store builds), after checking the AI Assistant still works in the Editor.
- `bundleVersion` is still `1.0`; set a real version scheme in M4.
- Settings screenshots show no selected state (the presenter highlights choices at runtime only).
- 16 hotspots still have placeholder coordinates (M1 hotspot tool).
- The CoplayDev "MCP for Unity" server did not connect this session; all Editor work went through the official Unity MCP (`Unity_RunCommand`, console). No functionality was lost.

## M1 should start with

`CaseSession` in Core (tests first: AskTopic / Present / Link / Accuse bundle + Pressure/Patience), then `IntentMatcher`, `ReplyValidator`, `SafetyFilter`, `HintEngine`, `Scoring`, and the three variant playthrough tests — then the screens in prompt order (CaseSelect → Briefing → Case shell → Scene + hotspot tool …).
