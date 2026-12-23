import { strict as assert } from "node:assert";
import { beforeEach, test } from "node:test";
import { forgetGoogleTokens } from "../src/commerce/google.ts";
import { notifyApple, notifyGoogle } from "../src/commerce/notify.ts";
import { reconcile } from "../src/commerce/reconcile.ts";
import { verify } from "../src/commerce/service.ts";
import { harness } from "./helpers/commerce.ts";
import { appleBody, googleBody } from "./helpers/receipts.ts";
import { createStores, googlePurchase, type AppleTx, type Stores } from "./helpers/stores.ts";

const s: Stores = await createStores();
beforeEach(() => {
  s.reset();
  forgetGoogleTokens();
});
const TOKEN = "redacted.AO-J1OxRedactedPurchaseTokenRedacted";
const addApple = (tx: AppleTx) => s.apple.production.set(tx.transactionId, tx);
const later = (ms: number) => Date.now() + ms;

test("apple: a refund notice triggers a store question; its own content decides nothing", async () => {
  addApple({ transactionId: "1" });
  const h = harness(s);
  await verify(h.c, appleBody("1"));
  // The notice claims a refund the store does not confirm.
  assert.equal(await notifyApple(h.c, await s.appleNotification({ transactionId: "1", revocationDate: 5 })), "owned");
  addApple({ transactionId: "1", revocationDate: 5, signedDate: later(1000) });
  const body = await s.appleNotification({ transactionId: "1" }, { uuid: "u-1" });
  assert.equal(await notifyApple(h.c, body), "revoked");
  s.calls.length = 0;
  assert.equal(await notifyApple(h.c, body), "duplicate");
  assert.equal(s.calls.length, 0);
  assert.equal(h.rows()[0].state, "revoked");
});

test("apple: notices arriving in the wrong order end in the store's current state", async () => {
  addApple({ transactionId: "1" });
  const h = harness(s);
  await verify(h.c, appleBody("1"));
  const refund = await s.appleNotification({ transactionId: "1", revocationDate: 5 }, { type: "REFUND" });
  const reversed = await s.appleNotification({ transactionId: "1" }, { type: "REFUND_REVERSED" });
  addApple({ transactionId: "1", signedDate: later(1000) });
  assert.equal(await notifyApple(h.c, reversed), "owned");
  addApple({ transactionId: "1", signedDate: later(2000) });
  assert.equal(await notifyApple(h.c, refund), "owned", "the late refund notice changes nothing");
});

test("apple: strangers, other apps, tests and junk cost no store call", async () => {
  const h = harness(s);
  assert.equal(await notifyApple(h.c, await s.appleNotification({ transactionId: "not-ours" })), "ignored");
  assert.equal(await notifyApple(h.c, await s.appleNotification({ transactionId: "1" }, { bundleId: "com.other" })), "ignored");
  assert.equal(await notifyApple(h.c, { signedPayload: "junk" }), "bad_request");
  assert.equal(await notifyApple(h.c, {}), "bad_request");
  assert.equal(await notifyApple(harness(s, { LEDGER_KEY: "" }).c, {}), "not_configured");
  assert.equal(s.calls.length, 0);
});

test("apple: anyone can send a notice, so it is followed only so often and leaves nothing behind when nothing changed", async () => {
  addApple({ transactionId: "1" });
  const h = harness(s);
  await verify(h.c, appleBody("1"));
  const body = await s.appleNotification({ transactionId: "1" }, { uuid: "u-2" });
  assert.equal(await notifyApple(h.c, body), "owned");
  assert.equal(await notifyApple(h.c, body), "owned", "not remembered: a refund that follows is still seen");
  s.calls.length = 0;
  h.c.mayFollowHint = async () => false;
  assert.equal(await notifyApple(h.c, body), "retry");
  assert.equal(s.calls.length, 0);
  assert.ok(Number(h.rows()[0].next_check_at) <= h.c.now(), "the sweep looks at it instead");
});

test("a notice during an outage is answered retry, not remembered, and picked up by the sweep", async () => {
  addApple({ transactionId: "1" });
  const h = harness(s);
  await verify(h.c, appleBody("1"));
  const body = await s.appleNotification({ transactionId: "1" });
  s.fault = { "apple.production": 503 };
  assert.equal(await notifyApple(h.c, body), "retry");
  assert.ok(Number(h.rows()[0].next_check_at) <= h.c.now());
  s.fault = {};
  addApple({ transactionId: "1", revocationDate: 5, signedDate: later(1000) });
  assert.equal(await notifyApple(h.c, body), "revoked", "the redelivery is processed");
});

test("google: only a genuine push for our audience and account is read", async () => {
  s.google.set(TOKEN, googlePurchase());
  const h = harness(s);
  await verify(h.c, googleBody(TOKEN));
  const body = s.googleNotification({ oneTimeProductNotification: { version: "1.0", notificationType: 1, purchaseToken: TOKEN, sku: "pack1_lamplighter" } });
  for (const o of [{ aud: "https://elsewhere" }, { email: "x@evil.example" }, { verified: false }, { iss: "https://evil.example" }, { exp: "-1h" }, { forged: true }]) {
    assert.equal(await notifyGoogle(h.c, await s.pushToken(o), body), "unauthorized", JSON.stringify(o));
  }
  for (const t of ["", "junk", "a.b.c"]) assert.equal(await notifyGoogle(h.c, t, body), "unauthorized");
  for (const GOOGLE_PUSH_AUDIENCE of ["", "REPLACE_WITH_PRODUCTION_PUSH_AUDIENCE"]) assert.equal(await notifyGoogle(harness(s, { GOOGLE_PUSH_AUDIENCE }).c, await s.pushToken(), body), "not_configured");
  assert.equal(await notifyGoogle(h.c, await s.pushToken(), body), "owned");
  assert.equal(await notifyGoogle(h.c, await s.pushToken(), body), "duplicate");
});

test("google: cancelled and voided notices revoke after the store confirms", async () => {
  const h = harness(s);
  for (const t of [TOKEN, `${TOKEN}2`]) {
    s.google.set(t, googlePurchase());
    await verify(h.c, googleBody(t));
  }
  const push = await s.pushToken();
  s.google.set(TOKEN, googlePurchase("CANCELLED"));
  assert.equal(await notifyGoogle(h.c, push, s.googleNotification({ oneTimeProductNotification: { notificationType: 2, purchaseToken: TOKEN } })), "revoked");
  const voided = () => s.googleNotification({ voidedPurchaseNotification: { purchaseToken: `${TOKEN}2`, orderId: "GPA.0", productType: 2, refundType: 1 } });
  assert.equal(await notifyGoogle(h.c, push, voided()), "owned", "claimed but not on Google's list");
  s.voided = [`${TOKEN}2`];
  assert.equal(await notifyGoogle(h.c, push, voided()), "revoked");
  assert.equal(await notifyGoogle(h.c, push, voided()), "revoked", "a second notice, no change");
});

test("google: test, foreign and malformed messages", async () => {
  const h = harness(s);
  const push = await s.pushToken();
  assert.equal(await notifyGoogle(h.c, push, s.googleNotification({ testNotification: { version: "1.0" } })), "ignored");
  assert.equal(await notifyGoogle(h.c, push, s.googleNotification({ oneTimeProductNotification: { purchaseToken: TOKEN } }, "m", "com.other")), "ignored");
  assert.equal(await notifyGoogle(h.c, push, s.googleNotification({ oneTimeProductNotification: { purchaseToken: TOKEN } })), "ignored");
  assert.equal(await notifyGoogle(h.c, push, { message: { data: "%%%", messageId: "1" } }), "bad_request");
  assert.equal(await notifyGoogle(h.c, push, null), "bad_request");
  assert.equal(s.calls.length, 0);
});

test("google: a failing key server is retried, not treated as a forged push", async () => {
  // A second host name keeps this test's key set apart from the one cached above.
  const h = harness(s, { ENV: "dev", TEST_GOOGLE_ORIGIN: "http://127.0.0.1:9" });
  h.c.fetch = async () => new Response("down", { status: 503 });
  assert.equal(await notifyGoogle(h.c, await s.pushToken(), { message: {} }), "retry");
});

test("the sweep finds refunds without notifications, within its limits, and covers every shard in 8 hours", async () => {
  const h = harness(s, { RECONCILE_MAX_CHECKS: "80" });
  for (let i = 0; i < 40; i++) {
    addApple({ transactionId: `tx${i}` });
    s.google.set(`token-number-${i}`, googlePurchase());
    await verify(h.c, appleBody(`tx${i}`));
    await verify(h.c, googleBody(`token-number-${i}`));
  }
  h.advance(8 * 86400_000);
  addApple({ transactionId: "tx7", revocationDate: 5, signedDate: later(8 * 86400_000) });
  s.voided = ["token-number-3", "token-number-9", "someone-elses-token"];
  const total = { checked: 0, revoked: 0, voided: 0, failed: 0 };
  for (let i = 0; i < 8; i++) {
    s.calls.length = 0;
    const r = await reconcile(h.c);
    assert.ok(r.checked <= 80);
    total.checked += r.checked; total.revoked += r.revoked; total.voided += r.voided; total.failed += r.failed;
    h.advance(3600_000);
  }
  assert.deepEqual(total, { checked: 78, revoked: 1, voided: 2, failed: 0 }, "every row once; voided rows need no question");
  assert.equal(h.rows().filter((r) => r.state === "revoked").length, 3);
});

test("the sweep stops asking a store that is down and keeps its rows", async () => {
  const h = harness(s);
  for (let i = 0; i < 64; i++) {
    addApple({ transactionId: `tx${i}` });
    await verify(h.c, appleBody(`tx${i}`));
  }
  h.advance(8 * 86400_000);
  s.calls.length = 0;
  s.fault = { "apple.production": 500, "google.voided": 500, "google.token": 500 };
  const r = await reconcile(h.c);
  assert.equal(r.failed, 1);
  assert.equal(s.count("apple"), 1);
  assert.equal(h.rows().filter((x) => x.state === "owned").length, 64);
  assert.deepEqual(await reconcile(harness(s, { LEDGER_KEY: "" }).c), { checked: 0, revoked: 0, failed: 0, voided: 0 });
});
