/**
 * Fogbound Casebook — LLM/STT proxy (Cloudflare Worker).
 *
 * Endpoints
 *   POST /v1/session  { deviceId }                          → { token, expiresAt }     (dev: Authorization: Bearer <DEV_TOKEN>)
 *   POST /v1/turn     SuspectAsk (Design Bible §5.5)        → SuspectReply (strict JSON)
 *   POST /v1/stt      audio/wav|webm body, ?lang=vi-VN       → { text }                  (cloud STT fallback)
 *   POST /v1/report   { sessionId, turn, reason, reply }     → { ok }
 *   POST /v1/delete   {}                                     → { removed }  (player's "Delete my data")
 *   POST /v1/iap/verify { store, productId, receipt, transactionId } → { valid, productId, reason? }
 *   GET  /v1/reports?since=<ms>&limit=<n>  (Authorization: Bearer <ADMIN_TOKEN>) → reported replies for review
 *   GET  /healthz
 *
 * Guarantees (Design Bible §2.9, §5.6): provider keys never leave the Worker; per-device token bucket (Durable
 * Object); daily USD budget kill switch (KV) → canned fallback lines; model ID pinned via vars; every reply validated
 * against the request's revealable fact ids (the client validates again); the culprit's true account is never in a
 * prompt because the client never sends it (and author marks are stripped here too).
 * A served fallback carries `source: "fallback"` + `reason`, so the client treats it as "actor unavailable".
 */
import { askClaude } from "./anthropic.ts";
import { askOpenAI } from "./openai.ts";
import { buildSystem, cacheMaterial, fallbackReply, sanitizeAsk, validateReply } from "./turn.ts";
import { deleteDeviceData, listReports, parseVerify, verifyPurchase } from "./store.ts";
import type { SuspectReply } from "./types.ts";

export interface Env {
  KV: KVNamespace;
  RATE: DurableObjectNamespace;
  ANTHROPIC_API_KEY: string;
  OPENAI_API_KEY?: string;
  DEEPGRAM_API_KEY?: string;
  SESSION_SECRET: string;
  DEV_TOKEN?: string;
  MODEL_PRIMARY: string;
  MODEL_FALLBACK: string;
  MAX_TOKENS: string;
  THINKING: string;
  EFFORT: string;
  DAILY_BUDGET_USD: string;
  CALLS_PER_12_MIN: string;
  CALLS_PER_HOUR: string;
  ENV: string;
  AI_GATEWAY_BASE: string;
  /** Bearer for GET /v1/reports (moderation review export). Unset = export disabled. */
  ADMIN_TOKEN?: string;
  APPLE_ISSUER_ID?: string;
  APPLE_KEY_ID?: string;
  APPLE_PRIVATE_KEY?: string;
  APPLE_BUNDLE_ID?: string;
  GOOGLE_SERVICE_ACCOUNT?: string;
  GOOGLE_PACKAGE?: string;
}

const json = (data: unknown, status = 200, extra: Record<string, string> = {}): Response =>
  new Response(JSON.stringify(data), { status, headers: { "content-type": "application/json; charset=utf-8", ...extra } });

async function hmac(secret: string, msg: string): Promise<string> {
  const key = await crypto.subtle.importKey("raw", new TextEncoder().encode(secret), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  const sig = await crypto.subtle.sign("HMAC", key, new TextEncoder().encode(msg));
  return btoa(String.fromCharCode(...new Uint8Array(sig))).replace(/=+$/, "");
}

async function makeToken(env: Env, deviceId: string): Promise<{ token: string; expiresAt: number }> {
  const expiresAt = Date.now() + 15 * 60 * 1000;
  const payload = `${deviceId}.${expiresAt}`;
  return { token: `${payload}.${await hmac(env.SESSION_SECRET, payload)}`, expiresAt };
}

async function verifyToken(env: Env, auth: string | null): Promise<string | null> {
  if (!auth?.startsWith("Bearer ")) return null;
  const t = auth.slice(7);
  if (env.ENV === "dev" && env.DEV_TOKEN && t === env.DEV_TOKEN) return "dev-device";
  const [deviceId, exp, sig] = t.split(".");
  if (!deviceId || !exp || !sig || Number(exp) < Date.now()) return null;
  return (await hmac(env.SESSION_SECRET, `${deviceId}.${exp}`)) === sig ? deviceId : null;
}

// ---------- rate limiter (Durable Object, one per device) ----------
export class RateLimiter {
  state: DurableObjectState;
  env: Env;
  constructor(state: DurableObjectState, env: Env) {
    this.state = state;
    this.env = env;
  }
  async fetch(): Promise<Response> {
    const now = Date.now();
    const stamps = ((await this.state.storage.get<number[]>("t")) ?? []).filter((t) => now - t < 3600_000);
    const last12 = stamps.filter((t) => now - t < 12 * 60_000).length;
    if (last12 >= Number(this.env.CALLS_PER_12_MIN) || stamps.length >= Number(this.env.CALLS_PER_HOUR)) return new Response("limit", { status: 429 });
    stamps.push(now);
    await this.state.storage.put("t", stamps);
    return new Response("ok");
  }
}

async function turn(req: Request, env: Env, ctx: ExecutionContext, deviceId: string): Promise<Response> {
  const a = sanitizeAsk(await req.json().catch(() => null));
  if (!a) return json({ error: "bad request" }, 400);

  // 1. rate limit per device
  const rl = await env.RATE.get(env.RATE.idFromName(deviceId)).fetch("https://rate/");
  if (rl.status === 429) return json(fallbackReply(a, "rate"), 429);

  // 2. daily budget kill switch
  const day = new Date().toISOString().slice(0, 10);
  const spent = Number((await env.KV.get(`spend:${day}`)) ?? "0");
  if (spent >= Number(env.DAILY_BUDGET_USD)) return json(fallbackReply(a, "budget"));

  // 3. cache (chip-equivalent questions repeat a lot)
  const { line, mask } = cacheMaterial(a);
  const key = `turn:${a.caseId}:${a.variant}:${a.suspectId}:${a.lang}:${await hmac(env.SESSION_SECRET, `${mask}|${line}`)}`;
  const cached = await env.KV.get(key);
  if (cached) return json({ ...(JSON.parse(cached) as SuspectReply), source: "cache" });

  // 4. model (primary → optional fallback), validated
  const system = buildSystem(a);
  let reply: SuspectReply | null = null;
  let usd = 0;
  // DECISION: the model stays pinned here (CLAUDE.md). ai_model_class is recorded per turn for the A/B readout;
  // a "standard" model needs its own pinned ID and per-token prices, which arrive with LiveOps (M5).
  let modelUsed = env.MODEL_PRIMARY;
  let problem = "invalid";
  try {
    const r = await askClaude({
      apiKey: env.ANTHROPIC_API_KEY,
      model: env.MODEL_PRIMARY,
      maxTokens: Number(env.MAX_TOKENS) || 1024,
      thinking: env.THINKING === "disabled" ? "disabled" : "adaptive",
      effort: env.EFFORT === "medium" || env.EFFORT === "high" ? env.EFFORT : "low",
      baseURL: env.AI_GATEWAY_BASE ? `${env.AI_GATEWAY_BASE}/anthropic` : undefined,
      timeoutMs: 12000,
    }, a, system);
    usd = r.usd;
    if (r.problem) problem = r.problem;
    else reply = validateReply(r.raw, a);
  } catch (e) {
    // Status + error class only: never log request text or keys.
    console.warn("model_error", (e as { status?: number }).status ?? "", (e as Error).name);
    problem = "model_error";
    if (env.OPENAI_API_KEY) {
      try {
        const r = await askOpenAI(env.OPENAI_API_KEY, env.MODEL_FALLBACK, Number(env.MAX_TOKENS) || 1024, env.AI_GATEWAY_BASE, a, system);
        usd = r.usd;
        modelUsed = env.MODEL_FALLBACK;
        reply = validateReply(r.raw, a);
      } catch {
        // fall through to the canned line
      }
    }
  }
  const final = reply ?? fallbackReply(a, problem);

  ctx.waitUntil((async () => {
    await env.KV.put(`spend:${day}`, String(spent + usd), { expirationTtl: 3 * 86400 });
    if (final.source === "model") await env.KV.put(key, JSON.stringify(final), { expirationTtl: 7 * 86400 });
    // 30-day log, device id hashed (Design Bible §5.6)
    const device = await hmac(env.SESSION_SECRET, deviceId);
    await env.KV.put(`log:${Date.now()}:${device}`, JSON.stringify({ sessionId: a.sessionId, caseId: a.caseId, suspectId: a.suspectId, q: a.line, r: final, model: modelUsed, modelClass: a.modelClass, usd }), { expirationTtl: 30 * 86400 });
  })());
  return json(final, 200, { "x-model": modelUsed, "x-cost-usd": usd.toFixed(6) });
}

const STT_MAX_BYTES = 1_000_000;

export default {
  async fetch(req: Request, env: Env, ctx: ExecutionContext): Promise<Response> {
    const url = new URL(req.url);
    if (req.method === "GET" && url.pathname === "/healthz") return json({ ok: true, model: env.MODEL_PRIMARY, env: env.ENV });
    if (req.method === "GET" && url.pathname === "/v1/reports") {
      if (!env.ADMIN_TOKEN || req.headers.get("authorization") !== `Bearer ${env.ADMIN_TOKEN}`) return json({ error: "unauthorized" }, 401);
      const since = Number(url.searchParams.get("since") ?? "0") || 0;
      const limit = Math.min(1000, Math.max(1, Number(url.searchParams.get("limit") ?? "200") || 200));
      return json({ reports: await listReports(env.KV, since, limit) });
    }
    if (req.method !== "POST") return json({ error: "method" }, 405);

    if (url.pathname === "/v1/session") {
      // TODO(M4): verify App Attest / Play Integrity / Steam ticket here; dev accepts any deviceId.
      const body = (await req.json().catch(() => ({}))) as { deviceId?: string };
      const auth = req.headers.get("authorization");
      if (env.ENV !== "dev" && !(env.DEV_TOKEN && auth === `Bearer ${env.DEV_TOKEN}`)) return json({ error: "attestation required" }, 401);
      const deviceId = (body.deviceId ?? "").replace(/[^A-Za-z0-9_-]/g, "").slice(0, 64) || crypto.randomUUID();
      return json(await makeToken(env, deviceId));
    }

    const deviceId = await verifyToken(env, req.headers.get("authorization"));
    if (!deviceId) return json({ error: "unauthorized" }, 401);

    if (url.pathname === "/v1/report") {
      const body = (await req.json().catch(() => ({}))) as Record<string, unknown>;
      const report = {
        sessionId: String(body.sessionId ?? "").slice(0, 64),
        caseId: String(body.caseId ?? "").slice(0, 64),
        suspectId: String(body.suspectId ?? "").slice(0, 64),
        turn: Number(body.turn ?? 0),
        reason: String(body.reason ?? "").slice(0, 200),
        reply: String(body.reply ?? "").slice(0, 400),
        device: await hmac(env.SESSION_SECRET, deviceId),
      };
      await env.KV.put(`report:${Date.now()}:${report.device}`, JSON.stringify(report), { expirationTtl: 90 * 86400 });
      return json({ ok: true });
    }

    if (url.pathname === "/v1/delete") {
      return json({ removed: await deleteDeviceData(env.KV, await hmac(env.SESSION_SECRET, deviceId)) });
    }

    if (url.pathname === "/v1/iap/verify") {
      const v = parseVerify(await req.json().catch(() => null));
      if (!v) return json({ valid: false, productId: "", reason: "bad_request" }, 400);
      const result = await verifyPurchase(v, {
        env: env.ENV,
        appleIssuerId: env.APPLE_ISSUER_ID, appleKeyId: env.APPLE_KEY_ID, applePrivateKey: env.APPLE_PRIVATE_KEY, appleBundleId: env.APPLE_BUNDLE_ID,
        googleServiceAccount: env.GOOGLE_SERVICE_ACCOUNT, googlePackage: env.GOOGLE_PACKAGE,
      }, env.KV, await hmac(env.SESSION_SECRET, deviceId));
      return json(result);
    }

    if (url.pathname === "/v1/stt") {
      if (!env.DEEPGRAM_API_KEY) return json({ error: "stt disabled" }, 503);
      // 15 s of 16 kHz mono PCM is ~480 KB; refuse anything far beyond a single spoken question.
      const length = Number(req.headers.get("content-length") ?? "0");
      if (!(length > 0) || length > STT_MAX_BYTES) return json({ error: "audio too large" }, 413);
      const lang = (url.searchParams.get("lang") ?? "en").split("-")[0];
      // mip_opt_out: keep players' audio out of Deepgram's model-improvement programme.
      const r = await fetch(`https://api.deepgram.com/v1/listen?model=nova-3&language=${encodeURIComponent(lang)}&smart_format=true&mip_opt_out=true`, {
        method: "POST",
        headers: { authorization: `Token ${env.DEEPGRAM_API_KEY}`, "content-type": req.headers.get("content-type") ?? "audio/wav" },
        body: req.body,
        signal: AbortSignal.timeout(15000),
      });
      if (!r.ok) return json({ error: "stt failed" }, 502);
      const d = (await r.json()) as { results?: { channels?: { alternatives?: { transcript?: string }[] }[] } };
      return json({ text: d.results?.channels?.[0]?.alternatives?.[0]?.transcript ?? "" });
    }

    if (url.pathname === "/v1/turn") return turn(req, env, ctx, deviceId);
    return json({ error: "not found" }, 404);
  },
} satisfies ExportedHandler<Env>;
