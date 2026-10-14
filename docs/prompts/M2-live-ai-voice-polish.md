# M2 — Live AI actor, voice, trust, polish

Prereq: M1 exit criteria met. Read Design Bible v2 §2.3, §2.7, §2.8, §2.9, §5.5–5.7.

## Proxy
1. `cd proxy && npm install`. Create KV namespace (`npx wrangler kv namespace create KV`) and paste the id into `wrangler.toml`. Set secrets: `ANTHROPIC_API_KEY`, `SESSION_SECRET` (random 32 bytes), `DEV_TOKEN` (dev only), optionally `OPENAI_API_KEY`, `DEEPGRAM_API_KEY`. `npx wrangler dev` then `npx wrangler deploy`. Verify `/healthz`.
2. Smoke test `/v1/turn` with a request built from Case 1 / variant A / crane and the line "Where were you after ten?" — expect `topicId: t_crane_alibi` (or a valid reply) and `facts ⊆ revealable`. Paste the response.

## Client
3. `UgsAiActor : IAiActor` (in Services) — builds `SuspectAsk` from `CaseSession` (**never includes the culprit's true account, `tells` only for the culprit's variant as authored, revealable facts = `UnlockGraph.RevealableNow(session, suspect)`**), bearer token from `/v1/session` (dev token in Editor), 12 s timeout, one retry on 5xx/429 with backoff, `destroyCancellationToken`. On failure → `CaseSession.ActorUnavailable()` → chips-only for 60 s + banner "The fog is thick — use the suggested questions for now." No Patience cost on failure.
4. Pipeline order in `SuspectScreen`: IntentMatcher → KV/local cache (`ReplyCache` in Core keyed by case/variant/suspect/revealedMask/normalisedLine) → actor. Show caption "↳ <topic label>" when a free line was resolved to a topic (match or `topicId`).
5. Consent sheet before the first live call (copy from Design Bible §2.9); stored in settings; "Report this reply" posts to `/v1/report` with sessionId/turn/reason.
6. Remote Config keys: `ai_enabled` (bool), `ai_model_class`, `daily_schedule` (JSON), `hint_price`. Analytics: `ai_reply{latencyMs,source,rejectedFacts}`, `ai_error{reason}`, `ai_fact_rejected`, `question_asked{mode}` with `mode ∈ suggested|free|voice|intent`.

## Voice
7. `ISpeech` native plugins: Android `SpeechRecognizer` (Kotlin, `Plugins/Android/`), iOS `SFSpeechRecognizer` (Swift, `Plugins/iOS/`), both `vi-VN`/`en-GB`, partial results → input field, release → final. Feature-detect; permission denied → hide mic for the session + one-time tip "use the 🎤 on your keyboard". Desktop: `ISpeech.Available = false` in M2 (whisper.cpp later). Cloud fallback via `/v1/stt` behind a Remote Config flag. Privacy line in Settings.

## Polish
8. Fog drift + gaslight flicker Shader Graph on Scene and Title; "Reduce motion" disables. Card slide/paper SFX stubs; stamp thunk; teacup clink; gasp on break (placeholder clips in `Audio/`; I will replace).
9. Eval harness: `tools/eval_actor.py` reads `content/eval/c01_clockmaker.questions.jsonl` (I will extend it), calls the deployed proxy for each (variant, suspect, line, expectedTopic?) and reports: JSON validity, fact leaks (any `facts` ∉ revealable — must be 0), modern-word hits, topic precision/recall, p50/p95 latency, cost. Add to README how to run it.

## Exit criteria
- 10 free-text questions per suspect on a real device: rejection < 5 %, intent-match ≥ 30 %, p95 latency < 4 s. Paste the eval report.
- Consent + report flows screenshot. Voice works on at least one Android device (paste `voice_used` analytics line).
