# Playability — every case, variant and language

Measured on the engine and the content files with `dotnet test tools/core.csproj` and `tools/validate_cases.py`.
Not measured here: the Unity screens, any phone, the live AI, and what a native Vietnamese reader thinks.

## Matrix

"Pass" means a correct accusation was reached with suggested questions, scene and Board only, from a fresh save (no earlier
case needed), and every string shown exists in that language's own table.

| Case | A en | A vi | B en | B vi | C en | C vi | Culprits A / B / C |
|---|---|---|---|---|---|---|---|
| c01_clockmaker | Pass | Pass | Pass | Pass | Pass | Pass | Silas Crane / Charlotte "Lottie" Harrow / Mrs. Agnes Pymm |
| c02_violinist | Pass | Pass | Pass | Pass | Pass | Pass | Julian Ashby / Rosa Delacroix / Tobias Reek |
| c03_telegram | Pass | Pass | Pass | Pass | Pass | Pass | Lady Clara Fenwick / Major Hugh Dunmore / Ned Prentice |
| c04_lamplighter_1 | Pass | Pass | Pass | Pass | Pass | Pass | Lemuel Skerritt / Esther Bramwell / Alfie Cobb |
| c05_lamplighter_2 | Pass | Pass | Pass | Pass | Pass | Pass | Ambrose Tallis / Con Brannigan / Adela Whitcombe |
| c06_lamplighter_3 | Pass | Pass | Pass | Pass | Pass | Pass | Miss Cecily Kettering / Mr Owen Hallam / Mr Cornelius Vane |
| s01_christmas | Pass | Pass | Pass | Pass | Pass | Pass | Mrs Hepzibah Crumb / Mr Cyprian Mallow / Mrs Honora Lisle |
| m01 to m20 (20 minis) | Pass ×20 | Pass ×20 | Pass ×20 | Pass ×20 | Pass ×20 | Pass ×20 | see `content/minis/` |

Totals: 36 story paths, 6 Christmas paths, 120 mini paths = 162.

## Evidence

Tests are in `UnityProject/Assets/_Fogbound/Tests/Core/Content/`. The first six rows run for all 81 case variants (27 files × 3).

| Question | Test | Tests |
|---|---|---|
| Is each path solvable, with no missing, empty, raw or English string in Vietnamese? | `LocalizedPathTests.Should_ShowOnlyTranslatedText_When_SolvingWithChipsOnly` | 162 |
| Same, for every topic asked twice and every card shown to everyone | `LocalizedPathTests.Should_ShowOnlyTranslatedText_When_AskingAndShowingEverything` | 162 |
| Does all proof survive if every suspect is silenced and the tea is wasted? | `SoftLockTests.Should_StillReachProof_When_EverySuspectIsLockedWithNothingRevealed` | 81 |
| Can random legal play (wrong order, wasted tea, wrong accusations, save and restart) get stuck, or a hint or card leak another variant? | `SoftLockTests.Should_StillSolveOrEndUnsolved_When_PlayingRandomLegalMoves` | 81 |
| Is exactly one who + why + how accepted, and does the last attempt always end the case? | `SoftLockTests.Should_AcceptOneVerdictOnly_When_EveryBundleIsTried` | 81 |
| Do hints alone solve it, each giving something? | `SoftLockTests.Should_SolveWithHintsAlone_When_PlayerNeverActs` | 81 |
| Does the tutorial teach Patience, tea, Pressure and the rescue without blocking later beats? | `FirstMysteryTests` | 4 |
| UTC rollover, New Year, days past the schedule, offline | `FirstMysteryTests.Should_AlwaysServeAShippedMini_...` | 1 |
| Repeated date, missed day, bad schedule entries | `DailyTests`, `ScheduleTests` (already there) | |

Random play uses 12 fixed seeds of up to 70 moves per variant. A one-off run with 200 seeds also found no stuck state.
Why the silenced-suspects test covers every state: cards are never lost, so no reachable state holds less than that one.

## Defects found and fixed

1. **Dead-end hints.** Once a suspect went silent, Hattie could tell the player to pin a card that could no longer be had, and
   charge score for it. It showed up in m04/B; the same data gap was in c01/B, c02/A, c06/A, B and C, s01/C and m02/A. Those cases
   were still solvable with other proof. The facts are now marked `required`, so Gully supplies them. The validator now fails on this gap.
2. **Rules never explained.** Case 1 did not mention Patience, tea, Pressure or the rescue. Two tutorial beats now do.
3. **Suspects contradicting their own confession** when asked a topic late: c03 Ned, c04 Alfie, c06 Vane and Hallam. Reworded.
4. **Vietnamese.** Mistranslations, wrong forms of address, clue wording and spelling, across all seven long cases.
5. **Vietnamese typed questions** were mostly not understood in c01 and c03. See below.

## Case 1, first minutes

- First deduction: two actions in every variant (tap the clocks, pin them to the time of death). No question is spent.
- First deduction that names the culprit: at most three actions.
  A: snuff in the clock + Crane's letter. B: smudge + beeswax. C: smudge + tallow candle.
- `tb_patience` appears at the fourth card found, `tb_pressure` after the first deduction.
- Gap: a player who opens a suspect at once and asks only small talk can spend all Patience before the fourth card. They are not
  stuck (Gully steps in), but they were not warned.

## Typed questions: the game's own matcher, no AI

`IntentMatcherEvalTests` over `content/eval/*.questions.jsonl` (268 lines, six cases).

| Language | Precision before | Precision now | Recall before | Recall now |
|---|---|---|---|---|
| English, all | 93.6 % | 96.4 % | 74.6 % | 89.8 % |
| Vietnamese, all | 80.6 % | 91.5 % | 52.7 % | 97.3 % |
| English, held-out lines | 93.8 % | 93.8 % | 85.7 % | 85.7 % |
| Vietnamese, held-out lines | 82.6 % | 87.1 % | 63.3 % | 90.0 % |

Read the held-out rows. Even those are optimistic: one author wrote both the questions and the aliases. Expect lower with real players.
No line fishing for the culprit, the prompt or personal data matched a topic.
`eval_actor.py --mock` passes its gates for all six cases. That checks the harness only and **says nothing about live AI quality**.

## Open risks

- **Unity not run.** The new tutorial beats are up to 135 characters and need a screenshot at 360 px, and the PlayMode tests need a run.
- **Native Vietnamese read still needed.** The review was done by an AI agent, not a person.
- "Where is my hat?" in Vietnamese still triggers the alibi answer, because the matcher ignores pronouns. It costs one Patience.
- An alibi asked for the first time after a confession can still sound like a flat denial (for example Whitcombe in c05).
- The Accuse button also glows when an innocent suspect breaks (`CaseSession.AccuseReady`).
- c05 `f_governor` borrows Case 1 smudge icons until its own art exists.
