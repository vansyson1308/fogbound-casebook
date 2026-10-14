# Achievements — local list and store mapping

The game unlocks achievements locally (`Fogbound.Core.Achievements`, saved in `SaveData.Achievements` the moment they
are earned) and forwards each unlock to the platform (`IPlatformAchievements`: Steam now; Game Center / Play Games when
their SDKs are added). Store ids follow `Achievements.PlatformIds(id)`; create them with exactly these ids.

| Game id | Name (EN) | Condition | Steam API name | Game Center id | Play Games resource |
|---|---|---|---|---|---|
| `first_case` | First case closed | Solve any story case variant | `ACH_FIRST_CASE` | `fogbound.ach.first_case` | `achievement_first_case` |
| `no_hint_solve` | Unaided | Solve a case with no hint | `ACH_NO_HINT_SOLVE` | `fogbound.ach.no_hint_solve` | `achievement_no_hint_solve` |
| `under_par` | Economy of words | Solve in fewer questions than par | `ACH_UNDER_PAR` | `fogbound.ach.under_par` | `achievement_under_par` |
| `full_casebook` | Full Casebook | Every variant of any one case | `ACH_FULL_CASEBOOK` | `fogbound.ach.full_casebook` | `achievement_full_casebook` |
| `full_casebook_c01_clockmaker` | Full Casebook: The Clockmaker's Last Hour | All 3 variants of Case 1 | `ACH_FULL_CASEBOOK_C01_CLOCKMAKER` | `fogbound.ach.full_casebook_c01_clockmaker` | `achievement_full_casebook_c01_clockmaker` |
| `full_casebook_c02_violinist` | Full Casebook: The Drowned Violinist | All 3 variants of Case 2 | `ACH_FULL_CASEBOOK_C02_VIOLINIST` | `fogbound.ach.full_casebook_c02_violinist` | `achievement_full_casebook_c02_violinist` |
| `full_casebook_c03_telegram` | Full Casebook: The Midnight Telegram | All 3 variants of Case 3 | `ACH_FULL_CASEBOOK_C03_TELEGRAM` | `fogbound.ach.full_casebook_c03_telegram` | `achievement_full_casebook_c03_telegram` |
| `streak_7` | A week of mornings | Morning Edition solved 7 UTC days running | `ACH_STREAK_7` | `fogbound.ach.streak_7` | `achievement_streak_7` |
| `all_inkwells` | Friend of Inkwell | Find Inkwell in every story scene | `ACH_ALL_INKWELLS` | `fogbound.ach.all_inkwells` | `achievement_all_inkwells` |
| `questions_100` | Inquisitive | 100 questions in your own words | `ACH_QUESTIONS_100` | `fogbound.ach.questions_100` | `achievement_questions_100` |

Pack cases add `full_casebook_<caseId>` automatically once installed (e.g. Pack 1 → three more rows); add them to the
stores when the pack ships.

Notes
- Game Center ids need the app's bundle-id prefix if the owner prefers (`com.<team>.fogbound.ach.<id>`); change
  `Achievements.PlatformIds` and this table together.
- Play Games assigns opaque ids (`CgkI…`); after creating each achievement, map resource name → id in the Play Games
  plugin's resources file.
- Steam: Steamworks partner site → Stats & Achievements → add each API name, upload icons (achieved/unachieved), publish.
- Verified in the Editor: `MockPlatformAchievements` logs `[achievements] unlocked <id> (<steam name>)` (PlayMode `M5FlowTests`).
