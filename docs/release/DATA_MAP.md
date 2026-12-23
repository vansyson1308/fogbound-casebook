# Data map - Fogbound Casebook, first release

Written on 2026-12-23 from the source code, not from a running build. Paths are relative to `UnityProject/Assets/_Fogbound/Scripts/`.
**TC** = must be confirmed by a device traffic capture (section 5). **Code** = read in source. The purchase client, the Worker's commerce code and the deletion flow were being changed by other agents on this date: reread their rows against the release commit.

## 1. Inventory

| # | Data | Source | Purpose | Recipient | Required? | Consent timing today | Retention | Deletion | Evidence |
|---|---|---|---|---|---|---|---|---|---|
| D1 | Anonymous player id and session token | Unity Authentication, created automatically | Tie cloud save, daily board and statistics together | Unity | Created whenever the services start online | None: created at first boot | Until the account is deleted; Unity's own period not verified | Settings > Delete my data deletes the account when online | `Services/Ugs/UgsServices.cs` |
| D2 | Save file: progress, settings, streak, shillings. On the device also owned packs, hints bought and opaque entitlement ids; **these are left out of the cloud copy** `[code]` | The game | Continue playing; second copy | Device; Unity Cloud Save | Local copy required, cloud copy automatic | None | Until deleted | Local and cloud delete | `Core/Save/SaveData.cs`, `Core/Save/CloudCopy.cs`, `UgsStorage` |
| D3 | **Words the player types as a question**, inside the saved transcript | Player | Show the conversation in the Casebook | **Device only** `[code]`: the cloud copy keeps the matched topic and our written answer, not the words | Optional feature | n/a: not sent | Until deleted | Settings > Delete my data, or removing the app | `Core/Save/CloudCopy.cs`, test `Should_LeaveWordsAndPurchasesOnTheDevice_When_CopyingToTheCloud` |
| D4 | Microphone audio | - | - | **Not in the first release** `[code]`: no microphone button, no `RECORD_AUDIO`, no microphone or speech usage text | - | - | - | - | Check the built bundle, section 5 step 0 |
| D5 | Gameplay events: case, variant, clue, deduction and achievement ids, scores, counts, durations, language, platform, version; `shop_open` with its source | The game | Improve the game | Unity Analytics | Optional | **Off until the player says yes** to a one-time question `[code]`; switch in Settings | Unity's documented default is 13 months (secondary source, confirm in the dashboard) | Analytics deletion request on Delete my data | `docs/TELEMETRY.md`, `UgsAnalytics`, `SettingsData.AnalyticsAllowed` |
| D6 | Data the analytics package adds. Its own manifest (6.3.0) lists: user id, device id, approximate location, purchase history, product interaction, advertising data, performance and other diagnostic data, other data types, all linked to the user | Unity package | Same | Unity Analytics | With D5 | As D5 | As D5 | As D5 | `PrivacyInfo.xcprivacy` in the package. A manifest lists what a package *may* collect. TC: what ours really sends |
| D7 | Daily board row: generated player name, score, assisted flag, question count, date | The game | Daily ranking shown to other players | Unity Leaderboards; **visible to other players** | Sent automatically after a daily case | None | Leaves the visible board at the daily reset. If archiving is on in the dashboard, old boards stay stored and the client API can still read them | **Not deletable by the app**: the client package (2.3.4) has add and read calls only. On request, with the player code | `UgsLeaderboard`; package source `InternalLeaderboardsApi.cs` read 2026-12-23 |
| D8 | Remote Config request with the language attribute. The package manifest (4.2.5) lists approximate location, user id, device id and crash data | The game | Daily schedule, switches such as `store_sale_enabled` | Unity Remote Config | Required when online | None | Not verified | n/a | `Services/ServiceLocator.cs`, package manifest |
| D9 | Purchase evidence: product id, store transaction id, receipt or purchase token | Apple or Google through Unity IAP | Verify the purchase | **Our Worker (Cloudflare)**, which asks Apple or Google | Only when buying or restoring | Player starts it | The receipt is not stored; D10 is | n/a | `docs/release/COMMERCE_CONTRACT.md` |
| D10 | Purchase ledger: HMAC entitlement id, store, product, state, environment, times, and **the store's transaction id or purchase token in encrypted form** (`sealed`, AES-256-GCM, key held by the Worker). Notification ids | Our Worker | Restore, refunds; an hourly job asks the store again | Cloudflare Durable Object (SQLite) | Only for buyers | n/a | Owned rows: **no end date in code**. Revoked rows 400 days. Notification ids 30 days. The owner must approve these | Not removed by Delete my data. The policy says so | `proxy/src/commerce/ledger.ts`, `identity.ts` (working tree, 2026-12-23) |
| D11 | IP address | Network | Delivery and rate limiting | Cloudflare, Unity, Apple, Google | Unavoidable online | n/a | Our code does not log it; `invocation_logs = false`. The limiter uses an HMAC of the address that changes daily. Cloudflare's own logs not verified | n/a | `proxy/src/index.ts`, `proxy/wrangler.toml` |
| D12 | Payment details | Player | Payment | Apple or Google only. We never receive them | Only when buying | Store sheet | Store policy | Store | Unity IAP |
| D13 | Data collected by Unity IAP itself | Unity package | Unity documents this for direct-to-consumer payments; ad identifiers only with ads consent | Unity | Not established | We never grant ads consent | Not verified | Not verified | TC. Unity docs, secondary (matrix row G8) |
| D14 | Random install id `fogbound.playerId` | The game | Used only by the AI proxy, which is off | Device only in this release | No | n/a | Until app data is cleared | `PlayerPrefs.DeleteAll()` | TC: confirm it is not sent |
| D15 | Reminder choice and hour (local reminders, no push package) | Player | Local notifications | Device (and D2) | Optional | Asked in the game, then the OS prompt | As D2 | As D2 | `Services`, `com.unity.mobile.notifications`; no push token requested |
| D16 | Game Center or Play Games player | - | - | **Not in the first release** `[code]`: no sign-in at boot. Achievements stay inside the game | - | - | - | - | Check the built app for the entitlement |
| D17 | Shared image or text | Player | Sharing | The app the player picks | Optional | Player taps Share | n/a | n/a | `share` event records only the type |
| D18 | Engine diagnostics and hardware statistics | Unity engine | Unity's own statistics | Unity, if active | Not established | None | Not verified | Not verified | TC. `submitAnalytics: 1`, `m_EngineDiagnosticsEnabled: 1` |
| D19 | Support email | Player | Answer | Our mailbox provider | Optional | Player writes | `REPLACE_WITH_SUPPORT_RETENTION` | On request | `docs/store/support.md` |

**Approximate location:** our code asks for none, but Unity's manifests for Authentication, Cloud Save, Leaderboards, Remote Config and Analytics all list it, and Google counts a location inferred from the IP address. Declare it.
**Phone backups:** nothing in the project excludes the save file from iCloud or Google backup, so typed words can sit in the player's own backup. The policy says so. A restored backup can also bring back a deleted save.
**Not collected, as far as the code shows:** name, email inside the game, contacts, photos, precise location, advertising id (no ad SDK and no ads consent; TC because of D13).
**Not used in this release:** Anthropic, OpenAI, Deepgram and our AI endpoints. No AI address in the build profile means no live actor, setting row or consent sheet `[code]`. TC: no request may reach `/v1/turn`, `/v1/stt` or `/v1/report`. The Worker now also has `/v1/session` and `/v1/delete`, which take the player's Unity access token. If the released app calls them, our server handles the player id too: add a row here and a line in the policy.

## 2. Sentences that would be false

| Tempting sentence | Why it is false |
|---|---|
| "Nothing leaves your device" | D1, D2 (cloud copy), D7 and D8 do. True version: "the words you type stay on your device" |
| "We collect nothing without asking" | The question covers statistics (D5, D6) only. D1, D2, D7 and D8 happen without one |
| "Delete my data removes everything" | D7 and D10 stay, and deletion may finish at a later launch |
| "Daily board entries disappear after a day" | Only from the visible board. An archive may keep them (D7) |
| "Anonymous" without explanation | Records hang on a player id, so they are pseudonymous. Google: "User data collected pseudonymously must be disclosed." Apple treats an assigned user id as "User ID" |

## 3. Code changes behind this map

`[code]` in this file means **implemented in code, not yet observed on a device**. The integrator decided and was still writing these changes on 2026-12-23. "Seen in source" is what this reader found in the working tree at 03:57 UTC that day: update it at the release commit, and treat a row that is not "yes" there as **not done**, wherever `[code]` is used in the store documents. The last column is filled only from a capture or a device run. If a change is dropped, the rows, the policy and both store forms go back with it.

| # | Change | Rows | Seen in source | Observed on a device |
|---|---|---|---|---|
| 1 | Typed words, purchase rights and bought hints are removed from the copy sent to Unity Cloud Save | D2, D3 | yes: `CloudCopy.cs`, used by `UgsStorage`, with a test | no |
| 2 | No statistics until a one-time question is answered; no answer means off | D5, D6 | partly: default off, `UgsAnalytics.Start()` gone. Question screen not found. `Bootstrapper` and `GameContext` pass `Settings.Analytics` instead of `AnalyticsAllowed`, so a yes from an older save still counts | no |
| 3 | Settings shows a privacy policy link, a help link and a player code. Links come from the build profile (`privacyUrl`, `supportUrl`) and are hidden when missing; `release_check.py` must block a release without them | D1 | partly: build profile fields and the gate check. Settings rows not found | no |
| 4 | Deletion ticket, resumed at the next launch, with an honest partial message | section 4 | partly: `DataDeletion.cs` with tests. `GameContext.DeleteAllData` still runs the old flow, and the new `UgsStorage.DeleteAll` clears the device only | no |
| 5 | `store_sale_enabled` (default true) hides only the Buy button | - | partly: key and default. Not read by the shop yet | no |
| 6 | No live AI without an AI address in the build profile | - | partly: no live actor without an address (except through `DevConfig`). Setting row and consent sheet not checked | no |
| 7 | No microphone, no push-notifications package, no Game Center or Play Games sign-in at boot | D4, D15, D16 | no: push package still in the manifest; speech and Game Center still created at start | no |
| 8 | `accusation` carries `caseId`; new event `shop_open` with `source` | D5 | no | no |

## 4. Deletion

Each place is tried in order and kept on a ticket on the device until it succeeds. The account goes last, because the other steps need it.

| Place | Button deletes it? | Note |
|---|---|---|
| Device save and preferences | Yes, at once | The ticket itself survives until the rest is done |
| Cloud Save | Yes, now or at the next online launch | The screen must say what is still waiting |
| Unity Analytics | Request sent, now or at the next online launch | Unity's processing time not verified |
| Automatic player account | Yes, last step | |
| Leaderboard rows (D7) | **No** | The client cannot delete a row (package 2.3.4). It leaves the visible board at the daily reset. Removal on request needs the player code, and **that code is gone from Settings once the account is deleted**: show it in the deletion dialog, or tell the player to note it first. Whether the Unity dashboard can delete one player's row or archived row is **unresolved** (docs.unity.com is blocked here). Simplest: switch archiving off |
| Purchase ledger (D10) | No, by design | Said in the policy; the owner approves the period |
| Removing the app before the ticket is finished | Stops it | The rest then needs an email request |

## 5. Traffic-check procedure

Run on the **release-candidate binary**, one iPhone and one Android phone. Status: **not run**.

0. **Without a phone:** in the built bundle and app, confirm no `RECORD_AUDIO`, no microphone or speech usage text, no push or Game Center entitlement, no AI address in `build_profile.json`, and real privacy and help links.
1. Put the phone behind an intercepting proxy you control (for example mitmproxy) with its certificate trusted on the test phone. Android release builds may refuse user certificates: use a build that differs only in its network-security setting, and also log host names from the unmodified release build at the network level.
2. Fresh install. Record build number, commit, OS version and time.
3. Run each script with a new capture file: **S1** first launch, wait 60 seconds, touch nothing. **S2** say no to the statistics question, restart, play one case. **S3** say yes, play one case, then switch it off and play on. **S4** type three unusual marker sentences, close the app, and search the capture and the cloud save in the Unity dashboard for the markers. **S5** open every screen: no microphone button, no AI setting, no sign-in sheet. **S6** complete a daily case. **S7** buy, restart, restore (store sandbox). **S8** Delete my data online. **S9** Delete my data in flight mode, read the message, relaunch offline, reconnect, relaunch. **S10** reminders on.
4. For every host note: owner, path, fields, identifiers, trigger, and whether it matches a row above.
5. Pass rules:
   - no host outside Apple, Google, Unity and our Worker;
   - no analytics event or analytics session before a yes, after a no, or after switching off (S1, S2, S3);
   - no request to any AI or speech path, and the markers appear **nowhere** outside the phone;
   - the Worker receives only the fields in the commerce contract;
   - no advertising identifier anywhere;
   - after S8 and S9, reading the old player's cloud data and account in the Unity dashboard finds nothing.
6. Correct this map, `docs/store/disclosure.md`, both store forms and the privacy policy to match what was seen. **The capture wins over the code reading.** Captures hold tokens: keep them out of the repo and delete them after review.

## 6. Owner and legal decisions

- Approve the ledger retention now in code (no end date while owned, 400 days after a refund), and set it for the support mailbox and Unity Analytics.
- Whether the daily board needs its own choice before a row is published, and whether its archive is switched off.
- What Unity's "tracking" marks on Device ID and Purchase History mean for the Apple label (`docs/store/disclosure.md` section 1).
- Controller identity, processor terms with Unity and Cloudflare, hosting regions and international transfers.
- Minimum age, and what happens when a store signals a child account.
