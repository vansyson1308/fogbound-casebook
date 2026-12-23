/** /v1/commerce/verify and /v1/commerce/status: store answer → ledger → the contract's states. */
import { isDev, isOn, type Env } from "../env.ts";
import { askApple, type StoreIo } from "./apple.ts";
import { askGoogle } from "./google.ts";
import { entitlementId, ENTITLEMENT_ID, ledgerConfigured, open, seal } from "./identity.ts";
import type { EntitlementRow, RecordInput, RecordResult } from "./ledger.ts";
import { isSupportedProduct } from "./products.ts";
import { parseVerify } from "./receipt.ts";
import type { Environment, Reason, StatusItem, StoreAnswer, StoreName, StoreStatement, VerifyResponse } from "./types.ts";

/** One ledger shard as the service sees it: a Durable Object stub in the Worker, the core itself in unit tests. */
export interface LedgerPort {
  record(input: RecordInput): Promise<RecordResult>;
  get(ids: string[]): Promise<EntitlementRow[]>;
  markVoided(ids: string[], now: number): Promise<number>;
  due(now: number, limit: number): Promise<EntitlementRow[]>;
  checkAt(id: string, at: number): Promise<void>;
  hasEvent(event: string): Promise<boolean>;
  addEvent(event: string, now: number): Promise<void>;
  purge(now: number): Promise<void>;
}

export interface Commerce extends StoreIo {
  env: Env;
  shard: (name: string) => LedgerPort;
  /** Whether an unauthenticated notice may cause a store question about this purchase now. */
  mayFollowHint: (entitlementId: string) => Promise<boolean>;
}

/** An id is 43 base64url characters of an HMAC, so its first character spreads rows evenly over 64 shards. */
export const SHARDS = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
export const shardOf = (c: Commerce, id: string): LedgerPort => c.shard(id[0]);

/** Recorded rights are asked about again after this long; a recorded revocation sooner, because it takes something away. */
const OWNED_FRESH_MS = 6 * 3600_000;
const REVOKED_FRESH_MS = 5 * 60_000;

/** Short: the game waits at most 8 seconds for a paying player before it leaves the order to the next launch. */
const STORE_RETRY_SEC = 3;
const RETRY_SEC: Partial<Record<Reason, number>> = { not_configured: 300, store_unavailable: STORE_RETRY_SEC };
export const retryResponse = (productId: string, reason: Reason, sec?: number): VerifyResponse => ({
  state: "retry",
  productId,
  reason,
  retryAfterSec: Math.min(3600, Math.max(1, Math.ceil(sec ?? RETRY_SEC[reason] ?? 30))),
});

export function ask(c: Commerce, store: StoreName, identity: string, opts: { known?: Environment; checkVoided?: boolean } = {}): Promise<StoreAnswer> {
  if (store === "apple") return askApple(c, identity, opts.known);
  if (store === "google") return askGoogle(c, identity, opts.checkVoided);
  return Promise.resolve(askMock(c, identity));
}

/** ENV=dev only. The id picks the answer: `mock_pending…`, `mock_revoked…`, `mock_rejected…`, `mock_retry…`, else owned. */
function askMock(c: Commerce, id: string): StoreAnswer {
  if (!isDev(c.env)) return { kind: "rejected", reason: "bad_request" };
  const kind = /^mock_(pending|revoked|rejected|retry)/.exec(id)?.[1] ?? "owned";
  if (kind === "rejected") return { kind, reason: "unknown_transaction" };
  if (kind === "retry") return { kind, reason: "store_unavailable" };
  return { kind: kind as StoreStatement["kind"], identity: id, productIds: [], environment: "sandbox", observedAt: c.now() };
}

export async function verify(c: Commerce, body: Record<string, unknown> | null): Promise<VerifyResponse> {
  const claimed = typeof body?.productId === "string" ? body.productId.slice(0, 128) : "";
  const req = parseVerify(body, isDev(c.env));
  if (!req) return { state: "rejected", productId: claimed, reason: "bad_request" };
  const { productId, store } = req;
  if (!isSupportedProduct(productId)) return { state: "rejected", productId, reason: "unsupported_product" };
  if (!ledgerConfigured(c.env)) return retryResponse(productId, "not_configured");

  const a = await ask(c, store, req.evidence);
  if (a.kind === "retry") return retryResponse(productId, a.reason, a.retryAfterSec);
  if (a.kind === "rejected") {
    // Apple documents that an id it knew can, rarely, answer "not found" later. We have a record of it: not final.
    if (a.reason === "unknown_transaction" && (await isRecorded(c, store, req.evidence))) return retryResponse(productId, "store_unavailable");
    return { state: "rejected", productId, reason: a.reason };
  }
  if (store !== "mock" && !a.productIds.includes(productId)) return { state: "rejected", productId, reason: "wrong_product" };
  if (a.kind === "pending") return { state: "pending", productId, environment: a.environment };

  const id = await entitlementId(c.env.ENTITLEMENT_SECRET!, store, a.environment, a.identity);
  const saved = await save(c, id, store, productId, a);
  return { state: saved.state, productId, entitlementId: id, environment: saved.environment };
}

async function isRecorded(c: Commerce, store: StoreName, identity: string): Promise<boolean> {
  for (const environment of ["production", "sandbox"] as const) {
    const id = await entitlementId(c.env.ENTITLEMENT_SECRET!, store, environment, identity);
    if ((await shardOf(c, id).get([id])).length > 0) return true;
  }
  return false;
}

async function save(c: Commerce, id: string, store: StoreName, productId: string, a: StoreStatement, checkSoon = false): Promise<RecordResult> {
  return shardOf(c, id).record({
    id, store, productId, environment: a.environment, state: a.kind === "revoked" ? "revoked" : "owned",
    sealed: await seal(c.env, a.identity), observedAt: a.observedAt, voided: a.voided, now: c.now(), checkSoon,
  });
}

/** Asks the store again about a recorded purchase. "unknown": the store no longer confirms it either way. */
export async function recheck(c: Commerce, row: EntitlementRow, opts: { checkVoided?: boolean; hinted?: boolean } = {}): Promise<"owned" | "revoked" | "unknown" | "retry"> {
  if (row.voided) return "revoked";
  let identity: string;
  try {
    identity = await open(c.env, row.sealed);
  } catch {
    // The key that sealed this row is gone. Nothing can be confirmed, and "unknown" never takes a right away.
    console.error("ledger_unseal_failed");
    await shardOf(c, row.id).checkAt(row.id, c.now() + 86400_000);
    return "unknown";
  }
  const a = await ask(c, row.store, identity, { known: row.environment, checkVoided: opts.checkVoided });
  if (a.kind === "retry") return "retry";
  if (a.kind === "rejected" || a.kind === "pending") {
    // Not a revocation. Keep the row as it is and look again later.
    await shardOf(c, row.id).checkAt(row.id, c.now() + 86400_000);
    return "unknown";
  }
  const unchanged = (a.kind === "revoked" ? "revoked" : "owned") === row.state;
  return (await save(c, row.id, row.store, row.productId, a, opts.hinted && unchanged)).state;
}

export type StatusResult = { items: StatusItem[] } | { state: "retry"; reason: Reason; retryAfterSec: number } | null;

export function wellFormedStatus(body: Record<string, unknown> | null): boolean {
  const ids = body?.entitlementIds;
  return Array.isArray(ids) && ids.length >= 1 && ids.length <= 10 && ids.every((i) => typeof i === "string" && i.length <= 128);
}

/** Whether verify would ask a store: a readable request for a product on sale. */
export function wellFormedVerify(env: Env, body: Record<string, unknown> | null): boolean {
  const req = parseVerify(body, isDev(env));
  return req !== null && isSupportedProduct(req.productId);
}

/** Null when the request is malformed. */
export async function status(c: Commerce, body: Record<string, unknown> | null): Promise<StatusResult> {
  if (!wellFormedStatus(body)) return null;
  if (!ledgerConfigured(c.env)) return { state: "retry", reason: "not_configured", retryAfterSec: 300 };
  const items = await Promise.all((body!.entitlementIds as string[]).map((id) => item(c, id)));
  if (items.some((i) => i === null)) return { state: "retry", reason: "store_unavailable", retryAfterSec: STORE_RETRY_SEC };
  return { items: items as StatusItem[] };
}

async function item(c: Commerce, id: string): Promise<StatusItem | null> {
  const unknown: StatusItem = { entitlementId: id, state: "unknown", productId: "", environment: "" };
  if (!ENTITLEMENT_ID.test(id)) return unknown;
  const row = (await shardOf(c, id).get([id]))[0];
  if (!row || (row.environment === "sandbox" && !isOn(c.env.ALLOW_SANDBOX) && row.store !== "mock")) return unknown;
  const age = c.now() - row.observedAt;
  const state = age < (row.state === "owned" ? OWNED_FRESH_MS : REVOKED_FRESH_MS) ? row.state : await recheck(c, row);
  if (state === "retry") return null;
  return state === "unknown" ? unknown : { entitlementId: id, state, productId: row.productId, environment: row.environment };
}
