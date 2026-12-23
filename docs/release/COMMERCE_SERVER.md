# Commerce server (Cloudflare Worker)

**Not used in the first release, which is free.** Everything here waits for Pack 1: `SELLING_PACK1.md`.

Code: `proxy/`. Contract with the client: `docs/release/COMMERCE_CONTRACT.md`. Written 2026-12-23. **Nothing here has been deployed and no real store has been contacted.**

## How it works

| Part | What it does | File |
|---|---|---|
| Verify | Asks Apple or Google about the evidence, writes the ledger, answers one of the contract's five states | `src/commerce/service.ts`, `apple.ts`, `google.ts` |
| Ledger | Durable Object with SQLite, 64 shards. One row per (store, original transaction) | `src/commerce/ledger.ts`, `src/do.ts` |
| Status | Finds a row from the entitlement id alone. Asks the store again if an `owned` row is over 6 hours old or a `revoked` one over 5 minutes | `src/commerce/service.ts` |
| Notifications | Apple V2 and Google RTDN tell us which purchase to ask about, nothing more | `src/commerce/notify.ts` |
| Sweep | Hourly cron, bounded: finds refunds that notifications missed | `src/commerce/reconcile.ts` |
| Session, AI | Separate from commerce. AI is off in staging and production | `src/session.ts`, `src/ai.ts` |

- **Apple:** Get Transaction Info, production first; the sandbox only after error 4040010 and with `ALLOW_SANDBOX=true`. Apple's Node library fails to start in workerd (its `jsrsasign` dependency uses random numbers at load), so the Worker uses `jose` and the REST API. The signed transaction is trusted because it arrives over TLS from Apple; its certificate chain is not checked again.
- **Google:** `purchases.productsv2.getproductpurchasev2`. A refund of a completed purchase is confirmed on the voided purchases list, because a refund made without "revoke" leaves the player the product. The Worker never acknowledges or consumes.
- **Shards:** the entitlement id is an HMAC, so its first character picks one of 64 shards evenly. No index is needed, and random ids create no storage.
- **Why the store identity is kept:** asking the store again needs the original transaction id or the purchase token. It is stored encrypted (JWE, A256GCM) with a key that lives only in the Worker's secrets.
- **Order:** the store's newest statement wins, not the order of arrival. A purchase on Google's voided list stays revoked.

## Failure table

| Situation | Answer |
|---|---|
| Timeout, 5xx, 429, unreadable or unfamiliar store answer | `retry` / `store_unavailable` |
| Missing or bad credentials, store says 401 or 403 | `retry` / `not_configured` |
| Our own Google package name is wrong (`applicationNotFound`) | `retry` |
| Store does not know a purchase we have on record | verify: `retry`; status: `unknown`. The row is kept |
| Store does not know it and neither do we | `rejected` / `unknown_transaction` |
| Wrong app, wrong product, not a non-consumable, product not sold | `rejected` |
| Ledger or limiter unavailable | `retry`; nothing is granted without a ledger row |
| Too many requests | 429 `retry` / `rate_limited`: 60 per address (600 per IPv6 /48) and 6000 in total per 10 minutes. Junk counts only against its own address. A flood of well-formed requests from many addresses can still use up the total: purchases then wait. If that lasts, it costs sales, because Google refunds a purchase that is not acknowledged within 3 days. See "Flood protection" |
| Many Apple notices about one purchase | At most 3 store questions a minute, then 503 and the hourly sweep looks at it. The notices are not authenticated |
| `LEDGER_KEY` lost | status: `unknown`; a new verify repairs the row |
| `ENTITLEMENT_SECRET` lost | Old ids read `unknown`; players keep what is on the device and get new ids on restore |

## Retention

| Data | Kept |
|---|---|
| Ledger row: id, store, product, environment, state, times, encrypted store identity. No account, device, address, price or order number | While owned, so a restore can be answered. 400 days after a revocation |
| Notification ids (hashed) | 30 days |
| Rate-limit counters, keyed by a hash of address and day | Until the window ends (10 minutes; 1 hour for AI calls) |
| AI turn logs / reported replies, under a hash of the player id | 30 / 90 days, or until `/v1/delete` |

`/v1/delete` answers 200 only when everything found was removed, otherwise 503 with counts; calling it again is safe. Workers KV can take about a minute to list a new record, so a reply logged in that last minute may survive until its 30 days end. The purchase ledger is not linked to a player and is not part of this deletion. Invocation logs are off because they would record addresses.

## Secrets

Set per environment with `npx wrangler secret put <NAME> --env staging|production`. Staging and production must not share values.

| Name | What |
|---|---|
| `ENTITLEMENT_SECRET` | `openssl rand -hex 32`. Keep a backup. **Never rotate it** |
| `LEDGER_KEY` | `openssl rand -base64 32`. To rotate: move the old value to `LEDGER_KEY_PREVIOUS` for 70 days while the sweep re-encrypts, then remove it. The sweep checks at most 40 rows an hour (about 960 a day, 67,000 in 70 days). With more purchases than about 57,000, raise `RECONCILE_MAX_CHECKS` first or keep the old key longer: a row sealed with a removed key reads `unknown` until its owner restores |
| `APPLE_ISSUER_ID`, `APPLE_KEY_ID`, `APPLE_PRIVATE_KEY` | App Store Connect, Users and Access, in-app purchase key; the `.p8` text |
| `GOOGLE_SERVICE_ACCOUNT` | JSON key of a service account with the "View financial data" permission in Play Console |
| `GOOGLE_PUSH_SERVICE_ACCOUNT` | E-mail of the account that signs the Pub/Sub push |
| `SESSION_SECRET`, `ADMIN_TOKEN` | `openssl rand -hex 32` each. Only for sessions, reports and the review export |
| `ANTHROPIC_API_KEY`, `OPENAI_API_KEY`, `DEEPGRAM_API_KEY` | Only if AI is ever switched on |

## Flood protection

The limits above run inside the Worker, so every request still reaches it. Before the first release add one rate-limiting rule in the Cloudflare dashboard (Security, WAF) on the Worker's own domain: path starts with `/v1/commerce/verify` or `/v1/commerce/status`, more than 100 requests in 10 seconds from one address, block for 10 seconds. A `workers.dev` address cannot have such rules; it needs a custom domain. Watch for `rate_limited` answers in the logs and raise `COMMERCE_GLOBAL_10_MIN` when real traffic comes near it.

## Sandbox purchases in production

`ALLOW_SANDBOX="true"` is needed because App Review buys in Apple's sandbox against the production Worker. The same switch accepts every TestFlight tester's free purchase. Such a right is recorded as `sandbox` and lasts. It opens Pack 1 in the public version too when the tester restores with the same sandbox account. That is acceptable for a small group of invited testers and is why a public TestFlight link is not advised. To end it, set the switch to `"false"` once no version is in review; rights already on a device stay.

## Deploy (owner)

1. In `proxy/`: `npm ci`, `npm run typecheck`, `npm test`.
2. `npx wrangler login`, then `npx wrangler kv namespace create KV --env staging`, and again for production. Put the two ids in `wrangler.toml`.
3. Set the commerce secrets for staging, then `npm run deploy:staging`. A command without an environment is refused.
4. Open `/healthz`: `commerce.ledger`, `.apple` and `.google` must all be `true`. This shows that values are present, not that they are right.
5. App Store Connect: set the V2 notification URLs. Production: `https://<production worker>/v1/commerce/notify/apple`. Sandbox: the same path on staging.
6. Google: create a Pub/Sub topic and give `google-play-developer-notifications@system.gserviceaccount.com` the Pub/Sub Publisher role. Add a push subscription to `/v1/commerce/notify/google` with authentication on. Put its audience in `GOOGLE_PUSH_AUDIENCE`. In Play Console choose "Subscriptions, voided purchases, and all one-time products", then send a test notification.
7. Buy, restore and refund once per platform against staging, then repeat steps 3 to 6 for production.

### First release: a decision before App Review

Developers report on Apple's forum that the production API answers **401 until the app's first release**. App Review buys in the sandbox, so with the strict rule above its purchase would stay at `retry` and the review could fail. Apple's documentation does not confirm or deny this.

`APPLE_UNRELEASED_APP="true"` handles it: a production 401 may then be answered by the sandbox, and only by a purchase that Apple's sandbox confirms. It is `false` everywhere. Test one TestFlight purchase first. If it returns `not_configured` while the credentials work in the sandbox, set it to `true` for the review, and back to `false` after release.

## Before switching AI on

- Set `UNITY_PROJECT_ID`. Then check one real Unity access token: the Worker expects `iss` = `https://player-auth.services.api.unity.com`, `aud` containing `upid:<project id>`, and an RS256 or ES256 signature. **These values are not confirmed**, because Unity's documentation site was unreachable. `UNITY_ISSUER`, `UNITY_AUDIENCE` and `UNITY_JWKS_URL` override them.
- Set `AI_ENABLED="true"`. Each call reserves its worst-case cost first, so calls in parallel cannot pass `DAILY_BUDGET_USD`. The prices in the code are estimates; also set a spending limit with each provider.

## Verified and simulated

| Claim | Evidence |
|---|---|
| State mapping, error classes, ordering, retention | Unit tests with fake stores that check our JWTs, and real SQL (`node:sqlite`) |
| 50 parallel verifications give one entitlement; 80 parallel AI calls stay under budget; limits, notifications, cron, log contents | Tests in the real workerd runtime with `wrangler.toml`, against local fakes |
| Production ignores fake stores, developer tokens and the mock store, and keeps AI off | Same, started with `--env production` settings |
| Apple endpoints, error codes and fields | Apple's documentation, 2026-12-23 |
| Google method, states and fields | Google's discovery document, revision 20261216, and Android developer guides |
| **Not proven:** real credentials, real receipts | Test receipts are reconstructed from documentation, not captured from a device |
| **Not proven:** Google error reasons (`purchaseTokenNotFound` and others) | Not found in a reachable official page. Anything unrecognised is `retry` |
| **Not proven:** how fast a refund shows up in each store API | Needs one real refund per platform |
