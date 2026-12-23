# Commerce contract — client ⇄ Worker (single source of truth)

**Not used in the first release, which is free.** Everything here waits for Pack 1: `SELLING_PACK1.md`.

Owner of this file: the integrator. Client code: `Fogbound.Core/Commerce`, `Fogbound.Services/Commerce`. Server code: `proxy/src/commerce/`.
Commerce is independent of AI: no `IAiActor`, no AI consent, no AI quota, no model key is involved.

## Who proves what

`/v1/commerce/*` needs **no session and no credential in the app**. The request carries store evidence (an Apple transaction
id, a Google purchase token). The Worker asks Apple or Google about that evidence with the owner's server credentials, over TLS.
Knowing a valid purchase identifier is the proof; a made-up one is refused by the store. Abuse is limited per IP and globally.

## POST /v1/commerce/verify

Request (JSON, ≤ 64 KB):

| Field | Type | Notes |
|---|---|---|
| `store` | `"apple"` or `"google"` | `"mock"` exists only when the Worker runs with `ENV=dev` |
| `productId` | string | must be a known, enabled product |
| `transactionId` | string | Unity IAP `Order.Info.TransactionID` |
| `receipt` | string | Unity unified receipt: a JSON envelope `{Store, TransactionID, Payload}`. Google's `Payload` is JSON holding `json` (with `purchaseToken`) and `signature`. Apple's is not trusted; only the transaction id is used |
| `jws` | string, optional | Apple signed transaction, used only to read a transaction id when `transactionId` is missing |

Response body (always this shape; `state` is what the client acts on):

| `state` | HTTP | Meaning | Client action |
|---|---|---|---|
| `owned` | 200 | The store confirms a paid, unrevoked purchase | grant durably, **then** finalize with the store, then install |
| `pending` | 200 | The store says payment is not complete | no grant, keep the order open, explain |
| `revoked` | 200 | Refunded, revoked or canceled | remove the entitlement, keep all progress |
| `rejected` | 200 | Definitive: wrong app, wrong product, unknown transaction, product not sold | no grant, do not retry, offer support |
| `retry` | 503 (429 when limited) | Outage, timeout, credentials not configured | bounded retry, keep the order open |

Other fields: `productId`; `entitlementId` (opaque, 43 chars base64url, HMAC of the store's original transaction identity; safe to
store on the device, useless elsewhere; present for `owned` and `revoked`); `environment` (`production` or `sandbox`, set by which store
endpoint answered, never by the client); `reason` (machine code for logs and support: `not_configured`, `store_unavailable`,
`rate_limited`, `wrong_bundle`, `wrong_product`, `unknown_transaction`, `unsupported_product`, `sandbox_not_allowed`, `bad_request`);
`retryAfterSec` with `retry`.

## POST /v1/commerce/status

Request `{ "entitlementIds": [string] }` (1–10). Response `{ "items": [{ entitlementId, state, productId, environment }] }` where `state`
is `owned`, `revoked` or `unknown`; 503 `{state:"retry"}` during an outage. Lets a device check a recorded right without keeping a receipt.
`unknown` never removes an entitlement.

## Rules

1. Order of work for a purchase: store payment → verify → **durable grant on the device** → store finalize (`ConfirmPurchase`; on Google
   this is the acknowledgement, due within 3 days) → install → available. Being killed between any two steps repeats the earlier steps safely.
2. The client (Unity IAP) is the only party that finalizes or acknowledges. The Worker never does.
3. One entitlement per (store, original transaction). Ownership belongs to the store account, not to a device: a new device presenting
   the same evidence gets `owned` again. The Worker keeps a transactional ledger (Durable Object, SQLite), not a KV replay flag.
4. Pack 1 is never consumed. Consumables are not sold in this release; the Worker answers `rejected` / `unsupported_product`.
5. Store notifications (Apple V2, Google RTDN) are hints: the Worker takes the transaction identity from them and asks the store again.
6. `sandbox` purchases are honoured by the production Worker only while `ALLOW_SANDBOX=true` (App Review and TestFlight use sandbox).
7. Logs never hold receipts, tokens, transaction ids or IP addresses. The ledger keeps the store identity encrypted, so the store can be asked again; revoked rows end after 400 days.

## Build profile

The player reads `StreamingAssets/build_profile.json`, written by the build script:
`{ "schema": 1, "channel": "dev|internal|release", "commerceUrl": "https://…", "aiUrl": "", "privacyUrl": "https://…", "supportUrl": "https://…", "version": "1.0.42", "build": 42, "commit": "<sha>", "contentHash": "<sha256>", "builtAtUtc": "…" }`.
No profile, or an unreadable one, means `release` with no commerce: the shop says it is unavailable and the free game works.
Only an explicit `dev` channel may use the mock store.
