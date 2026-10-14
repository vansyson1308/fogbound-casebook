# M0 — Bootstrap (paste into Claude Code at repo root, Unity Editor open on UnityProject, MCP connected)

Read CLAUDE.md, docs/DESIGN_BIBLE_v2.md §5 and §9, then do M0 end-to-end. Work in small verified steps; after each step compile, read the console, and commit. Do not start M1 features.

## 0. Preconditions (verify, don't assume)
- `UnityProject/ProjectSettings/ProjectVersion.txt` says `6000.3.x`. Project uses URP with the **2D Renderer** (check `Packages/manifest.json` and the URP asset). If the project was created from the "2D (URP)" template this is already true.
- MCP works: list the scene hierarchy and read the console through MCP before anything else. If either fails, stop and tell me exactly what to click.

## 1. Packages — ALREADY in Packages/manifest.json (verify they resolved without errors in Package Manager; fix any resolution error first). Installed: Input System 1.20, URP 17.3, 2D Animation 13, Test Framework 1.6, uGUI 2.0, AI Assistant 2.20-pre, Newtonsoft 3.2.2, Cinemachine 3.1.7, Addressables 2.8.1, Localization 1.5.13, IAP 5.4.4, UGS Authentication/CloudSave/Leaderboards/RemoteConfig/Analytics/Push, MCP for Unity (CoplayDev). Reference list:
`com.unity.inputsystem` 1.18.x · `com.unity.cinemachine` 3.1.x · `com.unity.addressables` 2.8.x · `com.unity.localization` 1.5.x · `com.unity.nuget.newtonsoft-json` 3.2.x · `com.unity.test-framework` 1.4.x · `com.unity.2d.animation` · `com.unity.2d.sprite` · `com.unity.services.authentication` · `com.unity.services.cloudsave` · `com.unity.services.leaderboards` · `com.unity.services.remote-config` · `com.unity.services.analytics` · `com.unity.purchasing` 5.3.x · `com.unity.ai.assistant` (Unity MCP; keep if present).
Project Settings: Active Input Handling = **Input System Package (New)**; Scripting Backend IL2CPP for Android/iOS; Api Compatibility .NET Standard 2.1; Asset Serialization **Force Text**; Version Control **Visible Meta Files**; Default orientation **Portrait** with Auto-rotation allowing Landscape Left/Right as well; Color space Linear; Android min API 25, target ARM64, ASTC default texture compression; Company "Van Sy Son", Product "Fogbound Casebook", bundle id `com.vansyson.fogbound`.

## 2. Folders + assembly definitions
Create exactly the layout in CLAUDE.md "Repo map". Asmdefs:
- `Fogbound.Core` — `"noEngineReferences": true`, references `Newtonsoft.Json` (precompiled), `autoReferenced: false`.
- `Fogbound.Services` — references Core, Unity services packages, `Unity.InputSystem` not needed here.
- `Fogbound.Runtime` — references Core, Services, `Unity.TextMeshPro`, `Unity.InputSystem`, `Unity.Cinemachine`, `Unity.Addressables`, `Unity.ResourceManager`, `Unity.Localization`, `Unity.2D.Animation.Runtime`.
- `Fogbound.Editor` — Editor only, references all above.
- `Fogbound.Tests.Core` (in `Tests/Core`) — references Core + `nunit.framework.dll`, `defineConstraints: ["UNITY_INCLUDE_TESTS"]`, no UnityEngine code inside. This is what `tools/core.csproj` also compiles.
- `Fogbound.Tests.EditMode`, `Fogbound.Tests.PlayMode` — standard test asmdefs.
Add `Assets/link.xml` preserving `Fogbound.Core` and `Newtonsoft.Json`.

## 3. Core skeleton (pure C#)
- `Model/CaseData.cs` etc.: records mirroring `content/schema/case.schema.json` (facts with per-variant text/card/icon/tokens, topics with `aliases/requires/requiresAny/reveals/revealsOnRepeat`, triggers with `pressure`, deductions, variants, reveal steps, tutorialBeats). `CaseLoader.FromJson(string)` with Newtonsoft; unknown fields ignored; `TRUE:`/`LIE:` prefixes and `(In truth …)` suffix stripped from `coverStory` on load into `coverStoryForModel`, kept raw in `coverStoryAuthor`.
- `Variants.Assign(playerId, caseId, variants)` = stable hash (FNV-1a over UTF-8) mod n; `Variants.Daily(dateUtc, miniId, n)`.
- `UnlockGraph.Reachable(case, variant)` — the same BFS as `tools/validate_cases.py` (reports + hotspots → topics (`requires` AND, `requiresAny` OR) → triggers → deductions, to fixed point). Port it faithfully; it will be used by hints and the safety net.
- `SaveData` (schema from GDD §17.3 + `attempts`, `pressure`) with `SaveMigrations.Upgrade(json)`.
- `Palette` constants and `Strings` key helpers.
Tests in `Tests/Core`: loader round-trips `c01_clockmaker.json` (read from `../content/cases` via a test helper that finds the repo root); `UnlockGraph` reaches every `proof` for A, B, C; variant hash is stable for 1,000 ids; save migration v1→v1 is identity.

## 4. Services
Interfaces exactly as Design Bible §5.4. Implement `Mock*` for all (in-memory storage with JSON file persistence under `Application.persistentDataPath`, scripted AI that answers from topics by alias match, speech unavailable, purchases return a static catalog, leaderboard in-memory, share logs to console, analytics logs to console + ring buffer, config from a ScriptableObject `DevConfig.asset`). `ServiceLocator` (ScriptableObject + static accessor) with a `ServicesProfile` enum {Mock, Ugs, Steam}; Boot picks Mock in Editor unless overridden.

## 5. Runtime boot
- `Assets/_Fogbound/Scenes/Boot.unity`: `Bootstrapper` MonoBehaviour → initialises `ServiceLocator`, loads `SaveData`, applies settings (text size, reduce motion, language), logs `app_open`, then shows `TitleScreen` prefab via a `ScreenRouter` (stack-based; screens are prefabs under `Prefabs/Screens/`; each screen is a `ScreenBase : MonoBehaviour` with `Show/Hide` + `OnBack`).
- Canvas: Screen Space – Overlay, CanvasScaler Scale With Screen Size (1080×1920 reference, match 0.5), a `SafeArea` component (write it: reads `Screen.safeArea`, re-applies on orientation/resolution change) on a root `SafeRoot` RectTransform. `OrientationWatcher` toggles `portrait`/`landscape` layout groups (both must exist on every screen prefab from now on).
- TMP font assets for the fonts already in `Assets/_Fogbound/Fonts/` (IMFellEnglishSC-Regular, LibreBaskerville-Variable + Italic, SpecialElite-Regular, AtkinsonHyperlegible-Regular/Bold). Generate SDF atlases via Font Asset Creator with the Vietnamese character set. Create `FogboundTheme.asset` (ScriptableObject) with the palette and font references; a `ThemedText`/`ThemedImage` helper applies it.
- `TitleScreen`: wordmark (`Art/Brand/logo_wordmark`), key art background, buttons Continue / Cases / Morning Edition / Office / Settings (all stubs except Settings which has text size, reduce motion, hunches toggle, language EN/VI placeholder). Must look right in both orientations.

## 6. Assets
Run `python tools/convert_assets.py --src ..\assets --skip-sm` if `Assets/_Fogbound/Art` is empty. Configure importers via an Editor script (`ArtImportRules`, `AssetPostprocessor`): Sprite (2D and UI), sRGB, mipmaps off for UI/Evidence/Chars, compression ASTC 6×6 (Scenes, Chars) / 4×4 (Evidence, UI, Brand), max size 2048; pivot center; Sprite Atlas v2 `Evidence.spriteatlasv2`, `UI.spriteatlasv2`, one atlas per suspect folder later. Scenes not in any atlas.

## 7. Content sync + validator menu
`python tools/sync_content.py` → StreamingAssets. Editor menu `Fogbound/Validate Cases` runs the same checks as the Python validator through Core (`CaseValidator` in Core, returns a list of findings) and prints to the console. Editor menu `Fogbound/Sync Content` shells out to the Python script.

## 8. Analytics + save proof
On boot: `IAnalytics.Event("app_open", {version, platform, lang})`. Save round-trip test in PlayMode: write SaveData, reload scene, read back equal.

## 9. Exit criteria (prove each, paste evidence)
- Console clean; `Tests/Core` + EditMode green (run via MCP `run_tests` and paste counts); PlayMode save test green.
- Title screen screenshot in 390×844 portrait and 1920×1080 landscape (Game view).
- `git status` clean after commits: `chore: bootstrap unity project`, `feat(core): case model + unlock graph`, `feat(services): interfaces + mocks`, `feat(runtime): boot + title`.
Then summarise in ≤10 lines what exists and what M1 should start with.
