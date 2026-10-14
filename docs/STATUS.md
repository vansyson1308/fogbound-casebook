# STATUS (updated 2026-10-15 01:00)
Current milestone: M4 — step 1 (stores: IAP, Steam, store listings prep)
Next action: read docs/prompts/M4-*.md and start; M2/M3 owner items below can be done in parallel.
Milestones: M0 DONE · M1 DONE · M2 PARTIAL (deploy/device BLOCKED) · M3 PARTIAL (dashboard/uploads/device BLOCKED) · M4 TODO · M5 TODO

How to work here (learned in M0):
- Unity MCP: use the official server (`mcp__unity-official__Unity_RunCommand` / `Unity_GetConsoleLogs`). CoplayDev "MCP for Unity" did not connect; not needed.
- After C# edits: `AssetDatabase.Refresh()` via RunCommand, wait ~75 s (domain reload ≈ 60 s), grep `%LOCALAPPDATA%/Unity/Editor/Editor.log` for `error CS|warning CS`. "Unity not detected" right after a refresh = reload in progress; wait and retry.
- Tests: `Fogbound.EditorTools.TestRunnerBridge.RunEditMode()` (synchronous) / `RunPlayMode()` (async) → read `UnityProject/Logs/tests/{EditMode,PlayMode}.txt`. Clear the console with `ConsoleUtil.Clear()`.
- Screens/Boot are generated: edit `Scripts/Editor/M1ScreenBuilder.cs` / `M1Widgets.cs` / `M0ScreenBuilder.cs` (+ `UiFactory`) and run `Fogbound.EditorTools.M1ScreenBuilder.BuildAll()` (rebuilds every screen, the catalogs and Boot). M0 screenshots: `ScreenCaptureTool.CaptureM0()`; M1 screenshots come from the PlayMode playthrough test (`docs/reports/M1`).
- PlayMode tests may pre-install services (`ServiceLocator.Install`) before loading Boot; Bootstrapper uses them.
- After `content/` changes: `python tools/validate_cases.py --strings content/strings`, `python tools/sync_content.py`, then `LocalizationSetup.SetupAndImport()`.
- Active build target is now **Android** (switched by the APK build).
- Android APK from inside the open Editor: RunCommand `Fogbound.EditorTools.BuildScripts.BuildAndroid()` (synchronous, ~3–20 min; `EditorApplication.delayCall` did not fire reliably). Check `Build Finished` in Editor.log.
- Local proxy: `cd proxy; npx wrangler dev` (reads `proxy/.dev.vars`); worker logs via `POST /cdn-cgi/local/explorer/api/local/observability/query` with SQL on table `logs`.
- `git commit` with `-n` anywhere in the same shell line trips the no-verify hook: commit in its own command with `-F -` heredoc.

BLOCKED (owner):
- [M0] Android on-device boot: install `UnityProject/Builds/Android/fogbound.apk` (or rebuild: Unity menu Fogbound → Build → Android APK) on a phone with `adb install -r UnityProject/Builds/Android/fogbound.apk`, open it, confirm the Title screen appears in portrait and landscape.
- [M0] Vietnamese-capable fonts: none of the bundled faces (IM Fell English SC, Libre Baskerville, Special Elite, Atkinson Hyperlegible) contain Vietnamese letters; LiberationSans fills in for now. Pick OFL replacements with full VI coverage (suggestion: "Playfair Display SC" for titles, "Noto Serif" or "Lora" for body, "Atkinson Hyperlegible Next" for easy-read; a typewriter face with VI for cards), drop the .ttf files into `UnityProject/Assets/_Fogbound/Fonts/`, tell me the file names — I'll wire them into `FontAssetBuilder` and rebuild.
- [M0] Optional: install the .NET 8 SDK so `dotnet test tools/core.csproj` runs outside Unity: `winget install Microsoft.DotNet.SDK.8` (Core tests already run in Unity: 58/58).
- [M2] Deploy the proxy (Cloudflare account + Anthropic key are yours):
  1. `cd proxy; npm install; npx wrangler login`
  2. `npx wrangler kv namespace create KV` → paste the printed id into `proxy/wrangler.toml` (`REPLACE_WITH_KV_ID`).
  3. `npx wrangler secret put ANTHROPIC_API_KEY` · `npx wrangler secret put SESSION_SECRET` (any random 32+ chars) · `npx wrangler secret put DEV_TOKEN` (random; dev only). Optional: `OPENAI_API_KEY`, `DEEPGRAM_API_KEY` (cloud voice).
  4. `npx wrangler deploy` → open `https://<worker>.workers.dev/healthz` (expect `{"ok":true,"model":"claude-haiku-5-5"}`).
  5. Tell me the worker URL; I set `proxyUrl` on `Assets/_Fogbound/Config/ServiceLocator.asset` and `DevConfig` (useLiveAi) and rebuild.
- [M2] Run the actor eval against the deployed proxy and paste the result (or let me run it once the URL + DEV_TOKEN are in `proxy/.dev.vars`): `$env:FOGBOUND_DEV_TOKEN="<DEV_TOKEN>"; python tools/eval_actor.py --proxy https://<worker>.workers.dev`. Gates: 0 leaks, rejection < 5 %, p95 < 4 s. Extend `content/eval/c01_clockmaker.questions.jsonl` to 10 lines per suspect as you planned.
- [M2] On an Android phone: `adb install -r UnityProject/Builds/Android/fogbound.apk`; open Case 1 → a suspect, hold the mic, ask a question in English and in Vietnamese; allow the microphone. Then `adb logcat -s Unity | findstr voice_used` and paste the line. Also refuse the permission once (Settings → Apps → reset) and confirm the mic disappears with the keyboard tip.
- [M2] Replace placeholder SFX: drop final clips over `UnityProject/Assets/_Fogbound/Audio/Sfx/sfx_{paper,card,stamp,teacup,gasp}.wav` (same names).
- [M3] Review the Vietnamese text: `content/strings/vi/ui.json`, `c01_clockmaker.json`, `c02_violinist.json`, `c03_telegram.json`, `m01…m14_*.json` (edit in place; then `python tools/validate_cases.py --strings content/strings` and `python tools/sync_content.py`).
- [M3] UGS dashboard (cloud.unity.com, project 72da6462…): (1) Authentication → enable Anonymous sign-in; (2) Leaderboards → create `morning_edition`, sort descending, reset daily at 00:00 UTC (keep archived versions); (3) Cloud Save → no setup needed; (4) Remote Config → add keys `ai_enabled` (bool true), `ai_model_class` ("quick"), `daily_schedule` (JSON array, may be `[]`), `hint_price` (int 1), `stt_cloud` (bool false); (5) Analytics → create custom events listed in docs/reports/M1-report.md + M3 (`daily_open`, `daily_complete`, `achievement_unlocked`, `notify_optin`, `decor_bought`, `decor_placed`, `voice_used`, `voice_unavailable`). Then install the APK/AAB on a phone, solve one Morning Edition, and confirm the entry appears in the leaderboard page.
- [M3] Store test uploads: (Android) create an upload keystore in Player Settings → Publishing Settings, rebuild with Unity menu Fogbound → Build → Android App Bundle, upload `UnityProject/Builds/Android/fogbound.aab` to Play Console → Internal testing. (iOS) copy `UnityProject/Builds/iOS` to a Mac, open `Unity-iPhone.xcodeproj`, set your team + bundle id, Product → Archive → upload to TestFlight; paste the sizes App Store Connect reports.
- [M3] On a phone: turn on airplane mode, play today's Morning Edition to the result screen, confirm the reminder notification arrives at the chosen hour.

Decisions in M3 (details in docs/reports/M3-report.md): UTC day boundary + yesterday-alive streaks; one UGS board with daily reset; rewards once per case:variant/day; local save truth + cloud mirror; icons for the on-screen grid; Pin-this-line folded into automatic testimony cards + transcript search; Sentis/Pipeline/GDK packages removed.

Decisions in M2 (details in docs/reports/M2-report.md): Java/ObjC++ speech bridges; ISpeech error callback; cloud STT only on mobile behind `stt_cloud`; HLSL UI fog shader instead of Shader Graph; `ai_model_class` forwarded + logged, model stays pinned in the proxy.

Decisions in M0 (details in docs/reports/M0-report.md):
- Mocks back every service profile until M3 (UGS) / M4 (Steam).
- Per-layout SafeRoot + full-bleed background; screens generated from C#.
- Atlased textures import uncompressed; per-case evidence atlases; scenes keep mipmaps.
- TMP fonts: dynamic, pre-filled Latin + VI, not cleared on build, 1024² @ 44 pt, LiberationSans VI fallback.
- SVG sources moved to art_source/ui_svg.

Known issues:
- Casebook card detail view not built yet (transcript search done in M3).
- Build report shows ~8 MB per scene texture despite ASTC overrides — audit in M4 (possible 40–60 MB saving).
- AAB is 113 MB after removing Sentis/Pipeline/GDK (budget ≤ 120 MB).
- bundleVersion 1.0 (set version scheme in M4).
