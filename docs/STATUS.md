# STATUS (updated 2026-10-14 20:35)
Current milestone: M1 — step 0/11 (Core: CaseSession, tests first)
Next action: write Core tests for CaseSession (AskTopic, Present → Pressure/break, Link, UseTea/rescue, Accuse bundle + feedback, scoring), then implement; then IntentMatcher/ReplyValidator/SafetyFilter/HintEngine/Scoring and the A/B/C playthrough tests.
Milestones: M0 DONE · M1 TODO · M2 TODO · M3 TODO · M4 TODO · M5 TODO

How to work here (learned in M0):
- Unity MCP: use the official server (`mcp__unity-official__Unity_RunCommand` / `Unity_GetConsoleLogs`). CoplayDev "MCP for Unity" did not connect; not needed.
- After C# edits: `AssetDatabase.Refresh()` via RunCommand, wait ~75 s (domain reload ≈ 60 s), grep `%LOCALAPPDATA%/Unity/Editor/Editor.log` for `error CS|warning CS`. "Unity not detected" right after a refresh = reload in progress; wait and retry.
- Tests: `Fogbound.EditorTools.TestRunnerBridge.RunEditMode()` (synchronous) / `RunPlayMode()` (async) → read `UnityProject/Logs/tests/{EditMode,PlayMode}.txt`. Clear the console with `ConsoleUtil.Clear()`.
- Screens/Boot are generated: edit `Scripts/Editor/M0ScreenBuilder.cs` (+ `UiFactory`) and run `M0ScreenBuilder.BuildAll()`; screenshots: `ScreenCaptureTool.CaptureM0()` → `docs/reports/M0/*.jpg`.
- After `content/` changes: `python tools/validate_cases.py --strings content/strings`, `python tools/sync_content.py`, then `LocalizationSetup.SetupAndImport()`.
- Active build target is now **Android** (switched by the APK build).

BLOCKED (owner):
- [M0] Android on-device boot: install `UnityProject/Builds/Android/fogbound.apk` (or rebuild: Unity menu Fogbound → Build → Android APK) on a phone with `adb install -r UnityProject/Builds/Android/fogbound.apk`, open it, confirm the Title screen appears in portrait and landscape.
- [M0] Vietnamese-capable fonts: none of the bundled faces (IM Fell English SC, Libre Baskerville, Special Elite, Atkinson Hyperlegible) contain Vietnamese letters; LiberationSans fills in for now. Pick OFL replacements with full VI coverage (suggestion: "Playfair Display SC" for titles, "Noto Serif" or "Lora" for body, "Atkinson Hyperlegible Next" for easy-read; a typewriter face with VI for cards), drop the .ttf files into `UnityProject/Assets/_Fogbound/Fonts/`, tell me the file names — I'll wire them into `FontAssetBuilder` and rebuild.
- [M0] Optional: install the .NET 8 SDK so `dotnet test tools/core.csproj` runs outside Unity: `winget install Microsoft.DotNet.SDK.8` (Core tests already run in Unity: 58/58).
- [M3] Review the Vietnamese UI strings draft in `content/strings/vi/ui.json`.

Decisions this session (details in docs/reports/M0-report.md):
- Mocks back every service profile until M3 (UGS) / M4 (Steam).
- Per-layout SafeRoot + full-bleed background; screens generated from C#.
- Atlased textures import uncompressed; per-case evidence atlases; scenes keep mipmaps.
- TMP fonts: dynamic, pre-filled Latin + VI, not cleared on build, 1024² @ 44 pt, LiberationSans VI fallback.
- SVG sources moved to art_source/ui_svg.

Known issues:
- 16 hotspots in c01_clockmaker.json have placeholder coordinates (fix in M1 with the hotspot tool).
- Player builds include com.unity.ai.inference (Sentis, ~20 MB shaders + DirectML.dll), com.unity.pipeline (exp), com.unity.microsoft.gdk — strip before M4 store builds (install budget ≤ 120 MB).
- No vi string table for c01_clockmaker yet (M3).
- bundleVersion 1.0 (set version scheme in M4).
