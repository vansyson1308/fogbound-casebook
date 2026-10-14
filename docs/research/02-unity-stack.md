# Research 02 — Unity stack, services, MCP, Claude Code workflow (14 Oct 2026)

## 1. Unity version, licensing
- **Unity 6.3 LTS = 6000.3.26f1** (patch 8 Oct 2026); supported to Dec 2027 (extended Dec 2028). 6.6 Update = 6000.6.5f1 (short support). 6.4/6.5 EOL. **6.0 LTS EOL 16 Oct 2026.** Next LTS 6.7 end of 2026; Unity 7 Preview Dec 2026 (continuation, CoreCLR/.NET 10).
- Recommendation: 6000.3.x LTS, pin patch in `ProjectSettings/ProjectVersion.txt`, migrate once to 6.7 LTS in early 2027.
- Android floor API 25, Vulkan/GLES 3.0+, default ASTC. Built-in RP deprecated as of 6.5 → **URP 2D Renderer**.
- Runtime Fee cancelled Sep 2024. Personal free ≤ $200k revenue+funding; Pro $2,310/seat/yr (+5% Jan 2026). Splash optional on Unity 6.

## 2. UI — uGUI vs UI Toolkit
- Unity's own comparison (6000.7 manual): runtime recommendation = **uGUI**, alternative = UI Toolkit.
- UI Toolkit runtime gaps that matter here: **mobile text input bugs** (bug IN-84253, Android soft keyboard lag/drop, OK key not submitting, keyboard not shown/closed — open since Sep 2024, no confirmed fix in 6.x); GPU-bound on low-end Mali; Addressables can't load UXML/USS yet; no keyframe animation until 6.7.
- **Recommendation: uGUI + TextMeshPro** (bundled in com.unity.ugui 2.x). uGUI 2.6 (6.3+) adds a built-in **SafeArea** component with reference orientation. CanvasScaler Scale With Screen Size, match 0.5, portrait/landscape layout variants via orientation watcher. Pooled recycler for chat log. TMP SDF atlases 4096² with explicit Vietnamese character set + Latin fallback.
- Use UI Toolkit only for Editor tools.

## 3. Assets
- **WebP not supported by the importer** (rename trick blocked since 6000.3.8f1; Unity "evaluating"). Convert to PNG once; keep WebP sources outside Assets (or in a `~` folder).
- Texture compression: ASTC 6×6 for 1536×1024 scenes (~700 KB), 5×5/6×6 portraits with alpha, 4×4 icons/UI. Mipmaps off for UI. Avoid ETC2 fallbacks (RGBA32 decompression blow-up).
- Sprite Atlas v2 for icons/UI; don't atlas scenes. 9-slice via Sprite Editor borders + Image Sliced.
- SVG: `com.unity.vectorgraphics` 3.0.0-preview.7 on the new built-in Vector Graphics module (6.3+); for uGUI rasterise icons to PNG at 2–3 sizes.
- Addressables **2.8.1** for 6.0–6.3 (4.0.2 targets 6.6+ Content Directories). One group per case pack, LZ4, remote load path, `DownloadDependenciesAsync` on purchase, catalog updates without store builds.
- Budget: Play 200 MB base, iOS cellular prompt at 200 MB; aim ≤ 120 MB install, packs 8–15 MB.

## 4. Data
- `com.unity.nuget.newtonsoft-json` 3.2.1 (Json.NET 13.0.2, IL2CPP-safe). Not System.Text.Json. `link.xml` for data classes.
- Cases as JSON (author/Claude-friendly, diffable, downloadable); tunables as ScriptableObjects. JSON → immutable C# records in a pure assembly.
- Validation: JSON Schema + Python/Node validator in CI before Unity; EditMode test loads every case; same validator as Editor menu item.
- StreamingAssets for the tutorial case (Android: read via UnityWebRequest); purchasable content via Addressables `TextAsset`.

## 5. Speech-to-text (tiered)
- Tier 0 native: iOS `SFSpeechRecognizer` (vi-VN supported; on-device varies), Android `SpeechRecognizer` (vi-VN). No official Unity package; write ~200-line Swift/Kotlin plugins (EricBatlle/UnityAndroidSpeechRecognizer as template).
- Tier 1 on-device Whisper: Unity Inference Engine (`com.unity.ai.inference`) + HF `unity/inference-engine-whisper-tiny` (sample, no benchmarks, VI poor); whisper.unity (whisper.cpp, MIT, stale ~1 yr, "too slow" on Android). Desktop-only path.
- Tier 2 cloud (per minute, mid-2026): OpenAI gpt-4o-mini-transcribe $0.003; Deepgram Nova-3 $0.0043–0.0092 (VI batch+streaming, $200 free); Google v2 $0.016; AssemblyAI $0.0025 (no VI streaming); CF Workers AI Whisper $0.0005. ~$0.0005 per 5-s question.
- Default: native → cloud via proxy → typed always.

## 6. Unity Gaming Services (pricing page)
- Authentication free (anonymous, Apple, Google Play Games, custom OpenID).
- Cloud Save free 5 GiB / 1M writes / 1M reads per month; 2,000 keys & 5 MiB per player per class; Protected class server-write-only.
- Leaderboards "free for a limited time", caps unenforced. Remote Config free. Analytics free to 50k MAU. Push Notifications require Analytics.
- Cloud Code: **15 s timeout, 2 MiB response, no streaming** → poor LLM proxy.
- Unity IAP **5.3.1** (May 2026): `StoreController`, Google Billing 8.3, StoreKit 2 default, iOS 15+. Validate receipts server-side before unlocking Addressables.
- **LLM proxy recommendation: Cloudflare Workers** (streaming, no cold start, free 100k req/day; paid $5/mo 10M req). Validate the UGS access token (JWT) in the Worker so only real players call it. Alternatives: Firebase Functions 2nd gen, Supabase Edge Functions.

## 7. Calling the LLM from Unity
- Unity 6 `Awaitable`; `UnityWebRequest.SendWebRequest()` awaitable; `destroyCancellationToken`; per-request CTS + `Abort()`; backoff on 429/5xx honouring `Retry-After`; idempotency key per turn.
- SSE: subclass `DownloadHandlerScript`, buffer by `\n\n`. Non-streaming: `UploadHandlerRaw` + `DownloadHandlerBuffer`.
- Skip third-party LLM packages on the client; write ~150 lines around UnityWebRequest for your own `/v1/turn` contract. LLMUnity (local llama.cpp) only for a desktop offline degraded mode.

## 8. Unity MCP for Claude Code
- **Official Unity MCP Server** in `com.unity.ai.assistant` 2.x (Unity 6.0+). Free, no credits (Unite Seoul Jul 2026). Relay binary `~/.unity/relay/relay_win.exe --mcp`. Setup: Edit > Project Settings > AI > Unity MCP → Running → Integrations → Configure Claude Code (or `claude mcp add unity-mcp -- "%USERPROFILE%\.unity\relay\relay_win.exe" --mcp`). Accept the first connection under Pending Connections. Tools: `Unity_ManageScene`, `Unity_ManageGameObject`, `Unity_ReadConsole`, script create/read/modify, component read/write, build settings, custom C# tools. Needs a Unity-Cloud-linked project. ToS 17.2 scare (Jun 2026) — Unity says local Editor MCP is allowed.
- **CoplayDev/unity-mcp** — MIT, 14.9k★, v10.3.0 (4 Oct 2026), Unity 2021.3–6.x, Python 3.10+/uv, stdio or HTTP `http://localhost:8080/mcp`, 40+ tools incl. `manage_script`, `apply_text_edits`, `manage_scene`, `manage_gameobject`, `manage_components`, `manage_prefabs`, `manage_ui`, `manage_asset`, **`run_tests`**, `read_console`, `execute_menu_item`, `batch_execute`, `validate_script`. Install: Package Manager git URL `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main` → Window > MCP for Unity > Start Server > Configure All Detected Clients; manual `claude mcp add --transport http unity-mcp http://localhost:8080/mcp`.
- Others: IvanMurzak/Unity-MCP (70+ tools, Roslyn `script-execute`, path must not contain spaces); CoderGamester/mcp-unity (Node, PlayMode run_tests drops bridge on domain reload — disable Reload Domain).
- Pitfalls: Editor must be open; script edits trigger domain reload killing in-flight calls — batch edits then one refresh; Windows path quoting; never hand-edit `.unity/.prefab/.asset/.meta` YAML.
- **Recommendation: both** official (scene/GO/console) + CoplayDev (tests, prefabs, UI, batch).

## 9. Claude Code + Unity workflow
- CLAUDE.md: exact editor version; URP 2D; Input System; uGUI+TMP; IL2CPP/.NET Standard 2.1; async rules; folder + asmdef map; "never edit YAML as text"; "after script changes: refresh → read_console; not done while errors"; headless test command; schema path + validator command; localisation rules; commit conventions.
- Headless (Windows): `"C:\Program Files\Unity\Hub\Editor\6000.3.26f1\Editor\Unity.exe" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults Results/edit.xml -logFile Logs/edit.log`; builds via `-executeMethod BuildScripts.BuildAndroid -quit`. Exit 0/2/3. Only one Editor instance per project — use a second clone/worktree for headless runs while the MCP editor is open.
- Test Framework 1.4.x stable (2.0 experimental). Assemblies: Core (pure C#), Runtime, Editor, Tests.EditMode, Tests.PlayMode. Mirror Core in a csproj for `dotnet test`.
- Packages: Input System 1.18.0, Localization 1.5.13, Addressables 2.8.1, Cinemachine 3.1.5, 2D Animation 9.x, Shader Graph with URP 17.x.
- Git: Force Text + Visible Meta Files; `.gitignore` Library/Temp/Obj/Build/Logs/UserSettings/.vs/.idea/*.csproj/*.sln; `.gitattributes` LFS for binaries, `-diff merge=unityyamlmerge` for YAML. Unity DevOps VCS per-seat free since Mar 2026 but Git keeps Claude Code's native workflow.
- CI: GameCI `game-ci/unity-test-runner@v4` + `unity-builder@v4` with `UNITY_LICENSE`; run JSON validator + `dotnet test` first.

## 10. 2D narrative extras
- Expressions: 2D Animation Sprite Swap (Sprite Library/Resolver) + two stacked Images alpha-tweened 150 ms.
- Cutscenes: Timeline + Signals; subtitles from Localization.
- Pan/zoom: Cinemachine 3.1.5 `CinemachineCamera` + `CinemachineConfiner2D`; EnhancedTouch controller for drag/pinch with inertia; two vcams for portrait/landscape.
- Fog/gaslight: URP 2D + Shader Graph (Sprite Unlit) scrolling noise × soft mask; Light 2D intensity on sin(time); one full-screen quad.
- Audio: built-in Unity Audio + Mixer snapshots is enough; FMOD/Wwise indie tiers exist but not worth it here.

## Flags
Cloudflare plan numbers, Timeline/2D Animation bundled versions, Anthropic .NET SDK Unity compatibility, FMOD thresholds — unverified. Leaderboards pricing "free for a limited time".

## Sources
unity.com/releases (6 releases; whats-new 6000.6.5f1) · latestat.com/unity · unity.com/runtime-fee · enginesdatabase (licensing 2026) · unity.com render-pipelines-strategy-2026 · unity.com Unite Seoul 2026 recap · docs.unity.com Android requirements 6000.3 · docs.unity.com ui-system-compare 6000.7 · discussions.unity.com (UI Toolkit status Nov 2025; Android input fields; UI Toolkit slow on old Android; WebP feature request; leaderboard pricing; Cinemachine 3.1.5; DevOps 2026) · docs.unity3d.com packages (ugui 2.0/2.6 SafeArea; vectorgraphics 3.0; addressables 2.8/4.0; newtonsoft 3.2; purchasing 5.3; inputsystem 1.18; localization 1.5; 2d.animation 9.2; test-framework 2.0; ai.assistant 2.0 MCP get-started) · unity.com/blog (content directories; unity-ai-mcp) · unity.com/products/ai · huggingface.co/unity/inference-engine-whisper-tiny · sourcepulse (whisper.unity; com.openai.unity; LLMUnity) · github EricBatlle/UnityAndroidSpeechRecognizer · convertaudiototext (STT pricing 2026) · unity.com gaming-services pricing · docs.unity.com cloud-code limits; cloud-save player-data; push-notifications · docs.unity3d.com Awaitable · roboin.io (Unity ToS clarification) · github CoplayDev/unity-mcp; CoderGamester/mcp-unity; IvanMurzak/Unity-MCP · thepromptshelf (Claude Code Unity 2026) · devinreimer.substack (CLAUDE.md for Unity) · docs.unity3d.com run-tests-from-command-line · game.ci activation · audiokinetic (Wwise indie) · gamefromscratch (FMOD indie)
