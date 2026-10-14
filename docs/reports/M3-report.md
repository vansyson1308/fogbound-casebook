# M3 — Chapter 1 complete + Morning Edition + social: report (2026-10-15)

**Status: PARTIAL.** All content, the Morning Edition, meta progression, the Study, UGS service code, local reminders,
EN+VI tables and both store build formats are done and verified locally. Still BLOCKED on the owner: the UGS dashboard
(leaderboard visible there), uploads to Play internal testing and TestFlight, an airplane-mode run on a phone,
Vietnamese-capable fonts, and the review of the Vietnamese text.

## Summary (≤ 10 lines)
1. Chapter 1 is complete: **c02 The Drowned Violinist** (evidence breaks lies; method differs per variant) and **c03 The Midnight Telegram** (4-card proof sets, first Lamplighter beat, Fogmoor Lane cliffhanger). Both have 3 variants.
2. **14 Morning Edition minis** (m01–m14): 1 scene, 2–3 Chapter 1 suspects, par 10, 3 variants, one attempt, chips only. All of them are cozy small crimes.
3. **The Morning Edition** shows today's front page, then Play/Resume, then results, a spoiler-free grid (icons on screen, emoji when shared), Wordle-style stats, the day's leaderboard, a share image (1080×1350) and a reminder opt-in. It works fully offline.
4. **Meta:** XP and titles (Constable → Master Sleuth), Shillings (score/10 per variant, 5 per daily, paid once), 7 achievements, and the Study (6 décor slots, basic set, Inkwell on the last item placed, Casebook library with write-ups, honours).
5. **UGS:** anonymous sign-in, a Cloud Save mirror, leaderboards (one board with a daily reset), Remote Config and Analytics (consent API). Every service falls back to local behaviour when offline. Local notifications use com.unity.mobile.notifications.
6. **Localization:** EN+VI tables for UI, Cases 1–3 and all 14 minis. The validator now fails on untranslated `TODO:` values and missing VI keys, and warns on long values identical to English.
7. **Casebook search** now also finds lines in every suspect's transcript and jumps to that line.
8. **Builds:** the Android AAB succeeds at **113 MB** (127 → 113 after removing unused Sentis/Pipeline/GDK packages). The iOS Xcode project is generated with Speech.framework and the usage strings.
9. **Tests:** Core 263 · EditMode 60 · PlayMode 10, all green. The validator reports 17 files, 0 failures, 0 warnings, and the console is clean.
10. **Next:** M4 (stores), once the owner has done the BLOCKED items in `docs/STATUS.md`.

## Exit criteria

| Criterion | Evidence | Status |
|---|---|---|
| All 3 cases + 14 minis validator green | `python tools/validate_cases.py --strings content/strings` → `17 file(s): 0 failure(s), 0 warning(s)` | ✅ |
| Playthrough tests for every variant of every case and mini (chips only) | `Tests/Core/AllContentPlaythroughTests.cs`: 17 files × 3 variants. Each solves with planner chips/scene/board and passes the engine validator; minis fit par. Plus `M3FlowTests` (UI daily flow) | ✅ |
| Daily works offline end to end | `M3FlowTests.Should_PlayTodaysEditionToResults_When_SolvedWithChips` on mock (offline) services: front page → solve → verdict → results/grid/stats/leaderboard/reminder. The daily never calls the model (free-text box hidden). An airplane-mode run on a real phone is an owner check | ✅ in tests · ⛔ device |
| Share grid matches spec | `ShareText.Daily` (≤ 6 lines, numbers/emoji only) tested in `DailyTests`; the test asserts no suspect names; on screen the same rows are drawn with icons | ✅ |
| Leaderboard submission visible in UGS dashboard | `UgsLeaderboard` code is in place (board `morning_edition`, daily reset, metadata assisted/questions/date). It needs the dashboard leaderboard and a device run | ⛔ BLOCKED (owner) |
| Internal test builds uploaded (AAB, iOS) — paste sizes, ≤ 120 MB | AAB `UnityProject/Builds/Android/fogbound.aab` 113 MB (118,918,233 bytes), built by `BuildScripts.BuildAndroidBundle`. iOS Xcode project `UnityProject/Builds/iOS` (IL2CPP output 1.7 GB on disk; the final IPA size comes from Xcode). Uploading needs the owner's Play Console / App Store Connect accounts, signing and a Mac | ⚠️ built · ⛔ upload |

Screenshots (`docs/reports/M3/`): MorningEdition portrait + landscape, notify opt-in, results portrait + landscape,
Study portrait + landscape, library, honours. The verdict/consent/voice screens from M1/M2 are unchanged.

## Content

| id | title | scene | culprit A/B/C | par |
|---|---|---|---|---|
| c02_violinist | The Drowned Violinist | dressing + stairs | ashby / rosa / reek | 26 |
| c03_telegram | The Midnight Telegram | club + telegraph | clara / dunmore / prentice | 28 |
| m01_mainspring | The Missing Mainspring | c01 workshop | crane / lottie / pymm | 10 |
| m02_milk | The Soured Milk | c01 shop | pymm / lottie / pymm | 10 |
| m03_rosin | The Rosin Thief | c02 dressing | reek / ashby / rosa | 10 |
| m04_mooring | The Loose Mooring | c02 stairs | reek / rosa / reek | 10 |
| m05_iou | The Forged IOU | c03 club | dunmore / clara / prentice | 10 |
| m06_wire | The Crossed Wire | c03 telegraph | prentice / dunmore / prentice | 10 |
| m07_cuckoo | The Silent Cuckoo | c01 shop | crane / lottie / pymm | 10 |
| m08_port | The Spilled Port | c03 club | dunmore / clara / dunmore | 10 |
| m09_programme | The Torn Programme | c02 dressing | rosa / ashby / rosa | 10 |
| m10_lantern | The Midnight Lantern | c02 stairs | reek / ashby / rosa | 10 |
| m11_misdelivered | The Misdelivered Telegram | c03 telegraph | prentice / clara / dunmore | 10 |
| m12_beeswax | The Beeswax Bargain | c01 workshop | crane / pymm / pymm | 10 |
| m13_cardroom | The Card-Room Cheat | c03 club | dunmore / clara / prentice | 10 |
| m14_metronome | The Stopped Metronome | c02 dressing | reek / rosa / ashby | 10 |

Where two variants share a culprit, their motive, method and proof differ. The minis never echo a story case's
clues or solution. Author guide: `docs/CASE_AUTHORING.md`.

## Steps

| # | Step | Where | Status |
|---|---|---|---|
| 1–2 | Cases 2 and 3 | `content/cases/c02_violinist.json`, `c03_telegram.json` | ✅ |
| 3 | Authoring guide | `docs/CASE_AUTHORING.md` | ✅ |
| 4 | 14 minis | `content/minis/*.json` | ✅ |
| 5 | DailyScheduler, stats, streaks | `Core/Daily/{DailyScheduler,DailyStats,DailyLeaderboard,Reminders}.cs` | ✅ |
| 6 | Morning Edition screen, leaderboard, share grid + image | `Runtime/Screens/MorningEditionScreen.cs`, `Runtime/UI/ShareCard.cs`, `Services/Ugs/UgsServices.cs` | ✅ (dashboard BLOCKED) |
| 7 | Local notifications (opt-in after first solve) | `Runtime/Daily/DailyNotifications.cs`, `Services/Ugs/LocalNotify.cs` | ✅ (device check BLOCKED) |
| 8 | XP, titles, Shillings, Study, library, achievements | `Core/Meta/*.cs`, `Runtime/Screens/StudyScreen.cs` | ✅ (décor art placeholder) |
| 9 | Localization EN+VI; language switch; VI glyphs | `content/strings/{en,vi}/*`; switch in Settings (M0) | ✅ text · ⛔ fonts (owner) |

## Decisions (`// DECISION:` in code)
- **Day boundary:** the Morning Edition flips at 00:00 UTC for everyone. A streak stays alive when the last solve was "yesterday" UTC; there is no other timezone grace.
- **Edition numbering:** No. 1 = 2026-11-01 UTC (planned soft launch).
- **Leaderboard ordering:** score desc → questions asc → time asc, packed into one integer. All daily buckets map to one UGS board with a daily reset (per-day boards can't be created in the dashboard).
- **Rewards:** paid once per case:variant (the `Rewarded` list) and once per daily date; replays pay nothing.
- **Stats:** derived from the daily history, never stored, so they can't drift.
- **Saves:** the local save is the truth; Cloud Save is a best-effort mirror and restore point on a fresh install.
- **Accusation:** keeps 2 proof slots (Design Bible §2.1). Case 3's 4-card chain is its proof set plus 4 breaking deductions.
- **"Pin this line" not added:** facts a reply reveals are already filed as testimony cards by the engine. Transcript search covers the rest of §2.4.
- **On-screen grid uses icons:** the bundled fonts have no emoji; the shared text keeps emoji.
- **Décor items:** labelled cards over the Study art until the owner supplies décor sprites.
- **Analytics consent:** granted through the Unity consent API at boot (anonymous, gameplay events only). A regional consent prompt comes with M4 store prep.
- **Removed packages:** Sentis/Pipeline/GDK were unreferenced; removing them cut 14 MB.

## Known gaps & risks
- Scene and UI-atlas textures still report ~8 MB each in the build report even with ASTC 6×6 overrides. Before M4, check what format actually ships (a possible 40–60 MB saving).
- Décor art, Inkwell outfits and final SFX are placeholders.
- None of the bundled fonts covers Vietnamese (the LiberationSans fallback renders it); this was already BLOCKED in M0.
- The UGS paths are compile-verified only. A live sign-in, Cloud Save, leaderboard and Remote Config run needs the dashboard setup.
- The AAB is signed with the debug key until the owner creates an upload keystore.
