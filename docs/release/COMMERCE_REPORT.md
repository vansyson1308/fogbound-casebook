# Commerce report

**Not used in the first release, which is free.** Everything here waits for Pack 1: `SELLING_PACK1.md`.

State on 23 December 2026. **No real or sandbox purchase has been made.** Everything marked "simulated" ran against scripted stores.

## Before and after

At baseline (`075c192`) a purchase was finished with the store first, and the pack was written to the save afterwards by the screen code. If the app was killed in between, the player had paid and the store no longer offered the order for delivery.

```mermaid
sequenceDiagram
    participant P as Player
    participant G as Game
    participant S as App Store or Google Play
    participant W as Worker
    Note over G,S: Before
    P->>G: Buy
    G->>S: Start payment
    S-->>G: Paid, waiting for delivery
    G->>W: Check receipt
    W-->>G: Valid
    G->>S: Finish order
    S-->>G: Finished
    Note over G: A crash here lost the purchase
    G->>G: Write the pack to the save
```

```mermaid
sequenceDiagram
    participant P as Player
    participant G as Game
    participant S as App Store or Google Play
    participant W as Worker
    Note over G,S: After
    P->>G: Buy
    G->>S: Start payment
    S-->>G: Paid, waiting for delivery
    G->>W: Store evidence
    W->>S: Ask about it with the owner's credentials
    S-->>W: Paid, not refunded
    W->>W: Write the ledger row
    W-->>G: Owned
    G->>G: Write the right to the save and wait for the disk
    G->>S: Finish order
    G->>P: Pack 1 opens
    Note over G,W: A crash at any step repeats the earlier steps at the next start
```

## Other faults found and closed

| Fault at baseline | Now |
|---|---|
| A player build without a server fell back to a pretend shop that always "paid" | No server address means no shop. The pretend shop exists only in the Editor and in explicit dev builds |
| Purchase checks depended on the AI client and its session | Commerce has its own endpoints and needs no AI, consent or account |
| A used receipt was refused, so a second device or a reinstall could fail | One right per store purchase; the same evidence gives the same right again |
| Refunds were never noticed | Store notices, an hourly check and a check at start and resume |
| "Restore" waited 0.5 seconds and could wrongly say nothing was found | It says so only when the store has really finished looking |
| Six products could be sold, five of them not ready | Only `pack1_lamplighter`; nothing remote can add another |
| Every failure said "Nothing was charged" | One message per outcome; the words "not charged" are gone |

## Sale matrix

**S** = simulated and passing. **R** = needs a store test on the signed build: not done on either platform.

| Scenario | S | R | Evidence |
|---|---|---|---|
| AI and microphone refused, free cases playable | yes | open | AI and microphone are not in this build; `LocalizedPathTests` (chips only) |
| No price, or no server | yes | open | `Should_ShowNoPriceAndSellNothing_When_StoreHasNoPrice`, `Should_GiveNothing_When_CommerceIsNotConfigured` |
| Cancelled | yes | open | `Should_NotUnlockOrFinalize_When_Cancelled` |
| Waiting for approval, approved later or while the app is closed | yes | open | `Should_WaitThenDeliver_...`, `Should_DeliverAtNextLaunch_When_ApprovedWhileAppClosed` |
| Two taps, repeated callbacks, 50 parallel checks | yes | open | `Should_ChargeAndGrantOnce_...`; Worker test in workerd |
| Killed during the check, before the save, after the save, before the order is finished | yes | open | four `Should_Converge_When_Killed...` and `Should_FinalizeAtNextLaunch_...` tests |
| Killed during install | by design | open | Pack 1 is inside the app; owned packs are installed again at every start |
| Network lost, server down, credentials missing | yes | open | `Should_NotGrantAndNotChargeAgain_When_ServerDown`; Worker tests |
| Reinstall and second device | yes | open | `Should_RestoreWithoutPaying_When_ReinstalledOrOnASecondDevice` |
| Store account changed, refund | yes | open | `Should_CheckTheRecordedRight_...`, `Should_TakeBackThePackButKeepProgress_When_Refunded` |
| Owner while sales are closed or the store list is empty | yes | open | `Should_KeepThePack_When_OfflineOrServerDownOrStoreListEmpty` |
| Disk full | yes | open | `Should_KeepOrderOpenAndRecover_When_DiskFull` |
| Slow restore answer | yes | open | `Should_KeepWaitingAndRestore_When_StoreAnswersAfterSeveralSeconds` |
| Store reviewer buys in the sandbox | partly | open | Production accepts sandbox purchases with `ALLOW_SANDBOX=true`. See `APPLE_UNRELEASED_APP` in `COMMERCE_SERVER.md` |

## The decisive test

Once per platform, on the exact signed build, by a person with a test account. Record build number, date, result and a redacted picture, then fill in `release_manifest.json`.

1. Install from the test track. Finish the first case.
2. Open The Shop. The price must come from the store.
3. Buy. Play c04 to its verdict.
4. Close the app, switch on flight mode, open it again. Pack 1 must still open.
5. Remove the app, install it again, tap "Restore purchases". Play on to c05.
6. The Worker ledger must hold one right for this purchase.
7. Refund the order. After the next start the pack is locked and the progress is still there.

## Not proven

- Real receipts, real store error codes and the time a refund takes to appear.
- The Worker on Cloudflare: it has never been deployed.
- The purchase screens on a phone.
