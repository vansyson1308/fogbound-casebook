/**
 * The optional AI routes: /v1/turn (suspect replies) and /v1/stt (cloud speech). Both need AI_ENABLED=true on the
 * server and a budget reservation taken before the paid call, so concurrent requests cannot pass the daily ceiling.
 */
import { askClaude, CACHE_WRITE_RATE, INPUT_USD, MAX_ATTEMPTS, OUTPUT_USD } from "./anthropic.ts";
import { isOn, num, type Env } from "./env.ts";
import { hmac, json, parseJson, readCapped } from "./http.ts";
import { askOpenAI } from "./openai.ts";
import { putLog } from "./records.ts";
import { buildSystem, cacheMaterial, fallbackReply, sanitizeAsk, validateReply } from "./turn.ts";
import type { SuspectAsk, SuspectReply } from "./types.ts";

const TURN_MAX_BYTES = 64 * 1024;
const STT_MAX_BYTES = 1_000_000;
/** Request parts outside the prompt text: the reply schema and message framing. */
const OVERHEAD_TOKENS = 2000;

const today = (): string => new Date().toISOString().slice(0, 10);
const budget = (env: Env) => env.SPEND.get(env.SPEND.idFromName("ai"));
const within = async (env: Env, key: string): Promise<boolean> =>
  env.RATE.get(env.RATE.idFromName(key)).slide(num(env.CALLS_PER_12_MIN, 0), num(env.CALLS_PER_HOUR, 0));

/** Upper bound of one turn's cost: a token is never shorter than one byte, and every attempt may be billed in full. */
export function worstCaseUsd(a: SuspectAsk, system: string, maxTokens: number, withFallback: boolean): number {
  const text = system + a.line + a.history.map((h) => h.q + h.a).join("");
  const input = (new TextEncoder().encode(text).length + OVERHEAD_TOKENS) * INPUT_USD * CACHE_WRITE_RATE;
  return (input + maxTokens * OUTPUT_USD) * (MAX_ATTEMPTS + (withFallback ? 1 : 0));
}

export async function turn(req: Request, env: Env, ctx: ExecutionContext, player: string): Promise<Response> {
  const a = sanitizeAsk(parseJson(await readCapped(req, TURN_MAX_BYTES)));
  if (!a) return json({ error: "bad request" }, 400);
  if (!isOn(env.AI_ENABLED) || !env.ANTHROPIC_API_KEY || !env.MODEL_PRIMARY) return json(fallbackReply(a, "disabled"));
  if (!(await within(env, `turn:${player}`))) return json(fallbackReply(a, "rate"), 429);

  // Cache first: a stored reply costs nothing, so it is served even when the day's budget is gone.
  const { line, mask, system: instructions } = cacheMaterial(a);
  const key = `turn:${a.caseId}:${a.variant}:${a.suspectId}:${a.lang}:${await hmac(env.SESSION_SECRET!, JSON.stringify([mask, line, instructions]))}`;
  const cached = await env.KV.get(key);
  if (cached) return json({ ...(JSON.parse(cached) as SuspectReply), source: "cache" });

  const system = buildSystem(a);
  const maxTokens = num(env.MAX_TOKENS, 1024);
  const reserved = worstCaseUsd(a, system, maxTokens, Boolean(env.OPENAI_API_KEY));
  const reservation = crypto.randomUUID();
  if (!(await budget(env).reserve(reservation, today(), reserved, num(env.DAILY_BUDGET_USD, 0)))) return json(fallbackReply(a, "budget"));

  let reply: SuspectReply | null = null;
  /** Null while some attempt's cost is unknown: the reservation then stays charged in full. */
  let usd: number | null = 0;
  // DECISION: the model stays pinned here (CLAUDE.md). ai_model_class is recorded per turn for the A/B readout;
  // a "standard" model needs its own pinned ID and per-token prices, which arrive with LiveOps (M5).
  let modelUsed = env.MODEL_PRIMARY;
  let problem = "invalid";
  try {
    const r = await askClaude({
      apiKey: env.ANTHROPIC_API_KEY,
      model: env.MODEL_PRIMARY,
      maxTokens,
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
    const status = (e as { status?: number }).status;
    console.warn("model_error", status ?? "", (e as Error).name);
    problem = "model_error";
    // An HTTP error answer is not billed; a timeout or a dropped connection may have been.
    if (status === undefined) usd = null;
    if (env.OPENAI_API_KEY && env.MODEL_FALLBACK) {
      try {
        const r = await askOpenAI(env.OPENAI_API_KEY, env.MODEL_FALLBACK, maxTokens, env.AI_GATEWAY_BASE ?? "", a, system);
        if (usd !== null) usd += r.usd;
        modelUsed = env.MODEL_FALLBACK;
        reply = validateReply(r.raw, a);
      } catch {
        usd = null;
      }
    }
  }
  const final = reply ?? fallbackReply(a, problem);

  ctx.waitUntil((async () => {
    if (usd !== null) await budget(env).settle(reservation, usd);
    if (final.source === "model") await env.KV.put(key, JSON.stringify(final), { expirationTtl: 7 * 86400 });
    // 30-day log under the player's hash (Design Bible §5.6)
    await putLog(env.KV, player, Date.now(), { sessionId: a.sessionId, caseId: a.caseId, suspectId: a.suspectId, q: a.line, r: final, model: modelUsed, modelClass: a.modelClass, usd: usd ?? reserved });
  })());
  return json(final, 200, { "x-model": modelUsed, "x-cost-usd": (usd ?? reserved).toFixed(6) });
}

/** Longest the audio can be: 16 kHz mono PCM is 32 000 bytes a second; compressed speech is taken at 8 kbit/s. */
export const sttWorstCaseMinutes = (bytes: number, contentType: string): number => bytes / (/wav|pcm/i.test(contentType) ? 32_000 : 1_000) / 60;

export async function stt(req: Request, env: Env, url: URL, player: string): Promise<Response> {
  if (!isOn(env.AI_ENABLED) || !env.DEEPGRAM_API_KEY) return json({ error: "stt disabled" }, 503);
  // 15 s of 16 kHz mono PCM is ~480 KB; refuse anything far beyond a single spoken question.
  const length = Number(req.headers.get("content-length") ?? "0");
  if (!(length > 0) || length > STT_MAX_BYTES) return json({ error: "audio too large" }, 413);
  if (!(await within(env, `stt:${player}`))) return json({ error: "rate" }, 429);
  const contentType = req.headers.get("content-type") ?? "audio/wav";
  const perMinute = num(env.STT_USD_PER_MIN, 0.01);
  const reservation = crypto.randomUUID();
  if (!(await budget(env).reserve(reservation, today(), sttWorstCaseMinutes(length, contentType) * perMinute, num(env.DAILY_BUDGET_USD, 0)))) return json({ error: "budget" }, 503);
  const lang = (url.searchParams.get("lang") ?? "en").split("-")[0];
  try {
    // mip_opt_out: keep players' audio out of Deepgram's model-improvement programme.
    const r = await fetch(`https://api.deepgram.com/v1/listen?model=nova-3&language=${encodeURIComponent(lang)}&smart_format=true&mip_opt_out=true`, {
      method: "POST",
      headers: { authorization: `Token ${env.DEEPGRAM_API_KEY}`, "content-type": contentType },
      body: req.body,
      signal: AbortSignal.timeout(15000),
    });
    if (!r.ok) {
      await budget(env).settle(reservation, 0);
      return json({ error: "stt failed" }, 502);
    }
    const d = (await r.json()) as { metadata?: { duration?: number }; results?: { channels?: { alternatives?: { transcript?: string }[] }[] } };
    if (typeof d.metadata?.duration === "number") await budget(env).settle(reservation, (d.metadata.duration / 60) * perMinute);
    return json({ text: d.results?.channels?.[0]?.alternatives?.[0]?.transcript ?? "" });
  } catch {
    // Unknown cost: the reservation stays charged.
    return json({ error: "stt failed" }, 502);
  }
}
