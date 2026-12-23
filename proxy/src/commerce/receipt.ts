/** Reads the store identifier out of a verify request. Nothing here is trusted: it only decides what to ask the store. */
import { decodeJwt } from "jose";
import { parseJson } from "../http.ts";
import type { StoreName } from "./types.ts";

export const MAX_BODY_BYTES = 64 * 1024;

export interface VerifyRequest {
  store: StoreName;
  productId: string;
  /** Apple transaction id, Google purchase token, or mock id. */
  evidence: string;
}

/** Apple ids are digits today; letters, "-" and "_" are tolerated. No dots or slashes: this becomes a URL path segment. */
const TRANSACTION_ID = /^[A-Za-z0-9_-]{1,64}$/;
/** Printable, no spaces or quotes. The minimum length also rules out "." and "..". */
const PURCHASE_TOKEN = /^[\x21\x23-\x7e]{10,2048}$/;

export function parseVerify(body: Record<string, unknown> | null, allowMock: boolean): VerifyRequest | null {
  if (!body) return null;
  const { store, productId } = body;
  if (store !== "apple" && store !== "google" && !(store === "mock" && allowMock)) return null;
  if (typeof productId !== "string" || !/^[A-Za-z0-9._]{1,128}$/.test(productId)) return null;
  const evidence = store === "google" ? googleToken(body.receipt) : transactionId(body);
  const shape = store === "google" ? PURCHASE_TOKEN : TRANSACTION_ID;
  return evidence !== null && shape.test(evidence) ? { store, productId, evidence } : null;
}

function transactionId(body: Record<string, unknown>): string | null {
  if (typeof body.transactionId === "string" && body.transactionId) return body.transactionId;
  if (typeof body.jws !== "string") return null;
  try {
    const id = decodeJwt(body.jws).transactionId;
    return typeof id === "string" ? id : null;
  } catch {
    return null;
  }
}

/** Unity unified receipt: {Store, TransactionID, Payload}, Payload = {json, signature}, json = {purchaseToken, …}. */
function googleToken(receipt: unknown): string | null {
  const nested = (v: unknown): Record<string, unknown> | null =>
    typeof v === "string" ? parseJson(v) : v && typeof v === "object" ? (v as Record<string, unknown>) : null;
  const token = nested(nested(nested(receipt)?.Payload)?.json)?.purchaseToken;
  return typeof token === "string" ? token : null;
}
