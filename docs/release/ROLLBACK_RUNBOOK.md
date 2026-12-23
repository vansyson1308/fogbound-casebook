# Rollback runbook

Status: **written from code and store documentation, not rehearsed.** Rehearse R1-R4 on staging and a test track before launch and write the date next to each heading.

**The first release is free and uses no server of ours:** R1, R2 and every line about payments apply from the version that sells Pack 1.

**The rule above all others:** whatever we stop, people who paid keep what they paid for, and "Restore purchases" keeps working.

## What can be undone

| Thing | Fast stop | True rollback | Does not come back |
|---|---|---|---|
| Worker | Redeploy the last good version | Yes | Wrong rows written to the ledger; they must be corrected |
| Remote Config | Publish the old value | Yes, but the game reads it only at start | Players in a running session |
| Content (cases, minis) | None: it ships in the app | No. Only the daily schedule can route around a broken mini | A new store version is needed |
| Sale of the pack | `store_sale_enabled` = false, then the store consoles | Yes | Payments already made: refund or fulfil |
| iOS app version | Pause a phased release (updates only), or remove from sale | **No.** Apple has no return to the old version; submit a new one | Installed copies |
| Android app version | Halt the rollout | A fully released version can also be halted, and the previous one is served to new users. **Not possible for the first release on a track**, and the first publication cannot be staged either (matrix G18) | Installed copies |
| Player saves | None | No: test migrations before release | Lost saves |

## R0. First five minutes (rehearsed: no)

1. Name one person who decides. Write the start time in UTC.
2. Is anyone paying and not getting the pack? If yes or unsure, go to R2 first, then look for the cause.
3. Record the version, platform, country, first report and what changed last (Worker, Remote Config, store).
4. Change one thing at a time and note it.

## R1. Worker is failing (rehearsed: no)

Signs: `/healthz` not ok, many `retry` answers, support mail "paid, still locked".

What players see: a new payment stays open and is tried again at the next launch. Packs already owned keep working, because the right is saved on the device and only an explicit `revoked` answer removes it. The free game does not need the Worker.

1. From `proxy/`: `npx wrangler deployments list --env production`.
2. Return to the last good version: `npx wrangler rollback <version-id> --env production`. Check the command's current help first: Cloudflare's pages could not be opened from here, and a version from before a Durable Object migration may be refused. If so, check out the last good commit and run `npm run deploy:production`.
3. Verify `/healthz` shows `commerce.ledger`, `commerce.apple` and `commerce.google` true, then one sandbox purchase and one restore on each platform.
4. **The clock:** Google refunds a purchase not acknowledged within three days. The app acknowledges only after the Worker says `owned`. An outage near 48 hours is an emergency: stop sales (R2), and tell affected buyers what will happen.

Never do these as a quick fix:

- **Do not rotate or lose `ENTITLEMENT_SECRET`.** Every ownership id is derived from it. Rotate `LEDGER_KEY` only with `LEDGER_KEY_PREVIOUS` set.
- Do not delete the Durable Object or its migration.
- Do not switch `ALLOW_SANDBOX` off while a version is in App Review.
- Do not make the Worker answer `owned` without asking the store.

## R2. Stop selling, keep ownership (rehearsed: no)

**Do not disable `pack1_lamplighter` in `proxy/src/commerce/products.ts`.** The stores would still take money, the Worker would answer `rejected`, and owners could no longer restore.

1. **Remote Config:** set `store_sale_enabled` to `false` and publish. It hides only the Buy button: "Owned", "Restore purchases" and the bought cases keep working (implemented in code, not yet observed on a device). It is read at start only, and a player who is offline keeps the default, `true`. It is the fastest step, never the only one.
2. **Apple:** App Store Connect > the app > In-App Purchases > `pack1_lamplighter` > Availability: remove it from sale. Takes effect at once; previous buyers keep access and their transactions stay available to StoreKit and the server API (https://developer.apple.com/help/app-store-connect/manage-in-app-purchases/set-availability-for-in-app-purchases). Apple asks for notice at least 31 days before a *planned* removal; explain an emergency to them.
3. **Google:** Play Console > Monetize with Play > Products > One-time products > `pack1_lamplighter` > purchase option > **Deactivate** (https://support.google.com/googleplay/android-developer/answer/16430488). An inactive option is no longer returned to the game. **Unpublishing the app does not stop the sale**: "An in-app product will be available for purchase as long as it's active, even if its app is unpublished" (https://support.google.com/googleplay/android-developer/answer/1153481). Google's pages do not say what deactivation does to people who already own the product: try it with a test product and a test buyer before launch.
4. Check with an account that has not bought, after closing and restarting the game: no Buy, no error page, Restore purchases still there.
5. Check with an account that has bought: reinstall, restore, open c04.
6. Purchases already open must still be verified and finished. Keep the Worker running.
7. Selling again: reverse steps 3, 2 and 1 in that order, then buy once in the sandbox.

## R3. Remote Config (rehearsed: no)

Every change: copy the old value into the incident note, publish, close and restart the game on two phones.

| Problem | Key | Safe value |
|---|---|---|
| Broken daily | `daily_schedule` | Put a mini known to work on that date. Do not change past dates |
| Schedule ran out (file ends 2027-01-29) | `daily_schedule` | Publish the next 90 days. Until then the game picks by date on its own |
| Stop selling | `store_sale_enabled` | `false`, together with R2 steps 2 and 3 |
| AI or cloud voice shows up. Should be impossible: the build has no AI address and no microphone | `ai_enabled`, `stt_cloud` | `false`. Set both to `false` in the dashboard **before launch**, even though the in-build default is now off |
| Unfinished pack visible | `show_art_pending` | `false` |

Remote Config is fetched only at start with a three-second limit. A player who is offline keeps the in-build default, so a switch must also be safe when it is never received.

## R4. A case or a clue is wrong (rehearsed: no)

1. Can it still be solved? Run `python tools/validate_cases.py --strings content/strings`, then play the variant by hand with suggested questions only.
2. Solvable but wrong text: fix in the next version, answer mail with macro M9.
3. A mini cannot be solved: route around it (R3).
4. A free case cannot be solved: urgent version (R5).
5. A **pack** case cannot be solved: stop sales (R2), urgent version (R5), tell buyers how to get a refund (macro M3).

## R5. Bad app version (rehearsed: no)

**Apple**
1. Update in a phased release: pause it (30 days in total). Everyone can still update by hand.
2. First version, or too serious to wait: remove the app from sale in the affected countries. Apple says this takes up to 24 hours, that existing users keep getting updates, and that they can download it again from their purchase history.
3. Submit a fixed version with a higher build number and ask for an expedited review with the facts.

**Google**
1. Staged rollout (updates only): halt it. No more users receive it; people who have it keep it.
2. Fully released: Releases > Manage rollout > Halt rollout. The previous version is served again. "You cannot halt your first release on a track", and a previous version with a policy violation cannot be used.
3. First release: remove countries or unpublish. Existing users can still use the app and get updates. Deactivate the product as well (R2 step 3). Then release a fixed bundle with a higher version code.

**Both:** the fixed version must read saves written by the bad one. Test that upgrade before release, not only a fresh install.

## R6. Data or privacy incident (rehearsed: no)

1. Stop the flow: look for a way to stop statistics in the Unity dashboard (not verified; there is no remote switch in the game); the Worker by R1; a wrong store form in the console.
2. Keep evidence; do not delete logs.
3. Write down which data, how many people, which countries, since when.
4. **Call counsel the same day.** Reporting deadlines depend on the country and can be short.
5. Correct the policy and both store forms if they were wrong.

## After every incident

Within two days write: what players saw, start and end, cause, what fixed it, what would have found it earlier, who was charged and whether everyone was made whole. Turn "found earlier" into a test.
