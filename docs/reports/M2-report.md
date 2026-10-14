# M2 — Live AI actor, voice, trust, polish: report (2026-10-14)

**Status: PARTIAL.** Everything that can be built and verified on this machine is done and green. The exit criteria
that need the owner's accounts or a physical phone (deployed proxy with a real model key, real-device eval, voice on
an Android device) are BLOCKED with exact steps in `docs/STATUS.md`.

## Summary (≤ 10 lines)
1. Proxy (Cloudflare Worker): Claude Haiku 5.5 via the official SDK with structured outputs, pinned model, KV cache + daily budget, rate limiter, VI-safe modern-word filter, `/v1/session|turn|report|stt`; per-turn `x-cost-usd`; node tests 6/6, typecheck clean.
2. Client live actor (`ProxyAiActor`): session token, 12 s timeout, one retry on 401/429/5xx; proxy fallback → `ActorUnavailableException` → no Patience cost, "The fog is thick" chips-only window.
3. Free-text pipeline in order: IntentMatcher → `ReplyCache` (Core, LRU) → consent gate → actor → `ReplyValidator`; caption "↳ topic" when a line resolves to a topic.
4. Trust: consent sheet before the first AI call (decline sends nothing, costs nothing), Report on every AI reply → `/v1/report`, privacy line in Settings, `ai_enabled` kill switch.
5. Voice: push-to-talk mic; Android `SpeechRecognizer` and iOS `SFSpeechRecognizer` bridges (vi-VN / en-GB, partials → input, release → final); refusal hides the mic for the session + keyboard-dictation tip; cloud `/v1/stt` fallback behind `stt_cloud`; desktop unavailable (mic hidden).
6. Polish: drifting fog (UI shader) and gaslight flicker on Title and Scene, frozen by Reduce motion; SFX cues (paper, card slide, stamp, teacup, gasp) with generated placeholder clips.
7. Eval harness `tools/eval_actor.py` (gates: 0 leaks, valid JSON, rejection < 5 %, p95 < 4 s) + README section.
8. Android IL2CPP APK builds with the speech plugin (manifest: RECORD_AUDIO + RecognitionService query).
9. Tests: Core 138 · EditMode 57 · PlayMode 8 — all green; console clean; validator green.
10. Next: M3 (Chapter 1 cases 2–3, daily minis, UGS services, EN+VI) once the owner unblocks the proxy.

## Exit criteria

| Criterion | Evidence | Status |
|---|---|---|
| 10 free-text questions per suspect on a real device: rejection < 5 %, intent-match ≥ 30 %, p95 < 4 s; paste eval report | Harness ready and run end to end against local `wrangler dev`: 10/10 valid JSON, **0 fact leaks**, 0 modern words, p95 0.38 s — but 100 % fallback `model_error` because the local key is a placeholder (proxy log: Anthropic `401`). `docs/reports/M2/eval_c01_clockmaker.md` | ⛔ BLOCKED (owner key + deploy + device) |
| Consent + report flows screenshot | `docs/reports/M2/Consent_portrait_390x844.jpg`, `Report_portrait_390x844.jpg` from PlayMode `TrustFlowTests` (decline → 0 calls, 0 Patience; agree → 1 call; Report → 1 `/v1/report`) | ✅ |
| Voice works on at least one Android device (`voice_used` line) | Flow verified in PlayMode `VoiceFlowTests` with a scripted recogniser (`voice_used`, `question_asked{mode=voice}`, refusal hides mic); `docs/reports/M2/Voice_listening_portrait_390x844.jpg`; APK with plugin builds. On-device check not possible here | ⛔ BLOCKED (owner device) |
| Proxy smoke test `/v1/turn` (step 2) | Local `wrangler dev`: `/healthz` ok, `/v1/session` token, `/v1/turn` → schema-valid reply (fallback without a key), 401 without token; deployed smoke test needs the owner's Cloudflare account | ⚠️ local only |

## Steps

| # | Step | Where | Status |
|---|---|---|---|
| 1 | Proxy install, KV, secrets, deploy | `proxy/` (code, tests, `wrangler.toml`); KV id + secrets + deploy are owner actions | ⚠️ code done, deploy BLOCKED |
| 2 | Smoke test `/v1/turn` | local dev run (above) | ⚠️ local |
| 3 | Live actor client | `Services/ProxyAiActor.cs`, `Core/Ai/PromptBuilder.cs` (revealable = reveals of available topics; cover story author marks stripped; true account never sent) | ✅ |
| 4 | Pipeline order + topic caption | `Runtime/Case/CaseController.cs` `AskFree`, `Core/Ai/ReplyCache.cs`, `SuspectScreen` "↳" caption | ✅ |
| 5 | Consent sheet + report | `SuspectScreen.EnsureConsent`, `CaseController.ReportReply`, `TrustFlowTests` | ✅ |
| 6 | Remote Config keys + analytics | `Services/RemoteKeys.cs`; `ai_reply{latencyMs,source,rejectedFacts}`, `ai_error{reason}`, `ai_fact_rejected`, `question_asked{mode}` in `CaseController.cs` | ✅ |
| 7 | Voice | `Plugins/Android/FogboundSpeech.java`, `Plugins/iOS/FogboundSpeech.mm`, `Services/Speech/*`, `Editor/SpeechBuildSteps.cs`, `SuspectScreen` voice section | ✅ (device check BLOCKED) |
| 8 | Polish | `Shaders/FogDrift.shader`, `Runtime/UI/FogDrift.cs`, `GaslightFlicker.cs`, `Runtime/Audio/Sfx*.cs`, `Editor/AtmosphereBuilder.cs`, `tools/make_placeholders.py` | ✅ (placeholder audio) |
| 9 | Eval harness + README | `tools/eval_actor.py`, README "Evaluating the live actor" | ✅ |

## Tests
- Core (`Fogbound.Tests.Core`): 138 passed.
- EditMode (`Fogbound.Tests.EditMode`): 57 passed — new: `SpeechTests` (locale map, mic-hiding codes, WAV encoder, manifest query idempotence, no mic in Editor), `PolishTests` (fog/gaslight on both Title layouts, nothing blocks taps, every SFX cue has a clip, Boot wires the catalog, flicker bounds, repeat-drop), `ProxyActorTests`.
- PlayMode: 8 passed — `BootTests` ×2, `Case1PlaythroughTests`, `TrustFlowTests`, `VoiceFlowTests` ×2, `PolishFlowTests` ×2.
- Proxy: `npm test` 6/6, `tsc --noEmit` clean.
- Validator: `python tools/validate_cases.py --strings content/strings` → 0 failures (1 expected warning: no vi case table — M3).
- Android: `BuildScripts.BuildAndroid` → `Build Finished, Result: Success` (IL2CPP ARM64, 127 MB).

## Decisions (`// DECISION:` in code)
- Native bridges in **Java** and **Objective-C++** instead of Kotlin/Swift: no Kotlin stdlib or Swift bridging setup in the generated Gradle/Xcode projects; same platform APIs.
- iOS `__Internal` imports compiled only for the iOS player (IL2CPP on Android links them statically and failed).
- `ISpeech.Start` gained an `error` callback (permission / unavailable / no_match / network); permission and unavailable hide the mic for the session.
- Cloud STT records 16 kHz mono WAV (≤ 15 s) and is used only on mobile when no native recogniser exists and `stt_cloud` is on; proxy caps uploads at 1 MB.
- Fog is a hand-written HLSL UI shader rather than Shader Graph (no `.shadergraph` authoring from code; reviewable as source); procedural noise, no texture.
- `ai_model_class` is forwarded and logged; the proxy keeps the pinned model (CLAUDE.md) — a "standard" class needs its own pinned ID and prices (M5 LiveOps).
- iOS usage strings are English for now; Vietnamese `InfoPlist.strings` with store prep (M4).
- Transcript search / "Pin this line" (Design Bible §2.4) moved to M3 with the Chapter 1 Casebook work; Casebook search and stars already exist.

## Known gaps & risks
- Real model quality/latency unmeasured until the proxy is deployed with a key (eval gates may need prompt or `THINKING=disabled` tuning).
- Voice untested on hardware; Vietnamese on-device models vary by phone (falls back to "unavailable" → hidden mic + tip).
- Placeholder SFX/fog art are synthetic; owner replaces `Assets/_Fogbound/Audio/Sfx/*.wav` (same names keep references).
- APK grew to 127 MB (M0: 64 MB) with Chapter 1 art and the unused Sentis / pipeline / GDK packages — strip before M4 (budget ≤ 120 MB install).
- If Android minify is enabled later, add a keep rule for `com.vansyson.fogbound.**`.
