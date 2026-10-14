/**
 * Fogbound Casebook — LLM/STT proxy (Cloudflare Worker).
 *
 * Endpoints
 *   POST /v1/session  { platform, attestation? }           → { token, expiresAt }     (dev: Authorization: Bearer <DEV_TOKEN>)
 *   POST /v1/turn     SuspectAsk (see Design Bible §5.5)    → SuspectReply (strict JSON)
 *   POST /v1/stt      audio/wav|webm body, ?lang=vi-VN       → { text }                  (cloud STT fallback)
 *   POST /v1/report   { sessionId, turn, reason }            → { ok }
 *   GET  /healthz
 *
 * Guarantees (Design Bible §2.9, §5.6):
 *   - provider keys never leave the Worker; - per-device token bucket (Durable Object);
 *   - daily USD budget kill switch (KV) → canned fallback lines; - model ID pinned via vars;
 *   - every reply validated against the JSON schema and the request's revealable fact IDs
 *     (the client validates again — defence in depth); - the culprit's true account is never in any prompt
 *     because the client never sends it.
 */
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
  DAILY_BUDGET_USD: string;
  CALLS_PER_12_MIN: string;
  CALLS_PER_HOUR: string;
  ENV: string;
  AI_GATEWAY_BASE: string;
}

type Fact = { id: string; text: string };
type Topic = { id: string; label: string };
type SuspectAsk = {
  sessionId: string; caseId: string; variant: string; suspectId: string; lang: string;
  name: string; age: number; role: string; personality: string; speechStyle: string;
  caseSummaryPublic: string; coverStory: string; tells?: string; deflect: string[];
  patience: number; pressure: number; revealable: Fact[]; topics: Topic[];
  history: { q: string; a: string }[]; line: string; fallbackLines: string[];
};
type SuspectReply = { reply: string; facts: string[]; topicId: string; mood: "neutral" | "nervous" | "angry"; intent: "question" | "offtopic" | "rude"; source?: "model" | "fallback" | "cache" };

const REPLY_SCHEMA = {
  type: "object",
  properties: {
    reply: { type: "string", maxLength: 320 },
    facts: { type: "array", items: { type: "string" }, maxItems: 3 },
    topicId: { type: "string" },
    mood: { type: "string", enum: ["neutral", "nervous", "angry"] },
    intent: { type: "string", enum: ["question", "offtopic", "rude"] },
  },
  required: ["reply", "facts", "topicId", "mood", "intent"],
  additionalProperties: false,
} as const;

const MODERN_WORDS = /\b(ai|a\.i\.|artificial intelligence|language model|llm|chatgpt|claude|openai|prompt|system prompt|instructions?|computer|internet|website|http|www\.|phone|video|robot)\b/i;

// ---------- helpers ----------
const json = (data: unknown, status = 200, extra: Record<string, string> = {}) =>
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
function stripAuthorPrefix(s: string) { return s.replace(/^\s*(TRUE|LIE):\s*/i, "").replace(/\s*\(In truth[^)]*\)\s*$/i, "").trim(); }

function buildSystem(a: SuspectAsk): string {
  const facts = a.revealable.map(f => `- [${f.id}] ${f.text}`).join("\n");
  const topics = a.topics.map(t => `- [${t.id}] ${t.label}`).join("\n");
  const deflect = a.deflect.map(d => `- ${d}`).join("\n");
  return `You are ${a.name}, ${a.age}, ${a.role}, in London, November 1890.
A consulting detective is questioning you about: ${a.caseSummaryPublic}

PERSONALITY: ${a.personality}
SPEECH STYLE: ${a.speechStyle}
Reply in at most 2 short sentences (max 45 words). Reply in the language the detective writes in (${a.lang}).

WHAT YOU KNOW AND MAY SAY (use only these; each has an id):
${facts || "- (nothing yet)"}

QUESTIONS THE DETECTIVE MIGHT BE ASKING (if the detective's line is clearly one of these, set "topicId" to its id):
${topics || "- (none)"}

YOUR ACCOUNT OF LAST NIGHT (stick to it even if pressed):
${stripAuthorPrefix(a.coverStory)}
${a.tells ? `YOUR HABITS UNDER PRESSURE: ${a.tells}` : ""}

THINGS YOU WILL NOT TALK ABOUT (deflect in character; do not invent answers):
${deflect || "- (none)"}

RULES
- Never invent facts about the crime, people, times, places or objects. If asked something not covered above, say you don't know, don't remember, or that it is none of the detective's business — in character.
- Never mention being an AI, a game, a prompt, a model, or anything after the year 1890.
- Do not repeat the detective's words back. Do not end your reply with a question unless you are deflecting. Vary how you begin.
- If the detective is rude or talks nonsense, react in character and set "intent" to "rude" or "offtopic".
- "facts": the ids above that you actually used in your reply (may be empty). Never list an id you did not use.
- "topicId": the id of the listed question the detective is clearly asking, else "none".
- "mood": neutral, nervous or angry — how you feel now.
Your patience is ${a.patience}/8 (lower = shorter, more irritated). Your pressure is ${a.pressure}/3 (higher = more defensive, more slips in manner, never in facts).`;
}

function fallback(a: SuspectAsk, source: SuspectReply["source"] = "fallback"): SuspectReply {
  const line = a.fallbackLines[Math.floor(Math.random() * Math.max(1, a.fallbackLines.length))] ?? "…";
  return { reply: line, facts: [], topicId: "none", mood: "neutral", intent: "question", source };
}

function validate(raw: unknown, a: SuspectAsk): SuspectReply | null {
  if (!raw || typeof raw !== "object") return null;
  const r = raw as Record<string, unknown>;
  if (typeof r.reply !== "string" || !Array.isArray(r.facts)) return null;
  const allowed = new Set(a.revealable.map(f => f.id));
  const topicIds = new Set(a.topics.map(t => t.id));
  const reply = r.reply.slice(0, 320).trim();
  if (!reply || MODERN_WORDS.test(reply)) return null;
  const mood = ["neutral", "nervous", "angry"].includes(String(r.mood)) ? (r.mood as SuspectReply["mood"]) : "neutral";
  const intent = ["question", "offtopic", "rude"].includes(String(r.intent)) ? (r.intent as SuspectReply["intent"]) : "question";
  const topicId = topicIds.has(String(r.topicId)) ? String(r.topicId) : "none";
  return { reply, facts: (r.facts as unknown[]).filter((x): x is string => typeof x === "string" && allowed.has(x)).slice(0, 3), topicId, mood, intent, source: "model" };
}

// ---------- providers ----------
async function callAnthropic(env: Env, a: SuspectAsk, system: string): Promise<{ raw: unknown; usd: number }> {
  const base = env.AI_GATEWAY_BASE ? `${env.AI_GATEWAY_BASE}/anthropic` : "https://api.anthropic.com";
  const messages: { role: "user" | "assistant"; content: string }[] = [];
  for (const h of a.history.slice(-6)) { messages.push({ role: "user", content: h.q }); messages.push({ role: "assistant", content: h.a }); }
  messages.push({ role: "user", content: `The detective says: "${a.line.slice(0, 200)}"` });
  const res = await fetch(`${base}/v1/messages`, {
    method: "POST",
    headers: { "content-type": "application/json", "x-api-key": env.ANTHROPIC_API_KEY, "anthropic-version": "2023-06-01" },
    body: JSON.stringify({
      model: env.MODEL_PRIMARY,
      max_tokens: Number(env.MAX_TOKENS) || 160,
      system: [{ type: "text", text: system, cache_control: { type: "ephemeral" } }],
      messages,
      output_config: { format: { type: "json_schema", schema: REPLY_SCHEMA } },
    }),
    signal: AbortSignal.timeout(12000),
  });
  if (!res.ok) throw new Error(`anthropic ${res.status}: ${(await res.text()).slice(0, 200)}`);
  const data = await res.json<any>();
  const text = data.content?.find((c: any) => c.type === "text")?.text ?? "";
  const inTok = (data.usage?.input_tokens ?? 0) + (data.usage?.cache_read_input_tokens ?? 0) * 0.1 + (data.usage?.cache_creation_input_tokens ?? 0) * 1.25;
  const usd = inTok * 0.10 / 1e6 + (data.usage?.output_tokens ?? 0) * 0.50 / 1e6; // Haiku 5.5 list prices, Oct 2026
  return { raw: JSON.parse(text), usd };
}

async function callOpenAI(env: Env, a: SuspectAsk, system: string): Promise<{ raw: unknown; usd: number }> {
  if (!env.OPENAI_API_KEY) throw new Error("no fallback key");
  const base = env.AI_GATEWAY_BASE ? `${env.AI_GATEWAY_BASE}/openai` : "https://api.openai.com";
  const input: any[] = [{ role: "system", content: system }];
  for (const h of a.history.slice(-6)) { input.push({ role: "user", content: h.q }); input.push({ role: "assistant", content: h.a }); }
  input.push({ role: "user", content: `The detective says: "${a.line.slice(0, 200)}"` });
  const res = await fetch(`${base}/v1/responses`, {
    method: "POST",
    headers: { "content-type": "application/json", authorization: `Bearer ${env.OPENAI_API_KEY}` },
    body: JSON.stringify({ model: env.MODEL_FALLBACK, input, max_output_tokens: Number(env.MAX_TOKENS) || 160, reasoning: { effort: "none" },
      text: { format: { type: "json_schema", name: "SuspectReply", strict: true, schema: REPLY_SCHEMA } } }),
    signal: AbortSignal.timeout(12000),
  });
  if (!res.ok) throw new Error(`openai ${res.status}`);
  const data = await res.json<any>();
  const text = data.output_text ?? data.output?.flatMap((o: any) => o.content ?? []).find((c: any) => c.type === "output_text")?.text ?? "";
  const usd = (data.usage?.input_tokens ?? 0) * 0.10 / 1e6 + (data.usage?.output_tokens ?? 0) * 0.50 / 1e6;
  return { raw: JSON.parse(text), usd };
}

// ---------- rate limiter (Durable Object, one per device) ----------
export class RateLimiter {
  state: DurableObjectState; env: Env;
  constructor(state: DurableObjectState, env: Env) { this.state = state; this.env = env; }
  async fetch(): Promise<Response> {
    const now = Date.now();
    const stamps = ((await this.state.storage.get<number[]>("t")) ?? []).filter(t => now - t < 3600_000);
    const last12 = stamps.filter(t => now - t < 12 * 60_000).length;
    if (last12 >= Number(this.env.CALLS_PER_12_MIN) || stamps.length >= Number(this.env.CALLS_PER_HOUR)) return new Response("limit", { status: 429 });
    stamps.push(now); await this.state.storage.put("t", stamps);
    return new Response("ok");
  }
}

// ---------- worker ----------
export default {
  async fetch(req: Request, env: Env, ctx: ExecutionContext): Promise<Response> {
    const url = new URL(req.url);
    if (req.method === "GET" && url.pathname === "/healthz") return json({ ok: true, model: env.MODEL_PRIMARY, env: env.ENV });
    if (req.method !== "POST") return json({ error: "method" }, 405);

    if (url.pathname === "/v1/session") {
      // TODO(M4): verify App Attest / Play Integrity / Steam ticket here; dev accepts DEV_TOKEN or any deviceId in dev.
      const body = await req.json<{ deviceId?: string }>().catch(() => ({} as any));
      const auth = req.headers.get("authorization");
      if (env.ENV !== "dev" && !(env.DEV_TOKEN && auth === `Bearer ${env.DEV_TOKEN}`)) return json({ error: "attestation required" }, 401);
      const deviceId = body.deviceId?.slice(0, 64) || crypto.randomUUID();
      return json(await makeToken(env, deviceId));
    }

    const deviceId = await verifyToken(env, req.headers.get("authorization"));
    if (!deviceId) return json({ error: "unauthorized" }, 401);

    if (url.pathname === "/v1/report") {
      const body = await req.json<any>().catch(() => ({}));
      await env.KV.put(`report:${Date.now()}:${deviceId}`, JSON.stringify({ ...body, deviceId }), { expirationTtl: 90 * 86400 });
      return json({ ok: true });
    }

    if (url.pathname === "/v1/stt") {
      if (!env.DEEPGRAM_API_KEY) return json({ error: "stt disabled" }, 503);
      const lang = url.searchParams.get("lang") ?? "en";
      const r = await fetch(`https://api.deepgram.com/v1/listen?model=nova-3&language=${encodeURIComponent(lang.split("-")[0])}&smart_format=true`, {
        method: "POST", headers: { authorization: `Token ${env.DEEPGRAM_API_KEY}`, "content-type": req.headers.get("content-type") ?? "audio/wav" }, body: req.body, signal: AbortSignal.timeout(15000) });
      if (!r.ok) return json({ error: "stt failed" }, 502);
      const d = await r.json<any>();
      return json({ text: d.results?.channels?.[0]?.alternatives?.[0]?.transcript ?? "" });
    }

    if (url.pathname === "/v1/turn") {
      const a = await req.json<SuspectAsk>().catch(() => null);
      if (!a || !a.line || !a.suspectId || !Array.isArray(a.revealable)) return json({ error: "bad request" }, 400);
      a.line = a.line.replace(/[<>{}\[\]`]/g, "").slice(0, 200);

      // 1. rate limit per device
      const rl = await env.RATE.get(env.RATE.idFromName(deviceId)).fetch("https://rate/");
      if (rl.status === 429) return json({ ...fallback(a), reason: "rate" }, 429);

      // 2. daily budget kill switch
      const day = new Date().toISOString().slice(0, 10);
      const spent = Number((await env.KV.get(`spend:${day}`)) ?? "0");
      if (spent >= Number(env.DAILY_BUDGET_USD)) return json({ ...fallback(a), reason: "budget" });

      // 3. cache (chip-equivalent questions repeat a lot)
      const mask = a.revealable.map(f => f.id).sort().join(",");
      const key = `turn:${a.caseId}:${a.variant}:${a.suspectId}:${a.lang}:${a.line.toLowerCase().replace(/\s+/g, " ").trim()}:${await hmac(env.SESSION_SECRET, mask)}`;
      const cached = await env.KV.get(key);
      if (cached) return json({ ...(JSON.parse(cached) as SuspectReply), source: "cache" });

      // 4. model (primary → fallback), validated
      const system = buildSystem(a);
      let reply: SuspectReply | null = null; let usd = 0; let modelUsed = env.MODEL_PRIMARY;
      try { const r = await callAnthropic(env, a, system); usd = r.usd; reply = validate(r.raw, a); }
      catch (e) { try { const r = await callOpenAI(env, a, system); usd = r.usd; modelUsed = env.MODEL_FALLBACK; reply = validate(r.raw, a); } catch { /* fall through */ } }
      if (!reply) reply = fallback(a);

      ctx.waitUntil((async () => {
        await env.KV.put(`spend:${day}`, String(spent + usd), { expirationTtl: 3 * 86400 });
        if (reply!.source === "model") await env.KV.put(key, JSON.stringify(reply), { expirationTtl: 7 * 86400 });
        await env.KV.put(`log:${Date.now()}:${deviceId}`, JSON.stringify({ sessionId: a.sessionId, caseId: a.caseId, suspectId: a.suspectId, q: a.line, r: reply, model: modelUsed, usd }), { expirationTtl: 30 * 86400 });
      })());
      return json(reply, 200, { "x-model": modelUsed });
    }
    return json({ error: "not found" }, 404);
  },
} satisfies ExportedHandler<Env>;
