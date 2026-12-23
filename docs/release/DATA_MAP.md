# Data map - Fogbound Casebook, first release

Written on 2026-12-23 from the source code, not from a running build. Paths are relative to `UnityProject/Assets/_Fogbound/Scripts/`.
**TC** = must be confirmed by a device traffic capture (section 5). **Code** = read in source. Read the rows again against the release commit.

**This release is free and holds no store package.** D9, D10, D12 and D13 describe the version that will sell Pack 1; they must not appear in the capture of this one.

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
| D9 | *(not in this release)* Purchase evidence: product id, store transaction id, and the receipt as Unity hands it over. Google: order number, purchase token, time, signature. Apple: the signed transaction | Apple or Google through Unity IAP | Verify the purchase | **Our Worker (Cloudflare)**, which asks Apple or Google | Only when buying or restoring | Player starts it | The receipt is not stored; D10 is | n/a | `docs/release/COMMERCE_CONTRACT.md` |
| D10 | *(not in this release)* Purchase ledger: HMAC entitlement id, store, product, state, environment, times, and **the store's transaction id or purchase token in encrypted form** (`sealed`, AES-256-GCM, key held by the Worker). Notification ids | Our Worker | Restore, refunds; an hourly job asks the store again | Cloudflare Durable Object (SQLite) | Only for buyers | n/a | Owned rows: **no end date in code**. Revoked rows 400 days. Notification ids 30 days. The owner must approve these | Not removed by Delete my data. The policy says so | `proxy/src/commerce/ledger.ts`, `identity.ts` (working tree, 2026-12-23) |
| D11 | IP address | Network | Delivery and rate limiting | Unity. Cloudflare, Apple and Google only once something is sold | Unavoidable online | n/a | Our code does not log it; `invocation_logs = false`. The limiter uses an HMAC of the address that changes daily. Cloudflare's own logs not verified | n/a | `proxy/src/index.ts`, `proxy/wrangler.toml` |
| D12 | *(not in this release)* Payment details | Player | Payment | Apple or Google only. We never receive them | Only when buying | Store sheet | Store policy | Store | Unity IAP |
| D13 | *(not in this release)* **Sent by Unity IAP itself**, straight to Unity (`prd.insights.analytics.unity3d.com`). At every online sign-in: installation id, player id, analytics id, vendor id (iOS), device model, language, OS version, disk size, boot time, app version, install time. At a purchase also: product, price, store transaction id, and **the store's signed proof of purchase** | Unity package 5.4.4 | Unity's own measurement of its purchase service | Unity | **Automatic, no off switch in the package**. It also asks `services.unity.com` for its settings | **None. It passes on the player's statistics answer but does not wait for it** | Not verified | Not verified | Package source read 2026-12-23: `SessionEventEmitter.cs`, `PurchaseEventEmitter.cs`, `PlayerData.cs`. Advertising ids are read only with ads consent, which we never give. TC |
| D14 | Random install id `fogbound.playerId` | The game | Used only by the AI proxy, which is off | Device only in this release | No | n/a | Until app data is cleared | `PlayerPrefs.DeleteAll()` | TC: confirm it is not sent |
| D15 | Reminder choice and hour (local reminders, no push package) | Player | Local notifications | Device (and D2) | Optional | Asked in the game, then the OS prompt | As D2 | As D2 | `Services`, `com.unity.mobile.notifications`; no push token requested |
| D16 | Game Center or Play Games player | - | - | **Not in the first release** `[code]`: no sign-in at boot. Achievements stay inside the game | - | - | - | - | Check the built app for the entitlement |
| D17 | Shared image or text | Player | Sharing | The app the player picks | Optional | Player taps Share | n/a | n/a | `share` event records only the type |
| D18 | Engine diagnostics and hardware statistics | Unity engine | Unity's own statistics | Unity, if active | Not established | None | Not verified | Not verified | TC. `submitAnalytics: 1`, `m_EngineDiagnosticsEnabled: 1` |
| D19 | Support email | Player | Answer | Our mailbox provider | Optional | Player writes | `REPLACE_WITH_SUPPORT_RETENTION` | On request | `docs/store/support.md` |

**Approximate location:** our code asks for none, but Unity's manifests for Authentication, Cloud Save, Leaderboards, Remote Config and Analytics all list it, and Google counts a location inferred from the IP address. Declare it.
**Phone backups:** nothing in the project excludes the save file from iCloud or Google backup, so typed words can sit in the player's own backup. The policy says so. A restored backup can also bring back a deleted save.
**Not collected, as far as the code shows:** name, email inside the game, contacts, photos, precise location, advertising id (no ad SDK and no ads consent; TC).
**Not used in this release:** Anthropic, OpenAI, Deepgram and our AI endpoints. No AI address in the build profile means no live actor, setting row or consent sheet `[code]`. TC: no request may reach `/v1/turn`, `/v1/stt` or `/v1/report`. The Worker now also has `/v1/session` and `/v1/delete`, which take the player's Unity access token. If the released app calls them, our server handles the player id too: add a row here and a line in the policy.

## 2. Sentences that would be false

| Tempting sentence | Why it is false |
|---|---|
| "Nothing leaves your device" | D1, D2 (cloud copy), D7 and D8 do. True version: "the words you type stay on your device" |
| "We collect nothing without asking" | The question covers statistics (D5, D6) only. D1, D2, D7 and D8 happen without one, and D13 once the store package is back |
| "Delete my data removes everything" | D7 stays (and D10 once something is sold), and deletion may finish at a later launch |
| "Daily board entries disappear after a day" | Only from the visible board. An archive may keep them (D7) |
| "Anonymous" without explanation | Records hang on a player id, so they are pseudonymous. Google: "User data collected pseudonymously must be disclosed." Apple treats an assigned user id as "User ID" |

## 3. Code changes behind this map

`[code]` in this file means **implemented in code, not yet observed on a device**. "In source" was read again after integration on 2026-12-23. The last column is filled only from a capture or a device run. If a change is dropped, the rows, the policy and both store forms go back with it.

| # | Change | Rows | In source | Observed on a device |
|---|---|---|---|---|
| 1 | Typed words, purchase rights and bought hints are removed from the copy sent to Unity Cloud Save | D2, D3 | yes: `CloudCopy.cs`, used by `UgsStorage`, with a test | no |
| 2 | No statistics until a one-time question is answered; no answer means off, and a yes from an older save does not count | D5, D6 | yes: `TitleScreen.AskStatistics`; `Bootstrapper` and `GameContext` use `AnalyticsAllowed` | no |
| 3 | Settings shows a privacy policy link, a help link and a player code; a link without an address is hidden | D1 | yes: `SettingsScreen.AddLinks` | no |
| 4 | Deletion ticket, resumed at the next launch, with an honest partial message | section 4 | yes: `GameContext.DeleteAllData`, `ResumeDeletion`, `DataDeletion.cs` with tests | no |
| 5 | `store_sale_enabled` (default true) can stop new sales; owned packs and Restore stay | - | yes: `Shop.Selling` | no |
| 6 | No live AI without an AI address in the build profile | - | yes: no actor, setting row or consent sheet | no |
| 7 | No microphone, no push-notifications package, no Game Center or Play Games sign-in | D4, D15, D16 | yes: package removed; native plug-ins left out by `FeatureBuildSteps` | no |
| 8 | `accusation` carries `caseId`; new events `shop_open`, `offer_view`, `question_unmatched` | D5 | yes: `docs/TELEMETRY.md` | no |

## 4. Deletion

Each place is tried in order and kept on a ticket on the device until it succeeds. The account goes last, because the other steps need it.

| Place | Button deletes it? | Note |
|---|---|---|
| Device save and preferences | Yes, at once | The ticket itself survives until the rest is done |
| Cloud Save | Yes, now or at the next online launch | The screen must say what is still waiting |
| Unity Analytics | Request sent, now or at the next online launch | Unity's processing time not verified |
| Automatic player account | Yes, last step | |
| Leaderboard rows (D7) | **No** | The client cannot delete a row (package 2.3.4). It leaves the visible board at the daily reset. Removal on request needs the player code, and **that code is gone from Settings once the account is deleted**: so the closing message of the deletion shows it once more. Whether the Unity dashboard can delete one player's row or archived row is **unresolved** (docs.unity.com is blocked here). Simplest: switch archiving off |
| Purchase ledger (D10) | No, by design | Said in the policy; the owner approves the period |
| Removing the app before the ticket is finished | Stops it | The rest then needs an email request |

## 5. Traffic-check procedure

Run on the **release-candidate binary**, one iPhone and one Android phone. Status: **not run**.

0. **Without a phone:** in the built bundle and app, confirm no `RECORD_AUDIO`, no microphone or speech usage text, no push or Game Center entitlement, no AI address in `build_profile.json`, and real privacy and help links.
1. Put the phone behind an intercepting proxy you control (for example mitmproxy) with its certificate trusted on the test phone. Android release builds may refuse user certificates: use a build that differs only in its network-security setting, and also log host names from the unmodified release build at the network level.
2. Fresh install. Record build number, commit, OS version and time.
3. Run each script with a new capture file: **S1** first launch, wait 60 seconds, touch nothing. **S2** say no to the statistics question, restart, play one case. **S3** say yes, play one case, then switch it off and play on. **S4** type three unusual marker sentences, close the app, and search the capture and the cloud save in the Unity dashboard for the markers. **S5** open every screen: no microphone button, no AI setting, no sign-in sheet. **S6** complete a daily case. **S7** open "Office" and "Cases": no shop, no locked door (when selling: buy, restart, restore in the store sandbox). **S8** Delete my data online. **S9** Delete my data in flight mode, read the message, relaunch offline, reconnect, relaunch. **S10** reminders on.
4. For every host note: owner, path, fields, identifiers, trigger, and whether it matches a row above.
5. Pass rules:
   - no host outside Unity, Apple and Google; **no request to our Worker**;
   - none **of our** analytics events or sessions before a yes, after a no, or after switching off (S1, S2, S3). **No message to `prd.insights.analytics.unity3d.com`** (D13): one would mean that the store package is still inside;
   - no request to any AI or speech path, and the markers appear **nowhere** outside the phone;
   - no advertising identifier anywhere;
   - after S8 and S9, reading the old player's cloud data and account in the Unity dashboard finds nothing.
6. Correct this map, `docs/store/disclosure.md`, both store forms and the privacy policy to match what was seen. **The capture wins over the code reading.** Captures hold tokens: keep them out of the repo and delete them after review.

## 6. Owner and legal decisions

- D13 is settled for this release: the package is left out. Before the first sale, ask Unity how to switch it off for this project (their "Developer Data framework" in the dashboard), or accept it and say so.
- Before the first sale: approve the ledger retention now in code (no end date while owned, 400 days after a refund). Now: set the period for the support mailbox and Unity Analytics.
- Whether the daily board needs its own choice before a row is published, and whether its archive is switched off.
- What Unity's "tracking" marks on Device ID and Purchase History mean for the Apple label (`docs/store/disclosure.md` section 1).
- Controller identity, processor terms with Unity and Cloudflare, hosting regions and international transfers.
- Minimum age, and what happens when a store signals a child account.
