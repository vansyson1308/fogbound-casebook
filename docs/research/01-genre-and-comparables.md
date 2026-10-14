# Research 01 — Genre top tier, AI-interrogation comparables, daily formats, cozy market (14 Oct 2026)

## 1. Top-tier deduction / detective games

**The Case of the Golden Idol (2022) / The Rise of the Golden Idol (Nov 2024)** — Steam 97% / MC 84. Redux added hints + Deck UI; Netflix mobile port 2024; standalone mobile re-release Feb 2026 (free + one unlock).
- Best: word bank → fill-in-the-blank script; clues harvested by clicking scene objects become draggable words. Scenes "freeze" at the moment of a power shift.
- Best: categorised partial-correctness feedback — deduction split into sub-categories checked separately; an indicator lights when a category has ≤2 mistakes ("warm/cold" without a brute-force oracle).
- Best (Rise): puzzles in toggleable pop-ups over the scene; cross-scene puzzles.
- Weaknesses: uneven difficulty & hidden-info late puzzles; weak ending; "short for price"; UI friction; Rise: translation errors that break puzzles; less memorable characters; ~7 s loads.

**Return of the Obra Dinn (2018)** — Steam 96% / MC 89.
- Best: three-at-a-time confirmation lock — fates verify only in sets of three, inked permanently; stops single-answer brute-forcing (still exploitable by cycling unnamed sailors).
- Best: snapshot flashbacks + a book that fills itself; 60 names × fate as one global puzzle.
- Weaknesses: motion sickness from 1-bit 3D; very high difficulty, tedious second half, guides needed; faces hard to distinguish; ambiguous death categories; relies on outside knowledge; clunky scene↔book switching.

**Her Story (2015) / Immortality (2022)** — 89% / 84%.
- Best: keyword search returning only the first 5 chronological hits — forces specific nouns and non-linear discovery; no completion requirement.
- Weaknesses: "passive / video browser"; luck-based keyword guessing; twist obvious early; short; no progression signal. Immortality: random clip unlocking, no notes/bookmarks.

**Ace Attorney** — Best: press/present cross-examination; penalty bar for wrong presents; Psyche-Locks. Weaknesses: obscure evidence selection forcing save-scum; strict linearity.

**Pentiment (2022)** — 95%. Best: investigation under a time budget; accusation has permanent consequences. Weaknesses: "no confirmation of culprit", "minimal gameplay", slow start. Lesson: fair-play fans want a confirmable truth.

**The Roottrees Are Dead (Jan 2025)** — 96%, breakout of 2025. Best: fake pre-Google search engine; 50 people × (name, occupation, photo) via dropdowns; 3-correct-at-once lock; "rubber duck" hint prompts praised; evidence released at scripted gates. Weaknesses: buried clues, re-reading/backtracking, exact search terms, **note system has no keyword search**, DLC harder/unfocused, heavy typing bad on Deck.

**Lorelei and the Laser Eyes (2024)** — 93%. Best: every document permanently readable in-menu; no moon logic. Weaknesses: unclear inputs, backtracking, Western-culture clue bias, menus without "back", no hints.

**Shadows of Doubt (1.0 Sept 2024)** — Best: red-string case board; forensic "what if"; simulated city. Weaknesses: bugs; **repetitive or literally unsolvable procedural cases**; NPCs "2D"; unfinished feel. Lesson: truth must be authored or tightly templated.

**Duck Detective (2024)** — Best: Mad-Libs "deducktion" sentences; magnifier detail mode; always-available hints. Weaknesses: zero penalty → brute-forceable; trivial deductions.

**Paradise Killer (2020)** — Best: open-order investigation; trial where you argue your interpretation. Weaknesses: **collectibles/platforming is the #1 complaint**, empty world, anticlimactic trial, repetitive NPC dialogue.

**Overboard! (2021)** — reverse whodunit, ~1 h runs, replay automates earlier decisions; failure is content.

**Tangle Tower (2019)** — 94%. Best: present evidence to witnesses, clue-triggered mini-puzzles, hint button. Weaknesses: 70% of game in first chapter; culprit under-foreshadowed; no replay.

**Disco Elysium** — 24 skills as interjecting inner voices gated by passive checks. Lesson: an inner voice that pipes up when a contradiction is adjacent adds personality to interrogation without an LLM.

**Blue Prince (2025)** — RNG top complaint (puzzles need rooms that may not spawn); no in-game notes. Avoid RNG blocking a theory test.

**Murdle** — daily web puzzle → #1 bestselling books; 3×3 logic grids, exact-wording clues, in-fiction hint-giver. Proof that a 5-minute whodunit daily is durable.

**2025–2026 breakouts:** Roottrees; Whispers from the Star (Aug 2025, AI companion); Detective '26 (Mar 2026, 2–5-minute dice-and-clue cases, turn countdown); **Case Solved** (Minimol 2026, "cozy noir" London, witness-statement contradictions, Zebra-puzzle structure, PC → mobile summer 2026 — closest direct comp). Only 19 of 400+ mystery games on Steam passed 1,000 reviews in 2024.

## 2. AI-interrogation games (direct comparables)

| Game | Stack | Steam | Findings |
|---|---|---|---|
| Vaudeville (EA 2023, 1.0 Nov 2025) | Inworld + DeepL | Mixed ~48% of 283; ~7,500 sales / 13k wishlists at Jan 2024 | Characters acknowledge but don't answer; chief & coroner give contradictory names; stalls/echoes; "exhausting". Dev post-mortem: substantial Inworld bill month 1; API outages during streamer spike; premium voices too expensive. |
| Uncover the Smoking Gun (Krafton/Relu, Jun 2024, $19.99) | GPT | 96% of 416 | Robot suspects justify stiltedness; "system overload" → confession mode when cornered. Critics: suspects misread precisely-phrased questions ("only significant shortcoming"); 20-minute tangents; bots lack personality; AI-written closing newspaper clumsy; reviewer skipped interrogation in later cases. |
| Doki Doki AI Interrogation (May 2024, $3.49) | ChatGPT | 81% of 487 | One suspect, "heartbeat" meter rises under pressure → confession; a model upgrade made the suspect "much more talkative" with no dev work — model drift changes the game. |
| Suck Up! (Steam Oct 2025, $16.99) | GPT, voice | Mixed 60–63% | Great clip engine; Steam audience punishes cloud-AI novelty; repetition; online dependency. |
| Whispers from the Star (Aug 2025, $9.99) | LLM multimodal | 80% of 1,662 | Praise: memory/natural flow. Top complaint: "unnatural, repetitive, generic chatbot", ends every line with a question, memory lapses, drifts, argumentative; always-online + account; privacy concerns. |
| Dead Meat (Meaning Machine) | free-text/voice, one suspect | unreleased | Bristol playtest: strongest audience response in 20 years of studies. |
| Verbal Verdict (demo) | local 7 GB model | — | "best use of genAI"; suspects sound alike; suggested hybrid: LLM parses intent, writers author answers. |
| Interrogation: You Will Be Deceived (2019) | scripted | — | Pressure/empathy choices, stress meter, time budget — the scripted baseline to match for fairness. |

Cross-cutting: ~20% of 2025 Steam releases carried a GenAI disclosure; disclosed games got ~53% fewer reviews (84.6% vs 88.3% rating); Quantic Foundry Dec 2025: 85% of gamers below-neutral on genAI; GDC 2026: 52% of devs negative. Inworld retired Character Studio (platform risk — keep the LLM swappable). Cloud LLM 1–3 s/turn.

Recurring complaints: (1) misunderstands precise questions; (2) NPCs contradict each other with no arbitration; (3) repetition/echoing; (4) no personality beyond tics; (5) no consequence → players stop interrogating; (6) always-online/account/cost; (7) drift/argumentative; (8) model updates silently change difficulty.

## 3. Viral daily / share mechanics
- Wordle: 90 → 2M players in two months; share grid = "an arc of decisions and failures" readable at a glance, spoiler-free, same puzzle for everyone. NYT 2025: 4.2B Wordle solves, ~46 shares/second; hardest word ended 36,337 streaks in a day. Streak loss is the strongest retention hook.
- Connections: colour-coded difficulty; share grid shows order + mistakes — struggle without the answer.
- Puzzmo: hard daily limits, "more interesting the more constricted"; share discoveries/scores; cross-game leaderboards.
- Murdle: one-page logic grid, every clue load-bearing, in-fiction hint character.
- Framed: progressive disclosure → natural 6-step grid.
- Rules: same puzzle for everyone; fixed small attempt budget; result encodable in ≤6 rows of emoji; no spoilers; streak + stats; midnight reset.

## 4. Cozy mystery market
- Steam "Cozy" tag: 1,041 releases Jan–Sep 2026 vs 428 in 2025 (+143%); cozy games hit 1,000 reviews 11% of the time vs 4.2% Steam-wide; Cozy+Puzzle 5.9%, Cozy+Hidden Object 10.3%, Cozy+Point&Click 8.2%. $15–19.99 median 344 reviews; <$5 median 33.
- DiGRA 2026 paper names "cosy crime" as a sub-genre.
- Mobile: June's Journey >$1B lifetime (energy per scene, diamonds, rewarded ads 80% opt-in). Small Town Murders criticised ("mysteries aren't mysterious", match-3 gating). Murder Mystery Machine: link icons on a board, grade per hypothesis; criticised for trial-and-error linking, hints reliance. Unsolved Case Files: paper-evidence feel. Premium cozy mystery on mobile largely unserved outside Netflix.
- Hated: energy gates on thinking, match-3 padding, mystery-as-wrapper, brute-forceable deductions, clue-breaking translations, always-online.
- Works: case packs/DLC, $10–20 premium on PC, free daily + paid bundles on mobile, rewarded-ad hints.

## 5. Synthesis — transferable mechanics (ranked)
1. Three-slot confirmation lock (Obra Dinn/Roottrees) → validate the accusation bundle, never a single slot.
2. Categorised near-miss feedback (Golden Idol) + cap accusations at 3.
3. Word-bank/authored cards for deductions; free text only for talking.
4. Pressure meter → confession mode, deterministic only.
5. Authored statement ledger; engine emits "contradiction found".
6. Inner-voice assistant (Disco Elysium/Roottrees/Murdle).
7. Keyword-limited recall (Her Story).
8. Permanent, searchable evidence binder (Lorelei; Roottrees' missing search).
9. Fixed investigation budget (Pentiment/Overboard/Detective '26).
10. Daily as 3×3 grid with Wordle share grammar.
11. Progressive reveal in the daily (Framed).
12. Scripted set pieces around the AI.
13. In-fiction justification for terse replies (Smoking Gun's robots → stenographer transcript).
14. Offline daily (no LLM).
15. Packs $10–20 PC / free daily + packs mobile; never energy.

Failure modes: misread precise questions; accidental NPC contradictions; repetition; no consequence; brute-force; unconfirmed culprit; procedural sameness; always-online + model drift; moon logic / culture-bound clues; GenAI disclosure backlash; cozy padding; translation breaking clues.

## Sources
slantmagazine (Rise review) · rpgfan (Golden Idol) · vaporlens.app (Golden Idol, Rise, Obra Dinn, Her Story, Immortality, Pentiment, Roottrees, Lorelei, Shadows of Doubt, Paradise Killer, Blue Prince, Whispers) · filmstories.co.uk (Obra Dinn exploit) · game-wisdom.com (Obra Dinn) · bfi.org.uk (Her Story 10 years) · gamedeveloper.com (Ace Attorney reception; Vaudeville pre-mortem) · shacknews (Pentiment, Sawyer) · thinkygames (Roottrees, Lorelei) · pcgamer (Shadows of Doubt; Overboard) · destructoid (Duck Detective) · punishedbacklog (Tangle Tower) · gamecritics (Disco Elysium; Smoking Gun) · gmtk.substack (Blue Prince) · crimereads / arkansasbusiness (Murdle) · indieinsights (Detective '26) · cogconnected (Case Solved) · mysterygamedev.substack (2024 analysis; deep vs shallow) · keengamer (Vaudeville preview) · avclub (Smoking Gun) · store.steampowered.com (Smoking Gun 2492290, Doki Doki 2844700, Suck Up 2726370, Whispers 3730100) · automaton-media (Doki Doki model upgrade) · bristoldigitalgamelab (Dead Meat study) · 404media / lemmy (Verbal Verdict) · arcanumrpgs / aftermath.site (Inworld pivot) · digitalcitizen.life (disclosure study) · screenhub (Steam GenAI share) · smithsonianmag (Wordle) · nbcnewyork (NYT 2025 stats) · sixcolors (Zach Gage) · steampageanalyzer (cozy report 2026) · dl.digra.org (cosy crime paper) · udonis / si.com (June's Journey) · commonsensemedia (Small Town Murders) · gamechronicles (Murder Mystery Machine) · meeplemountain (Unsolved Case Files)
