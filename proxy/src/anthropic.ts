/** Primary actor: Claude via the official SDK, strict JSON through structured outputs. */
import Anthropic from "@anthropic-ai/sdk";
import { REPLY_SCHEMA, type SuspectAsk } from "./types.ts";
import { userTurn } from "./turn.ts";

export interface ActorConfig {
  apiKey: string;
  model: string;
  maxTokens: number;
  /** "adaptive" (model decides) or "disabled" — Haiku 5.5 accepts "disabled" at effort low/medium/high. */
  thinking: "adaptive" | "disabled";
  effort: "low" | "medium" | "high";
  /** Optional Cloudflare AI Gateway base, e.g. https://gateway.ai.cloudflare.com/v1/<acct>/<gw>/anthropic */
  baseURL?: string;
  timeoutMs: number;
}

export interface ActorResult {
  raw: unknown;
  usd: number;
  /** Set when the model declined or the output was cut short — the caller serves a fallback. */
  problem?: "refusal" | "max_tokens" | "no_text" | "bad_json";
}

// Claude Haiku 5.5 rates for prompts up to 100K tokens (USD per token); cache reads are billed at 0.1x input,
// cache writes at 1.25x. Pinned with the model ID: changing the model is a release (Design Bible §2.8).
export const INPUT_USD = 0.1 / 1e6;
export const OUTPUT_USD = 0.5 / 1e6;
export const CACHE_WRITE_RATE = 1.25;
const MAX_RETRIES = 1;
/** Requests one `askClaude` call may bill: the first try plus the SDK's retries. */
export const MAX_ATTEMPTS = 1 + MAX_RETRIES;

export async function askClaude(cfg: ActorConfig, a: SuspectAsk, system: string): Promise<ActorResult> {
  const client = new Anthropic({ apiKey: cfg.apiKey, baseURL: cfg.baseURL || undefined, timeout: cfg.timeoutMs, maxRetries: MAX_RETRIES });
  const messages: Anthropic.MessageParam[] = [];
  for (const h of a.history) {
    messages.push({ role: "user", content: `The detective says: "${h.q}"` });
    messages.push({ role: "assistant", content: h.a });
  }
  messages.push({ role: "user", content: userTurn(a) });

  const response = await client.messages.create({
    model: cfg.model,
    max_tokens: cfg.maxTokens,
    // The persona prompt is stable per suspect and turn-independent up to the line → cache it.
    system: [{ type: "text", text: system, cache_control: { type: "ephemeral" } }],
    messages,
    thinking: { type: cfg.thinking },
    output_config: { effort: cfg.effort, format: { type: "json_schema", schema: REPLY_SCHEMA } },
  });

  const u = response.usage;
  const inputTokens = (u.input_tokens ?? 0) + (u.cache_read_input_tokens ?? 0) * 0.1 + (u.cache_creation_input_tokens ?? 0) * CACHE_WRITE_RATE;
  const usd = inputTokens * INPUT_USD + (u.output_tokens ?? 0) * OUTPUT_USD;

  if (response.stop_reason === "refusal") return { raw: null, usd, problem: "refusal" };
  if (response.stop_reason === "max_tokens") return { raw: null, usd, problem: "max_tokens" };
  // A response may start with thinking blocks: read the answer by block type, never by position.
  const text = response.content.find((b): b is Anthropic.TextBlock => b.type === "text")?.text;
  if (!text) return { raw: null, usd, problem: "no_text" };
  try {
    return { raw: JSON.parse(text), usd };
  } catch {
    return { raw: null, usd, problem: "bad_json" };
  }
}
