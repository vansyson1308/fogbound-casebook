/** Wire shapes of /v1/commerce/* (docs/release/COMMERCE_CONTRACT.md) and the answer every store adapter gives. */

export type StoreName = "apple" | "google" | "mock";
export type Environment = "production" | "sandbox";
export type VerifyState = "owned" | "pending" | "revoked" | "rejected" | "retry";

export type Reason =
  | "not_configured"
  | "store_unavailable"
  | "rate_limited"
  | "wrong_bundle"
  | "wrong_product"
  | "unknown_transaction"
  | "unsupported_product"
  | "sandbox_not_allowed"
  | "bad_request";

export interface VerifyResponse {
  state: VerifyState;
  productId: string;
  entitlementId?: string;
  environment?: Environment;
  reason?: Reason;
  retryAfterSec?: number;
}

export interface StatusItem {
  entitlementId: string;
  state: "owned" | "revoked" | "unknown";
  /** Empty for "unknown". */
  productId: string;
  environment: Environment | "";
}

/** The store made a statement about a real purchase. */
export interface StoreStatement {
  kind: "owned" | "pending" | "revoked";
  /** What identifies the purchase for good: Apple's original transaction id, Google's purchase token. */
  identity: string;
  productIds: string[];
  environment: Environment;
  observedAt: number;
  /** Google lists the purchase as voided: final. */
  voided?: boolean;
}

export type StoreAnswer =
  | StoreStatement
  /** Definitive refusal. Never used for an outage, a credential problem or an answer this version does not know. */
  | { kind: "rejected"; reason: Reason }
  | { kind: "retry"; reason: "not_configured" | "store_unavailable"; retryAfterSec?: number };

export const retry = (reason: "not_configured" | "store_unavailable", retryAfterSec?: number): StoreAnswer => ({ kind: "retry", reason, retryAfterSec });
export const rejected = (reason: Reason): StoreAnswer => ({ kind: "rejected", reason });
