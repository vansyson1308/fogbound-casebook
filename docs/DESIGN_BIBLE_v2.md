# FOGBOUND CASEBOOK — Design Bible v2 (Unity build)

**Version:** 2.0 · 14 Oct 2026 · supersedes GDD v1 §17 (tech) and amends the sections named below. Everything in GDD v1 not amended here still applies.
**Owner:** Van Sy Son (vansyson1308) · **Engine:** Unity 6.3 LTS · **Targets:** iOS, Android (portrait-first), Steam (landscape). The RUN.world build is a separate target and is *not* built from this repo.

This document is the result of a competitive study of the genre's top tier (Golden Idol, Obra Dinn, Her Story, Ace Attorney, Pentiment, Roottrees, Lorelei, Shadows of Doubt, Paradise Killer, Overboard!, Tangle Tower, Disco Elysium, Blue Prince, Murdle), of every shipped AI-interrogation game (Vaudeville, Uncover the Smoking Gun, Doki Doki AI Interrogation, Suck Up!, Whispers from the Star, Verbal Verdict, Dead Meat), of viral daily formats (Wordle, Connections, Puzzmo, Framed), and of the cozy-mystery market. Full reports: `docs/research/`.

---

## 1. What we keep (the GDD v1 core is right)

| GDD v1 idea | Why research confirms it |
|---|---|
| **Engine owns truth, AI only acts** (§6) | Every AI-interrogation game's #1 complaint is suspects contradicting each other or the plot by accident (Vaudeville, Whispers). A single truth table with the LLM constrained to revealable fact IDs is the only known fix. Verbal Verdict's community reached the same conclusion: "LLM parses intent, writers author answers." |
| **Solvable without AI** (§0.2) | Smoking Gun reviewers skipped interrogation in later cases because it was unreliable. Suggested chips must be a complete path. |
| **Scripted confession + newspaper epilogue** (§5.5) | Smoking Gun's AI-written case-closing newspaper "felt clumsy". Hand-write every set piece; AI only in the middle. |
| **3 culprit variants** + "Your culprit might not be mine" (§8.9, §13) | Shadows of Doubt proves pure procgen mysteries read as samey/unsolvable; authored variants with a validator is the right middle. |
| **Patience** (§5.3.4) | Fixed question budget (Pentiment's days, Detective '26's turn counter) forces strategy *and* bounds LLM cost. |
| **Cozy, no gore, cat** (§1.1) | Steam "Cozy" tag releases +143% YoY in 2026; Cozy+Puzzle games hit 1,000 reviews at 2.6× the Steam-wide rate. "Cosy crime" is now a named sub-genre (DiGRA 2026). |
| **No energy, no timers, case packs** (§14) | Players punish energy gates on *thinking* actions (Small Town Murders, June's Journey). Monetise cases, never questions. |

---

## 2. What we add (ranked by impact)

### 2.1 Accusation v2 — bundle lock + near-miss feedback (amends §5.5)
*From Obra Dinn / Roottrees (3-slot lock) and Golden Idol ("≤2 mistakes" indicator).*

- The accusation is validated as **one bundle**: who + why + how + 2 proof cards. Never reveal which single slot is wrong.
- **3 attempts per story case** (was 1). After a wrong bundle the game shows **categorised feedback only**: *"Your proof holds. Your reasoning about why does not."* — i.e. one line per category group: `{suspect+proof}` and `{motive+method}`, each either "holds" or "does not hold". Never "the culprit is wrong".
- Attempt penalty: −15 score per failed attempt. After 3 failures: case marked **Unsolved**, full reveal shown, reopen allowed with the next variant.
- Morning Edition keeps **1 attempt** (leaderboard fairness).
- Rank thresholds unchanged (95/80/60).

### 2.2 Pressure → Break (new mechanic, amends §5.3)
*From Doki Doki's heartbeat, Smoking Gun's "system overload", Kaigan's Interrogation stress meter.*

- Each suspect has **Pressure 0–3** (shown as cracks on the portrait frame) next to Patience.
- Pressure rises **only** on deterministic events: presenting a card that is a `trigger` for this suspect in this variant (+1), or confronting with a deduction whose `suspect` is them (+1). Free-text can never raise it (the LLM has no authority).
- At Pressure 3 the suspect **breaks**: portrait → `broken`, scripted `breakLine` from JSON, a new `report` card "X's story has collapsed", and the Accuse button glows. The culprit breaking is the strongest possible hint without naming them.
- Innocent suspects can also break (on herring triggers) — they confess the *herring* ("Fine! I sell my designs under a man's name…"), which is both a red herring and a satisfying beat.
- Pressure is **not** required to solve. It is the drama layer.

### 2.3 Intent-first dialogue pipeline (amends §6)
*From Smoking Gun's top complaint ("misreads precisely-phrased questions") and Vaudeville's cost post-mortem.*

Every free-text/voice line goes through three stages, cheapest first:

1. **Local intent match (0 ms, $0):** normalise the line, match against each unlocked `topic.aliases` (lowercase keywords/regex per language). Hit → play the **scripted** answer + reveal, no LLM call. Show the chip label as a small caption ("↳ Where were you last night?") so the player learns the vocabulary. Target: ≥40 % of free-text hits this path.
2. **Cached:** `(caseId, suspectId, variant, revealedMask, normalisedLine)` → previous validated reply. Hit → replay.
3. **LLM actor (Claude Haiku 5.5 via proxy):** the JSON schema gains a field `topicId` (enum of currently unlocked topic IDs + `"none"`). If the model returns a topic ID, the engine **overrides the reply with the scripted answer** for that topic and still reveals its facts. The AI reply text is only shown when `topicId == "none"`. This makes "precisely phrased question → wrong answer" nearly impossible while keeping free-form chatter alive.

Response-shape rules in the system prompt (from Whispers' "ends every line with a question" complaint): never end on a question unless deflecting; never repeat the detective's words back; vary openers; ≤45 words; no modern words.

### 2.4 Searchable Casebook and transcript (amends §5.2)
*From Lorelei (all documents readable anywhere) and Roottrees' top missing feature.*

- Casebook has a search field; matches card text, suspect names, times, places.
- Every suspect's chat log is kept and searchable; tapping a line in search jumps to it. A **"Pin this line"** action turns any suspect reply that revealed a fact into its testimony card (cards always use scripted `cardText`).
- Cards can be **starred**; starred cards appear first in the Board and accusation pickers.

### 2.5 Hattie's inner voice (amends §5.6)
*From Disco Elysium's interjecting skills, Roottrees' "rubber duck", Murdle's Inspector Irratino.*

- When both cards of an undiscovered valid deduction are in the Casebook, Hattie may interject once (subtle: a small speech bubble on the Board tab, "Something in here doesn't add up") after 90 s of no progress. Setting: *Hattie's hunches: on/off*. Not a hint (no penalty), it only says *that* a link exists.
- Tier-1/2/3 hints stay as in §5.6.

### 2.6 Morning Edition v2 — fully offline, Wordle grammar (amends §11.2, §13.1)
*From Wordle (46 shares/second), Connections' mistake row, Puzzmo's "hard limits", Murdle's 5-minute logic grid.*

- The daily **never calls the LLM** — suggested chips only. Streaks can't break on an outage, cost is zero, and it runs on airplane mode.
- Same mini + same variant for everyone (hash of UTC date).
- Share grid (≤6 rows, no spoilers):
  ```
  🕯️ Fogbound #014 · 4:52 · 🔥7
  🔎🔎🔎🔎⬜
  🧩🧩⬜
  ⚖️✅
  ```
  Row 1 clues found / total · Row 2 deductions made / total · Row 3 accusation result (✅ / ❌); 💡 appended per hint. Numbers only, never names.
- Stats page like Wordle: played, win %, current/max streak, distribution of question counts.
- Daily attempt locked at **1**; hints allowed but mark the share with 💡 and the leaderboard entry "assisted".

### 2.7 Stenographer transcript framing (amends §15.2)
*From Smoking Gun's robots: justify terse AI replies in-fiction.*

- The chat log is styled as a **police stenographer's transcript** (Special Elite, "Q." / "A." prefixes, time stamps). Two-sentence replies read as a period record, not as a chatbot. Hattie's margin notes appear in ink.

### 2.8 Model pinning + regression corpus (new, §17)
*From Doki Doki's silent difficulty change on a model upgrade.*

- The proxy pins an exact model ID; changing it is a release.
- `content/eval/<caseId>.questions.jsonl`: 60–100 real tester questions per suspect. CI runs them against the actor with each variant and asserts: zero unrevealable fact IDs accepted, zero modern-word filter hits, ≥95 % valid JSON, topic-match precision on labelled lines. Runs nightly and before any prompt/model change.

### 2.9 Trust & disclosure (new, §18)
*From the 2025 Steam study (−53 % reviews for disclosed GenAI games), Vapor World backlash, Apple 1.2 / 5.1.2(i), Google Play AI-content policy.*

- Store disclosure text (all stores): *"Every mystery, clue and solution in Fogbound Casebook is written by hand. A language model is used only to phrase suspects' replies in character; it can reveal only facts the game engine has unlocked and cannot change what is true. Replies are filtered and can be reported in-game. No AI-generated art."*
- First interrogation shows a one-time consent sheet: typed/spoken questions are sent to our server and a third-party model; only the text is sent; nothing is stored with your identity. (Apple 5.1.2(i).)
- **"Report this reply"** on every suspect bubble (Google Play AI policy, Apple 1.2, Steam overlay). Reports POST to the proxy with session/turn; we answer within days.
- Age rating 13+/Teen. Under-13 (if ever allowed) get chips only.
- Steam rule: ongoing live-AI cost must be paid through Steam → bake a per-session call cap into the base price; case packs as DLC replenish the budget.

### 2.10 Localisation as puzzle QA (amends §15.4)
*From Golden Idol/Rise/Pentiment: translations that break clues are a top complaint.*

- Every fact has `clueTokens` (e.g. `["9:40", "snuff"]`). The validator asserts every localised string for that fact contains every token (or a declared translation of it). Translators cannot silently drop the clue.

---

## 3. What we drop or defer

| Item | Decision | Reason |
|---|---|---|
| One accusation per case | **Replaced** by 3 attempts + bundle feedback | Single-shot felt punitive in tests of similar games; brute force is prevented by bundle validation, not by one attempt |
| Procedural minis (§11.2 M6) | **Deferred indefinitely** | Shadows of Doubt: procgen mysteries read as samey/unsolvable; authored minis at 1/week is cheaper than a generator + validator that produces fun |
| Community Casebook / Duo Detective (§11.3) | **Out of scope** | Core must be proven first; UGC moderation is a second company |
| Voice *output* | **Out of scope** (GDD §23 agrees) | Inworld's premium voices sank Vaudeville's margin |
| RUN SDK `PlatformAdapter` (§17.2) | **Replaced** by C# service interfaces (§5 below) | Different engine |
| Collectibles beyond Inkwell | **Never** | Paradise Killer's #1 complaint |

---

## 4. Player-facing rules v2 (replaces §4)

1. **Look.** Tap anything in the scene. Useful things become cards.
2. **Ask.** Pick a question, type your own, or speak. Each question costs a cup of the suspect's **Patience**.
3. **Show.** Present a card. The right card puts a suspect under **Pressure** — three cracks and their story breaks.
4. **Connect.** On the Board, pin two cards that quarrel. A true contradiction becomes a **Deduction**.
5. **Accuse.** Name who, why and how, backed by two cards. You get three tries; Hattie will tell you *what kind* of thing is wrong, never *which*.

---

## 5. Unity architecture (replaces §17)

### 5.1 Versions and packages (pinned, Oct 2026)
- **Unity 6000.3.25f1** (6.3 LTS). Do not use 6.0 (EOL 16 Oct 2026) or 6.6 (short support). Plan one migration to 6.7 LTS in Q1 2027.
- Render pipeline: **URP 17.x, 2D Renderer**. Built-in RP is deprecated.
- UI: **uGUI (com.unity.ugui 2.6+) + TextMeshPro** (bundled). Not UI Toolkit (open Android soft-keyboard bugs on TextField; this game has a text input on its main screen). uGUI 2.6 `SafeArea` component for notches.
- Input: `com.unity.inputsystem` 1.18 (`EnhancedTouch` for drag/pinch).
- Camera: `com.unity.cinemachine` 3.1.5 (`CinemachineConfiner2D` on the 1536×1024 panorama).
- Data: `com.unity.nuget.newtonsoft-json` 3.2.1. Cases are JSON.
- Content delivery: `com.unity.addressables` 2.8.x (one group per case pack; tutorial case in StreamingAssets).
- Localisation: `com.unity.localization` 1.5.x (String Tables EN, VI).
- Tests: `com.unity.test-framework` 1.4.x (not 2.0-exp).
- Services: `com.unity.services.authentication`, `cloudsave`, `leaderboards`, `remote-config`, `analytics`, `push-notifications`, `com.unity.purchasing` 5.3.x.
- 2D: `com.unity.2d.animation` (Sprite Library/Resolver for expressions), `com.unity.2d.sprite`.
- Scripting backend IL2CPP, API level .NET Standard 2.1, `link.xml` preserves `Fogbound.Core`.

### 5.2 Assemblies
```
Fogbound.Core        pure C#, NO UnityEngine reference. Case model, loader, unlock graph (BFS),
                     interrogation state, pressure/patience, deduction check, accusation scoring,
                     hints, variant assignment, daily schedule, share-grid builder, intent matcher,
                     reply validator, safety filter, save model + migrations.
Fogbound.Services    interfaces (IStorage, IAiActor, ISpeech, IPurchases, ILeaderboard, IShare,
                     IAnalytics, INotify, IRemoteConfig, IPlayer) + UGS/Steam/Editor-mock impls.
Fogbound.Runtime     MonoBehaviours, presenters, uGUI screens, Addressables loading, audio.
Fogbound.Editor      hotspot placement tool, case inspector, validator menu item, build scripts.
Fogbound.Tests.EditMode   Core + validator tests (fast, headless).
Fogbound.Tests.PlayMode   screen smoke tests, mock-AI playthrough of every variant.
```
Rule: if a class needs `UnityEngine`, it is not Core. Core must compile under `dotnet build` with `tools/core.csproj` (mirrors the asmdef) so tests run in seconds in CI before the Editor boots.

### 5.3 Folders
```
/UnityProject               the Unity project (Assets/, Packages/, ProjectSettings/)
  Assets/_Fogbound/
    Scripts/{Core,Services,Runtime,Editor}
    Art/{Scenes,Chars,Evidence,UI,Brand}     PNG (converted from WebP by tools/convert_assets.py)
    Fonts/                                   IM Fell English SC, Libre Baskerville, Special Elite, Atkinson Hyperlegible (OFL)
    Prefabs/, Scenes/, Audio/, Localization/, AddressableAssetsData/
  Assets/StreamingAssets/cases/c01_clockmaker.json   (tutorial case ships in-build)
/content                    canonical game data (source of truth, copied into the Unity project by tools)
  cases/*.json  minis/*.json  strings/<lang>/*.json  prompts/*.txt  schema/case.schema.json  eval/*.jsonl
/proxy                      Cloudflare Worker (LLM + STT proxy, rate limits, kill switch, report endpoint)
/tools                      validate_cases.py, convert_assets.py, core.csproj
/docs                       GDD.md (v1), DESIGN_BIBLE_v2.md (this), research/, prompts/ (milestone prompts for Claude Code)
/art_source                 the original WebP/PNG masters (gitignored except manifest; large files via LFS if committed)
```

### 5.4 Services (replaces PlatformAdapter)
```csharp
public interface IStorage      { Task<string?> Get(string key); Task Set(string key, string json); }
public interface IAiActor      { Task<SuspectReply> Ask(SuspectAsk req, CancellationToken ct); bool Enabled { get; } }
public interface ISpeech       { bool Available { get; } void Start(string lang, Action<string> partial, Action<string> final); void Stop(); }
public interface IPurchases    { Task<IReadOnlyList<Product>> Catalog(); Task<PurchaseResult> Buy(string id); Task<IReadOnlyList<string>> Owned(); }
public interface ILeaderboard  { Task Submit(string boardId, int score, LeaderboardMeta meta); Task<IReadOnlyList<Entry>> Top(string boardId, int n); }
public interface IShare        { Task Text(string t); Task Image(byte[] png, string t); }
public interface IAnalytics    { void Event(string name, IDictionary<string, object>? props = null); void Milestone(string name); }
public interface INotify       { Task Schedule(string id, DateTime local, string text); Task Cancel(string id); }
public interface IRemoteConfig { T Get<T>(string key, T fallback); }
public interface IPlayer       { string Id { get; } string Name { get; } string Lang { get; } }
```
Implementations: `Ugs*` (mobile), `Steam*` (Steamworks.NET for achievements/leaderboards/share; UGS still for save/config), `Mock*` (Editor/tests: scripted AI from `topics`, in-memory storage). A `ServiceLocator` ScriptableObject picks the set per platform define.

### 5.5 AI actor contract (client ↔ proxy)
`POST https://<worker>/v1/turn` with bearer short-lived JWT (issued by `/v1/session` after device attestation — App Attest / Play Integrity / Steam auth ticket; Editor uses a dev token).
```json
// request (built by Core.PromptBuilder; the proxy adds the system prompt from content/prompts)
{ "caseId":"c01_clockmaker","variant":"A","suspectId":"crane","lang":"en","patience":5,"pressure":1,
  "revealable":[{"id":"f_crane_alibi","text":"..."}], "topics":[{"id":"t_crane_quarrel","label":"About the quarrel"}],
  "coverStory":"...","tells":"...","deflect":["your other clients"],
  "history":[{"q":"...","a":"..."}], "line":"Where were you after ten?" }
// response (strict JSON schema, enforced by Claude structured outputs)
{ "reply":"...", "facts":["f_crane_alibi"], "topicId":"t_crane_alibi", "mood":"nervous", "intent":"question" }
```
Core validates: facts ⊆ revealable, `topicId` ∈ topics ∪ none, safety filter, length clamp. Any failure → `fallbackLines`. The culprit's true account is **never** sent (GDD §6.1).

### 5.6 Proxy (Cloudflare)
Worker + AI Gateway (model fallback Haiku 5.5 → GPT-6 Luna) + Durable Object per device for token-bucket rate limit (30 calls / 12 min, 60 / h) + KV cache for chip-equivalent questions + KV daily spend counter with kill switch (returns canned `fallbackLines`) + `/v1/report` + `/v1/stt` (cloud STT fallback, Deepgram Nova-3 or OpenAI mini-transcribe). Secrets never on device. Logs 30 days, device-id hashed. Estimated infra ≈ $10–20/mo at 10k DAU; model ≈ $0.003–0.005/session.

### 5.7 Speech
Tier 0 native OS recognisers (iOS `SFSpeechRecognizer`, Android `SpeechRecognizer`; tiny Swift/Kotlin plugins, both support vi-VN) → Tier 1 cloud via proxy → typed always. Desktop: whisper.cpp `small` optional. Feature-detect; never show a dead mic.

### 5.8 Assets
- WebP masters → **PNG** via `tools/convert_assets.py` (Unity's importer has no WebP). Unity compresses to **ASTC** (scenes 6×6, portraits 6×6, icons 4×4). Scenes not atlased; icons/UI in Sprite Atlas v2. SVG icons rasterised to PNG at 48/96 px; SVG kept as source.
- Portrait expressions: Sprite Library (category = suspect, label = expression) + two stacked Images crossfaded 150 ms.
- Fog drift + gaslight flicker: one Shader Graph (Sprite Unlit) full-screen quad + Light 2D intensity on `sin(time)`; "Reduce motion" disables.
- Budget: install ≤ 120 MB with Case 1; each pack 8–15 MB as Addressables bundles.

### 5.9 Save
Same schema as GDD §17.3 (`fogbound_save_v1`), stored via `IStorage` → Cloud Save (Default class) + local file cache; migrations keyed on `v`. Add `attempts` per case and `pressure` per suspect.

### 5.10 Tests before every publish
1. `python tools/validate_cases.py` — every case/mini, every variant (GDD §8.10 + clueTokens + pressure reachability).
2. `dotnet test tools/core.csproj` — Core unit tests.
3. Unity EditMode + PlayMode headless (`-batchmode -runTests`).
4. Eval corpus against the actor (nightly).

---

## 6. Monetisation v2 (amends §14)
| Platform | Model |
|---|---|
| iOS/Android | Free download: Chapter 1 (3 cases) + Morning Edition. One-time **"Full Casebook" unlock** for Pack 1 at launch (≈ US$4.99); later packs $2.99–4.99 each; cosmetics $0.49–1.99. Hints: 3 free per case; extra via **rewarded ad or $0.99/10** (never on daily). |
| Steam | Premium **US$14.99** (Chapter 1 + Pack 1 + daily), packs as DLC $3.99. Free-text calls capped per session (Steam live-AI cost rule); DLC purchases raise the cap. |
No energy, no timers, no loot, no pay-to-win. Prices shown before purchase.

---

## 7. KPIs (amends §19.2)
Add: free-text **intent-match rate** ≥ 40 % · AI reply rejection rate < 3 % · report rate < 0.1 % of replies · daily offline completion ≥ 95 % of starts.

---

## 8. Roadmap (replaces §20 for the Unity build)
| Milestone | Scope | Exit criteria |
|---|---|---|
| **M0 Bootstrap** | Repo, Unity project, packages, asmdefs, folders, fonts, palette, Services interfaces + mocks, save round-trip, analytics `app_open`, assets converted & imported, validator green on Case 1 | Boots on Android + Windows; `app_open` logged; EditMode tests green |
| **M1 Engine + Case 1 (mock AI)** | Core: loader, unlock graph, chips, triggers, Pressure/Patience, Board, Accusation v2, scoring, hints; Runtime: Scene (pan/zoom, hotspots, dev hotspot tool), Casebook (search), Suspect screen, Board, Accusation, Verdict; mock actor | All 3 variants of Case 1 solvable via chips; PlayMode playthrough test green |
| **M2 Live AI + voice + polish** | Proxy deployed; Haiku 5.5 actor; intent matcher; cache; safety; consent sheet; report button; native STT plugins; tutorial; How to play; settings; fog/gaslight shaders; audio | 10 private testers finish Case 1; rejection < 5 %; intent-match ≥ 30 % |
| **M3 Chapter 1 + Morning Edition** | Cases 2–3 dossiers + JSON; 14 offline minis; leaderboards; streaks; share text+image; notifications; The Study (basic); EN+VI | Closed beta (TestFlight/Play internal); KPIs tracked |
| **M4 Stores** | IAP (Pack 1), Addressables remote packs, store pages + disclosure, age rating, privacy policy, Steam build + Deck text input | Store submissions |
| **M5 LiveOps** | Remote Config daily schedule, weekly minis, Christmas case, achievements, Full Casebook | Christmas case live |

---

## 9. Non-negotiables (replaces §0)
1. Truth lives in `content/cases/*.json`; the LLM never decides what is true, found, or correct.
2. Every case solvable with chips alone; validator proves it per variant.
3. Pressure and Patience change only on deterministic events.
4. Nothing from the Sherlock Holmes canon (names, places, quotes).
5. `Fogbound.Core` has no `UnityEngine` reference; it is tested headless.
6. All player strings via Localization tables; clue tokens validated per language.
7. No API keys on device; all model calls go through the proxy; model ID pinned.
8. Analytics from the first build; `tutorial_complete` at `d_time_faked`.
9. Report button on every AI reply; consent before the first AI call.
10. Mobile portrait 360×640 minimum; every screen also works landscape.
