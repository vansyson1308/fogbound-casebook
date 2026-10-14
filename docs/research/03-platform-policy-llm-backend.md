# Research 03 — Store policy, LLM provider, proxy, safety, STT, pricing (14 Oct 2026)

## 1. Steam
- Content survey §3 Generative AI: Pre-Generated vs **Live-Generated** ("content created with the help of AI tools while the game is running"). Live-generated must also "describe the guardrails on your AI to ensure it isn't generating illegal content"; players can report via Overlay; games lacking safeguards risk removal. Disclosure shown in an "AI Generated Content Disclosure" box on the store page.
- Jan 2026 rewrite: focus on player-consumed content (art, sound, story, localisation, marketing, runtime generation); coding assistants out of scope.
- **Ongoing API cost rule:** live-generated AI with ongoing costs must collect payment via Steam (base price, MTX, subscription, or DLC). No off-Steam credit sales.
- Peers: Vaudeville one-sentence disclosure, no guardrail statement, Mixed 48%; Suck Up! "uses advanced AI … responds in real time", Mixed 63%. Backlash hits *visible AI replacing authored work* and *vague* disclosure. Recommended wording names category, scope, safeguards — the deterministic engine is a differentiator; say so.
- Steam Deck: use `ISteamUtils::ShowFloatingGamepadTextInput` (pass field rect; `FloatingGamepadTextInputDismissed_t`) or `ShowGamepadTextInput`; keep chips + voice so controller players never must type.
- Prices (GameDiscoverCo to Oct 2025): median top-50 new game $15.64; ">$25 getting trickier". AI-NPC indies $16.99–19.99. Band: **$12.99–19.99** with API cost baked in + per-session cap.

## 2. Apple / Google
- Apple 1.2 (UGC): filter, report with timely response, block, contact info; WWDC26 (9 Jun 2026) update: active moderation, remediation plan, age-appropriate content for children. **5.1.2(i)** (Nov 2025): disclose sharing personal data with third-party AI and get explicit permission first → one-time consent screen naming the provider. 5.1.1(v): no forced login. New age tiers 13+/16+/18+ (mandatory from Sept 2026); murder-mystery → 13+.
- Google Play "AI-Generated Content" policy: prevent Restricted Content; **in-app report/flag without leaving the app**; UGC policy (report/block). July 2026 update tightened chat-app scrutiny. IARC Teen/PEGI 12–16.
- Fees: Apple Small Business 15% (<$1M). US link-out: no commission today; Apple proposed 15%/5% Aug 2026 (pending). Google post-Epic (Jun/Sep 2026): IAP 20% + 5% billing (new installs), 15%/20% external links; "first $1M at 10%" tier reported. Plan ≈15–25% effective.
- COPPA amended rule compliance 22 Apr 2026: chat text is personal info → keep 13+/Teen; under-13 chips only.

## 3. LLM provider (per 1M tokens, Oct 2026)
| Model | In / cached / Out | JSON schema | Notes |
|---|---|---|---|
| **Claude Haiku 5.5** (8 Oct 2026) | $0.10 / $0.01 / $0.50 | Native structured outputs (`output_config.format`) | Min cacheable prompt **512 tokens** (4.5 was 4,096). Effort levels. Tokeniser ~30% more tokens → budget 1.3×. Expect ~0.5–1.5 s TTFT at effort=low (unverified). |
| Claude Haiku 4.5 | $1 / $0.10 / $5 | yes | superseded |
| OpenAI GPT-6 Luna (23 Sep 2026) | $0.10 / $0.01 / $0.50 | yes | auto prefix cache ≥1,024 tokens; effort `none` |
| Gemini 2.5 Flash-Lite | $0.10 / $0.01 / $0.40 | responseSchema | newer Flash-Lite 3.x pricier, thinking on by default |
| DeepSeek V4.1 Flash | $0.30 / $0.006 / $1.20 (half off-peak) | JSON mode | variable latency, China-hosted optics |
| Mistral Small 4 | $0.15 / – / $0.60 | JSON mode | weakest Vietnamese |
| Groq GPT-OSS-20B / Llama 8B | $0.075/$0.30; $0.05/$0.08 | JSON mode | fastest; Llama 8B VI poor |
- Vietnamese: Gemini/GPT/Claude strong; DeepSeek/Qwen good; Llama 8B/Mistral weak. Run a 50-prompt VI eval before committing.
- Cost per session (20 calls × 1.2k in / 120 out): Haiku 5.5 ≈ **$0.0026–0.0047** (cached prefix); GPT-6 Luna ≈ $0.0025–0.0036; Flash-Lite $0.0034. Per 10k DAU/month (300k sessions): Haiku ≈ $780–1,400. **$200/mo Anthropic credit ≈ 45–75k sessions ≈ 1,500–2,500 DAU.**
- **Recommendation: Haiku 5.5 primary, GPT-6 Luna fallback** via AI Gateway; `max_tokens` ≈ 160, effort=low, no thinking.

## 4. Proxy
- **Cloudflare Workers + AI Gateway + Durable Objects + KV**: Workers Paid $5/mo (10M req, 30M CPU-ms); AI Gateway free (caching, rate limit, retries, model fallback); DO 1M req included then $0.15/M; KV reads $0.50/M. **≈ $10–20/mo infra at 10k DAU.** Workers AI can host Llama Guard for guardrails.
- Supabase Edge Functions: Pro $25 + $2/M beyond 2M → ≈ $33/mo; Postgres + anon auth. Unity Cloud Code: 15 s timeout, billed on wait time — not for the hot path. Railway: ≈ $15/mo always-on Node; only for long WebSockets.
- Controls: key only in Worker secrets; short-lived JWT (15 min) after attestation (iOS App Attest; Android Play Integrity — default 10k tokens/day, raise via console; Steam `GetAuthTicketForWebApi`); per-device token bucket (30/12 min, 60/h), per-IP, global breaker; nonce+timestamp; daily $ budget kill switch returning canned per-suspect fallback; AI Gateway rate limit as second fuse; provider spend limits; cache chip-equivalent questions by `(caseId, suspectId, variant, revealedMask, normalisedLine)`; logs 30–90 days, hashed device id; GDPR delete endpoint.

## 5. Safety
- Input: OpenAI `omni-moderation-latest` free (40 languages; VI unconfirmed); Mistral Moderation free; Llama Guard 4 on Groq/Workers AI ($0.48/M). Zero-cost block-list first (slurs, PII regex, "ignore previous instructions", "system prompt").
- Output matters more: JSON schema validation; `facts[]` ⊆ allowlist; reject replies containing unrevealed fact text or "as an AI"/"language model"/"prompt".
- Injection pattern: engine owns truth; LLM sees persona, mood, allowlisted facts with IDs, last 6 turns, player line wrapped as data. Structured `intent`/`facts` enums make injections inert. Canned fallback on schema failure; one regenerate with stronger instruction; cap input ~200 chars; strip markup/unicode tricks.
- Report button on every reply (Play AI policy, Apple 1.2, Steam Overlay); respond within days.

## 6. STT (per minute)
OpenAI gpt-4o-mini-transcribe $0.003 (realtime WS) · Deepgram Nova-3 $0.0043–0.0058 (VI batch+streaming, ~300 ms partials, $200 free) · Google v2 $0.016 · AssemblyAI $0.0025 (no VI streaming) · Mistral Voxtral $0.003 · CF Workers AI Whisper turbo $0.0005 (batch) · Groq Whisper $0.0007 (batch). ~2 min audio/session → $0.001–0.01; at 300k sessions $300–3,000/mo — comparable to the LLM bill. **On-device first**: iOS `SFSpeechRecognizer` vi-VN (iOS 26 `SpeechAnalyzer` has no VI at launch), Android `SpeechRecognizer` vi-VN. Desktop whisper.cpp small. Voice optional; chips baseline.

## 7. Competitive pricing
Golden Idol mobile (Feb 2026): free + one unlock (~$7.99–9.99 est.); Rise mobile Jul 2026 ≈ $4–5 regional. Obra Dinn $19.99 (no mobile). Overboard! $5.99 iOS. Tangle Tower $4.99 mobile. Ace Attorney Trilogy mobile $24.99 (sale $14.99). Unsolved Case Files 3D free + ads, packs $6.99–59.99 (tiny volume). → Premium mobile mystery **$4.99–9.99** (free download + one unlock dominant); Steam **$12.99–19.99**. Hybrid for an LLM game: paid base incl. first cases + call cap, DLC packs $2.99–4.99 that also replenish the budget.

## Uncertainties
Haiku 5.5 short-prompt TTFT; VI ranking in the $0.10 tier; Apple link-out commission; Google $1M-tier eligibility; Golden Idol unlock price; moderation VI coverage.

## Sources
partner.steamgames.com (contentsurvey; ISteamUtils) · videogameschronicle / notebookcheck / tbreak (Steam AI disclosure 2024, Jan 2026) · store.steampowered.com (Vaudeville 2240920; Suck Up 2726370) · gamedeveloper.com (Vaudeville pre-mortem) · everythingedinburgh (Vapor World) · strayspark (disclosure examples 2026) · gamedevreports.substack (GameDiscoverCo pricing) · steampageanalyzer (median game 2026) · developer.apple.com guidelines · conductatlas (Apple 2026-06-09 change) · igeeksblog (5.1.2(i)) · iclarified / trysonar (age tiers) · iphoneincanada (link-out fee proposal) · support.google.com (AI-generated content 13985936; UGC 112622) · notebookcheck / pixelappy (Google fees 2026) · platform.claude.com (pricing; prompt-caching; structured-outputs) · androidauthority (Haiku 5.5) · artificialanalysis.ai · developers.openai.com pricing · eesel (GPT-6 Luna) · ai.google.dev pricing · api-docs.deepseek.com · docs.mistral.ai pricing · costbench (Groq Apr 2026) · cerebras.ai pricing · developers.cloudflare.com (workers; ai-gateway; workers-ai pricing) · supabase.com/pricing · docs.unity.com cloud-code cost · railway.com/pricing · developer.android.com Play Integrity setup · nativephp (API attestation) · ggwp.com (COPPA) · developers.openai.com moderation · respan.ai (NPC guide) · deepgram.com (pricing; Nova-3 languages) · cloud.google.com STT pricing · assemblyai.com/pricing · addpipe (SpeechAnalyzer) · ixbt.games (Golden Idol mobile Feb/Jul 2026) · apppricinglab · apps.apple.com (Unsolved Case Files 3D) · gamingtrend (Overboard!) · pocketgamer (Tangle Tower) · pockettactics (Ace Attorney mobile)
