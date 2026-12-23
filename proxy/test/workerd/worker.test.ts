/** End to end inside workerd: the bundled Worker, its Durable Objects and wrangler.toml, against fake services. */
import { strict as assert } from "node:assert";
import { resolve } from "node:path";
import { after, before, beforeEach, test } from "node:test";
import { unstable_startWorker } from "wrangler";
import type { Env } from "../../src/env.ts";
import { issue } from "../../src/session.ts";
import { appleBody, googleBody } from "../helpers/receipts.ts";
import { createStores, googlePurchase, PACK, type Stores } from "../helpers/stores.ts";
import { close, fakes, ROOT, serve, start } from "./run.ts";

const s: Stores = await createStores();
const TOKEN = "redacted.AO-J1OxRedactedPurchaseTokenRedacted";
const TX = "2000000987654321";

/** Fake Claude behind the gateway var: slow enough that concurrent calls overlap. */
const model = { calls: 0, status: 200 };
const gateway = await serve(async () => {
  model.calls++;
  await new Promise((r) => setTimeout(r, 60));
  if (model.status !== 200) return Response.json({ type: "error", error: { type: "api_error", message: "x" } }, { status: model.status });
  return Response.json({
    id: "msg", type: "message", role: "assistant", model: "claude-haiku-5-5", stop_reason: "end_turn", stop_sequence: null,
    content: [{ type: "text", text: JSON.stringify({ reply: "Home by ten.", facts: [], topicId: "none", mood: "neutral", intent: "question" }) }],
    usage: { input_tokens: 500, output_tokens: 40 },
  });
});

let stores: Awaited<ReturnType<typeof fakes>>;
let dev: Awaited<ReturnType<typeof start>>;
let production: Awaited<ReturnType<typeof start>>;

before(async () => {
  stores = await fakes(s);
  dev = await start("dev", { ...s.secrets, ...stores.vars, DEV_TOKEN: "local-dev-token", ANTHROPIC_API_KEY: "sk-fake", AI_GATEWAY_BASE: gateway.origin, DAILY_BUDGET_USD: "0.05", COMMERCE_PER_IP_10_MIN: "100" });
  // Production with everything a mistake could leak into it: fakes, developer token, model key. No store credentials.
  const { ENTITLEMENT_SECRET, LEDGER_KEY, SESSION_SECRET } = s.secrets;
  production = await start("production", { ENTITLEMENT_SECRET, LEDGER_KEY, SESSION_SECRET, ...stores.vars, DEV_TOKEN: "local-dev-token", ANTHROPIC_API_KEY: "sk-fake", DEEPGRAM_API_KEY: "fake", AI_GATEWAY_BASE: gateway.origin });
});
after(async () => {
  await dev.worker.dispose();
  await production.worker.dispose();
  stores.close();
  close(gateway.server);
});
beforeEach(() => s.reset());

const COMMERCE = "/v1/commerce";
const statusOf = async (id: string) => ((await dev.call(`${COMMERCE}/status`, { entitlementIds: [id] })).body.items as { state: string }[])[0].state;
const session = async (token: string) => {
  const r = await dev.call("/v1/session", { deviceId: "d" }, { authorization: `Bearer ${token}` });
  return { authorization: `Bearer ${String(r.body.token)}` };
};
const askBody = (line: string) => ({ sessionId: "s1", caseId: "c01", variant: "A", suspectId: "crane", lang: "en", name: "Silas Crane", age: 54, role: "pawnbroker", coverStory: "Home by ten.", revealable: [], topics: [], history: [], line, fallbackLines: ["I'll not answer that."] });

test("workerd: fifty concurrent verifications of one purchase give one entitlement, readable by id alone", async () => {
  s.google.set(TOKEN, googlePurchase());
  const all = await Promise.all(Array.from({ length: 50 }, () => dev.call(`${COMMERCE}/verify`, googleBody(TOKEN))));
  assert.ok(all.every((r) => r.status === 200 && r.body.state === "owned"));
  assert.equal(new Set(all.map((r) => r.body.entitlementId)).size, 1);
  const id = String(all[0].body.entitlementId);
  assert.deepEqual((await dev.call(`${COMMERCE}/status`, { entitlementIds: [id, "A".repeat(43)] })).body, {
    items: [{ entitlementId: id, state: "owned", productId: PACK, environment: "production" }, { entitlementId: "A".repeat(43), state: "unknown", productId: "", environment: "" }],
  });
});

test("workerd: apple purchase, refund notice, revoked; an outage is 503 with Retry-After", async () => {
  s.apple.sandbox.set(TX, { transactionId: TX });
  const r = await dev.call(`${COMMERCE}/verify`, appleBody(TX), { "cf-connecting-ip": "198.51.100.2" });
  assert.deepEqual([r.status, r.body.state, r.body.environment], [200, "owned", "sandbox"]);
  s.apple.sandbox.set(TX, { transactionId: TX, revocationDate: Date.now(), signedDate: Date.now() + 5000 });
  const notice = await s.appleNotification({ transactionId: TX }, { environment: "Sandbox" });
  assert.deepEqual((await dev.call(`${COMMERCE}/notify/apple`, notice)).body, { result: "revoked" });
  assert.deepEqual((await dev.call(`${COMMERCE}/notify/apple`, notice)).body, { result: "duplicate" });
  assert.equal(await statusOf(String(r.body.entitlementId)), "revoked");

  s.fault = { "apple.production": 503 };
  const down = await dev.call(`${COMMERCE}/verify`, appleBody("1"), { "cf-connecting-ip": "198.51.100.2" });
  assert.deepEqual([down.status, down.body.state, down.body.reason, down.headers.get("retry-after")], [503, "retry", "store_unavailable", "3"]);
});

test("workerd: google push needs a genuine OIDC token; the cron sweep runs", async () => {
  s.google.set(`${TOKEN}-push`, googlePurchase());
  const id = String((await dev.call(`${COMMERCE}/verify`, googleBody(`${TOKEN}-push`))).body.entitlementId);
  s.google.set(`${TOKEN}-push`, googlePurchase("CANCELLED"));
  const body = s.googleNotification({ oneTimeProductNotification: { notificationType: 2, purchaseToken: `${TOKEN}-push` } });
  assert.equal((await dev.call(`${COMMERCE}/notify/google`, body)).status, 401);
  assert.equal((await dev.call(`${COMMERCE}/notify/google`, body, { authorization: `Bearer ${await s.pushToken({ forged: true })}` })).status, 401);
  assert.equal(await statusOf(id), "owned");
  assert.deepEqual((await dev.call(`${COMMERCE}/notify/google`, body, { authorization: `Bearer ${await s.pushToken()}` })).body, { result: "revoked" });
  assert.equal(await statusOf(id), "revoked");

  s.google.set(`${TOKEN}-cron`, googlePurchase());
  const other = String((await dev.call(`${COMMERCE}/verify`, googleBody(`${TOKEN}-cron`))).body.entitlementId);
  s.voided = [`${TOKEN}-cron`];
  const cron = await dev.worker.fetch("http://worker/cdn-cgi/handler/scheduled?cron=17+*+*+*+*");
  assert.deepEqual([cron.status, await cron.text()], [200, "ok"]);
  assert.equal(await statusOf(other), "revoked");
});

test("workerd: refusals are 200, malformed status is 400, the old path is gone", async () => {
  assert.deepEqual(await dev.call(`${COMMERCE}/verify`, { junk: 1 }).then((r) => [r.status, r.body.state, r.body.reason]), [200, "rejected", "bad_request"]);
  assert.deepEqual(await dev.call(`${COMMERCE}/verify`, { ...appleBody("1"), receipt: "x".repeat(70_000) }).then((r) => [r.status, r.body.reason]), [200, "bad_request"]);
  assert.equal((await dev.call(`${COMMERCE}/status`, { entitlementIds: [] })).status, 400);
  assert.equal((await dev.call("/v1/iap/verify", appleBody("1"))).status, 410);
  assert.equal((await dev.call(`${COMMERCE}/other`, {})).status, 404);
});

test("workerd: one address is limited to its quota with 429, others are not", async () => {
  const from = (ip: string) => dev.call(`${COMMERCE}/verify`, { junk: 1 }, { "cf-connecting-ip": ip });
  const all = await Promise.all(Array.from({ length: 110 }, () => from("203.0.113.9")));
  assert.equal(all.filter((r) => r.status === 200).length, 100);
  const refused = all.find((r) => r.status === 429)!;
  assert.deepEqual([refused.body.state, refused.body.reason], ["retry", "rate_limited"]);
  assert.ok(Number(refused.headers.get("retry-after")) > 0);
  assert.equal((await from("203.0.113.10")).status, 200);
});

test("workerd: junk from many addresses does not use up everyone's quota; reports are limited", async () => {
  const small = await start("dev", { ...s.secrets, ...stores.vars, COMMERCE_GLOBAL_10_MIN: "2" });
  try {
    const from = (i: number, body: unknown) => small.call(`${COMMERCE}/verify`, body, { "cf-connecting-ip": `198.51.100.${i}` });
    for (let i = 0; i < 5; i++) assert.equal((await from(i, { junk: 1 })).status, 200);
    s.apple.production.set("88", { transactionId: "88" });
    assert.equal((await from(10, appleBody("88"))).body.state, "owned");
    assert.equal((await from(11, appleBody("88"))).body.state, "owned");
    assert.deepEqual([(await from(12, appleBody("88"))).status, (await from(13, { junk: 1 })).status], [429, 200]);
  } finally {
    await small.worker.dispose();
  }
  const player = { ...(await session(await s.unityToken({ sub: "flooder" }))), "cf-connecting-ip": "198.51.100.40" };
  const reports = await Promise.all(Array.from({ length: 65 }, () => dev.call("/v1/report", { reason: "x", reply: "y" }, player)));
  assert.equal(reports.filter((r) => r.status === 200).length, 60);
  assert.equal(reports.filter((r) => r.status === 429).length, 5);
});

test("workerd: concurrent turns cannot pass the daily budget; commerce does not touch it", async () => {
  model.calls = 0;
  const players = await Promise.all(Array.from({ length: 4 }, async (_, i) => session(await s.unityToken({ sub: `p${i}` }))));
  const all = await Promise.all(Array.from({ length: 80 }, (_, i) => dev.call("/v1/turn", askBody(`Question number ${i}?`), players[i % 4])));
  const answered = all.filter((r) => r.body.source === "model").length;
  const refused = all.filter((r) => r.body.reason === "budget").length;
  assert.equal(answered + refused, 80);
  assert.equal(model.calls, answered);
  // Every admitted call held a worst-case reservation, so 80 overlapping calls could not all pass under $0.05.
  assert.ok(answered > 0 && refused > 0, `${answered} answered, ${refused} refused`);
  s.apple.production.set("77", { transactionId: "77" });
  assert.equal((await dev.call(`${COMMERCE}/verify`, appleBody("77"), { "cf-connecting-ip": "198.51.100.3" })).body.state, "owned");
  // Settling released the difference between worst case and real cost.
  assert.equal((await dev.call("/v1/turn", askBody("And now?"), await session(await s.unityToken({ sub: "p9" })))).body.source, "model");
});

test("workerd: report and delete with a player session; sessions need a valid token", async () => {
  const me = await session(await s.unityToken({ sub: "reporter" }));
  assert.deepEqual((await dev.call("/v1/report", { reason: "player_report", reply: "x" }, me)).body, { ok: true });
  assert.deepEqual((await dev.call("/v1/delete", {}, me)).body, { ok: true, removed: 1, failed: 0 });
  assert.deepEqual((await dev.call("/v1/delete", {}, me)).body, { ok: true, removed: 0, failed: 0 });
  assert.equal((await dev.call("/v1/delete", {})).status, 401);
  assert.equal((await dev.call("/v1/session", {}, { authorization: `Bearer ${await s.unityToken({ forged: true })}` })).status, 401);
  assert.equal((await dev.call("/v1/session", {}, { authorization: "Bearer local-dev-token" })).status, 200);
});

test("workerd: production ignores fakes and developer tokens, keeps AI off, and still serves report and delete", async () => {
  model.calls = 0;
  const health = (await production.call("/healthz")).body;
  assert.deepEqual([health.env, health.ai], ["production", false]);
  s.apple.production.set("1", { transactionId: "1" });
  assert.deepEqual(await production.call(`${COMMERCE}/verify`, appleBody("1")).then((r) => [r.status, r.body.state, r.body.reason]), [503, "retry", "not_configured"]);
  assert.deepEqual(await production.call(`${COMMERCE}/verify`, { store: "mock", productId: PACK, transactionId: "mock_1" }).then((r) => r.body.reason), "bad_request");
  assert.equal((await production.call(`${COMMERCE}/notify/google`, {})).status, 503);
  assert.equal(s.calls.length, 0, "no fake was contacted");
  for (const h of [{}, { authorization: "Bearer local-dev-token" }]) assert.notEqual((await production.call("/v1/session", { deviceId: "d" }, h as Record<string, string>)).status, 200);
  assert.equal((await production.call("/v1/turn", askBody("x"), { authorization: "Bearer local-dev-token" })).status, 401);

  const me = { authorization: `Bearer ${(await issue(s.secrets as unknown as Env, "player-hash", Date.now())).token}` };
  assert.equal((await production.call("/v1/turn", askBody("Where were you?"), me)).body.reason, "disabled");
  assert.equal((await production.call("/v1/stt", "audio", me)).status, 503);
  assert.equal(model.calls, 0);
  assert.deepEqual((await production.call("/v1/report", { reply: "x" }, me)).body, { ok: true });
  assert.deepEqual((await production.call("/v1/delete", {}, me)).body, { ok: true, removed: 1, failed: 0 });
});

test("workerd: the logs of everything above hold no identifier, token or address", async () => {
  await new Promise((r) => setTimeout(r, 100));
  const logs = [...dev.logs, ...production.logs].join("\n");
  assert.match(logs, /commerce_verify google owned/);
  for (const secret of [TOKEN, TX, "198.51.100", "203.0.113", "GPA.", "Question number", "local-dev-token", "Bearer", "eyJ"]) assert.ok(!logs.includes(secret), secret);
  assert.ok(!/unhandled/.test(logs), logs);
});

test("workerd: a rate-limit object empties its storage after the window", async () => {
  const w = await unstable_startWorker({
    name: "limiter-test",
    entrypoint: resolve(ROOT, "test/workerd/limiter-worker.ts"),
    compatibilityDate: "2026-09-01",
    compatibilityFlags: ["nodejs_compat"],
    envFiles: [],
    bindings: { LIMIT: { type: "durable_object_namespace", class_name: "Limiter" } },
    migrations: [{ tag: "v1", new_sqlite_classes: ["Limiter"] }],
    dev: { persist: false, inspector: false, watch: false, logLevel: "none", server: { port: 0 } },
  });
  try {
    const get = async (p: string) => (await w.fetch(`http://w${p}`)).json() as Promise<unknown>;
    const hits = [];
    for (let i = 0; i < 3; i++) hits.push(((await get("/count?ms=600")) as { ok: boolean }).ok);
    assert.deepEqual(hits, [true, true, false]);
    assert.equal(await get("/stored"), 2);
    let left: unknown = 2;
    for (let i = 0; i < 40 && left !== 0; i++) {
      await new Promise((r) => setTimeout(r, 100));
      left = await get("/stored");
    }
    assert.equal(left, 0);
  } finally {
    await w.dispose();
  }
});
