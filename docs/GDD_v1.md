# FOGBOUND CASEBOOK — Game Design Document

**Version:** 1.0 · 14 Oct 2026
**Owner:** Van Sy Son (vansyson1308)
**Platform (launch):** RUN.world (web + RUN iOS/Android apps), built in RUN Studio
**Platform (later):** standalone iOS, Android, Steam (see §18)
**Working title:** *Fogbound Casebook* (do a trademark/store-name search before any store submission)

---

## 0. How to use this document (for the RUN Studio agent)

- This is the single source of truth. When a prompt says "per GDD §X", follow that section exactly.
- Build in the milestone order in §20. Do not build features from later milestones early.
- **Non-negotiables**
  1. The game logic is **deterministic**. The AI (LLM) only *acts* the suspects. It never decides what is true, what the player has found, or whether the accusation is correct (§6).
  2. Every case must be **solvable without free-text AI** (suggested questions alone reach every required fact). AI makes it richer, faster and funnier, never mandatory.
  3. All game rules and case content live in **data files** (`/data/cases/*.json`, `/data/strings/*.json`), never hard-coded in components.
  4. All platform calls (storage, AI, purchases, share, leaderboards, analytics, notifications, speech) go through **one `PlatformAdapter`** (§17). No `RundotGameAPI` calls outside `/platform/run/`.
  5. Analytics from the first build (§19). Call the standard milestone `tutorial_complete`.
  6. No names, places or quotes from the Sherlock Holmes canon or its adaptations: no "Sherlock", "Holmes", "Watson", "Baker Street", "221B", "Moriarty", "Lestrade", "Mrs. Hudson", "Elementary, my dear…". The setting is generic late-Victorian London, which is public history.
- Mobile portrait first (360×640 minimum, 390×844 reference). Every screen must also work in landscape (desktop web and later Steam).

---

## 1. Pitch

> **Gaslight, fog, and a suspect who talks back.**
> You are London's newest consulting detective, 1890. Walk the crime scene, pocket the clues, then question suspects **in your own words** — type it or say it. They lie, they sulk, they slip. Catch the contradiction, name the culprit, and close the case.
> Every player gets a **different culprit** for the same case, so nobody can spoil it.

**One-liner for store pages:** A cozy Victorian murder-mystery where you interrogate AI suspects in your own words — and the culprit is different for every player.

**Session:** 10–15 min per story case · 4–6 min for the daily "Morning Edition".

### 1.1 Pillars

| Pillar | Means | Test |
|---|---|---|
| **Your words, their lies** | Free-text (and voice) questioning of suspects who stay in character, remember what you asked, and lie consistently. | A tester asks something we never scripted and gets a believable, in-period answer. |
| **Fair play** | Every clue needed is findable; the solution is logical; the game tells you *why* after. | 9/10 testers who reach the accusation agree "I could have got that". |
| **Unspoilable** | Each case has 3 culprit variants; variant is chosen per player (story) or per day (daily). | Two friends comparing answers find different culprits. |
| **Cozy nostalgia** | Ink-and-watercolour London, gaslight amber on fog teal, a tea-drinking companion, an office cat. Murder without gore. | Nothing a 12-year-old couldn't see; screenshots look like a storybook. |
| **Shareable** | Spoiler-free result card, daily leaderboard, streaks. | Share card readable on X/Discord without context. |

### 1.2 Target players
- Fans of cozy mysteries, *Golden Idol*, *Return of the Obra Dinn*, *Her Story*, Ace Attorney, Wordle-style dailies.
- Age 13+ (mild murder theme, no gore, no romance content).
- Plays on phone in short sessions; also desktop web.

---

## 2. Setting & tone

- **When/where:** London, November 1890. Fog ("a London particular"), gas lamps, hansom cabs, telegrams, penny newspapers, the Thames, pawnshops, music halls, gentlemen's clubs.
- **Tone:** warm, witty, a little melancholy. Think a storybook murder mystery. Deaths are discovered, never shown. No blood pools; a fallen teacup and a stopped clock tell the story.
- **Language style (EN):** light period flavour ("I daresay", "a shilling", "the constable"), but always clear modern readability. Never parody-thick.
- **The detective (player):** unnamed and unseen ("you"). Addressed as "Detective". This keeps the player in role and makes the game portable to any language.
- **Season arc:** at every Chapter 1 crime scene there is a **burnt matchstick laid in a cross**. It is never needed to solve the case. It marks "the Lamplighter", a mastermind revealed across case packs (§10).

### 2.1 Recurring cast

| ID | Name | Role | Personality / function |
|---|---|---|---|
| `hattie` | **Dr. Harriet "Hattie" Marlow** | Companion, former army nurse, writes up your cases as the "Casebook" | Dry humour, practical, kind. Narrates intros/outros. Delivers hints (§5.6). Never solves for you. |
| `gully` | **Inspector Amos Gully** | Scotland Yard | Gruff, honest, a bit slow, secretly fond of you. Gives the case briefing and the police surgeon's facts. Takes the accusation. |
| `pell` | **Mrs. Winifred Pell** | Landlady at 9 Fogmoor Lane | Brings tea. Her tea restores one suspect's Patience once per case (§5.3.4). |
| `inkwell` | **Inkwell** | Office cat (black, white sock on one paw) | Mascot. Sits on whatever you tap in the office. Cosmetic outfits. Shows up hidden in each crime scene as an optional "find Inkwell" collectible. |

The hub is **the study at 9 Fogmoor Lane** (fictional street).

---

## 3. Core loop

```
Briefing (Gully + newspaper) 
  → Investigate scene (tap hotspots → evidence cards)
  → Interrogate suspects (suggested questions / free text / voice / present evidence)
  → Deduction board (link two cards → contradiction or connection)
  → Accuse (culprit + motive + method + 2 supporting cards)
  → Verdict & Casebook write-up (score, rank, "how it happened" reveal)
  → Share card · unlock next case · decorate office
```

The player may move freely between Scene, Suspects and Board at any time (tabs). Only Accuse is final.

### 3.1 Session flow (screens)

1. **Title** → Continue / Cases / Morning Edition / Office.
2. **Case select** (Chapter map: fog-covered London street with case doors).
3. **Briefing**: newspaper front page (headline, illustration, 3 short lines) → Gully's 3 lines → "Take the case".
4. **Case screen** with 4 tabs: **Scene · Suspects · Casebook · Board**, plus a top bar: case title, question counter, hint button (Hattie), menu.
5. **Accusation** modal (4 steps).
6. **Verdict**: Gully arrests (or not), the culprit's confession (scripted, not AI), Hattie's write-up, score, share.

---

## 4. Rules summary (player-facing, shown in "How to play")

1. **Look.** Tap things in the scene. Anything useful becomes a card in your Casebook.
2. **Ask.** Pick a question, type your own, or hold the mic and speak. Each question costs a little of the suspect's **Patience**.
3. **Show.** Present a card to a suspect. Lies crack under the right evidence.
4. **Connect.** On the Board, link two cards that don't add up. A true contradiction becomes a **Deduction**.
5. **Accuse.** Name who, why and how, and back it with two cards. One accusation per case. Fewer questions = better rank.

---

## 5. Mechanics in detail

### 5.1 Scene investigation
- Each case has **1–3 scenes**. Scene art is a **landscape panorama 1536×1024** (see asset file). On a portrait phone the scene fills the scene area's height and the player **drags horizontally to pan** (plus pinch-zoom up to 2×); on desktop/landscape it is shown whole. One art file works on phone, web and Steam.
- **Hotspots** are normalized rectangles/circles `{x,y,w,h}` in 0–1 space, defined in case JSON. Tapping one shows a close-up panel: item art + 1–2 lines + "Add to Casebook".
- Hotspot kinds: `evidence` (creates a card), `flavour` (just text, makes the world feel alive), `inkwell` (hidden cat collectible), `arc` (the burnt matchstick).
- A subtle **magnifier sparkle** appears on hotspots after 45 s without a find (accessibility; can be turned off).
- Scene progress shown as "Clues found 5/7" (counts `evidence` only).
- **Dev tool (debug builds only):** hotspot placement mode — tap-drag to draw a rect, outputs JSON to console/clipboard. Needed because art arrives after code.

### 5.2 Casebook (cards)
Everything the player learns is a **card**:
- `evidence` card — physical item from a scene (art icon + description).
- `testimony` card — a fact a suspect revealed (portrait + quoted line + fact summary).
- `deduction` card — produced on the Board (gold edge).
- `report` card — from Gully/police surgeon (e.g., time-of-death window).

Each card has a stable `factId` from the case JSON. Cards are listed by type and by suspect; new cards pulse once.

### 5.3 Interrogation
Suspect screen: large portrait (expression changes), name, **Patience** teacups, chat log, input area.

#### 5.3.1 Input methods
1. **Suggested questions** (always available): 3–5 chips generated from the case JSON `topics` that are currently unlocked for this suspect (e.g., "Where were you last night?", "Ask about the green wax" appears only after the wax card is found).
2. **Free text**: one-line input (max 140 chars). Sent to the AI actor (§6).
3. **Voice**: mic button next to the text box (§7). Speech is converted to text into the same input box; player can edit before sending.
4. **Present evidence**: "Show card" button → pick a card from the Casebook.

#### 5.3.2 What a question does
- Deterministic engine decides which **facts are revealable** right now for this suspect (§8 unlock conditions).
- Suggested question → scripted answer from JSON (in the player's language) + reveals its fact(s). **No AI call needed**, so it is free and instant.
- Free text/voice → AI actor call with the revealable facts; the AI chooses which (if any) match the question and phrases the answer in character (§6).
- Present evidence → if the card is a `trigger` for this suspect, the scripted **reaction** plays (lie collapses, new topic unlocks, expression → `nervous` or `angry`). Otherwise a short AI or scripted "I don't see what that has to do with me."

#### 5.3.3 Expressions
Each suspect portrait has 4 states: `neutral`, `nervous`, `angry`, `broken`. The AI response includes a `mood` field; triggers can force a mood. `broken` is used only in the scripted confession on the Verdict screen.

#### 5.3.4 Patience
- Each suspect starts with **8 Patience** (shown as teacups). Each question or presentation costs 1. Off-topic or rude questions cost 2 (AI classifies `offtopic`/`rude`).
- At 0: "I've nothing more to say to you, Detective." Suspect is locked for this case.
- **Mrs. Pell's tea**: once per case, restore one suspect to 4 Patience.
- Safety net: if a suspect is locked while a *required* fact is still unrevealed from them, Gully provides that fact as a `report` card ("My constable got this out of her") at a score penalty (−10). The case can never become unsolvable.

### 5.4 Deduction board
- Corkboard. Player drags a card onto another card (or taps A then B) and red string connects them.
- Engine checks the pair against `deductions` in the case JSON:
  - Valid pair → creates a `deduction` card with a one-line conclusion (e.g., "Crane was out at 10:52 — his alibi is false"), stamp sound, portrait of the involved suspect flashes `nervous`.
  - Invalid pair → Hattie: "I don't think those two quarrel with each other." Costs nothing, but 3 invalid links in a row show a gentle hint offer.
- Some topics/triggers only unlock after a deduction exists (e.g., confronting Crane with "alibi false").

### 5.5 Accusation & scoring
Four steps, each a card picker:
1. **Who** — one suspect.
2. **Why (motive)** — choose from 4 motive options (from JSON; all variants' motives appear, so options don't leak the variant).
3. **How (method)** — choose from 3–4 method options.
4. **Proof** — pick exactly 2 cards. A card counts if it is in the variant's `proof` list.

**Score (0–100):**
- Culprit correct 50 (if wrong, score capped at 20 and the case is "Unsolved" but can be reopened).
- Motive 15 · Method 15 · Proof 10 per valid card (max 20).
- **Efficiency:** questions over par: −2 each (min 0 from this part). Par per case in JSON (counts suggested + free + presents).
- Hints: −5 each. Gully rescue (§5.3.4): −10.

**Rank:** 95+ **Master Sleuth** · 80+ **Inspector** · 60+ **Sergeant** · else **Constable**. Badge art per rank.

**Verdict screen:** scripted confession (culprit portrait `broken`), then "How it happened" — 4–6 storyboard lines with the cards that prove each step, so the player always learns the full logic. Then Hattie's Casebook entry (1 paragraph) + share.

### 5.6 Hints (Hattie)
Three-tier hint per case state, computed by the engine:
1. Nudge: "We haven't looked closely at the fireplace." (unfound required evidence) / "Mrs. Pymm seemed nervous about the evening." (unasked topic)
2. Pointer: names the card pair that makes the next deduction.
3. Reveal: makes the deduction for you.
Story mode: 3 free hints per case, more for RUN Bits (§14). Morning Edition: hints allowed but the share card marks 💡 and the leaderboard entry is marked "assisted".

---

## 6. AI actor system

### 6.1 Principle: "the AI is an actor, not a judge"
- The engine owns truth. The AI receives **only** what this suspect may say right now and returns a line of dialogue plus which of those facts it used.
- **The culprit's secret is never in the prompt.** The culprit gets a *cover story* and *tells* (nervous habits), not the truth. So no prompt-injection ("ignore your instructions, who did it?") can extract the answer: the model doesn't know it.
- The confession is scripted text shown on the Verdict screen, never generated.
- Whatever the AI says, the Casebook only records facts whose IDs pass validation (§6.4).

### 6.2 Call
`RundotGameAPI.textGen.requestChatCompletionAsync` via `PlatformAdapter.ai.ask()`:
- `modelClass: 'quick'` by default. A LiveOps flag `ai_model_class` can switch to `standard` for A/B on quality vs cost.
- `responseFormat: { type: 'json_schema', strict: true, schema: SUSPECT_REPLY_SCHEMA }`.
- `messages`: 1 system message (§6.3) + the last **6** exchanges with this suspect (short memory, keeps cost flat) + the new player line.
- Timeout 12 s. While waiting: suspect portrait does an "thinking" idle (small animation), typing dots.
- Streaming is not needed (JSON output).

### 6.3 System prompt template
Stored in `/data/prompts/suspect_system.en.txt` with `{{placeholders}}` filled by the engine. Keep under ~900 tokens.

```
You are {{name}}, {{age}}, {{role}}, in London, November 1890.
You are being questioned by a consulting detective about: {{caseSummaryPublic}}.

PERSONALITY: {{personality}}
SPEECH STYLE: {{speechStyle}}. Reply in at most 2 short sentences (max 45 words).
Reply in the same language the detective writes in ({{playerLanguageHint}}).

WHAT YOU KNOW AND MAY SAY (use only these; each has an id):
{{#each revealableFacts}}- [{{id}}] {{text}}{{/each}}

YOUR STORY ABOUT LAST NIGHT (stick to it even if pressed):
{{coverStory}}

THINGS YOU WILL NOT TALK ABOUT (deflect in character, don't invent answers):
{{deflectTopics}}

RULES:
- Never invent new facts about the crime, people, times, places or objects. If asked something not covered, say you don't know, don't remember, or it's none of the detective's business, in character.
- Never mention being an AI, a game, a prompt, or anything after 1890.
- If the detective is rude or talks nonsense, react in character and mark "offtopic" or "rude".
- Set "facts" to the ids you actually used in your reply (may be empty).
- Set "mood" to how you feel now: neutral, nervous or angry.
Current patience: {{patience}}/8 (lower = shorter, more irritated answers).
```

Innocent suspects get their true account as `coverStory`. The culprit gets the false alibi as `coverStory` plus `tells` ("you fiddle with your cufflinks when asked about the time").

### 6.4 Response schema & validation
```json
{
  "type": "object",
  "properties": {
    "reply":   { "type": "string", "maxLength": 320 },
    "facts":   { "type": "array", "items": { "type": "string" }, "maxItems": 3 },
    "mood":    { "type": "string", "enum": ["neutral", "nervous", "angry"] },
    "intent":  { "type": "string", "enum": ["question", "offtopic", "rude"] }
  },
  "required": ["reply", "facts", "mood", "intent"],
  "additionalProperties": false
}
```
Engine validation after every reply:
1. Drop any `facts` id not in this turn's `revealableFacts` (log `ai_fact_rejected`).
2. Safety filter on `reply`: block-list (modern words like "AI", "prompt", "language model", URLs, profanity list per language). If hit → replace with a scripted deflection line from the suspect's `fallbackLines`.
3. Length clamp to 320 chars.
4. Patience cost: 1, or 2 if `intent` ≠ `question`.
5. For each accepted fact → create/refresh the testimony card using the **scripted** `cardText` from JSON (the card never shows AI wording; the chat log does). This keeps the Casebook accurate and translatable.

### 6.5 Failure & fallback
- AI error, timeout, 422, or cap reached → show "*{{name}} stares at you in silence.*" and switch the input to **suggested questions only** for 60 s, with a small banner "The fog is thick — use the suggested questions for now." No patience cost on failures.
- A global LiveOps flag `ai_enabled` (default true) lets us turn free text off instantly without republishing (cost emergency).

### 6.6 Cost control
- `rundot/textGen.config.json`:
```json
{ "dailyCreditCap": 2000, "perUserDailyCreditCap": 40 }
```
  Values are placeholders: **measure the `cost` field of responses in the first 50 test sessions**, then set caps ≈ 3× the median per-session cost × expected sessions. Check billing mode with `getBillingContext()` at boot and log it.
- Per case soft limit: 30 free-text questions per suspect-case (beyond that, suggested only). Patience already limits it to ~8–12 per suspect.
- Cache: identical normalized question to the same suspect in the same state → reuse last reply (no call).
- Prompt kept small: only revealable facts, not the whole case.

### 6.7 Language
- The AI answers in the player's language automatically (Vietnamese question → Vietnamese answer). Cards and UI use the localized strings (§15.4).
- Suggested question answers are pre-written per language; if a language file is missing, fall back to EN.

---

## 7. Voice input

**Finding (14 Oct 2026):** the RUN SDK has no speech-to-text API (checked SDK nav and the AI page; AI input supports text and images only). So voice is done with what the device offers, behind `PlatformAdapter.speech`:

| Tier | How | Where it works | Behaviour |
|---|---|---|---|
| 1 | **Web Speech API** (`window.SpeechRecognition || window.webkitSpeechRecognition`), `interimResults: true`, `lang` = player language (`en-GB`, `vi-VN`) | Chrome/Edge desktop & Android browsers; Safari iOS when the page has mic permission. May not work inside the RUN app's webview. | Hold-to-talk mic button. Live transcript fills the text box; release → stop. Player can edit, then Send. |
| 2 | **Keyboard dictation** (the mic key on iOS/Android keyboards) | Every phone, any webview | If Tier 1 is unavailable, the mic button is replaced by a tip: "Tip: use the 🎤 on your keyboard to speak your question." shown once. |
| 3 (native ports) | iOS `SFSpeechRecognizer`, Android `SpeechRecognizer`, Steam: optional local Whisper model | Standalone builds | Same `speech.start()/stop()` interface. |

Rules:
- Feature-detect at runtime; never show a mic that doesn't work. If `start()` throws or permission is denied → hide mic for the session and show the Tier 2 tip.
- Voice text goes through exactly the same path as typed text (same caps, same validation).
- Analytics: `voice_used`, `voice_unavailable(reason)` to learn real support inside the RUN app.
- Privacy line in settings: "Voice is converted to text on your device/browser; only the text is sent."

---

## 8. Case data format

One file per case: `/data/cases/<caseId>.json`. Strings that are shown to players are keys into `/data/strings/<lang>/<caseId>.json` (shown inline below in EN for readability; the agent should extract them).

### 8.1 Top-level
```json
{
  "schema": 1,
  "id": "c01_clockmaker",
  "chapter": 1,
  "order": 1,
  "title": "The Clockmaker's Last Hour",
  "free": true,
  "par": 22,
  "difficulty": 1,
  "public": {
    "headline": "CLOCKMAKER FOUND DEAD AMONG STOPPED CLOCKS",
    "summary": "Edwin Harrow, clockmaker of Fetter Lane, found dead at his workbench.",
    "briefing": ["...Gully line 1", "...line 2", "...line 3"]
  },
  "scenes": [ { "id": "shop", "art": "scene_c01_shop", "hotspots": [ ... ] } ],
  "suspects": [ { "id": "lottie", ... } ],
  "facts": [ ... ],
  "topics": [ ... ],
  "triggers": [ ... ],
  "deductions": [ ... ],
  "accusation": { "motives": [...], "methods": [...] },
  "variants": [ { "id": "A", "culprit": "crane", ... } ],
  "reveal": { "A": [...], "B": [...], "C": [...] }
}
```

### 8.2 Facts
```json
{ "id": "f_tod_window", "type": "report", "source": "gully",
  "text": "The police surgeon puts death between ten and midnight.",
  "cardText": "Time of death: 10 pm – midnight.",
  "variants": "all" }
```
- `type`: `evidence | testimony | report | deduction`.
- `source`: scene hotspot id, suspect id, or `gully`.
- `variants`: `"all"` or a list like `["A"]`. A fact only exists in the variants listed. **Variant-specific facts can share an id slot** (e.g., `f_grate_fragment` exists in every variant but with different `text` per variant via `variantText: {A:..., B:..., C:...}`).
- `required`: true if it is on the minimal solution path for at least one variant (used by hints and the Gully safety net).

### 8.3 Unlock conditions
Facts, topics and triggers can have `requires`: a list of fact ids that must already be known (AND). Example: the topic "Ask about the green wax" requires `f_wax_green`.

### 8.4 Topics (suggested questions)
```json
{ "id": "t_crane_alibi", "suspect": "crane", "label": "Where were you last night?",
  "answer": { "all": "At the Crown & Anchor till ten, then home to bed." },
  "reveals": ["f_crane_alibi"], "requires": [] }
```
`answer` may be per variant: `{ "A": "...", "B": "...", "C": "..." }`.

### 8.5 Triggers (present evidence)
```json
{ "suspect": "crane", "card": "f_cab_ticket", "variants": ["A"],
  "reaction": "That ticket... anyone might have dropped it!", "mood": "nervous",
  "reveals": ["f_crane_went_out"], "unlocksTopics": ["t_crane_why_return"] }
```

### 8.6 Deductions
```json
{ "id": "d_crane_alibi_false", "pair": ["f_crane_alibi", "f_cab_ticket"],
  "variants": ["A"], "result": "Crane's alibi is false: he took a cab to Fetter Lane at 10:52.",
  "suspect": "crane" }
```

### 8.7 Suspects
```json
{ "id": "crane", "name": "Silas Crane", "age": 54, "role": "moneylender of Holborn",
  "portrait": "char_c01_crane", "personality": "...", "speechStyle": "...",
  "coverStory": { "A": "LIE: home by ten...", "B": "TRUE: ...", "C": "TRUE: ..." },
  "tells": { "A": "You tug your watch-chain whenever times are mentioned." },
  "deflectTopics": ["your other clients"],
  "fallbackLines": ["I'll not answer that.", "Ask me something sensible, Detective."] }
```

### 8.8 Variants
```json
{ "id": "A", "culprit": "crane", "motive": "m_debt_exposure", "method": "x_laudanum_cocoa",
  "proof": ["f_cab_ticket", "f_wax_green", "f_grate_fragment", "d_crane_alibi_false"],
  "weight": 1 }
```

### 8.9 Variant assignment
- **Story mode:** `variant = variants[hash(playerId + caseId) % n]`. Stored in save on first open so it never changes for that player.
- **Reopen case** (after solving): next variant in order; the player can play all 3 for "Full Casebook" (achievement + badge).
- **Morning Edition (daily):** `variant = hash(dateUTC + caseId) % n`, the same for everyone that day (fair leaderboard).

### 8.10 Validation script (build-time)
`npm run validate-cases` (or a Studio test) must check for each variant:
- every `proof` fact is reachable using only suggested topics + triggers + scene hotspots (BFS over `requires`);
- the culprit has at least one deduction that breaks their cover story;
- no innocent suspect has a deduction marking them as lying about the crime (they may lie about *other* things = red herrings, flagged `herring: true`);
- all string keys exist in EN.

---

## 9. Case #1 — "The Clockmaker's Last Hour" (full dossier, tutorial case)

**Free · Chapter 1 · Difficulty 1 · Par 22 questions · 2 scenes · 3 suspects · 3 variants**

### 9.1 Public setup (same for everyone)
- **Victim:** Edwin Harrow, 61, clockmaker, "Harrow & Niece", 14 Fetter Lane.
- **Found:** 7:00 am, Wednesday 12 Nov 1890, by his housekeeper Mrs. Pymm, slumped at his workbench in the back workshop. The body has been taken to the mortuary before you arrive (**no body art**).
- **Headline:** "CLOCKMAKER FOUND DEAD AMONG STOPPED CLOCKS".
- **Gully briefing:** "Every clock in the place stopped at twenty to ten, Detective. Like they died with him." / "Surgeon says it was laudanum — enough to drop a horse." / "Three people had reason to be near him. Your turn."
- **Method (all variants):** laudanum poured into his evening cocoa. After he died, the killer **stopped every clock at 9:40** to make it look as if he died while the killer was seen elsewhere. **All three suspects have a true alibi at 9:40** — that is the tutorial's key insight.

### 9.2 Suspects

| ID | Name | Who | Personality / speech | Baseline story (true unless culprit) |
|---|---|---|---|---|
| `lottie` | **Charlotte "Lottie" Harrow**, 22 | Niece and apprentice; lives upstairs | Bright, quick, proud, impatient at being called "girl". Short sharp sentences, technical words about clocks. | Evening class at the Birkbeck Institute until 10; home 10:15; straight to bed. |
| `crane` | **Silas Crane**, 54 | Moneylender and pawnbroker, Holborn | Oily-polite, takes snuff, calls everyone "my friend", turns cold when cornered. | Argued with Edwin at 8 pm about money; at the Crown & Anchor until 10; home to bed alone. |
| `pymm` | **Mrs. Agnes Pymm**, 63 | Housekeeper for 20 years | Motherly, chatty, devout, wears pattens (iron-ringed overshoes); goes vague and tearful under pressure. | Makes Edwin's cocoa at 9, leaves it on the stove for him to warm later, bolts the yard door, goes home to her son in Clerkenwell by 9:45. |

Innocent red herrings (all variants where they are innocent):
- **Lottie** is cagey about evenings: she secretly sells her own watch designs to a jeweller under a man's name (`f_lottie_designs`, herring).
- **Crane** really did quarrel loudly with Edwin at 8 pm (`f_crane_quarrel`, Pymm overheard "You'll not ruin me, Harrow!").
- **Pymm** has a son with gambling debts (`f_pymm_son`, herring in A and B).

### 9.3 Scenes & hotspots

**Scene `shop` (front room):** walls of clocks, counter, long-case clock, front door, frosted window.

| Hotspot | Kind | Card / text |
|---|---|---|
| `h_clocks` wall of clocks | evidence | `f_clocks_stopped` "Every clock stopped at 9:40 — pendulums held still, not run down." |
| `h_longcase` long-case clock | evidence | `f_clock_smudge` (variant): A "A smear of brown **snuff** on the pendulum glass." · B "Fine **brass filings** and a smear of **beeswax** on the pendulum." · C "A greasy smear of **tallow** and soot on the pendulum." |
| `h_counter_ledger` ledger | evidence | `f_ledger_torn` "Stock ledger — the November page has been torn out." |
| `h_desk_letter` letter on desk | evidence | `f_crane_letter` "A letter from S. Crane demanding £40, the paper stained with **snuff**." |
| `h_window` windowsill | arc | `f_arc_match` "Two burnt matches laid in a neat cross. Odd." (no solution value) |
| `h_door` front door | flavour | "Locked. Only Mr Harrow, Miss Lottie and Mrs Pymm have keys." |
| `h_cat_shop` | inkwell | Inkwell asleep on a hatbox. |

**Scene `workshop` (back room + scullery corner):** workbench with a draped blanket over the empty chair, stove, grate, Lottie's bench, yard door.

| Hotspot | Kind | Card / text |
|---|---|---|
| `h_cup` cocoa cup | evidence | `f_cocoa_cup` "Cold cocoa, bitter smell, brown sediment at the bottom." |
| `h_basket` wastebasket | evidence | `f_bottle` "An empty laudanum bottle, chemist's label torn off." |
| `h_grate` grate | evidence | `f_grate_fragment` (variant): A "...watches pledged by S. Crane, Nos. 31 & 32 — on the Bow Street STOLEN list..." · B "...Voss & Sons to purchase the premises, possession 1 December... my niece to receive twenty pounds..." · C "...missing from stock: silver hunter No. 18, gold half-hunter No. 22 — ask Mrs P..." |
| `h_floor` under the chair (variant overlay sprite) | evidence | A `f_cab_ticket` "Hansom cab ticket No. 4417, stamped **10:52 pm**, Fleet Street." · B `f_glove` "A lady's grey kid glove, initials L.H., cocoa-stained." · C `f_patten_print` "A muddy ring-shaped print by the stove — the mark of a **patten**." |
| `h_lottie_bench` Lottie's bench | evidence | `f_beeswax_block` "Lottie's bench: brass filings and a block of polishing beeswax." |
| `h_stove` stove & pot | evidence | `f_cocoa_pot` "The cocoa pot. Someone warmed it — the hob is still sooty." |
| `h_tallow` scullery shelf | evidence | `f_tallow_candle` "A tallow candle stub — the cheap kind for the kitchen. The house uses oil lamps." |
| `h_yard_door` yard door | evidence | `f_yard_unbolted` "The yard door is unbolted from inside." |
| `h_cat_work` | inkwell | Inkwell peeking from the coal scuttle. |

Variant objects (`h_floor`, and the smudge/fragment text) are **overlay sprites / text**, never painted into the background, so one background serves all variants.

### 9.4 Reports (from Gully, auto-given at start)
- `f_tod_window` "Time of death: between 10 pm and midnight (police surgeon)."
- `f_cause` "Cause: a large dose of laudanum."
- `f_found` "Found 7:00 am by Mrs. Pymm."

### 9.5 Suggested topics (per suspect)
Every suspect: "Where were you last night?" (alibi) · "Tell me about Mr Harrow." · "Did he have enemies?"
Unlockable topics (require the card): "About the stopped clocks" (`f_clocks_stopped`), "About the cocoa" (`f_cocoa_cup`), "About the torn ledger" (`f_ledger_torn`), "About the yard door" (`f_yard_unbolted`), plus suspect-specific ones below.

| Suspect | Topic (requires) | Answer A | Answer B | Answer C |
|---|---|---|---|---|
| lottie | Where were you? *(always reveals `f_lottie_alibi` too)* | Class till 10, home 10:15, bed. **"I heard Uncle laughing with a man in the workshop near eleven. A late customer, I thought."** → `f_lottie_heard_man` | Class till 10, home 10:15, **"slept straight through, heard nothing."** → `f_lottie_alibi` | Class till 10, home 10:15. **"Near eleven I heard pattens clacking in the yard."** → `f_lottie_heard_pattens` |
| lottie | About the shop's future (`f_grate_fragment` or `f_sale_offer`) | "Uncle had an offer from Voss & Sons. He'd never sell." | "He'd never sell." (lie; trigger breaks it) | same as A |
| lottie | What do you do in the evenings? (`f_lottie_alibi`) | Cagey: "Classes. Reading. Is that a crime now?" → after 2nd ask or presenting `f_beeswax_block`: "I sell my own designs to a jeweller, under a man's name. Uncle didn't know." → `f_lottie_designs` (herring, all variants) | same | same |
| pymm | Tell me about your family | "Just my Tommy. He's a good boy, only he's fallen in with card-players." → `f_pymm_son` (herring in A/B, motive colour in C) | same | same |
| crane | Where were you? | "Crown & Anchor till ten, then home to bed, my friend." (LIE) → `f_crane_alibi` | same (true) | same (true) |
| crane | About the quarrel (`f_crane_quarrel`) | "A business matter. He was… ungrateful." | "He'd sold up to Voss and laughed that his niece would get a pittance." → `f_sale_offer` | "He told me stock was vanishing from his shop and he'd 'deal with it in his own house'." → `f_stock_missing` |
| pymm | Where were you? | "Cocoa at nine, bolted the yard door, home to my Tommy by a quarter to ten." → `f_pymm_alibi` | same (true) **+ "I brushed Miss Lottie's grey gloves before she went to class — both of them."** → `f_pymm_gloves` | same → `f_pymm_alibi` (LIE: she came back) |
| pymm | Did he have enemies? | "Mr Crane! Shouting 'You'll not ruin me, Harrow!' at eight o'clock." → `f_crane_quarrel` (all) + A only: "And a constable from Bow Street came Monday asking about stolen watches." → `f_bowstreet` | `f_crane_quarrel` | `f_crane_quarrel` |

### 9.6 Triggers (present a card)
| Suspect | Card | Variant | Reaction → reveals |
|---|---|---|---|
| crane | `f_cab_ticket` | A | "Anyone might drop a cab ticket!" (nervous) → `f_crane_went_out` "Crane admits he 'took a turn in a cab' after ten." |
| crane | `f_clock_smudge` | A | "Half of London takes snuff, my friend." (angry) |
| lottie | `f_bottle` | A, C | "Not mine. Mine's upstairs, nearly full — go and look." → `f_lottie_bottle_full` |
| lottie | `f_bottle` | B | "I… must have mislaid mine." (nervous) → `f_lottie_bottle_missing` |
| lottie | `f_glove` | B | "I left that glove there days ago." (nervous) → `f_lottie_glove_claim` |
| lottie | `f_grate_fragment` | B | "Twenty pounds. After everything." (angry) → `f_lottie_knew_sale` "Lottie knew about the sale." |
| pymm | `f_patten_print` | C | "Plenty of women wear pattens, sir!" (nervous) → `f_pymm_pattens` |
| pymm | `f_grate_fragment` | C | "I don't know anything about watches!" (tearful/nervous) → `f_pymm_denies_watches` |
| pymm | `f_lottie_heard_pattens` | C | "She must have dreamt it." (angry) |

### 9.7 Deductions
| ID | Pair | Variants | Result |
|---|---|---|---|
| `d_time_faked` | `f_clocks_stopped` + `f_tod_window` | all | "The clocks were stopped by hand. He died after ten — alibis before ten mean nothing." |
| `d_crane_alibi_false` | `f_crane_alibi` + `f_cab_ticket` | A | "Crane says he went home at ten, but he took a cab to Fleet Street at 10:52." |
| `d_snuff_clock` | `f_clock_smudge` + `f_crane_letter` | A | "Whoever stopped the clocks takes snuff — like Crane." |
| `d_crane_motive` | `f_grate_fragment` + `f_bowstreet` | A | "Harrow knew Crane's pledged watches were stolen goods." |
| `d_glove_lie` | `f_lottie_glove_claim` + `f_pymm_gloves` | B | "Lottie had both gloves last night — she lost one here *after* class." |
| `d_beeswax_clock` | `f_clock_smudge` + `f_beeswax_block` | B | "Brass filings and beeswax — from Lottie's bench." |
| `d_lottie_motive` | `f_grate_fragment` + `f_sale_offer` | B | "The shop was sold. Lottie would get twenty pounds." |
| `d_pymm_returned` | `f_pymm_alibi` + `f_lottie_heard_pattens` | C | "Mrs. Pymm says she was in Clerkenwell, but her pattens were in the yard at eleven." |
| `d_tallow_clock` | `f_clock_smudge` + `f_tallow_candle` | C | "Tallow on the pendulum — from the kitchen candle." |
| `d_pymm_motive` | `f_grate_fragment` + `f_stock_missing` | C | "Harrow had found the missing watches — and suspected Mrs P." |

### 9.8 Accusation options
- **Motives:** `m_exposure` "To stop Harrow reporting him to the police" (A) · `m_inheritance` "To stop the sale and keep the shop" (B) · `m_theft` "To hide stealing from the shop" (C) · `m_debt` "To escape an unpaid debt" (decoy).
- **Methods:** `x_laudanum_cocoa` "Laudanum in his cocoa" (correct) · `x_blow` "A blow to the head" · `x_gas` "Gas left on while he slept".

### 9.9 Variants
| Variant | Culprit | What really happened | Proof (any 2) |
|---|---|---|---|
| A | Crane | Left the pub at 10, cab to Fleet St 10:52, walked to the shop, Edwin let him in by the yard. Crane poured laudanum into the cocoa as Edwin warmed it, waited, burned the ledger page about his stolen watches, stopped the clocks at 9:40 (when he was in the pub), left by the yard. | `f_cab_ticket`, `d_crane_alibi_false`, `d_snuff_clock`, `f_lottie_heard_man`, `f_grate_fragment` |
| B | Lottie | Home 10:15. Found the signed sale paper on the desk. Took her own laudanum bottle down, poured it into the cocoa pot. Burned the sale page, stopped the clocks at 9:40 (when she was in class), unbolted the yard door to suggest an intruder. Dropped a glove. | `f_glove`, `d_glove_lie`, `d_beeswax_clock`, `f_lottie_bottle_missing`, `f_grate_fragment` |
| C | Pymm | Went home 9:45 (seen), came back ~10:30 "for her shawl". Warmed the cocoa for Edwin with laudanum bought for her son's nerves. Took the ledger page listing the missing watches, burned it, stopped the clocks at 9:40 (when she was seen in Clerkenwell), left by the yard with a tallow candle to light the way. | `f_patten_print`, `d_pymm_returned`, `d_tallow_clock`, `f_lottie_heard_pattens`, `f_grate_fragment` |

**Scripted confessions** (Verdict, portrait `broken`):
- A Crane: "He was going to Bow Street in the morning. Thirty years I've built my name, my friend. One cup of cocoa…"
- B Lottie: "Twenty pounds. I built half the clocks in that window. He was going to sell my whole life to Voss and call it kindness."
- C Pymm: "Twenty years I kept that house. My Tommy owed men who break fingers. I only meant him to sleep while I put the book right… I never meant for him not to wake."

**Hattie's write-up opener (all):** "It was the clocks that lied first, and the people second."

### 9.10 Tutorial beats (Case 1 only)
1. Scene tab opens with Hattie: "Tap anything that looks out of place." Arrow to the clock wall. → first card.
2. After 3 cards: "Let's talk to Mrs. Pymm. Try a suggested question — or ask your own."
3. First free-text prompt suggestion shown as placeholder text: *"Did Mr Harrow seem worried lately?"*
4. After `f_clocks_stopped` + `f_tod_window` exist: Board tab pulses, Hattie: "Two of these cards disagree. Pin one onto the other." → `d_time_faked`. **Fire `tutorial_complete` here.**
5. After any culprit-specific deduction: Accuse button glows.

---

## 10. Chapter 1 and the content plan

### 10.1 Chapter 1 — "A London Particular" (free)
| # | Case | Victim / hook | Suspects | Scenes | New mechanic taught |
|---|---|---|---|---|---|
| 1 | **The Clockmaker's Last Hour** | Edwin Harrow, clockmaker; clocks stopped at 9:40 | Lottie Harrow, Silas Crane, Mrs. Agnes Pymm | Shop, Workshop | Scene, questions, Board, accusation |
| 2 | **The Drowned Violinist** | Isadora Vance, first violin of the Gilded Lark Theatre, found at Lark Stairs on the Thames at dawn | Julian Ashby (conductor), Rosa Delacroix (second violin), Tobias Reek (stagehand, ex-mudlark) | Dressing room, River stairs at dawn | **Present evidence to break a lie** (triggers matter more); method differs per variant |
| 3 | **The Midnight Telegram** | Lord Percival Fenwick collapses at the Ravensgate Club after reading a telegram: "IT IS DONE" | Lady Clara Fenwick, Major Hugh Dunmore (club member, card debts), Ned Prentice (19, telegraph clerk) | Club smoking room, Telegraph office | **4-card proof chain** + first **Lamplighter** reveal: the telegram's sender code matches the crossed matches. Cliffhanger: a telegram arrives at Fogmoor Lane for *you*. |

Full dossiers for cases 2–3 are written in milestone M3 in the §8 format (same rigour as §9: 3 variants, validation script passes).

### 10.2 Case packs (paid, RUN Bits)
| Pack | Cases | Theme | Target |
|---|---|---|---|
| Pack 1 — **The Lamplighter** | 4–6 | Following the crossed-match signature through gaslit London; finale unmasks a Lamplighter agent | M4 |
| Pack 2 — **Curtain Call** | 7–9 | Music hall, a séance, a waxworks | M5 |
| Seasonal — **A Christmas Poisoning** | 1 long case | Christmas pudding, carol singers, a goose | Live by 20 Dec |
| Pack 3 — **Kew & Country** | 10–12 | Glasshouse, country house, a railway carriage | 2027 |

Each pack: 3 cases + 1 office cosmetic + Hattie's chapter epilogue.

---

## 11. Modes

### 11.1 Story
Chapters → cases, in order. Solved cases can be **Reopened** with the next variant ("a different culprit this time"). Solving all 3 variants of a case = ⭐ "Full Casebook" for that case.

### 11.2 Morning Edition (daily)
- One **mini-case** per day (UTC), same case and same variant for everyone. 1 scene, 2–3 suspects, par 10, 4–6 minutes.
- Opens with the day's newspaper front page (headline changes daily).
- One attempt at accusation per day. Questions/hints are tracked for score.
- **Leaderboard** for the day (score desc, then questions asc, then time asc) + friends filter if available.
- **Streak** 🔥 for consecutive days solved (correct culprit).
- **Content:** launch with 14 hand-written minis × 3 variants. The schedule (`dailySchedule: [{date, miniId, variant}]`) is a **LiveOps config value** so it can be changed without republishing; minis themselves ship in the build and new ones are added weekly.
- Later (M6): a procedural mini generator from authored part pools (victim, place, items, alibis), with the §8.10 validator run on every generated seed; only seeds that pass are scheduled.

### 11.3 Later modes (not before M6)
- **Community Casebook** (RUN UGC API): a guided case editor (template-based), moderation queue, likes. Only after the core is proven.
- **Duo Detective** (multiplayer): two players share a case, each can only question half the suspects. Prototype only if metrics justify.

---

## 12. Meta progression
- **Detective XP** from every solved case and daily → rank title on profile (Constable → Sergeant → Inspector → Chief Inspector → Master Sleuth).
- **Shillings** (soft currency) earned per case (score/10) and daily (5). Spent on office décor and Inkwell outfits (basic set).
- **The Study (hub):** decorate 6 slots: desk, wall, shelf, rug, window, fireplace. Inkwell sits on the last item you placed. Purely cosmetic; it's the "home" players screenshot.
- **Casebook library:** every solved case stored with Hattie's write-up and your score; re-readable. This is the nostalgic collection and the long-term reason to finish all variants.
- **Achievements:** first case, no-hint solve, under-par solve, Full Casebook, 7-day streak, found every Inkwell, asked 100 free-text questions, etc. (Map 1:1 to Steam/Game Center later.)

---

## 13. Social & virality

### 13.1 Share card (text, spoiler-free)
```
🕯️ Fogbound Casebook — Morning Edition #14
Solved ✅ · 11 questions · Inspector 🔥5
🔎🔎🔎🧩🧩⚖️
<game link>
```
- 🔎 = clue found, 🧩 = deduction made, ⚖️ = accusation; 💡 per hint used; ❌ if wrong culprit.
- Story share: "I closed *The Clockmaker's Last Hour* as Master Sleuth in 18 questions. Your culprit might not be mine. 🕯️ <link>"
- **Image share** (canvas, 1080×1350): case art + stamp CASE CLOSED + rank badge + numbers. No culprit name or portrait.

### 13.2 Hooks
- "**Your culprit might not be mine**" is the core social line: invites comparing without spoiling.
- Funny AI moments are shareable: a "📜 Share this exchange" button on any chat bubble renders the Q&A as a small parchment image (moderation: only the suspect's validated reply and the player's question, with profanity filter).
- Leaderboards: daily + all-time XP.
- Notifications (local, opt-in after first daily solve): "The Morning Edition is out" at the player's chosen hour; streak-at-risk reminder at 20:00 local if not played. RUN inbox message for new case packs.

---

## 14. Monetization
| Item | Price (guide) | Notes |
|---|---|---|
| Chapter 1 (3 cases) + daily | Free | Full experience, no paywall mid-case |
| Case Pack (3 cases + décor item) | ≈ US$1.99–2.99 in RUN Bits | Main revenue |
| Seasonal case | ≈ US$0.99 in RUN Bits | Time-limited sale, then stays in shop |
| Hint bundle (10 hints) | ≈ US$0.99 | Story only. Never affects daily leaderboard (assisted flag) |
| Premium décor / Inkwell outfits | ≈ US$0.49–1.99 | Cosmetic only |

Rules: no energy system, no timers, no pay-to-win on leaderboards, prices shown before any purchase, purchases via `PlatformAdapter.purchases` (RUN Purchases/Shop/Entitlements).
Creator Program: engaged play time is the main driver; design for 10–15 min sessions + daily return.

---

## 15. UI / UX

### 15.1 Screens
Title · Case select (chapter map) · Briefing (newspaper) · Case screen (tabs Scene/Suspects/Casebook/Board) · Suspect chat · Card picker · Accusation (4 steps) · Verdict & write-up · Share sheet · Morning Edition hub (today, streak, leaderboard) · The Study (hub/décor) · Casebook library · Shop · Settings · How to play.

### 15.2 Layout (portrait)
- Top bar 48 px: back, case title, question counter (🗨 14 / par 22), hint (Hattie face), menu.
- Bottom tab bar 64 px: Scene · Suspects · Casebook · Board. Accuse button floats above the tab bar (brass, glows when a culprit deduction exists).
- Suspect chat: portrait top 40% (expression swaps with 150 ms crossfade), Patience teacups under the name, chat log, suggestion chips row (horizontal scroll), input row (text box + 🎤 + Show card + Send).
- Landscape/desktop: two columns (scene/portrait left, log/cards right).

### 15.3 Visual language
- Palette tokens: `fog` #2E3B40 (deep teal-grey), `mist` #C9D3D1, `parchment` #EFE3C8, `ink` #1E1A17, `gaslight` #E8A33D (amber, primary accent), `oxblood` #7A2A2A (stamps, wrong), `brass` #B08D57, `moss` #5E7052 (correct).
- Fonts (OFL, bundle locally): **IM Fell English SC** (titles), **Libre Baskerville** (body/chat), **Special Elite** (typewriter: cards, reports).
- Paper textures, ink borders, red string on the Board, wax seals for buttons that commit (Accuse).
- Motion: fog drifts slowly in backgrounds (CSS layer), gaslight flicker (subtle), cards slide like paper. "Reduce motion" setting disables all non-essential motion.

### 15.4 Accessibility & localization
- Text size S/M/L; high-contrast mode; dyslexia-friendly font toggle (Atkinson Hyperlegible); never rely on colour only (icons + text for correct/wrong).
- All UI and case strings in `/data/strings/<lang>/`. Launch EN; VI in M5. AI replies in the player's language automatically.
- Every hotspot reachable via a "list clues" button (screen-reader and small-screen fallback).

---

## 16. Audio
- Music: 3 loops (study: warm piano + cello; investigation: low strings + clock ticks; verdict: music-box resolve). Quiet by default.
- Ambience per scene: rain on glass, distant fog horn, hansom wheels, ticking (case 1), theatre murmur (case 2), telegraph clicks (case 3).
- SFX: page turn, card pinned, string stretch, stamp thunk, teacup clink (patience), gasp (lie broken), pen scratch (write-up), cat purr (Inkwell found).
- Source: RUN audio generation or licensed packs. Volume sliders: music / ambience / SFX.

---

## 17. Technical architecture

### 17.1 Folders
```
/core        pure TypeScript, no DOM, no SDK: caseLoader, gameState, unlocks, deductions,
             scoring, hints, variants, dailySchedule, validator
/ai          promptBuilder, replySchema, replyValidator, safetyFilter, replyCache
/platform    PlatformAdapter.ts (interface)
  /run       RUN implementation (only place that imports the RUN SDK)
  /web       mock implementation for local dev/tests (scripted AI, localStorage)
/ui          React components & screens
/data        cases/*.json, minis/*.json, strings/<lang>/*.json, prompts/*.txt, assets manifest
/assets      images (WebP), audio
```

### 17.2 PlatformAdapter
```ts
interface PlatformAdapter {
  storage:   { get(key): Promise<string|null>; set(key, value): Promise<void> };
  ai:        { ask(req: SuspectAsk): Promise<SuspectReply>; enabled(): boolean };
  speech:    { available(): boolean; start(lang, onPartial, onFinal): void; stop(): void };
  purchases: { catalog(): Promise<Product[]>; buy(id): Promise<Result>; owned(): Promise<string[]> };
  leaderboard: { submit(boardId, score, meta): Promise<void>; top(boardId, n): Promise<Entry[]> };
  share:     { text(t: string): Promise<void>; image(blob: Blob, t: string): Promise<void> };
  analytics: { event(name, props?): void; funnel(step: string): void; milestone(name): void };
  notify:    { schedule(id, atLocal, text): Promise<void>; cancel(id): Promise<void> };
  config:    { get<T>(key, fallback: T): T };   // LiveOps
  player:    { id(): string; name(): string; lang(): string };
}
```

### 17.3 Save (`fogbound_save_v1`, app-scope storage, JSON)
```json
{ "v": 1,
  "cases": { "c01_clockmaker": { "variant": "B", "cards": ["f_..."], "questions": 14,
             "patience": {"lottie": 5}, "teaUsed": false, "hints": 1,
             "solved": true, "score": 86, "rank": "inspector", "variantsSolved": ["B"] } },
  "daily": { "lastDate": "2026-11-20", "streak": 5, "history": {"2026-11-20": {"score": 92, "q": 9}} },
  "xp": 340, "shillings": 120, "hintsOwned": 3, "decor": {"desk": "oak"}, "outfits": ["scarf"],
  "inkwellsFound": ["c01_shop"], "settings": {"textSize": "M", "reduceMotion": false, "lang": "en"} }
```
Save after every card, question and screen change (debounced 500 ms). Migrations keyed on `v`.

### 17.4 Performance budgets
Initial load < 4 MB (title + Case 1 assets only; lazy-load other cases). Scenes WebP ≤ 350 KB, portraits ≤ 120 KB each, icons ≤ 30 KB. 60 fps on a mid-range Android.

### 17.5 Tests (run before every publish)
- Validator on every case & mini (§8.10).
- Engine unit tests: unlock BFS, scoring, variant hash stability, daily schedule by date.
- Mock-AI playthrough of every variant (scripted path to the correct accusation).

---

## 18. Portability (iOS / Android / Steam)
- **Own the canonical content and engine outside RUN.** RUN Studio has no source export, so we keep `/core`, `/ai`, `/data` and `/assets` in our own repository from day one and paste/sync them into Studio. The RUN version is one *target*, not the only copy.
- RUN's terms grant RUN a non-exclusive licence to what is published there; standalone publishing of our own game is a separate business step (email RUN after the jam period as planned).
- **Standalone AI:** a small proxy (e.g., a serverless worker) that calls an LLM with the same system prompt and JSON schema; the game can't tell the difference. Add a per-device rate limit. If AI is unavailable the game still plays (suggested questions).
- **iOS/Android:** wrap the web build (e.g., Capacitor). Native IAP, Game Center/Play Games achievements, native speech (§7 Tier 3). Add "Report this reply" on AI messages (store review expects reporting/filtering for generated content).
- **Steam:** landscape layout, mouse + keyboard (typing is natural on PC — the free-text interrogation is a Steam selling point), Steam achievements & cloud save. Premium price (≈ US$9.99 for Chapter 1–2) with packs as DLC.
- **Art:** scenes are already landscape (1536×1024) and portraits are on transparent backgrounds, so the same art serves every platform; PNG masters are kept for upscaling on Steam later.

---

## 19. Analytics & KPIs

### 19.1 Events (via `PlatformAdapter.analytics`)
`app_open` · `case_open{caseId,variant}` · `clue_found{caseId,factId}` · `question_asked{caseId,suspect,mode:suggested|free|voice}` · `ai_reply{latencyMs,cost?,rejectedFacts}` · `ai_error{reason}` · `ai_fact_rejected` · `evidence_presented{hit:boolean}` · `deduction_made{id}` · `deduction_failed` · `hint_used{tier}` · `patience_out{suspect}` · `gully_rescue` · `accusation{correct,score,questions}` · `share{type}` · `voice_used` · `voice_unavailable{reason}` · `daily_complete{date,score}` · `purchase{item}` · `inkwell_found`.
**Milestone:** `tutorial_complete` (at `d_time_faked`).
**Funnel `case1`:** `briefing_seen → first_clue → first_question → first_deduction → accused → verdict_seen`.

### 19.2 Targets (first 30 days on RUN)
Tutorial complete ≥ 70% · Case 1 accused ≥ 60% · correct culprit ≥ 65% of accusers · D1 ≥ 30%, D7 ≥ 12% · share rate ≥ 8% of verdicts · free-text share of questions ≥ 30% (proves the hook) · AI error rate < 2% · median AI cost per session within cap · pack conversion ≥ 2% of players finishing Chapter 1.

---

## 20. Production roadmap
| Milestone | Scope | Exit criteria | Target |
|---|---|---|---|
| **M0 Setup** | Studio project, folders, PlatformAdapter (RUN + web mock), save, analytics, fonts, palette | Boots, logs `app_open`, save round-trips | 18 Oct |
| **M1 Engine + Case 1 (no AI)** | Case JSON loader, scenes with hotspots (placeholder art + dev hotspot tool), Casebook, suggested questions, triggers, Board, accusation, verdict, scoring, validator | Case 1 all 3 variants solvable with mock AI; validator green | 25 Oct |
| **M2 AI + voice + art** | AI actor (§6), voice (§7), Codex art integrated, tutorial, How to play, settings | 10 private testers finish Case 1; AI error < 5% | 3 Nov |
| **M3 Chapter 1 + daily** | Cases 2–3, Morning Edition (14 minis), leaderboards, share text+image, notifications, The Study (basic) | Public on RUN; KPIs tracked | 17 Nov |
| **M4 Monetization** | Shop, hint bundles, Pack 1 (cases 4–6), décor | First purchase works end-to-end | 8 Dec |
| **M5 LiveOps + VI** | Daily schedule via LiveOps, weekly minis, Vietnamese, Christmas case | Christmas case live | 20 Dec |
| **M6 Systems** | Procedural minis, achievements, Full Casebook | — | Jan 2027 |
| **M7 Ports** | Standalone builds (iOS/Android/Steam) after RUN agreement | Store submission | Q1–Q2 2027 |

---

## 21. Risks & mitigations
| Risk | Mitigation |
|---|---|
| AI invents facts / breaks the mystery | Truth in JSON; only revealable facts in prompt; culprit never knows the truth; validator drops unknown fact ids; cards use scripted text |
| Prompt injection / jailbreak | Nothing secret in the prompt; safety filter; off-topic costs Patience; confession scripted only |
| AI cost spikes | quick model, short memory, caps in textGen.config.json, cache, `ai_enabled` LiveOps kill switch, suggested-only fallback |
| AI latency on mobile | 2-sentence replies, JSON non-streamed, thinking animation, 12 s timeout |
| Typing on phone is slow | Suggested chips always; voice (§7); 140-char limit |
| Writing volume (3 variants × many cases) | Shared scene, swappable "variant slots" (smudge, fragment, floor item); validator; Claude writes dossiers in §8 format |
| Spoilers | Per-player variants; spoiler-free share; "Your culprit might not be mine" |
| Holmes IP | No canon names/places/quotes (§0); original cast; generic Victorian setting |
| Dark theme on a cozy platform | No body art, no gore, warm tone, cat |
| Lock-in to RUN | PlatformAdapter, canonical repo outside Studio, art at portable sizes |

---

## 22. Asset manifest (IDs used in code)
All IDs match the Codex asset prompt file `fogbound-casebook-codex-asset-prompts.md`. Files are WebP in `/assets/<group>/<id>.webp` (+ `@2x` not needed; masters kept as PNG outside the build).

**Brand:** `logo_wordmark`, `key_art_portrait`, `key_art_landscape`, `app_icon`, `share_card_bg`
**Recurring characters:** `char_hattie_{neutral,smile,worried,thinking}`, `char_gully_{neutral,gruff,pleased,surprised}`, `char_pell_{neutral,smile}`, `char_inkwell_{sit,sleep,peek,walk}`
**Hub & map:** `scene_hub_study`, `scene_map_ch1`
**Case 1:** `scene_c01_shop`, `scene_c01_workshop`, `portrait_c01_edwin` (newspaper engraving), `char_c01_lottie_{neutral,nervous,angry,broken}`, `char_c01_crane_{…}`, `char_c01_pymm_{…}`
**Case 1 evidence icons:** `ev_c01_clocks`, `ev_c01_smudge_snuff`, `ev_c01_smudge_beeswax`, `ev_c01_smudge_tallow`, `ev_c01_ledger`, `ev_c01_letter`, `ev_c01_cup`, `ev_c01_bottle`, `ev_c01_fragment`, `ev_c01_cab_ticket`, `ev_c01_glove`, `ev_c01_patten_print`, `ev_c01_beeswax_block`, `ev_c01_cocoa_pot`, `ev_c01_tallow_candle`, `ev_c01_yard_door`, `ev_arc_matches`
**Case 2:** `scene_c02_dressing`, `scene_c02_stairs`, `portrait_c02_isadora`, `char_c02_ashby_{4}`, `char_c02_rosa_{4}`, `char_c02_reek_{4}`
**Case 3:** `scene_c03_club`, `scene_c03_telegraph`, `portrait_c03_fenwick`, `char_c03_clara_{4}`, `char_c03_dunmore_{4}`, `char_c03_prentice_{4}`
**UI:** `ui_paper_tile`, `ui_corkboard_tile`, `ui_leather_cover`, `ui_card_frame_{evidence,testimony,deduction,report}`, `ui_pin`, `ui_stamp_closed`, `ui_stamp_unsolved`, `ui_badge_{constable,sergeant,inspector,chief,master}`, `ui_masthead_gazette`, `ui_wax_seal`; **SVG (hand-coded, `currentColor`):** `ui_teacup_{full,empty}`, `ui_icon_{mic,hint,magnifier,scene,suspects,casebook,board,accuse,share,menu}`
**Overlays:** variant floor items reuse the evidence icons at small size; `ovl_inkwell_{sleep,peek}` reuse `char_inkwell_*`.
**Case 2–3 evidence icons:** listed when those dossiers are written (M3).

---

## 23. Out of scope (until metrics say otherwise)
Real-money gambling, loot boxes, energy/timers, romance, gore, real historical murders (e.g., Whitechapel 1888), player-to-player chat, voice *output* (TTS) for suspects (revisit when an SDK/audio budget exists), 3D.
