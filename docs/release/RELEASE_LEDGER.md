# Release ledger

One line per check, with what it proves. Update it at every candidate build. "Not run" is never a pass.

## Candidate

| | |
|---|---|
| Branch | `claude/affectionate-goodall-vljfob`, from `075c192` |
| Binary | **none**: the Unity Editor is not available where this work was done |
| Android | BLOCKED: no build, no device, no store test |
| iOS | BLOCKED: no build, no Mac, no device, no store test |

## Checks

| Check | Command | Baseline | Now |
|---|---|---|---|
| Rules engine and purchases | `dotnet test tools/core.csproj` | 362 pass | 1109 pass |
| Content | `python tools/validate_cases.py --strings content/strings` | 0 failures | 27 files, 0 failures |
| Worker | `npm run typecheck`, `npm test` in `proxy/` | 12 pass | 71 pass, 10 of them in Cloudflare's own runtime |
| Release gates and their tests | `python -m unittest discover -s tools/tests/release` | none | 28 pass |
| Art pipeline | `python -m unittest discover -s tools/tests/art` | none | 30 pass |
| Store texts | `python tools/check_listing.py` | none | 41 fields, 0 failures, 4 owner values open |
| C# against the real Unity 6000.3.25f1 libraries | compiler only, no Editor | not known | Editor, Android and iOS targets: 0 errors, 0 warnings, with the real Unity IAP 5.4.4 source |
| Unity EditMode and PlayMode tests | Unity Editor | 82 and 18 reported on 19 October, not reproduced | **not run** |
| GitHub Actions | `content.yml` | failing since October | **not run**: GitHub refuses to start jobs because of the account's billing. The same commands were run by hand; results above |
| Phone or tablet | - | none | **not run** |
| Store sandbox | - | none | **not run** |

## Rounds

| Round | State | What is still open |
|---|---|---|
| 0 Baseline, gates, ledger | done | - |
| 1 First case | written, engine part tested | See it on a phone; five people who have never played (`PLAYTEST_SCRIPT.md`) |
| 2 Content | c01-c06 solvable in 36 of 36 story paths | Pack 1 art; a native Vietnamese reader |
| 3 Commerce | written, simulated | Every "R" in `COMMERCE_REPORT.md` |
| 4 AI | switched off in the build; matcher tested | Live quality gates, only if AI is ever switched on |
| 5 Privacy and rights | drafts and in-app controls written | Owner and legal facts; traffic capture; origin of 175 pictures |
| 6 Builds | scripts and gates written | Run them on the owner's PC and a Mac |
| 7 Offer, store kit, economics | written | Approve price and countries; new screenshots |
| 8 Independent check | in progress | Repeat on the final binary |

## Risks, worst first

| Risk | Effect | Answer |
|---|---|---|
| Pack 1 has no final art (105 pictures) | Nothing can be sold | Commission it, or launch the free game first |
| Runtime screens were never seen in Unity | Layout faults, a broken button | EditMode, PlayMode and screenshots on the owner's PC before anything else |
| Unknown origin of 175 pictures | A store or a rights holder can take the game down | Owner records origin and rights in `ART_MANIFEST.md` |
| Apple's server may refuse checks before the first release | Review purchase fails | One TestFlight purchase first; `APPLE_UNRELEASED_APP` |
| Unity IAP reports device and purchase data to Unity without a choice (`DATA_MAP.md` D13) | A privacy form or policy that says otherwise would be false | Policy and forms say it; ask Unity for a switch; legal view before any EU launch |
| `ENTITLEMENT_SECRET` lost | Old rights cannot be looked up | Backup in the owner's password manager |
| Google needs 12 testers for 14 days on new personal accounts | Two weeks of delay | Check the account type now |
| Income at the base case is very small (about 6.44 USD per 1,000 installs) | Costs are not covered | No paid advertising before day 7 numbers |
| Daily schedule ends on 29 January 2027 | The game falls back to a fixed rotation | Extend it before launch |

## Dates

12 January 2027: Apple age-rating answers · 29 January 2027: end of the daily schedule · 1 February 2027: Google 16 KB rule · April 2027: iOS 27 SDK for uploads.
