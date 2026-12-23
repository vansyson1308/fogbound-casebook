/**
 * Fogbound Casebook — Cloudflare Worker: purchase verification, player sessions, and the optional AI features.
 *
 * Commerce (docs/release/COMMERCE_CONTRACT.md; no session, never touches the AI budget)
 *   POST /v1/commerce/verify          store evidence → owned | pending | revoked | rejected | retry
 *   POST /v1/commerce/status          { entitlementIds } → recorded state, re-checked with the store
 *   POST /v1/commerce/notify/apple    App Store Server Notifications V2 (hint)
 *   POST /v1/commerce/notify/google   Google Play RTDN through Pub/Sub push (hint, OIDC-authenticated)
 *   cron                              bounded reconciliation with the stores
 *   POST /v1/iap/verify               removed: 410
 *
 * Player session and data (work whether AI is on or off)
 *   POST /v1/session  Authorization: Bearer <Unity Authentication access token> → { token, expiresAt }
 *   POST /v1/report   { sessionId, turn, reason, reply }  → { ok }
 *   POST /v1/delete   {}                                  → { ok, removed, failed }, 503 when anything is left
 *   GET  /v1/reports?since=<ms>&limit=<n>  (Authorization: Bearer <ADMIN_TOKEN>) → reported replies for review
 *
 * Optional AI (AI_ENABLED=true)
 *   POST /v1/turn     SuspectAsk (Design Bible §5.5)      → SuspectReply (strict JSON)
 *   POST /v1/stt      audio/wav|webm body, ?lang=vi-VN    → { text }
 *   GET  /healthz
 *
 * Guarantees (Design Bible §2.9, §5.6): provider and store keys never leave the Worker; the model ID is pinned via vars;
 * every reply is validated against the request's revealable fact ids (the client validates again); the culprit's true
 * account is never in a prompt because the client never sends it (and author marks are stripped here too). Logs never
 * hold receipts, tokens, transaction ids, addresses or player text.
 */
import { stt, turn } from "./ai.ts";
import { appleConfigured } from "./commerce/apple.ts";
import { googleConfigured } from "./commerce/google.ts";
import { ledgerConfigured } from "./commerce/identity.ts";
import { notifyApple, notifyGoogle, notifyResponse, type NotifyOutcome } from "./commerce/notify.ts";
import { MAX_BODY_BYTES } from "./commerce/receipt.ts";
import { reconcile } from "./commerce/reconcile.ts";
import { retryResponse, status, verify, wellFormedStatus, wellFormedVerify, type Commerce, type LedgerPort } from "./commerce/service.ts";
import type { VerifyResponse } from "./commerce/types.ts";
import { isOn, num, type Env } from "./env.ts";
import { bearer, hmac, ipBucket, json, parseJson, readCapped, sameSecret } from "./http.ts";
import type { Hit } from "./limiter.ts";
import { deletePlayerData, listReports, putReport } from "./records.ts";
import { authenticate, identify, issue, sessionConfigured } from "./session.ts";

export { EntitlementLedger, RateLimiter, SpendLedger } from "./do.ts";

const TEN_MINUTES = 600_000;
/** Notification bodies are small; Apple's nested signatures fit well inside this. */
const NOTIFY_MAX_BYTES = 256 * 1024;

/** Anyone can send an Apple notice, so a purchase is only looked up this often because of one. */
const HINTS_PER_MINUTE = 3;

const commerce = (env: Env): Commerce => ({
  env,
  fetch: (input, init) => fetch(input, init),
  now: () => Date.now(),
  shard: (name) => env.LEDGER.get(env.LEDGER.idFromName(`shard:${name}`)) as unknown as LedgerPort,
  mayFollowHint: async (id) => (await env.RATE.get(env.RATE.idFromName(`hint:${id}`)).count(HINTS_PER_MINUTE, 60_000)).ok,
});

/** One IPv6 customer often holds a whole /48, which is 65,536 of the networks counted first. */
const NETWORK_FACTOR = 10;

/** Counts one request against its address. The address is only ever used as a daily-salted hash. */
async function limitedByAddress(req: Request, env: Env, scope: string, secret: string, perIp: number): Promise<Hit> {
  const day = new Date().toISOString().slice(0, 10);
  const address = req.headers.get("cf-connecting-ip");
  const count = async (kind: string, bucket: string, limit: number): Promise<Hit> =>
    env.RATE.get(env.RATE.idFromName(`${scope}:${kind}:${await hmac(secret, `${kind}|${day}|${bucket}`)}`)).count(limit, TEN_MINUTES);
  const mine = await count("ip", ipBucket(address), perIp);
  return mine.ok && address?.includes(":") ? count("net", ipBucket(address, 3), perIp * NETWORK_FACTOR) : mine;
}

/** Counts one request against everyone's total. Only for requests that would cost something: junk must not use it up. */
const limitedGlobally = async (env: Env, scope: string, limit: number): Promise<Hit> =>
  env.RATE.get(env.RATE.idFromName(`${scope}:global`)).count(limit, TEN_MINUTES);

async function limited(req: Request, env: Env, scope: string, secret: string, perIp: number, global: number): Promise<Hit> {
  const mine = await limitedByAddress(req, env, scope, secret, perIp);
  return mine.ok ? limitedGlobally(env, scope, global) : mine;
}

const retryHttp = (body: VerifyResponse): Response =>
  json(body, body.reason === "rate_limited" ? 429 : 503, { "retry-after": String(body.retryAfterSec) });

async function commerceRoute(req: Request, env: Env, path: string): Promise<Response> {
  const c = commerce(env);
  if (path === "notify/google") {
    // Authenticated before anything else is looked at.
    return notified("google", await notifyGoogle(c, bearer(req), parseJson(await readCapped(req, NOTIFY_MAX_BYTES))));
  }
  if (path !== "verify" && path !== "status" && path !== "notify/apple") return json({ error: "not found" }, 404);
  if (!ledgerConfigured(env)) {
    console.error("commerce_not_configured");
    return retryHttp(retryResponse("", "not_configured"));
  }
  const perIp = num(env.COMMERCE_PER_IP_10_MIN, 60);
  // Apple sends every notification from a few addresses, and one for a purchase we do not know costs no store call.
  const scope = path === "notify/apple" ? "notify" : "commerce";
  const slowDown = (hit: Hit): Response => retryHttp(retryResponse("", "rate_limited", hit.retryAfterSec));
  const mine = await limitedByAddress(req, env, scope, env.ENTITLEMENT_SECRET!, path === "notify/apple" ? perIp * 50 : perIp);
  if (!mine.ok) return slowDown(mine);
  const body = parseJson(await readCapped(req, path === "notify/apple" ? NOTIFY_MAX_BYTES : MAX_BODY_BYTES));
  if (path === "notify/apple" ? typeof body?.signedPayload === "string" : path === "status" ? wellFormedStatus(body) : wellFormedVerify(env, body)) {
    const all = await limitedGlobally(env, scope, num(env.COMMERCE_GLOBAL_10_MIN, 6000));
    if (!all.ok) return slowDown(all);
  }

  if (path === "notify/apple") return notified("apple", await notifyApple(c, body));
  if (path === "status") {
    const r = await status(c, body);
    if (!r) return json({ error: "bad_request" }, 400);
    return "state" in r ? json(r, 503, { "retry-after": String(r.retryAfterSec) }) : json(r);
  }
  const r = await verify(c, body);
  const store = body?.store === "apple" || body?.store === "google" ? body.store : "other";
  console.log("commerce_verify", store, r.state, r.reason ?? "", r.environment ?? "");
  return r.state === "retry" ? retryHttp(r) : json(r);
}

function notified(store: string, outcome: NotifyOutcome): Response {
  console.log("commerce_notify", store, outcome);
  return notifyResponse(outcome);
}

async function route(req: Request, env: Env, ctx: ExecutionContext): Promise<Response> {
  const url = new URL(req.url);
  const path = url.pathname;
  if (req.method === "GET" && path === "/healthz") {
    return json({
      ok: true, env: env.ENV ?? "", ai: isOn(env.AI_ENABLED), model: env.MODEL_PRIMARY ?? "", session: sessionConfigured(env),
      commerce: { ledger: ledgerConfigured(env), apple: appleConfigured(env), google: googleConfigured(env), sandbox: isOn(env.ALLOW_SANDBOX) },
    });
  }
  if (req.method === "GET" && path === "/v1/reports") {
    if (!env.ADMIN_TOKEN || !(await sameSecret(bearer(req), env.ADMIN_TOKEN))) return json({ error: "unauthorized" }, 401);
    const limit = Math.min(1000, Math.max(1, num(url.searchParams.get("limit") ?? undefined, 200)));
    return json({ reports: await listReports(env.KV, num(url.searchParams.get("since") ?? undefined, 0), limit) });
  }
  if (req.method !== "POST") return json({ error: "method" }, 405);
  if (path.startsWith("/v1/commerce/")) return commerceRoute(req, env, path.slice("/v1/commerce/".length));
  if (path === "/v1/iap/verify") return json({ error: "gone", use: "/v1/commerce/verify" }, 410);

  const now = Date.now();
  if (path === "/v1/session") {
    if (!sessionConfigured(env)) return json({ error: "not_configured" }, 503);
    const hit = await limited(req, env, "session", env.SESSION_SECRET!, 60, 6000);
    if (!hit.ok) return json({ error: "rate" }, 429, { "retry-after": String(hit.retryAfterSec) });
    const who = await identify(env, bearer(req), parseJson(await readCapped(req, 8192))?.deviceId, (i, init) => fetch(i, init), now);
    return "error" in who ? json({ error: who.error }, who.status) : json(await issue(env, who.player, now));
  }

  const player = await authenticate(env, bearer(req), now);
  if (!player) return json({ error: "unauthorized" }, 401);

  if (path === "/v1/report") {
    const hit = await limited(req, env, "report", env.SESSION_SECRET!, 60, 3000);
    if (!hit.ok) return json({ error: "rate" }, 429, { "retry-after": String(hit.retryAfterSec) });
    const body = parseJson(await readCapped(req, 16 * 1024)) ?? {};
    await putReport(env.KV, player, now, {
      sessionId: String(body.sessionId ?? "").slice(0, 64),
      caseId: String(body.caseId ?? "").slice(0, 64),
      suspectId: String(body.suspectId ?? "").slice(0, 64),
      turn: Number(body.turn ?? 0),
      reason: String(body.reason ?? "").slice(0, 200),
      reply: String(body.reply ?? "").slice(0, 400),
      device: player,
    });
    return json({ ok: true });
  }
  if (path === "/v1/delete") {
    const { complete, removed, failed } = await deletePlayerData(env.KV, player);
    return complete ? json({ ok: true, removed, failed: 0 }) : json({ ok: false, error: "incomplete", removed, failed, retry: true }, 503);
  }
  if (path === "/v1/stt") return stt(req, env, url, player);
  if (path === "/v1/turn") return turn(req, env, ctx, player);
  return json({ error: "not found" }, 404);
}

export default {
  async fetch(req: Request, env: Env, ctx: ExecutionContext): Promise<Response> {
    try {
      return await route(req, env, ctx);
    } catch (e) {
      // Class name only: a message could quote a request.
      console.error("unhandled", (e as Error)?.name ?? "");
      if (new URL(req.url).pathname.startsWith("/v1/commerce/")) return retryHttp(retryResponse("", "store_unavailable"));
      return json({ error: "unavailable" }, 503);
    }
  },
  async scheduled(_event: ScheduledController, env: Env): Promise<void> {
    const r = await reconcile(commerce(env));
    console.log("commerce_reconcile", r.checked, r.revoked, r.failed, r.voided);
  },
} satisfies ExportedHandler<Env>;
