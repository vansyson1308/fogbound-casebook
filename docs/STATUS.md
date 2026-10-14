# STATUS (updated 2026-10-14 22:30)
Current milestone: M3 — step 1 (Chapter 1: cases 2–3, daily minis, UGS services, EN+VI)
Next action: read docs/prompts/M3-chapter1-daily.md and start Case 2; M2 owner items below can be done in parallel.
Milestones: M0 DONE · M1 DONE · M2 PARTIAL (code done; deploy/device BLOCKED) · M3 TODO · M4 TODO · M5 TODO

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
- [M3] Review the Vietnamese UI strings draft in `content/strings/vi/ui.json`.

Decisions in M2 (details in docs/reports/M2-report.md): Java/ObjC++ speech bridges; ISpeech error callback; cloud STT only on mobile behind `stt_cloud`; HLSL UI fog shader instead of Shader Graph; `ai_model_class` forwarded + logged, model stays pinned in the proxy.

Decisions in M0 (details in docs/reports/M0-report.md):
- Mocks back every service profile until M3 (UGS) / M4 (Steam).
- Per-layout SafeRoot + full-bleed background; screens generated from C#.
- Atlased textures import uncompressed; per-case evidence atlases; scenes keep mipmaps.
- TMP fonts: dynamic, pre-filled Latin + VI, not cleared on build, 1024² @ 44 pt, LiberationSans VI fallback.
- SVG sources moved to art_source/ui_svg.

Known issues:
- Transcript search / "Pin this line" (Design Bible §2.4) and Casebook card detail view not built yet — do with the M3 Casebook work.
- APK is 127 MB (M0: 64 MB). Player builds include com.unity.ai.inference (Sentis, ~20 MB shaders + DirectML.dll), com.unity.pipeline (exp), com.unity.microsoft.gdk — strip before M4 store builds (install budget ≤ 120 MB).
- No vi string table for c01_clockmaker yet (M3).
- bundleVersion 1.0 (set version scheme in M4).
