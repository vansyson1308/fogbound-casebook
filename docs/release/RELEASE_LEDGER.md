# Release ledger

One line per check, with what it proves. Update it at every candidate build. "Not run" is never a pass.

## Candidate

| | |
|---|---|
| Branch | `claude/affectionate-goodall-vljfob`, from `075c192` |
| Offer | **free**: c01-c03 and the Morning Edition, nothing sold (owner, 23 December 2026). `SELLING_PACK1.md` leads back to selling |
| Binary | **none**: the Unity Editor is not available where this work was done |
| Android | BLOCKED: no build, no device, no store test |
| iOS | BLOCKED: no build, no Mac, no device, no store test |

## Checks

| Check | Command | Baseline | Now |
|---|---|---|---|
| Rules engine and purchases | `dotnet test tools/core.csproj` | 362 pass | 1113 pass |
| Content | `python tools/validate_cases.py --strings content/strings` | 0 failures | 27 files, 0 failures |
| Worker | `npm run typecheck`, `npm test` in `proxy/` | 12 pass | 73 pass, 11 of them in Cloudflare's own runtime |
| Release gates and their tests | `python -m unittest discover -s tools/tests/release` | none | 38 pass |
| Art pipeline | `python -m unittest discover -s tools/tests/art` | none | 30 pass |
| Store texts | `python tools/check_listing.py` | none | 43 fields, 0 failures, 4 owner values open |
| C# against the real Unity 6000.3.25f1 libraries | compiler only, no Editor | not known | Editor, Android and iOS targets: 0 errors, 0 warnings, both without the store package (this release) and with the real Unity IAP 5.4.4 source |
| Unity EditMode and PlayMode tests | Unity Editor | 82 and 18 reported on 19 October, not reproduced | **not run** |
| GitHub Actions | `content.yml` | failing since October | pass on `eed6b80` (23 December 2026): rules engine, content, Worker, release gates, art pipeline. The Unity tests are not part of it |
| Phone or tablet | - | none | **not run** |
| Store sandbox | - | none | **not run** |

## Rounds

| Round | State | What is still open |
|---|---|---|
| 0 Baseline, gates, ledger | done | - |
| 1 First case | written, engine part tested | See it on a phone; five people who have never played (`PLAYTEST_SCRIPT.md`) |
| 2 Content | c01-c06 solvable in 36 of 36 story paths | Pack 1 art; a native Vietnamese reader |
| 3 Commerce | written, simulated, **left out of the first release** | Every "R" in `COMMERCE_REPORT.md`, before Pack 1 is sold |
| 4 AI | switched off in the build; matcher tested | Live quality gates, only if AI is ever switched on |
| 5 Privacy and rights | drafts and in-app controls written | Owner and legal facts; traffic capture; origin of 175 pictures |
| 6 Builds | scripts and gates written | Run them on the owner's PC and a Mac |
| 7 Offer, store kit, economics | free offer decided; texts follow it | Approve the countries; new screenshots. Price: later |
| 8 Independent check | done on the source code: 25 faults found and answered, see below | Repeat on the final binary |

## Independent check of the source code

Two reviewers who had not written the code looked for faults. The client review found 11, the server and gate review 14. All 25 were
fixed or, where no code can fix them, written down. The ones that mattered most:

- `com.unity.mobile.notifications` had lost its place in the package list, so phone builds would not have compiled.
- Deleting data could write the save again afterwards, and reported success before Unity had taken the request.
- A failed or lost connection to the store was taken for a working one, so buying and restoring could stay stuck.
- Anyone could put their own text into the stored AI answers of other players. (AI is off in this release.)
- A release could be approved although the game had changed after the build, or with live AI switched on.
- This ledger said that the art pipeline tests passed; one failed. The test was out of date and is corrected.

Accepted, not fixed: TestFlight testers keep a free Pack 1, and a large flood can delay purchases (`COMMERCE_SERVER.md`).
Not covered: the Steam build, and how the changed answer matcher behaves in the two Unity-only test groups `VoiceFlowTests` and `TrustFlowTests`.

## Free release: what changed on 23 December 2026

- The store package is out of the project. It is the one switch; the game, the builds, the gates and the text checker follow it.
- Without a store there is no Shop button, no locked door and no offer. Paid cases stay out of Internal and Release builds.
- The Study no longer shows three pieces of the unsold Gaslight set. They read "0 shillings" and pointed to a shop that did not have them.
- No server of ours is needed: nothing is sold and live AI is off.
- 17 gates no longer apply. They return by themselves with the package.
- Privacy policy, store forms, listing, help and deletion pages describe a game without purchases.

## Risks, worst first

| Risk | Effect | Answer |
|---|---|---|
| Pack 1 has no final art (105 pictures) | Nothing can be sold | Decided: the free game first. The pack stays out of the build until the art is in |
| Runtime screens were never seen in Unity | Layout faults, a broken button | EditMode, PlayMode and screenshots on the owner's PC before anything else |
| Unknown origin of 175 pictures | A store or a rights holder can take the game down | Owner records origin and rights in `ART_MANIFEST.md` |
| *(when selling)* Apple's server may refuse checks before the first release | Review purchase fails | One TestFlight purchase first; `APPLE_UNRELEASED_APP` |
| *(when selling)* Unity IAP reports device and purchase data to Unity without a choice (`DATA_MAP.md` D13), also when nothing is on sale | A privacy form or policy that says otherwise would be false | Settled for the free release: the package is out, `release_check.py` refuses a build that holds it. Ask Unity for a switch before the first sale |
| *(when selling)* `ENTITLEMENT_SECRET` lost | Old rights cannot be looked up | Backup in the owner's password manager |
| Google needs 12 testers for 14 days on new personal accounts | Two weeks of delay | Check the account type now |
| The free release has no income. With Pack 1 the base case is about 6.44 USD per 1,000 installs | Costs are not covered | No paid advertising. Use the free release to measure how many finish Chapter 1 before paying for 105 pictures |
| Daily schedule ends on 29 January 2027 | The game falls back to a fixed rotation | Extend it before launch |

## Dates

12 January 2027: Apple age-rating answers · 29 January 2027: end of the daily schedule · 1 February 2027: Google 16 KB rule · April 2027: iOS 27 SDK for uploads.
