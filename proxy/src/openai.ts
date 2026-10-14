/**
 * Optional fallback actor (Design Bible §5.6: "model fallback Haiku 5.5 → GPT-6 Luna"), used only when the primary
 * call throws and OPENAI_API_KEY is set. Unchanged from the original harness apart from the module split.
 */
import { REPLY_SCHEMA, type SuspectAsk } from "./types.ts";
import { userTurn } from "./turn.ts";

export async function askOpenAI(apiKey: string, model: string, maxTokens: number, baseURL: string, a: SuspectAsk, system: string): Promise<{ raw: unknown; usd: number }> {
  const base = baseURL ? `${baseURL}/openai` : "https://api.openai.com";
  const input: { role: string; content: string }[] = [{ role: "system", content: system }];
  for (const h of a.history) {
    input.push({ role: "user", content: `The detective says: "${h.q}"` });
    input.push({ role: "assistant", content: h.a });
  }
  input.push({ role: "user", content: userTurn(a) });
  const res = await fetch(`${base}/v1/responses`, {
    method: "POST",
    headers: { "content-type": "application/json", authorization: `Bearer ${apiKey}` },
    body: JSON.stringify({
      model, input, max_output_tokens: maxTokens, reasoning: { effort: "none" },
      text: { format: { type: "json_schema", name: "SuspectReply", strict: true, schema: REPLY_SCHEMA } },
    }),
    signal: AbortSignal.timeout(12000),
  });
  if (!res.ok) throw new Error(`openai ${res.status}`);
  const data = (await res.json()) as {
    output_text?: string;
    output?: { content?: { type: string; text?: string }[] }[];
    usage?: { input_tokens?: number; output_tokens?: number };
  };
  const text = data.output_text ?? data.output?.flatMap((o) => o.content ?? []).find((c) => c.type === "output_text")?.text ?? "";
  const usd = (data.usage?.input_tokens ?? 0) * 0.1 / 1e6 + (data.usage?.output_tokens ?? 0) * 0.5 / 1e6;
  return { raw: JSON.parse(text), usd };
}
