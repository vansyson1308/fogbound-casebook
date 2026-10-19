# STATUS (updated 2026-10-15 05:20)
Current milestone: M7 — QC round-2 fixes + art landing pipeline (docs/prompts/M7-art-landing.md). QC 19 Oct: Core 362/362, EditMode 82/82, PlayMode 18/18 confirmed headless. Art batches for the owner: ../art_direction/source-prompts-B9-B13.md (copy in docs/ART_BATCHES_B9-B13.md).
Next action: run docs/prompts/M7-art-landing.md in the RUN_ALL loop (M7 TODO).
Milestones: M0 DONE Â· M1 DONE Â· M2 PARTIAL Â· M3 PARTIAL Â· M4 PARTIAL Â· M5 PARTIAL Â· M6 DONE (every PARTIAL waits only on accounts, keys, devices, art or the Vietnamese review)

How to work here (learned in M0):
- Unity MCP: use the official server (`mcp__unity-official__Unity_RunCommand` / `Unity_GetConsoleLogs`). CoplayDev "MCP for Unity" did not connect; not needed.
- After C# edits: `AssetDatabase.Refresh()` via RunCommand, wait ~75 s (domain reload Ã¢â€°Ë† 60 s), grep `%LOCALAPPDATA%/Unity/Editor/Editor.log` for `error CS|warning CS`. "Unity not detected" right after a refresh = reload in progress; wait and retry.
- Tests: `Fogbound.EditorTools.TestRunnerBridge.RunEditMode()` (synchronous) / `RunPlayMode()` (async) Ã¢â€ â€™ read `UnityProject/Logs/tests/{EditMode,PlayMode}.txt`. Clear the console with `ConsoleUtil.Clear()`.
- Screens/Boot are generated: edit `Scripts/Editor/M1ScreenBuilder.cs` / `M1Widgets.cs` / `M0ScreenBuilder.cs` (+ `UiFactory`) and run `Fogbound.EditorTools.M1ScreenBuilder.BuildAll()` (rebuilds every screen, the catalogs and Boot). M0 screenshots: `ScreenCaptureTool.CaptureM0()`; M1 screenshots come from the PlayMode playthrough test (`docs/reports/M1`).
- PlayMode tests may pre-install services (`ServiceLocator.Install`) before loading Boot; Bootstrapper uses them.
- After `content/` changes: `python tools/validate_cases.py --strings content/strings`, `python tools/sync_content.py`, then `LocalizationSetup.SetupAndImport()`.
- Active build target is now **Android** (switched by the APK build).
- Android APK from inside the open Editor: RunCommand `Fogbound.EditorTools.BuildScripts.BuildAndroid()` (synchronous, ~3Ã¢â‚¬â€œ20 min; `EditorApplication.delayCall` did not fire reliably). Check `Build Finished` in Editor.log.
- Local proxy: `cd proxy; npx wrangler dev` (reads `proxy/.dev.vars`); worker logs via `POST /cdn-cgi/local/explorer/api/local/observability/query` with SQL on table `logs`.
- Run PlayMode tests in their own RunCommand after BuildAll / LocalizationSetup (same-tick runs time out at boot).
- Builds switch the active target themselves (BuildScripts); switch back to Android afterwards (`EditorUserBuildSettings.SwitchActiveBuildTarget`).
- Store screenshots: `TestRunnerBridge.CaptureStoreScreenshots()` (explicit PlayMode test) Ã¢â€ â€™ docs/store/assets/screenshots.
- `git commit` with `-n` anywhere in the same shell line trips the no-verify hook: commit in its own command with `-F -` heredoc.

BLOCKED (owner):
- [M0] Android on-device boot: install `UnityProject/Builds/Android/fogbound.apk` (or rebuild: Unity menu Fogbound Ã¢â€ â€™ Build Ã¢â€ â€™ Android APK) on a phone with `adb install -r UnityProject/Builds/Android/fogbound.apk`, open it, confirm the Title screen appears in portrait and landscape.
- [M2] Deploy the proxy (Cloudflare account + Anthropic key are yours):
  1. `cd proxy; npm install; npx wrangler login`
  2. `npx wrangler kv namespace create KV` Ã¢â€ â€™ paste the printed id into `proxy/wrangler.toml` (`REPLACE_WITH_KV_ID`).
  3. `npx wrangler secret put ANTHROPIC_API_KEY` Ã‚Â· `npx wrangler secret put SESSION_SECRET` (any random 32+ chars) Ã‚Â· `npx wrangler secret put DEV_TOKEN` (random; dev only). Optional: `OPENAI_API_KEY`, `DEEPGRAM_API_KEY` (cloud voice).
  4. `npx wrangler deploy` Ã¢â€ â€™ open `https://<worker>.workers.dev/healthz` (expect `{"ok":true,"model":"claude-haiku-5-5"}`).
  5. Tell me the worker URL; I set `proxyUrl` on `Assets/_Fogbound/Config/ServiceLocator.asset` and `DevConfig` (useLiveAi) and rebuild.
- [M2] Run the actor eval against the deployed proxy and paste the result (or let me run it once the URL + DEV_TOKEN are in `proxy/.dev.vars`): `$env:FOGBOUND_DEV_TOKEN="<DEV_TOKEN>"; python tools/eval_actor.py --proxy https://<worker>.workers.dev`. Gates: 0 leaks, rejection < 5 %, p95 < 4 s. Extend `content/eval/c01_clockmaker.questions.jsonl` to 10 lines per suspect as you planned.
- [M2] On an Android phone: `adb install -r UnityProject/Builds/Android/fogbound.apk`; open Case 1 Ã¢â€ â€™ a suspect, hold the mic, ask a question in English and in Vietnamese; allow the microphone. Then `adb logcat -s Unity | findstr voice_used` and paste the line. Also refuse the permission once (Settings Ã¢â€ â€™ Apps Ã¢â€ â€™ reset) and confirm the mic disappears with the keyboard tip.
- [M2] Replace placeholder SFX: drop final clips over `UnityProject/Assets/_Fogbound/Audio/Sfx/sfx_{paper,card,stamp,teacup,gasp}.wav` (same names).
- [M4] Developer accounts: Apple Developer Program, Google Play Console, Steamworks (app + DLC). Then:
  - Products (same ids as `Core/Commerce/Store.cs`): `pack1_lamplighter` (non-consumable), `hints_10` (consumable), `decor_gaslight`, `outfit_scarf`, `outfit_bowtie` (non-consumable) in App Store Connect and Play Console; set prices there.
  - Steam: put the AppID in `Fogbound.Services.SteamIds.App` and DLC ids in `DlcByPack`; create the achievements listed in `docs/ACHIEVEMENTS.md` (Steam API names `ACH_<ID>`).
- [M4] Release keystore: create one (`keytool -genkeypair -v -keystore fogbound-release.keystore -alias fogbound -keyalg RSA -keysize 2048 -validity 10000`), keep it outside the repo, set env vars `FOGBOUND_KEYSTORE` (path), `FOGBOUND_KEYSTORE_PASS`, `FOGBOUND_KEY_ALIAS`, `FOGBOUND_KEY_PASS`, then Unity menu Fogbound Ã¢â€ â€™ Build Ã¢â€ â€™ Android App Bundle.
- [M4] IAP receipt verification secrets on the proxy: `npx wrangler secret put APPLE_ISSUER_ID` / `APPLE_KEY_ID` / `APPLE_PRIVATE_KEY` / `APPLE_BUNDLE_ID` (App Store Connect Ã¢â€ â€™ Keys Ã¢â€ â€™ In-App Purchase), `GOOGLE_SERVICE_ACCOUNT` (JSON) / `GOOGLE_PACKAGE`; then I finish the two TODO verification calls in `proxy/src/store.ts`. Also `ADMIN_TOKEN` for the reports export.
- [M4] CDN for packs: create an HTTPS bucket (e.g. Cloudflare R2 + custom domain), upload `UnityProject/ServerData/{Android,iOS,StandaloneWindows64}/` (rebuild with Fogbound â†’ Content â†’ Build Pack Bundles â†’ <platform> after any content change) per `tools/publish_pack.md`, set Remote Config `cdn_base`.
- [M6] Pack 1 art: generate every row of `docs/ART_REQUESTS.md` Â§ Pack 1 (Codex prompts included: 6 scenes, 9 suspects Ã— 4 expressions, 3 victim engravings, the evidence icons per case), drop the PNGs into `UnityProject/Assets/_Fogbound/Art/<group>/`, tell me â€” I swap the ids, move the listed hotspots and clear `artPending` so the shop sells Pack 1.
- [M4] Store listings: fill `REPLACE_WITH_Ã¢â‚¬Â¦` placeholders in `docs/store/privacy-policy.md`, host it at a public URL, choose disclosure option A or B in `docs/store/disclosure.md`, answer the rating questionnaires from `docs/store/age-rating.md`, upload `docs/store/assets/*`.
- [M3] Review the Vietnamese text: `content/strings/vi/ui.json`, `c01_clockmaker.json`, `c02_violinist.json`, `c03_telegram.json`, `m01Ã¢â‚¬Â¦m14_*.json` (edit in place; then `python tools/validate_cases.py --strings content/strings` and `python tools/sync_content.py`).
- [M3] UGS dashboard (cloud.unity.com, project 72da6462Ã¢â‚¬Â¦): (1) Authentication Ã¢â€ â€™ enable Anonymous sign-in; (2) Leaderboards Ã¢â€ â€™ create `morning_edition`, sort descending, reset daily at 00:00 UTC (keep archived versions); (3) Cloud Save Ã¢â€ â€™ no setup needed; (4) Remote Config Ã¢â€ â€™ add keys `ai_enabled` (bool true), `ai_model_class` ("quick"), `daily_schedule` (JSON array, may be `[]`), `hint_price` (int 1), `stt_cloud` (bool false); (5) Analytics Ã¢â€ â€™ create custom events listed in docs/reports/M1-report.md + M3 (`daily_open`, `daily_complete`, `achievement_unlocked`, `notify_optin`, `decor_bought`, `decor_placed`, `voice_used`, `voice_unavailable`). Then install the APK/AAB on a phone, solve one Morning Edition, and confirm the entry appears in the leaderboard page.
- [M3] Store test uploads: (Android) create an upload keystore in Player Settings Ã¢â€ â€™ Publishing Settings, rebuild with Unity menu Fogbound Ã¢â€ â€™ Build Ã¢â€ â€™ Android App Bundle, upload `UnityProject/Builds/Android/fogbound.aab` to Play Console Ã¢â€ â€™ Internal testing. (iOS) copy `UnityProject/Builds/iOS` to a Mac, open `Unity-iPhone.xcodeproj`, set your team + bundle id, Product Ã¢â€ â€™ Archive Ã¢â€ â€™ upload to TestFlight; paste the sizes App Store Connect reports.
- [M3] On a phone: turn on airplane mode, play today's Morning Edition to the result screen, confirm the reminder notification arrives at the chosen hour.

- [M5] Remote Config: create keys `cdn_base`, `interrogation_cap`, `interrogation_cap_per_pack`, `seasonal_sale` (defaults in `docs/LIVEOPS.md`); run `python tools/make_schedule.py --start 2026-11-01 --days 90`, paste the printed JSON into `daily_schedule`, Publish. Set `seasonal_sale` = `xmas` on 1 Dec, `""` on 6 Jan. Refill the schedule before mid-January 2027.
- [M5/M6] Store achievements: create every id in `docs/ACHIEVEMENTS.md` on Steamworks (Stats & Achievements), App Store Connect (Game Center) and Play Console (Play Games). The hooks are in (M6): for Android also save Play Console's `games-ids.xml` + APP_ID meta-data as `Assets/Plugins/Android/FogboundGames.androidlib` and add `implementation 'com.google.android.gms:play-services-games-v2:20.1.2'` to a custom main Gradle template (exact steps in docs/ACHIEVEMENTS.md); then unlock one achievement on each phone.
- [M5] Product `seasonal_xmas` (non-consumable) in App Store Connect and Play Console; Steam DLC id into `SteamIds.DlcByPack["xmas"]`.
- [M5] Christmas art per `docs/ART_REQUESTS.md` (2 scenes, 4 suspects Ãƒâ€” 4 expressions, victim engraving, evidence) by ~20 Nov for a 1 Dec sale; the case must not be sold with the Chapter 1 stand-in faces.
- [M5/M6] Vietnamese review of `content/strings/vi/m15Ã¢â‚¬Â¦m20_*.json`, `s01_christmas.json` (was c05_christmas) and Pack 1 `c04_lamplighter_1.json`, `c05_lamplighter_2.json`, `c06_lamplighter_3.json`.
- [M5] UGS Analytics Event Manager: register every event/parameter in `docs/TELEMETRY.md` (new: `daily_complete.date`, `daily_complete.offline`, `share.type=library_case`).

Decisions in M6 (details in docs/reports/M6-report.md): VI faces as primaries for lang=vi (EN faces fall back to them); tutorial beats close when followed or when leaving their tab; card detail lists only made deductions; Game Center via a GameKit bridge (Social API deprecated) and Play Games via JNI; art-pending packs never sold (QA flag show_art_pending); c05_christmas â†’ s01_christmas (art ids unchanged); Vane never a suspect before the finale.

Decisions in M5 (details in docs/reports/M5-report.md): schedule = no (mini,variant) repeat in 30 days + full rotation, deterministic, hash fallback; Christmas cast is new characters on stand-in portraits; seasonal case listed only during `seasonal_sale`, owners keep it; no mipmaps (NPOT + mips imported as RGBA32); Settle flushes the save before achievements.

Decisions in M4 (details in docs/reports/M4-report.md): grants only on verified+confirmed orders; packs remote via Addressables with static PackPaths.CdnBase; c04_sample is placeholder pack content; Steam premium includes Pack 1; Windows Mono until the IL2CPP module; analytics opt-out + Delete my data.

Decisions in M3 (details in docs/reports/M3-report.md): UTC day boundary + yesterday-alive streaks; one UGS board with daily reset; rewards once per case:variant/day; local save truth + cloud mirror; icons for the on-screen grid; Pin-this-line folded into automatic testimony cards + transcript search; Sentis/Pipeline/GDK packages removed.

Decisions in M2 (details in docs/reports/M2-report.md): Java/ObjC++ speech bridges; ISpeech error callback; cloud STT only on mobile behind `stt_cloud`; HLSL UI fog shader instead of Shader Graph; `ai_model_class` forwarded + logged, model stays pinned in the proxy.

Decisions in M0 (details in docs/reports/M0-report.md):
- Mocks back every service profile until M3 (UGS) / M4 (Steam).
- Per-layout SafeRoot + full-bleed background; screens generated from C#.
- Atlased textures import uncompressed; per-case evidence atlases; scenes keep mipmaps.
- TMP fonts: dynamic, pre-filled Latin + VI, not cleared on build, 1024Ã‚Â² @ 44 pt, LiberationSans VI fallback.
- SVG sources moved to art_source/ui_svg.

Known issues:
- Game Center / Play Games hooks are unverified on devices until the owner's store setup exists; Steam and the Editor mock work.
- Pack 1 and the Christmas case run on Chapter 1â€“3 stand-in art (docs/ART_REQUESTS.md).
- (Fixed in M5) scene textures imported as RGBA32 Ã¢â‚¬â€ AAB now 84.5 MB (1.0.31). Version scheme `1.0.<commit count>` since M4.
