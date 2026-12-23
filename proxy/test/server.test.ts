import { strict as assert } from "node:assert";
import { resolve } from "node:path";
import { beforeEach, test } from "node:test";
import { unstable_readConfig } from "wrangler";
import { sttWorstCaseMinutes, worstCaseUsd } from "../src/ai.ts";
import { LedgerCore, REVOKED_RETENTION_MS, type RecordInput } from "../src/commerce/ledger.ts";
import { origins, type Env } from "../src/env.ts";
import { ipBucket, readCapped, sameSecret } from "../src/http.ts";
import { countHit, slideHit } from "../src/limiter.ts";
import { deletePlayerData, listReports, putLog, putReport, type KvLike } from "../src/records.ts";
import { authenticate, identify, issue } from "../src/session.ts";
import { SpendCore } from "../src/spend.ts";
import { buildSystem, sanitizeAsk } from "../src/turn.ts";
import { sqlite } from "./helpers/commerce.ts";
import { createStores, type Stores } from "./helpers/stores.ts";

const DAY = 86400_000;

// ---------------------------------------------------------------- ledger SQL

const row = (o: Partial<RecordInput> = {}): RecordInput => ({ id: "a", store: "google", productId: "p", environment: "production", state: "owned", sealed: "x", observedAt: 100, now: 100, ...o });

test("ledger: one row per entitlement; older statements lose; ties go to the revocation", () => {
  const l = new LedgerCore(sqlite());
  assert.equal(l.record(row()).created, true);
  assert.equal(l.record(row()).created, false);
  assert.equal(l.record(row({ state: "revoked", observedAt: 200 })).state, "revoked");
  assert.equal(l.record(row({ observedAt: 150 })).state, "revoked");
  assert.equal(l.record(row({ observedAt: 200 })).state, "revoked");
  assert.equal(l.record(row({ observedAt: 201 })).state, "owned");
  assert.equal(l.markVoided(["a", "missing"], 300), 1);
  assert.equal(l.markVoided(["a"], 300), 0);
  assert.equal(l.record(row({ observedAt: 999 })).state, "revoked", "voided is final");
});

test("ledger: retention", () => {
  const l = new LedgerCore(sqlite());
  l.record(row({ id: "kept" }));
  l.record(row({ id: "gone", state: "revoked" }));
  l.addEvent("e", 100);
  l.record(row({ id: "gone", state: "revoked", observedAt: 300 * DAY, now: 300 * DAY }));
  l.purge(REVOKED_RETENTION_MS + 101);
  assert.deepEqual([l.get(["kept"]).length, l.get(["gone"]).length, l.hasEvent("e")], [1, 0, false]);
});

// ---------------------------------------------------------------- limits and spend

test("limits: fixed window and sliding window", () => {
  let w = countHit(undefined, 2, 1000, 0);
  w = countHit(w.next, 2, 1000, 10);
  assert.equal(w.hit.ok, true);
  assert.deepEqual(countHit(w.next, 2, 1000, 500).hit, { ok: false, retryAfterSec: 1 });
  assert.equal(countHit(w.next, 2, 1000, 1000).hit.ok, true);
  assert.equal(slideHit([0, 1], 2, 5, 60_000).ok, false);
  assert.equal(slideHit([0, 1], 2, 5, 13 * 60_000).ok, true);
  assert.deepEqual(slideHit([0, 1], 2, 5, 3600_001).next, [3600_001]);
  assert.equal(slideHit([], 0, 0, 0).ok, false, "a missing limit means no calls");
});

test("addresses are limited per IPv4 or per IPv6 /64", () => {
  assert.equal(ipBucket("203.0.113.7"), "203.0.113.7");
  assert.equal(ipBucket("2001:0db8:0:1:aaaa::1"), ipBucket("2001:db8:0:1:bbbb:cccc:dddd:eeee"));
  assert.notEqual(ipBucket("2001:db8:0:1::1"), ipBucket("2001:db8:0:2::1"));
  assert.equal(ipBucket("2001:db8::1"), "2001:db8:0:0");
  assert.equal(ipBucket("2001:db8:7:1::1", 3), ipBucket("2001:db8:7:ffff::9", 3));
  assert.equal(ipBucket("203.0.113.7", 3), "203.0.113.7");
  assert.equal(ipBucket(null), "none");
});

test("spend: reservations cannot pass the ceiling, settle once, and stay charged when never settled", () => {
  const b = new SpendCore(sqlite());
  const got = Array.from({ length: 100 }, (_, i) => b.reserve(`r${i}`, "2026-12-23", 0.3, 1)).filter(Boolean).length;
  assert.equal(got, 3);
  b.settle("r0", 0.05);
  b.settle("r0", 0);
  assert.equal(b.spentUsd("2026-12-23"), 0.65);
  assert.equal(b.reserve("x", "2026-12-23", 0.3, 1), true);
  assert.equal(b.reserve("y", "2026-12-24", 0.9, 1), true, "a new day starts at zero");
  assert.equal(b.reserve("z", "2026-12-24", 0.01, NaN), false);
  assert.equal(b.reserve("z", "2026-12-24", NaN, 1), false);
});

test("spend: the worst case covers every billed attempt", () => {
  const a = sanitizeAsk({ suspectId: "x", line: "Ở đâu?", revealable: [], coverStory: "c".repeat(1200) })!;
  const one = worstCaseUsd(a, buildSystem(a), 1024, false);
  assert.ok(one > 2 * 1024 * 0.5e-6);
  assert.ok(worstCaseUsd(a, buildSystem(a), 1024, true) > one);
  assert.equal(sttWorstCaseMinutes(960_000, "audio/wav"), 0.5);
  assert.ok(sttWorstCaseMinutes(960_000, "audio/webm") >= 16);
});

// ---------------------------------------------------------------- session

const s: Stores = await createStores();
let env: Env;
beforeEach(() => {
  s.reset();
  // An address of its own per test keeps the module-level key cache out of the outage test.
  env = { ...s.secrets, ENV: "production", UNITY_JWKS_URL: `https://player-auth.services.api.unity.com/${crypto.randomUUID()}` } as unknown as Env;
});
const who = (token: string, e: Partial<Env> = {}, deviceId: unknown = "d1") => identify({ ...env, ...e } as Env, token, deviceId, s.fetch, Date.now());

test("session: a Unity player token is exchanged for a session bound to the player, not the device", async () => {
  const a = await who(await s.unityToken());
  const b = await who(await s.unityToken(), {}, "another-device");
  assert.ok("player" in a);
  assert.deepEqual(a, b);
  assert.notDeepEqual(a, await who(await s.unityToken({ sub: "player-2" })));
  assert.ok(!JSON.stringify(a).includes("player-1"));
  const { token, expiresAt } = await issue(env, a.player, Date.now());
  assert.equal(await authenticate(env, token, Date.now()), a.player);
  assert.equal(await authenticate(env, token, expiresAt + 1000), null);
  assert.equal(await authenticate(env, `${token}x`, Date.now()), null);
  assert.equal(await authenticate({ ...env, SESSION_SECRET: "another-secret-another-secret-another" } as Env, token, Date.now()), null);
});

test("session: wrong issuer, project, expiry or signature is refused", async () => {
  const other = "99999999-2222-3333-4444-555555555555";
  for (const o of [{ iss: "https://evil.example" }, { aud: [`upid:${other}`] }, { project: other }, { exp: "-1m" }, { forged: true }]) {
    assert.deepEqual(await who(await s.unityToken(o)), { error: "player_token_invalid", status: 401 }, JSON.stringify(o));
  }
  assert.deepEqual(await who("junk"), { error: "player_token_invalid", status: 401 });
  assert.deepEqual(await who(""), { error: "player_token_required", status: 401 });
  assert.deepEqual(await who(await s.unityToken(), { UNITY_ENVIRONMENT: "development" }), { error: "player_token_invalid", status: 401 });
  assert.ok("player" in (await who(await s.unityToken({ aud: ["custom"] }), { UNITY_AUDIENCE: "custom" })));
});

test("session: our own configuration or Unity's outage is 503, not a refused player", async () => {
  assert.deepEqual(await who(await s.unityToken(), { UNITY_PROJECT_ID: "" }), { error: "not_configured", status: 503 });
  assert.deepEqual(await who(await s.unityToken(), { SESSION_SECRET: "short" }), { error: "not_configured", status: 503 });
  s.fault = { unity: 500 };
  assert.deepEqual(await who(await s.unityToken()), { error: "unavailable", status: 503 });
});

test("session: the developer token opens nothing outside dev", async () => {
  const DEV_TOKEN = "local-dev-token";
  for (const ENV of ["staging", "production", "", undefined]) assert.equal(((await who(DEV_TOKEN, { ENV, DEV_TOKEN })) as { status: number }).status, 401);
  assert.ok("player" in (await who(DEV_TOKEN, { ENV: "dev", DEV_TOKEN })));
  assert.ok("player" in (await who("", { ENV: "dev" })), "open locally while no token is set");
  assert.equal(((await who("", { ENV: "dev", DEV_TOKEN })) as { status: number }).status, 401);
});

// ---------------------------------------------------------------- player data

function memoryKv(broken = new Set<string>()): KvLike & { data: Map<string, string>; broken: Set<string> } {
  const data = new Map<string, string>();
  return {
    data, broken,
    get: async (k) => data.get(k) ?? null,
    put: async (k, v) => { data.set(k, v); },
    delete: async (k) => {
      if (broken.has(k)) throw new Error("kv");
      data.delete(k);
    },
    async list({ prefix, cursor, limit = 1000 }) {
      if (broken.has(`list ${prefix}`)) throw new Error("kv");
      const all = [...data.keys()].filter((k) => k.startsWith(prefix) && k > (cursor ?? "")).sort();
      const keys = all.slice(0, limit).map((name) => ({ name }));
      return { keys, list_complete: all.length <= limit, cursor: keys.at(-1)?.name };
    },
  };
}

test("delete: removes this player's logs and reports only, and can be repeated", async () => {
  const kv = memoryKv();
  for (const p of ["A", "B"]) {
    await putLog(kv, p, 1, {});
    await putReport(kv, p, 2, { reply: p });
  }
  assert.deepEqual(await deletePlayerData(kv, "A"), { complete: true, removed: 2, failed: 0 });
  assert.deepEqual([...kv.data.keys()].sort(), ["log:B:1", "mine:B:2", "report:2:B"]);
  assert.deepEqual(await deletePlayerData(kv, "A"), { complete: true, removed: 0, failed: 0 });
});

test("delete: a failure is reported and the retry finishes the job", async () => {
  const kv = memoryKv(new Set(["report:2:A", "list log:A:"]));
  await putLog(kv, "A", 1, {});
  await putReport(kv, "A", 2, {});
  await putReport(kv, "A", 3, {});
  assert.deepEqual(await deletePlayerData(kv, "A"), { complete: false, removed: 1, failed: 2 });
  assert.ok(kv.data.has("mine:A:2"), "the failed report is still indexed");
  kv.broken.clear();
  assert.deepEqual(await deletePlayerData(kv, "A"), { complete: true, removed: 2, failed: 0 });
  assert.equal(kv.data.size, 0);
});

test("delete: a large history is finished over several calls, never claimed early", async () => {
  const kv = memoryKv();
  for (let i = 0; i < 25; i++) await putLog(kv, "A", i, {});
  const results = [];
  do results.push(await deletePlayerData(kv, "A", 10)); while (!results.at(-1)!.complete);
  assert.deepEqual(results.map((r) => r.removed), [10, 10, 5]);
});

test("reports: newer than since, oldest first, capped, corrupt records skipped", async () => {
  const kv = memoryKv();
  await putReport(kv, "a", 1000, { reply: "one" });
  await putReport(kv, "b", 3000, { reply: "three" });
  kv.data.set("report:2000:c", "{broken");
  assert.deepEqual((await listReports(kv, 0, 10)).map((r) => r.reply), ["one", "three"]);
  assert.deepEqual((await listReports(kv, 1000, 10)).map((r) => r.at), [3000]);
  assert.equal((await listReports(kv, 0, 1)).length, 1);
});

// ---------------------------------------------------------------- environments

test("fake store origins need ENV=dev and a loopback address", () => {
  const fakes = { TEST_APPLE_PRODUCTION_ORIGIN: "http://127.0.0.1:1", TEST_APPLE_SANDBOX_ORIGIN: "http://127.0.0.1:2", TEST_GOOGLE_ORIGIN: "http://localhost:3", TEST_UNITY_JWKS_ORIGIN: "http://127.0.0.1:4" };
  const real = origins({} as Env);
  assert.equal(real.appleProduction, "https://api.storekit.apple.com");
  for (const ENV of ["production", "staging", "", undefined, "Dev"]) assert.deepEqual(origins({ ENV, ...fakes } as Env), real);
  assert.equal(origins({ ENV: "dev", ...fakes } as Env).appleProduction, "http://127.0.0.1:1");
  for (const bad of ["https://evil.example", "http://127.0.0.1.evil.example", "http://localhost@evil.example", "http://127.0.0.1:1/x"]) {
    assert.equal(origins({ ENV: "dev", TEST_APPLE_PRODUCTION_ORIGIN: bad } as Env).appleProduction, real.appleProduction, bad);
  }
});

test("wrangler.toml: production and staging carry no development defaults", () => {
  const config = resolve(import.meta.dirname, "../wrangler.toml");
  const base = unstable_readConfig({ config });
  assert.deepEqual([base.vars, base.kv_namespaces, base.durable_objects.bindings], [{}, [], []], "nothing works without --env");
  for (const name of ["staging", "production"]) {
    const c = unstable_readConfig({ config, env: name });
    assert.equal(c.vars.ENV, name);
    assert.equal(c.vars.AI_ENABLED, "false");
    assert.equal(c.vars.APPLE_UNRELEASED_APP, "false");
    assert.deepEqual(Object.keys(c.vars).filter((k) => /^TEST_|_TOKEN$|SECRET|PRIVATE|_KEY$/.test(k)), []);
    assert.equal(c.observability?.logs?.invocation_logs, false, "request headers must not be logged");
    assert.deepEqual(c.triggers.crons, ["17 * * * *"]);
    assert.deepEqual(c.durable_objects.bindings.map((b: { class_name: string }) => b.class_name).sort(), ["EntitlementLedger", "RateLimiter", "SpendLedger"]);
    assert.deepEqual(c.migrations[0].new_sqlite_classes?.length, 3);
    assert.match(String(c.kv_namespaces[0].id), /^(REPLACE_WITH_|[0-9a-f]{32}$)/);
  }
  assert.notEqual(unstable_readConfig({ config, env: "staging" }).kv_namespaces[0].id, unstable_readConfig({ config, env: "production" }).kv_namespaces[0].id);
});

test("http helpers", async () => {
  const post = (body: string) => new Request("http://x", { method: "POST", body });
  assert.equal(await readCapped(post("ăn"), 10), "ăn");
  assert.equal(await readCapped(post("x".repeat(11)), 10), null);
  assert.equal(await sameSecret("a", "a"), true);
  assert.equal(await sameSecret("a", "ab"), false);
});
