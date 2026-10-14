# M1 — Engine + Case 1 (mock AI): report (2026-10-14)

**Status: DONE.** All three variants of *The Clockmaker's Last Hour* are playable end to end through the real
screens with the mock actor and chips only.

## Summary (≤ 10 lines)
1. Core `CaseSession` owns every rule: unlocks, Patience (8, lock + Gully rescue), Pressure (0–3, break), triggers, deductions, hints (3 tiers), bundle accusation (3 attempts, categorised feedback), scoring/ranks, transcript.
2. Dialogue pipeline stage 1 is live: diacritic-insensitive `IntentMatcher` answers free text offline; otherwise `PromptBuilder` → actor → `ReplyValidator` (+ `SafetyFilter`) with scripted topic override.
3. `SolutionPlanner` + `HintEngine` give hints that always lead somewhere; a hints-only route reaches every proof in all variants.
4. Screens: Case select → Briefing → Case (Scene / Suspects / Casebook / Board, Hattie, Accuse) → Suspect → Accusation → Verdict, in portrait and landscape.
5. Case 1 hotspots placed on the real art (16/16); `Fogbound/Hotspot Placement` dev tool for future cases.
6. Analytics events of GDD §19.1 wired through `CaseController` (see list below); `tutorial_complete` fires on `d_time_faked`.
7. Progress persists (debounced 500 ms + flush on leave/pause); Continue resumes the case in progress.
8. Tests: Core 134, EditMode 37, PlayMode 3 (incl. `Case1_Playthrough_AllVariants`) — all green; console clean.
9. Validator: 0 failures, 0 placeholder warnings (1 expected warning: no Vietnamese case table yet — M3).
10. Next: M2 (proxy + live actor + consent/report flow, STT, tutorial polish, audio, shaders).

## Exit criteria

| Criterion | Evidence | Status |
|---|---|---|
| PlayMode `Case1_Playthrough_AllVariants` drives the real screens via the mock actor to a correct verdict for A, B, C | `Tests/PlayMode/Case1PlaythroughTests.cs`; `UnityProject/Logs/tests/PlayMode.txt`: passed=3 failed=0 | ✅ |
| Validator green with no `placeholder` warnings | `python tools/validate_cases.py --strings content/strings` → `0 failure(s), 1 warning(s)` (only "no vi string table") | ✅ |
| Screenshots: Scene, Suspect, Board, Accusation, Verdict (portrait) + Suspect (landscape) | `docs/reports/M1/Scene_portrait_390x844.jpg`, `Suspect_portrait_390x844.jpg`, `Board_portrait_390x844.jpg`, `Accusation_portrait_390x844.jpg`, `Verdict_portrait_390x844.jpg`, `Suspect_landscape_1920x1080.jpg` (+ CaseSelect, Briefing, Verdict landscape) | ✅ |
| Commits per screen | Core in one commit, all screens in one commit (`0ae7df3`) + polish — see gaps | ⚠️ batched |

Core tests of note: per-variant chips-only playthrough (score ≥ 80, no rescue needed: A 10 actions, B 13, C 11),
hints-only route, bundle feedback, Pressure break (Crane in A), confrontation Pressure, Patience lock + rescue,
tea, three-miss hint offer, intent matching incl. Vietnamese without tone marks, validator/reply/safety rules,
save round-trip of the full session (transcript included).

## Analytics wired (GDD §19.1)
`app_open` (Bootstrapper) · `case_open{caseId,variant}` · `clue_found{caseId,factId}` · `question_asked{caseId,suspect,mode}` ·
`ai_reply{latencyMs,rejectedFacts,topicOverride,filtered}` · `ai_error{reason}` · `ai_fact_rejected` · `evidence_presented{hit}` ·
`deduction_made{id}` · `deduction_failed` · `hint_used{tier}` · `patience_out{suspect}` · `gully_rescue` ·
`accusation{correct,score,questions}` · `share{type}` · `inkwell_found` · milestone `tutorial_complete` ·
funnel `funnel_c01_clockmaker{step}` (briefing_seen → first_clue → first_question → first_deduction → accused → verdict_seen),
`ai_reply_reported`. Not yet: `voice_used`, `voice_unavailable` (M2), `daily_complete` (M3), `purchase` (M4).

## Decisions (`// DECISION:` in code)
- Engine: re-presenting a fired trigger replays the reaction without Pressure (still costs Patience and counts toward par); confronting a suspect with a deduction about them raises Pressure once even without an explicit trigger; hint tier 3 hands over the next card (no Patience) or makes the deduction; every hint counts −5.
- Intent matching: token overlap needs ≥ 2 content words ("what was he like" must not match "do you like turnips").
- UI: data-heavy screens use one widget tree with `AdaptiveRect` anchors per orientation instead of two duplicated layouts.
- Art: one in-build `ArtCatalog` for Chapter 1 (packs → Addressables in M4); portraits by `<id>_<mood>` naming rather than Sprite Library assets (same result, no extra asset to maintain).
- Card rows use paper + a coloured type band (the ornate frames' ornaments collided with text when stretched wide); board tiles keep the frames.
- Content: the 16 Case 1 hotspots were placed from the art (grid overlay), not with the dev tool, which was written afterwards for future cases.

## Known gaps
- Commits were batched (engine; screens) rather than one per screen.
- Searchable *transcripts* and "Pin this line" (Design Bible §2.4) are not in yet — the Casebook searches cards only. Planned for M2 with the live actor.
- Casebook card tap has no detail view yet; long card texts auto-shrink.
- Pinch zoom and touch drag were not exercised on a device (no device here); mouse-wheel zoom and drag work in the Editor.
- No audio, fog/gaslight shaders, consent sheet or mic yet (M2 scope). The mic button stays hidden while `ISpeech.Available` is false.
- Free hints are unlimited (the 3-free + IAP rule is M4 monetisation).
- Vietnamese: UI table is a draft; Case 1 has no VI table yet (M3); diacritics render in the LiberationSans fallback.
