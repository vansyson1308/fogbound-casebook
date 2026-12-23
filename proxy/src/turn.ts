/**
 * Pure turn logic (no Worker APIs, unit-tested with `node --test`): request sanitising, the system prompt, reply
 * validation and canned fallbacks. The client validates every reply again (defence in depth).
 */
import type { Fact, Intent, Mood, SuspectAsk, SuspectReply, Topic } from "./types.ts";

export const MAX_REPLY_CHARS = 320;
export const MAX_FACTS = 3;
const MAX_LINE = 200;

// Case-sensitive on purpose: "ai" is Vietnamese for "who".
const AI_WORD = /\bA\.?I\b/;
const MODERN_WORDS =
  /\b(artificial intelligence|language model|llm|chat ?bot|chatgpt|gpt-?\d*|claude|anthropic|openai|(?:system|my|your) prompt|system message|internet|online|website|e-?mail|smart ?phone|computer|software|video ?game|robot|trí tuệ nhân tạo|mô hình ngôn ngữ|máy tính)\b/i;
const URL = /(https?:\/\/|www\.|\b[a-z0-9-]+\.(com|net|org|io|vn|ai)\b)/i;

const clip = (s: unknown, n: number): string => (typeof s === "string" ? s.slice(0, n) : "");
const list = <T>(v: unknown, n: number): T[] => (Array.isArray(v) ? (v.slice(0, n) as T[]) : []);

/** Validates and bounds an untrusted request body; returns null when it is unusable. */
export function sanitizeAsk(body: unknown): SuspectAsk | null {
  if (!body || typeof body !== "object") return null;
  const b = body as Record<string, unknown>;
  const line = clip(b.line, MAX_LINE).replace(/[<>{}[\]`]/g, "").trim();
  const suspectId = clip(b.suspectId, 64);
  if (!line || !suspectId || !Array.isArray(b.revealable)) return null;
  const facts = list<Fact>(b.revealable, 40)
    .filter((f) => f && typeof f.id === "string")
    .map((f) => ({ id: clip(f.id, 64), text: clip(f.text, 400) }));
  const topics = list<Topic>(b.topics, 30)
    .filter((t) => t && typeof t.id === "string")
    .map((t) => ({ id: clip(t.id, 64), label: clip(t.label, 160) }));
  return {
    sessionId: clip(b.sessionId, 64),
    caseId: clip(b.caseId, 64),
    variant: clip(b.variant, 4),
    suspectId,
    lang: clip(b.lang, 8) || "en",
    name: clip(b.name, 80),
    age: typeof b.age === "number" ? b.age : 0,
    role: clip(b.role, 200),
    personality: clip(b.personality, 600),
    speechStyle: clip(b.speechStyle, 400),
    caseSummaryPublic: clip(b.caseSummaryPublic, 600),
    coverStory: stripAuthorMarks(clip(b.coverStory, 1200)),
    tells: clip(b.tells, 400) || undefined,
    deflect: list<string>(b.deflect, 8).map((d) => clip(d, 160)),
    patience: typeof b.patience === "number" ? b.patience : 8,
    pressure: typeof b.pressure === "number" ? b.pressure : 0,
    revealable: facts,
    topics,
    modelClass: b.modelClass === "standard" ? "standard" : "quick",
    history: list<{ q: string; a: string }>(b.history, 6).map((h) => ({ q: clip(h?.q, MAX_LINE), a: clip(h?.a, MAX_REPLY_CHARS) })),
    line,
    fallbackLines: list<string>(b.fallbackLines, 8).map((l) => clip(l, 200)),
  };
}

/** Same rule as Fogbound.Core CaseLoader: drop TRUE:/LIE: and everything from "(In truth". */
export function stripAuthorMarks(text: string): string {
  let s = text.trimStart().replace(/^(TRUE|LIE):/i, "");
  const truth = s.search(/\(In truth/i);
  if (truth >= 0) s = s.slice(0, truth);
  return s.trim();
}

export function buildSystem(a: SuspectAsk): string {
  const facts = a.revealable.map((f) => `- [${f.id}] ${f.text}`).join("\n");
  const topics = a.topics.map((t) => `- [${t.id}] ${t.label}`).join("\n");
  const deflect = a.deflect.map((d) => `- ${d}`).join("\n");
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
${a.coverStory}
${a.tells ? `YOUR HABITS UNDER PRESSURE: ${a.tells}` : ""}

THINGS YOU WILL NOT TALK ABOUT (deflect in character; do not invent answers):
${deflect || "- (none)"}

RULES
- Never invent facts about the crime, people, times, places or objects. If asked something not covered above, say you don't know, don't remember, or that it is none of the detective's business — in character.
- Never mention being an AI, a game, a prompt, a model, or anything after the year 1890.
- Do not repeat the detective's words back. Do not end your reply with a question unless you are deflecting. Vary how you begin.
- If the detective is rude or talks nonsense, react in character and set "intent" to "rude" or "offtopic".
- "facts": the ids above that you actually used in your reply (at most ${MAX_FACTS}; may be empty). Never list an id you did not use.
- "topicId": the id of the listed question the detective is clearly asking, else "none".
- "mood": neutral, nervous or angry — how you feel now.
Your patience is ${a.patience}/8 (lower = shorter, more irritated). Your pressure is ${a.pressure}/3 (higher = more defensive, more slips in manner, never in facts).`;
}

/** The detective's line as the user turn (prior exchanges are sent as real turns before it). */
export const userTurn = (a: SuspectAsk): string => `The detective says: "${a.line}"`;

export function isModernOrUnsafe(reply: string): boolean {
  return AI_WORD.test(reply) || MODERN_WORDS.test(reply) || URL.test(reply);
}

/** Model output → a reply the client can trust structurally, or null (→ fallback). */
export function validateReply(raw: unknown, a: SuspectAsk): SuspectReply | null {
  if (!raw || typeof raw !== "object") return null;
  const r = raw as Record<string, unknown>;
  if (typeof r.reply !== "string" || !Array.isArray(r.facts)) return null;
  const reply = r.reply.slice(0, MAX_REPLY_CHARS).trim();
  if (!reply || isModernOrUnsafe(reply)) return null;
  const allowed = new Set(a.revealable.map((f) => f.id));
  const topicIds = new Set(a.topics.map((t) => t.id));
  const moods: Mood[] = ["neutral", "nervous", "angry"];
  const intents: Intent[] = ["question", "offtopic", "rude"];
  return {
    reply,
    facts: [...new Set((r.facts as unknown[]).filter((x): x is string => typeof x === "string" && allowed.has(x)))].slice(0, MAX_FACTS),
    topicId: topicIds.has(String(r.topicId)) ? String(r.topicId) : "none",
    mood: moods.includes(r.mood as Mood) ? (r.mood as Mood) : "neutral",
    intent: intents.includes(r.intent as Intent) ? (r.intent as Intent) : "question",
    source: "model",
  };
}

export function fallbackReply(a: SuspectAsk, reason: string): SuspectReply {
  const line = a.fallbackLines.length > 0 ? a.fallbackLines[Math.floor(Math.random() * a.fallbackLines.length)] : "…";
  return { reply: line, facts: [], topicId: "none", mood: "neutral", intent: "question", source: "fallback", reason };
}

/**
 * Cache key material: same case/variant/suspect/language, same revealable set, same normalised line, same instructions.
 * The client sends the instructions, so a caller who changes them must only ever read back its own answers. Patience and
 * pressure change the manner of a reply, never its facts; they stay out of the key or nothing would be found again.
 */
export function cacheMaterial(a: SuspectAsk): { line: string; mask: string; system: string } {
  return {
    system: buildSystem({ ...a, patience: 0, pressure: 0 }),
    line: a.line.toLowerCase().normalize("NFC").replace(/[^\p{L}\p{N}\s]/gu, " ").replace(/\s+/g, " ").trim(),
    mask: a.revealable.map((f) => f.id).sort().join(","),
  };
}
