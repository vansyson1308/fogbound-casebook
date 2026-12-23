import { strict as assert } from "node:assert";
import { beforeEach, test } from "node:test";
import { forgetGoogleTokens } from "../src/commerce/google.ts";
import { status, verify } from "../src/commerce/service.ts";
import { harness } from "./helpers/commerce.ts";
import { appleBody, googleBody } from "./helpers/receipts.ts";
import { createStores, googlePurchase, PACK, type AppleTx, type Fault, type Stores } from "./helpers/stores.ts";

const s: Stores = await createStores();
beforeEach(() => {
  s.reset();
  forgetGoogleTokens();
});
const TOKEN = "redacted.AO-J1OxRedactedPurchaseTokenRedacted";
const ID = /^[A-Za-z0-9_-]{43}$/;
const addApple = (tx: AppleTx, env: "production" | "sandbox" = "production") => s.apple[env].set(tx.transactionId, tx);

// ---------------------------------------------------------------- Apple

test("apple: a paid purchase is owned, identified by the original transaction", async () => {
  addApple({ transactionId: "200", originalTransactionId: "100" });
  const { c, rows } = harness(s);
  const r = await verify(c, appleBody("200"));
  assert.equal(r.state, "owned");
  assert.equal(r.environment, "production");
  assert.match(r.entitlementId!, ID);
  assert.deepEqual(await verify(c, appleBody("100")), r, "original and restored transaction give the same entitlement");
  assert.equal(rows().length, 1);
  assert.equal(s.count("apple.sandbox"), 0);
});

test("apple: the ledger row holds no readable store identity", async () => {
  addApple({ transactionId: "2000000999999999" });
  const { c, rows } = harness(s);
  await verify(c, appleBody("2000000999999999"));
  assert.ok(!JSON.stringify(rows()).includes("2000000999999999"));
});

test("apple: falls back to the sandbox only after not-found, and only when allowed", async () => {
  addApple({ transactionId: "300" }, "sandbox");
  const r = await verify(harness(s).c, appleBody("300"));
  assert.equal(r.state, "owned");
  assert.equal(r.environment, "sandbox");
  assert.deepEqual(s.calls.map((x) => x.split(" ")[0]), ["apple.production", "apple.sandbox"]);
  s.calls.length = 0;
  const strict = await verify(harness(s, { ALLOW_SANDBOX: "false" }).c, appleBody("300"));
  assert.deepEqual([strict.state, strict.reason], ["rejected", "unknown_transaction"]);
  assert.equal(s.count("apple.sandbox"), 0);
  for (const fault of [401, 403, 429, 500, 503, "timeout", "garbage"] as Fault[]) {
    s.calls.length = 0;
    s.fault = { "apple.production": fault };
    assert.equal((await verify(harness(s).c, appleBody("300"))).state, "retry", String(fault));
    assert.equal(s.count("apple.sandbox"), 0, `no sandbox fallback after ${String(fault)}`);
  }
});

test("apple: before the first release, an opt-in lets the sandbox answer a production 401, and never rejects on it", async () => {
  addApple({ transactionId: "300" }, "sandbox");
  s.fault = { "apple.production": 401 };
  const { c } = harness(s, { APPLE_UNRELEASED_APP: "true" });
  assert.equal((await verify(c, appleBody("300"))).environment, "sandbox");
  const missing = await verify(c, appleBody("301"));
  assert.deepEqual([missing.state, missing.reason], ["retry", "not_configured"]);
  assert.equal((await verify(harness(s, { APPLE_UNRELEASED_APP: "true", ALLOW_SANDBOX: "false" }).c, appleBody("300"))).state, "retry");
});

test("apple: refunds are revoked; a reversed refund is owned again", async () => {
  const { c, advance } = harness(s);
  addApple({ transactionId: "400" });
  const id = (await verify(c, appleBody("400"))).entitlementId!;
  addApple({ transactionId: "400", revocationDate: Date.now(), signedDate: Date.now() + 1000 });
  const r = await verify(c, appleBody("400"));
  assert.deepEqual([r.state, r.entitlementId], ["revoked", id]);
  addApple({ transactionId: "400", signedDate: Date.now() + 2000 });
  advance(3600_000);
  assert.equal((await status(c, { entitlementIds: [id] }) as { items: { state: string }[] }).items[0].state, "owned");
});

test("apple: definitive refusals", async () => {
  addApple({ transactionId: "1", bundleId: "com.other.app" });
  addApple({ transactionId: "2", productId: "something_else" });
  addApple({ transactionId: "3", type: "Consumable" });
  const { c, rows } = harness(s);
  const reasons = [];
  for (const id of ["1", "2", "3", "999"]) reasons.push(await verify(c, appleBody(id)));
  assert.deepEqual(reasons.map((r) => [r.state, r.reason]), [
    ["rejected", "wrong_bundle"], ["rejected", "wrong_product"], ["rejected", "wrong_product"], ["rejected", "unknown_transaction"],
  ]);
  assert.ok(reasons.every((r) => r.entitlementId === undefined));
  assert.equal(rows().length, 0);
});

test("apple: only the documented not-found code is final", async () => {
  const { c } = harness(s);
  const cases: [number, unknown, string][] = [
    [404, { errorCode: 4040010 }, "rejected"], [404, { errorCode: 4040003 }, "retry"], [404, { errorCode: 4040004 }, "retry"], [404, {}, "retry"],
    [400, { errorCode: 4000006 }, "rejected"], [400, { errorCode: 4000002 }, "retry"], [400, { errorCode: 4000000 }, "retry"],
    [500, { errorCode: 5000001 }, "retry"], [302, {}, "retry"], [200, { signedTransactionInfo: "junk" }, "retry"], [200, {}, "retry"],
  ];
  for (const [code, body, want] of cases) {
    s.fault = { "apple.production": () => Response.json(body, { status: code }), "apple.sandbox": () => Response.json(body, { status: code }) };
    assert.equal((await verify(c, appleBody("5"))).state, want, `${code} ${JSON.stringify(body)}`);
  }
});

test("apple: family sharing is honoured; an answer this version cannot read is retried, not refused", async () => {
  addApple({ transactionId: "10", inAppOwnershipType: "FAMILY_SHARED" });
  addApple({ transactionId: "11", inAppOwnershipType: "SOMETHING_NEW" });
  addApple({ transactionId: "12", environment: "Sandbox" });
  const { c } = harness(s);
  const states = [];
  for (const id of ["10", "11", "12"]) states.push((await verify(c, appleBody(id))).state);
  assert.deepEqual(states, ["owned", "retry", "retry"]);
});

test("apple: 429 passes on Apple's Retry-After (a UNIX time in ms), bounded", async () => {
  s.fault = { "apple.production": () => new Response("{}", { status: 429, headers: { "retry-after": String(Date.now() + 90_000) } }) };
  const r = await verify(harness(s).c, appleBody("1"));
  assert.ok(r.retryAfterSec! > 80 && r.retryAfterSec! <= 90, String(r.retryAfterSec));
});

test("apple: 'not found' for a purchase already on record is retried", async () => {
  addApple({ transactionId: "500" });
  const { c } = harness(s);
  await verify(c, appleBody("500"));
  s.apple.production.clear();
  assert.equal((await verify(c, appleBody("500"))).state, "retry");
});

test("apple: the transaction id may come from the signed transaction when it is missing", async () => {
  addApple({ transactionId: "600" });
  const { signedPayload } = await s.appleNotification({ transactionId: "600" });
  const inner = (JSON.parse(atob(signedPayload.split(".")[1].replace(/-/g, "+").replace(/_/g, "/"))) as { data: { signedTransactionInfo: string } }).data.signedTransactionInfo;
  const { c } = harness(s);
  assert.equal((await verify(c, { ...appleBody(""), jws: inner })).state, "owned");
  assert.equal((await verify(c, { ...appleBody(""), jws: "junk" })).reason, "bad_request");
});

// ---------------------------------------------------------------- Google

test("google: purchased, pending, cancelled", async () => {
  const { c, rows } = harness(s);
  s.google.set(TOKEN, googlePurchase("PENDING"));
  const pending = await verify(c, googleBody(TOKEN));
  assert.deepEqual([pending.state, pending.entitlementId], ["pending", undefined]);
  assert.equal(rows().length, 0, "nothing is recorded before payment");
  s.google.set(TOKEN, googlePurchase());
  const owned = await verify(c, googleBody(TOKEN));
  assert.deepEqual([owned.state, owned.environment], ["owned", "production"]);
  s.google.set(TOKEN, googlePurchase("CANCELLED"));
  const revoked = await verify(c, googleBody(TOKEN));
  assert.deepEqual([revoked.state, revoked.entitlementId], ["revoked", owned.entitlementId]);
  assert.equal(s.count("google.token"), 1, "the OAuth token is reused");
  assert.ok(!JSON.stringify(rows()).includes(TOKEN));
});

test("google: a refund is taken from the voided list and stays final", async () => {
  const { c, advance } = harness(s);
  s.google.set(TOKEN, googlePurchase("PURCHASED", { refundable: 1 }));
  const id = (await verify(c, googleBody(TOKEN))).entitlementId!;
  assert.equal(s.count("google.voided"), 0);
  s.google.set(TOKEN, googlePurchase("PURCHASED", { refundable: 0 }));
  assert.equal((await verify(c, googleBody(TOKEN))).state, "owned", "refunded without 'revoke': the player keeps it");
  s.voided = ["other-token-1", "other-token-2", TOKEN];
  assert.equal((await verify(c, googleBody(TOKEN))).state, "revoked", "found on the second page");
  s.voided = [];
  advance(40 * 86400_000);
  assert.equal((await verify(c, googleBody(TOKEN))).state, "revoked", "no longer listed after 30 days, still revoked");
  assert.equal(((await status(c, { entitlementIds: [id] })) as { items: { state: string }[] }).items[0].state, "revoked");
});

test("google: license-test purchases are sandbox and follow ALLOW_SANDBOX", async () => {
  s.google.set(TOKEN, googlePurchase("PURCHASED", { test: true }));
  assert.equal((await verify(harness(s).c, googleBody(TOKEN))).environment, "sandbox");
  const r = await verify(harness(s, { ALLOW_SANDBOX: "false" }).c, googleBody(TOKEN));
  assert.deepEqual([r.state, r.reason], ["rejected", "sandbox_not_allowed"]);
});

test("google: definitive refusals and everything else", async () => {
  const { c } = harness(s);
  s.google.set(TOKEN, googlePurchase("PURCHASED", { product: "another_product" }));
  assert.equal((await verify(c, googleBody(TOKEN))).reason, "wrong_product");
  assert.equal((await verify(c, googleBody("unknown-token-123"))).reason, "unknown_transaction");
  const err = (code: number, ...reasons: string[]) => () => Response.json({ error: { code, errors: reasons.map((reason) => ({ reason })) } }, { status: code });
  const cases: [Fault, string, string][] = [
    [err(400, "invalid"), "rejected", "unknown_transaction"],
    [err(400, "purchaseTokenDoesNotMatchPackageName"), "rejected", "wrong_bundle"],
    [err(410, "purchaseTokenNoLongerValid"), "rejected", "unknown_transaction"],
    [err(400), "retry", "store_unavailable"], [err(400, "somethingNew"), "retry", "store_unavailable"],
    [err(404, "applicationNotFound"), "retry", "store_unavailable"], [err(404), "retry", "store_unavailable"],
    [err(401, "authError"), "retry", "not_configured"], [err(403, "permissionDenied"), "retry", "not_configured"],
    [err(403, "rateLimitExceeded"), "retry", "store_unavailable"], [429, "retry", "store_unavailable"],
    [500, "retry", "store_unavailable"], [503, "retry", "store_unavailable"], ["timeout", "retry", "store_unavailable"], ["garbage", "retry", "store_unavailable"],
    [() => Response.json(googlePurchase("PURCHASE_STATE_UNSPECIFIED")), "retry", "store_unavailable"], [() => Response.json({}), "retry", "store_unavailable"],
  ];
  for (const [fault, state, reason] of cases) {
    s.fault = { google: fault };
    const r = await verify(c, googleBody(TOKEN));
    assert.deepEqual([r.state, r.reason], [state, reason]);
  }
});

test("google: a wrong package name in our own settings never refuses a purchase", async () => {
  s.google.set(TOKEN, googlePurchase());
  assert.equal((await verify(harness(s, { GOOGLE_PACKAGE: "com.vansyson.typo" }).c, googleBody(TOKEN))).state, "retry");
});

test("google: OAuth failures are retried", async () => {
  const { c } = harness(s);
  for (const [fault, reason] of [[400, "not_configured"], [401, "not_configured"], [500, "store_unavailable"], ["timeout", "store_unavailable"], ["garbage", "store_unavailable"]] as [Fault, string][]) {
    s.fault = { "google.token": fault };
    const r = await verify(c, googleBody(TOKEN));
    assert.deepEqual([r.state, r.reason], ["retry", reason], String(fault));
  }
});

test("google: an access token refused by the API is not reused", async () => {
  s.google.set(TOKEN, googlePurchase());
  const { c } = harness(s);
  s.fault = { google: 401 };
  assert.equal((await verify(c, googleBody(TOKEN))).state, "retry");
  s.fault = {};
  assert.equal((await verify(c, googleBody(TOKEN))).state, "owned");
  assert.equal(s.count("google.token"), 2);
});

// ---------------------------------------------------------------- request and configuration

test("malformed requests and unsold products are refused without asking a store", async () => {
  const { c } = harness(s);
  const bad: [Record<string, unknown> | null, string][] = [
    [null, "bad_request"], [{}, "bad_request"], [{ ...appleBody("1"), store: "nokia" }, "bad_request"], [appleBody("../../v2/history/1"), "bad_request"],
    [{ ...googleBody(TOKEN), receipt: "{}" }, "bad_request"], [{ ...googleBody(TOKEN), receipt: "{broken" }, "bad_request"], [googleBody(".."), "bad_request"],
    [{ store: "mock", productId: PACK, transactionId: "m1", receipt: "" }, "bad_request"],
    [appleBody("1", "hints_10"), "unsupported_product"], [googleBody(TOKEN, "seasonal_xmas"), "unsupported_product"], [appleBody("1", "constructor"), "unsupported_product"],
  ];
  for (const [body, reason] of bad) {
    const r = await verify(c, body);
    assert.deepEqual([r.state, r.reason], ["rejected", reason], JSON.stringify(body));
  }
  assert.equal(s.calls.length, 0);
});

test("missing or broken credentials are retry / not_configured, never a refusal", async () => {
  addApple({ transactionId: "1" });
  s.google.set(TOKEN, googlePurchase());
  const broken: Record<string, string | undefined>[] = [
    { ENTITLEMENT_SECRET: undefined }, { ENTITLEMENT_SECRET: "short" }, { LEDGER_KEY: undefined }, { LEDGER_KEY: "bm90LTMyLWJ5dGVz" },
    { APPLE_PRIVATE_KEY: undefined, GOOGLE_SERVICE_ACCOUNT: undefined }, { APPLE_PRIVATE_KEY: "-----BEGIN PRIVATE KEY-----\nnope\n-----END PRIVATE KEY-----", GOOGLE_SERVICE_ACCOUNT: "{" },
    { APPLE_KEY_ID: "OTHER", GOOGLE_PACKAGE: "REPLACE ME" }, { APPLE_BUNDLE_ID: "com.other", GOOGLE_PACKAGE: "" },
  ];
  for (const vars of broken) {
    for (const body of [appleBody("1"), googleBody(TOKEN)]) {
      const r = await verify(harness(s, vars).c, body);
      assert.deepEqual([r.state, r.reason], ["retry", "not_configured"], `${Object.keys(vars)} ${body.store}`);
      assert.ok(r.retryAfterSec! > 0);
    }
  }
});

test("a .p8 key saved with literal \\n still works", async () => {
  addApple({ transactionId: "1" });
  assert.equal((await verify(harness(s, { APPLE_PRIVATE_KEY: s.secrets.APPLE_PRIVATE_KEY.replace(/\n/g, "\\n") }).c, appleBody("1"))).state, "owned");
});

test("the mock store exists only in dev and covers every state", async () => {
  const { c } = harness(s, { ENV: "dev" });
  const states = [];
  for (const id of ["mock_1", "mock_pending_1", "mock_revoked_1", "mock_rejected_1", "mock_retry_1"]) states.push((await verify(c, { store: "mock", productId: PACK, transactionId: id, receipt: "" })).state);
  assert.deepEqual(states, ["owned", "pending", "revoked", "rejected", "retry"]);
  for (const ENV of ["staging", "production", "", undefined, "DEV"]) assert.equal((await verify(harness(s, { ENV }).c, { store: "mock", productId: PACK, transactionId: "mock_1" })).reason, "bad_request");
});

// ---------------------------------------------------------------- status

const items = async (h: ReturnType<typeof harness>, ids: string[]) => ((await status(h.c, { entitlementIds: ids })) as { items: { state: string; productId: string; environment: string }[] }).items;

test("status: answers from the ledger while fresh, asks the store when stale, finds a refund", async () => {
  addApple({ transactionId: "700" }, "sandbox");
  const h = harness(s);
  const id = (await verify(h.c, appleBody("700"))).entitlementId!;
  s.calls.length = 0;
  assert.deepEqual(await items(h, [id]), [{ entitlementId: id, state: "owned", productId: PACK, environment: "sandbox" }]);
  assert.equal(s.calls.length, 0);
  h.advance(7 * 3600_000);
  addApple({ transactionId: "700", revocationDate: 1, signedDate: Date.now() + 7 * 3600_000 }, "sandbox");
  assert.equal((await items(h, [id]))[0].state, "revoked");
  assert.deepEqual(s.calls.map((x) => x.split(" ")[0]), ["apple.sandbox"], "asked where the purchase was recorded");
});

test("status: unknown ids, malformed requests, outage", async () => {
  s.google.set(TOKEN, googlePurchase());
  const h = harness(s);
  const id = (await verify(h.c, googleBody(TOKEN))).entitlementId!;
  assert.deepEqual((await items(h, ["A".repeat(43), "not-an-id", id])).map((i) => i.state), ["unknown", "unknown", "owned"]);
  for (const bad of [null, {}, { entitlementIds: [] }, { entitlementIds: Array(11).fill(id) }, { entitlementIds: [5] }]) assert.equal(await status(h.c, bad), null);
  h.advance(86400_000);
  s.fault = { google: 503 };
  assert.equal(((await status(h.c, { entitlementIds: [id] })) as { state: string }).state, "retry");
});

test("status: a store that stops recognising a purchase makes it unknown, not revoked", async () => {
  addApple({ transactionId: "800" });
  const h = harness(s);
  const id = (await verify(h.c, appleBody("800"))).entitlementId!;
  s.apple.production.clear();
  h.advance(86400_000);
  assert.equal((await items(h, [id]))[0].state, "unknown");
  assert.equal(h.rows()[0].state, "owned");
});

test("LEDGER_KEY can rotate; a lost key makes status unknown, never revoked", async () => {
  addApple({ transactionId: "900" });
  const h = harness(s);
  const id = (await verify(h.c, appleBody("900"))).entitlementId!;
  h.advance(86400_000);
  h.env.LEDGER_KEY_PREVIOUS = h.env.LEDGER_KEY;
  h.env.LEDGER_KEY = btoa("n".repeat(32));
  addApple({ transactionId: "900", signedDate: Date.now() + 86400_000 });
  assert.equal((await items(h, [id]))[0].state, "owned");
  h.env.LEDGER_KEY_PREVIOUS = undefined;
  h.advance(86400_000);
  addApple({ transactionId: "900", signedDate: Date.now() + 2 * 86400_000 });
  assert.equal((await items(h, [id]))[0].state, "owned", "the re-check sealed the row with the new key");
  h.env.LEDGER_KEY = btoa("x".repeat(32));
  h.advance(86400_000);
  assert.equal((await items(h, [id]))[0].state, "unknown");
});

// ---------------------------------------------------------------- concurrency and ordering

test("fifty concurrent deliveries of one purchase make one entitlement", async () => {
  s.google.set(TOKEN, googlePurchase());
  const { c, rows } = harness(s);
  const all = await Promise.all(Array.from({ length: 50 }, () => verify(c, googleBody(TOKEN))));
  assert.ok(all.every((r) => r.state === "owned"));
  assert.equal(new Set(all.map((r) => r.entitlementId)).size, 1);
  assert.equal(rows().length, 1);
});

test("a slow 'purchased' answer that lands after a refund does not undo it", async () => {
  s.google.set(TOKEN, googlePurchase());
  const { c } = harness(s);
  let release = (): void => {};
  const gate = new Promise<void>((r) => { release = r; });
  s.fault = { google: async (n) => {
    if (n > 1) return Response.json(googlePurchase("CANCELLED"));
    await gate;
    return Response.json(googlePurchase());
  } };
  const slow = verify(c, googleBody(TOKEN));
  await new Promise((r) => setTimeout(r, 20));
  assert.equal((await verify(c, googleBody(TOKEN))).state, "revoked");
  release();
  assert.equal((await slow).state, "revoked", "the caller is told the newer state");
});
