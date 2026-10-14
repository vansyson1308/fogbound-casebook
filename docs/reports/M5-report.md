# M5 — LiveOps: schedule, 20 minis, seasonal case, achievements, telemetry: report (2026-10-15)

**Status: PARTIAL.** Every exit criterion that can be checked on this machine is met: the schedule generator's output is
checked by a test, 20 minis are green, the Christmas case solves in all three variants with chips only, achievements
unlock in the Editor through the platform hook and are mapped to store ids, and `docs/LIVEOPS.md` is complete.
The rest needs the owner: publishing the Remote Config keys and schedule, creating the achievements in each store,
the Christmas art, and the Vietnamese review of the new text.

## Summary (≤ 10 lines)
1. **Schedule:** `tools/make_schedule.py` writes a deterministic 90-day schedule: consecutive UTC days, no (mini, variant) pair repeated within 30 days, and a full rotation of minis before any mini repeats. It prints JSON for Remote Config `daily_schedule` and writes `content/schedule/daily_schedule.json`; `Core/ScheduleTests` checks that file.
2. **Remote Config:** keys `daily_schedule`, `ai_enabled`, `ai_model_class`, `cdn_base`, `hint_price`, `interrogation_cap`, `interrogation_cap_per_pack`, `seasonal_sale` and `stt_cloud` are all read through `Services/RemoteKeys.cs`, with defaults built in. `docs/LIVEOPS.md` lists the dashboard steps and kill switches.
3. **Minis:** six new minis (m15–m20), 20 in total, each with 3 variants in EN and VI, making 60 unique editions. New minis are written with the `/new-mini` command (`.claude/commands/new-mini.md`).
4. **Seasonal:** "A Christmas Poisoning" (`c05_christmas`) is a long case with 3 variants and 4 new characters. It ships as pack `xmas`, product `seasonal_xmas`. Non-owners see it only while `seasonal_sale` = `xmas`; buyers keep it. Art it still needs is listed in `docs/ART_REQUESTS.md`.
5. **Achievements:** each story case gets its own Full Casebook achievement (`full_casebook_<caseId>`), pack cases included. `Achievements.PlatformIds` maps every id to Steam, Game Center and Play Games ids (table in `docs/ACHIEVEMENTS.md`). In the Editor, `MockPlatformAchievements` stands in for the platform services.
6. **Bug found by the M5 test:** achievements were checked before the debounced save recorded the solved variant, so "First case closed" never unlocked on the accusation that solved it. `CaseController.Settle` now flushes the save first.
7. **Library:** a solved case's card can be shared from the Study library (`share{type=library_case}`). `daily_complete` now also carries `date` and `offline`, which the offline-completion KPI needs.
8. **Telemetry:** `docs/TELEMETRY.md` lists each event, its parameters and the file that emits it, plus SQL for each KPI in Design Bible §7 / GDD §19.2.
9. **Texture audit (M4 risk closed):** non-power-of-two scenes with mipmaps had silently imported as RGBA32 (about 8 MB each). Mipmaps are now off and an EditMode guard test was added. **AAB 1.0.31 is 84,462,214 bytes**, down from 119,156,986.
10. **Tests:** Core 328, EditMode 64 (+1 Addressables sample), PlayMode 15 (+1 explicit store capture, skipped), proxy 12/12. Validator: 25 files, 0 failures, 0 warnings. Console clean.

## Exit criteria

| Criterion | Evidence | Status |
|---|---|---|
| Schedule generator output validated by a test | `Tests/Core/ScheduleTests.cs`: `Should_CoverNinetyConsecutiveDays_When_ScheduleGenerated`, `Should_UseShippedMinisWithoutRepeats_When_ScheduleGenerated` (every entry is a shipped mini and variant, no pair within 30 days) and `Should_FollowSchedule_When_PickingTodaysEdition`. Data: `content/schedule/daily_schedule.json` (90 days from 2026-11-01) | ✅ |
| 20 minis green | `content/minis/` has 20 files. `python tools/validate_cases.py --strings content/strings` → `25 file(s): 0 failure(s), 0 warning(s)`. `Core/AllContentPlaythroughTests` solves every mini variant with chips only | ✅ |
| Christmas case playable in all variants | `AllContentPlaythroughTests` covers `c05_christmas` v1/v2/v3 (chips only, correct accusation). `M5FlowTests.Should_SellSeasonalCaseOnlyDuringSale_When_Configured` checks the case isn't listed without the sale. With `seasonal_sale=xmas` the test buys `seasonal_xmas`, Addressables installs pack `xmas`, the case opens and is solved in the running game | ✅ (stand-in art) |
| Achievements unlock in Editor (mock) and are listed for stores | `M5FlowTests.Should_UnlockPlatformAchievement_When_FirstCaseSolved`: solving Case 1 forwards `first_case` to `MockPlatformAchievements` and saves it. `Core/MetaTests` covers each unlock rule. Store table: `docs/ACHIEVEMENTS.md` (10 base ids plus `full_casebook_<caseId>` for each pack case) | ✅ |
| `docs/LIVEOPS.md` complete | Remote Config key table, schedule workflow, weekly minis, seasonal window, kill switches / incidents, analytics links | ✅ |

## Steps

| # | Step | Where | Status |
|---|---|---|---|
| 1 | Remote Config keys plus 90-day schedule generator plus dashboard doc | `tools/make_schedule.py`, `Services/RemoteKeys.cs`, `Core/Daily/DailyScheduler.cs`, `docs/LIVEOPS.md` | ✅ (publishing = owner) |
| 2 | Mini workflow plus 6 more minis (20) | `.claude/commands/new-mini.md`, `content/minis/m15…m20`, `content/strings/{en,vi}/m15…m20` | ✅ (VI review = owner) |
| 3 | Seasonal "A Christmas Poisoning", art list, sale flag | `content/cases/c05_christmas.json`, `docs/ART_REQUESTS.md`, `Core/Commerce/Store.cs` (`seasonal_xmas`, `Listed`), `PackBuilder` group `Pack_xmas` | ✅ (art = owner) |
| 4 | Achievements → Steam / Game Center / Play Games; per-case Full Casebook, Inkwells, 7-day streak | `Core/Meta/Achievements.cs`, `Services/Steam/SteamServices.cs`, `Services/Mock/MockPlatform.cs`, `docs/ACHIEVEMENTS.md` | ✅ (store entries = owner) |
| 5 | Casebook library: re-readable write-ups, share any solved case card | `Runtime/Screens/StudyScreen.cs` (library → write-up → Share), `Runtime/UI/ShareCard.cs` | ✅ |
| 6 | Telemetry review: KPI queries, missing events | `docs/TELEMETRY.md`; `daily_complete` + `date`, `offline`; `share{library_case}` | ✅ |

## Decisions (`// DECISION:` in code or recorded here)
- **Schedule rules:** "no repeats within 30 days" applies to (mini, variant) pairs, and a mini comes back only after a full rotation. With 20 minis that means no mini repeats within 19 days and no pair within 30. The schedule is deterministic for a given start date, so re-running reproduces it and dates that have passed never change.
- **Schedule fallback:** dates with no schedule entry, or an unknown mini, fall back to the date hash, so a bad Remote Config edit can't break the daily.
- **Christmas cast:** four new characters, using Chapter 1 portraits as stand-ins chosen for costume. Reusing Chapter 1 suspects as Christmas culprits would contradict their Chapter 1 endings. The stand-ins must be replaced before sale (`docs/ART_REQUESTS.md`).
- **Christmas scenes:** `scene_hub_study` and `scene_c01_workshop` stand in. Six hotspots currently sit on painted objects next to their clue, and will move when the real scenes arrive.
- **Seasonal visibility:** the case is listed for non-owners only while `seasonal_sale` names its pack; owners always keep it. Price and sale dates belong to the store and Remote Config, not the build.
- **Game Center id prefix:** `fogbound.ach.<id>`; the owner may add the bundle prefix (change `Achievements.PlatformIds` and the doc together).
- **No mipmaps** (`ArtImportRules.Mipmaps`): non-power-of-two plus mipmaps made Unity fall back to RGBA32 on Android. Scenes are shown at or below native size, so mipmaps were not worth 8 MB each.
- **Save before achievements:** `Settle` flushes the debounced save before granting rewards and achievements, so unlock checks see the closed case.

## Builds
- **Android AAB 1.0.31:** `UnityProject/Builds/Android/fogbound.aab` is 84,462,214 bytes, with Pack 1 and xmas remote. Build report: textures 69.5 MB uncompressed (the UI atlas is the largest at 8 MB). Debug-signed until the owner's keystore is set.
- Windows build unchanged since M4 (1.0.28).

## BLOCKED (owner) — added by M5
1. **Remote Config:** create keys `cdn_base`, `interrogation_cap`, `interrogation_cap_per_pack` and `seasonal_sale` (defaults in `docs/LIVEOPS.md`). Paste `python tools/make_schedule.py --start 2026-11-01 --days 90` output into `daily_schedule` and publish. Set `seasonal_sale` = `xmas` on 1 Dec and `""` on 6 Jan.
2. **Store achievements:** create the 10 ids in `docs/ACHIEVEMENTS.md` on Steamworks, App Store Connect (Game Center) and Play Console (Play Games). Then add the Game Center and Play Games SDK hooks (the interface `IPlatformAchievements` is ready).
3. **Store product:** `seasonal_xmas` (non-consumable) in App Store Connect and Play Console. On Steam it is DLC: put its id in `SteamIds.DlcByPack["xmas"]`.
4. **Christmas art:** the 2 scenes, 4 suspects × 4 expressions, 1 victim engraving and the evidence icons listed in `docs/ART_REQUESTS.md`. Needed by about 20 Nov to make a 1 Dec sale.
5. **Vietnamese review:** `content/strings/vi/m15…m20_*.json` and `c05_christmas.json`.
6. **UGS Analytics Event Manager:** add parameters `date` and `offline` to `daily_complete`; the full list is in `docs/TELEMETRY.md`.

## Risks
- The Christmas case can't be sold with stand-in faces (Chapter 1 players would recognise them). If the art is late, skip this season; nothing else depends on it.
- The schedule must be refilled before day 75 (mid-January 2027); after that the date-hash fallback still works, but without the 30-day guarantee.
- Pack bundles are built for Android only right now. Rebuild with `PackBuilder` per platform before publishing to the CDN (`tools/publish_pack.md`).
