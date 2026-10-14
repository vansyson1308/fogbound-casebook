/** Wire types shared by the proxy modules. Mirrors Fogbound.Core SuspectAsk / SuspectReply (Design Bible §5.5). */

export interface Fact {
  id: string;
  text: string;
}

export interface Topic {
  id: string;
  label: string;
}

export interface Exchange {
  q: string;
  a: string;
}

/**
 * One turn request. Built by the client from public case data only: the culprit's true account is never part of it
 * (cover stories arrive with author marks already stripped; the proxy strips again).
 */
export interface SuspectAsk {
  sessionId: string;
  caseId: string;
  variant: string;
  suspectId: string;
  lang: string;
  name: string;
  age: number;
  role: string;
  personality: string;
  speechStyle: string;
  caseSummaryPublic: string;
  coverStory: string;
  tells?: string;
  deflect: string[];
  patience: number;
  pressure: number;
  revealable: Fact[];
  topics: Topic[];
  history: Exchange[];
  line: string;
  fallbackLines: string[];
  /** Remote Config ai_model_class as the client saw it ("quick" | "standard"). Logged only; see index.ts. */
  modelClass: "quick" | "standard";
}

export type Mood = "neutral" | "nervous" | "angry";
export type Intent = "question" | "offtopic" | "rude";
export type ReplySource = "model" | "fallback" | "cache";

export interface SuspectReply {
  reply: string;
  facts: string[];
  topicId: string;
  mood: Mood;
  intent: Intent;
  source?: ReplySource;
  /** Why a fallback was served (rate, budget, model_error, refusal, invalid) — the client then costs no Patience. */
  reason?: string;
}

export const REPLY_SCHEMA = {
  type: "object",
  properties: {
    reply: { type: "string" },
    facts: { type: "array", items: { type: "string" } },
    topicId: { type: "string" },
    mood: { type: "string", enum: ["neutral", "nervous", "angry"] },
    intent: { type: "string", enum: ["question", "offtopic", "rude"] },
  },
  required: ["reply", "facts", "topicId", "mood", "intent"],
  additionalProperties: false,
} as const;
