# M3 — Chapter 1 complete + Morning Edition + social

Prereq: M2 exit criteria met. Read GDD v1 §10.1 (cases 2–3), §11.2, §12, §13 and Design Bible v2 §2.6.

## Content (write JSON in `content/cases/`, validator green, strings extracted)
1. **c02_violinist** — "The Drowned Violinist" per GDD §10.1 with the same rigour as Case 1 (3 variants, 2 scenes `scene_c02_dressing`/`scene_c02_stairs`, suspects ashby/rosa/reek with 4 expressions each, evidence icons `ev_c02_*` already in Art/Evidence — map every icon to a fact). New mechanic taught: presenting evidence to break a lie (more triggers, Pressure matters). Method differs per variant.
2. **c03_telegram** — "The Midnight Telegram": 4-card proof chain; the Lamplighter arc beat (telegram sender code matches the crossed matches); cliffhanger line at the end. Icons `ev_c03_*`.
3. Write a one-page author guide `docs/CASE_AUTHORING.md` from what you learned (how to design variant slots, herrings, pressure paths, alias lists, clue tokens).
4. **14 minis** in `content/minis/` (`daily: true`, 1 scene, 2–3 suspects, par ≤ 12, 3 variants, reuse existing scenes/portraits/icons; `free: true`). Validator green. **No AI path needed**: minis must be fully solvable and fun with chips only.

## Morning Edition
5. `DailyScheduler` in Core: `(dateUtc) → (miniId, variant)` from Remote Config `daily_schedule` with a deterministic fallback (hash). One attempt; hints mark `assisted`. Stats (played, win %, streak, max streak, distribution). Streak logic with UTC day boundaries and a grace for timezone edge (count by UTC only — document it).
6. **MorningEditionScreen**: today's front page (masthead, headline), Play / Results, streak 🔥, leaderboard (UGS Leaderboards, daily bucket `me_<yyyymmdd>`, score desc → questions asc → time asc; "assisted" flag in metadata), share grid per Design Bible §2.6 + image share (1080×1350 canvas via `share_card_bg`, stamps, numbers, no culprit).
7. Local notifications (opt-in after first daily solve): "The Morning Edition is out" at chosen hour; streak-at-risk at 20:00 local.

## Meta
8. XP + rank titles; Shillings (score/10, daily 5); **The Study** hub with 6 décor slots (basic set) and Inkwell sitting on the last placed item; Casebook library (every solved case with write-up and score); achievements list (local for now).
9. Localization: VI string tables for Case 1–3 and UI (I will review the Vietnamese); validator `--strings` green incl. clue tokens; language switch in Settings; TMP atlases contain Vietnamese.

## Exit criteria
- All 3 cases + 14 minis validator green; playthrough tests for every variant of every case and mini (chips only).
- Daily works offline (airplane mode) end-to-end; share grid matches spec; leaderboard submission visible in UGS dashboard.
- Internal test build (Android AAB via `BuildScripts.BuildAndroid`, iOS Xcode project) uploaded to Play internal testing / TestFlight — paste build sizes (target ≤ 120 MB).
