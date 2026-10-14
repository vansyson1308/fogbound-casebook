/**
 * Store-side helpers: purchase receipt verification (/v1/iap/verify) and the reported-replies export (/v1/reports).
 * Pure functions over a small KV-like interface so they can be unit-tested without the Workers runtime.
 */

export interface KvLike {
  get(key: string): Promise<string | null>;
  put(key: string, value: string, opts?: { expirationTtl?: number }): Promise<void>;
  list(opts: { prefix: string; cursor?: string; limit?: number }): Promise<{ keys: { name: string }[]; list_complete: boolean; cursor?: string }>;
  delete(key: string): Promise<void>;
}

/**
 * "Delete my data" (privacy policy; Play/App Store account-deletion rules): removes every turn log and report stored
 * for this device's hashed id. Purchase replay guards are kept (fraud prevention, no content). Returns the count.
 */
export async function deleteDeviceData(kv: KvLike, deviceHash: string): Promise<number> {
  let removed = 0;
  for (const prefix of ["log:", "report:"]) {
    let cursor: string | undefined;
    do {
      const page = await kv.list({ prefix, cursor, limit: 1000 });
      for (const k of page.keys) {
        if (!k.name.endsWith(`:${deviceHash}`)) continue;
        await kv.delete(k.name);
        removed++;
      }
      cursor = page.list_complete ? undefined : page.cursor;
    } while (cursor);
  }
  return removed;
}

export type StoreName = "apple" | "google" | "steam" | "mock";

export interface VerifyRequest {
  store: StoreName;
  productId: string;
  receipt: string;
  transactionId: string;
}

export interface VerifyResult {
  valid: boolean;
  productId: string;
  /** Why a receipt was refused (never includes credentials or raw store responses). */
  reason?: "bad_request" | "not_configured" | "unknown_product" | "replayed" | "store_rejected";
}

/** Product ids the game sells (mirror of Fogbound.Core.StoreCatalog). */
export const PRODUCTS = new Set(["pack1_lamplighter", "seasonal_xmas", "hints_10", "decor_gaslight", "outfit_scarf", "outfit_bowtie"]);
export const CONSUMABLES = new Set(["hints_10"]);

export interface StoreCredentials {
  env: string;
  /** App Store Server API (issuer id, key id, private key, bundle id). */
  appleIssuerId?: string;
  appleKeyId?: string;
  applePrivateKey?: string;
  appleBundleId?: string;
  /** Google Play Developer API service account JSON + package name. */
  googleServiceAccount?: string;
  googlePackage?: string;
}

export function parseVerify(body: unknown): VerifyRequest | null {
  if (!body || typeof body !== "object") return null;
  const b = body as Record<string, unknown>;
  const store = b.store;
  if (store !== "apple" && store !== "google" && store !== "steam" && store !== "mock") return null;
  const productId = typeof b.productId === "string" ? b.productId.slice(0, 64) : "";
  const receipt = typeof b.receipt === "string" ? b.receipt.slice(0, 64_000) : "";
  const transactionId = typeof b.transactionId === "string" ? b.transactionId.slice(0, 128) : "";
  if (!productId || !transactionId) return null;
  return { store, productId, receipt, transactionId };
}

/**
 * Verifies one purchase. Dev accepts every well-formed receipt (mock store, sandbox testing). Production verifies with
 * the store; until the owner adds credentials the answer is `not_configured` and the client keeps the purchase pending
 * (it is not lost: the store re-delivers it on next launch).
 * A consumable transaction id is honoured once (replay protection); non-consumables may be re-verified (restore).
 */
export async function verifyPurchase(req: VerifyRequest, creds: StoreCredentials, kv: KvLike, device: string): Promise<VerifyResult> {
  if (!PRODUCTS.has(req.productId)) return { valid: false, productId: req.productId, reason: "unknown_product" };
  const replayKey = `iap:${req.store}:${req.transactionId}`;
  if (CONSUMABLES.has(req.productId)) {
    const seen = await kv.get(replayKey);
    if (seen && seen !== device) return { valid: false, productId: req.productId, reason: "replayed" };
  }

  let ok = false;
  if (creds.env === "dev") ok = true;
  else if (req.store === "apple") {
    if (!creds.appleIssuerId || !creds.appleKeyId || !creds.applePrivateKey || !creds.appleBundleId)
      return { valid: false, productId: req.productId, reason: "not_configured" };
    // TODO(owner credentials): App Store Server API — sign an ES256 JWT (issuer/key id/private key), then
    // GET https://api.storekit.itunes.apple.com/inApps/v1/transactions/{transactionId}; decode the signed
    // transaction, check bundleId === appleBundleId and productId === req.productId.
    return { valid: false, productId: req.productId, reason: "not_configured" };
  } else if (req.store === "google") {
    if (!creds.googleServiceAccount || !creds.googlePackage) return { valid: false, productId: req.productId, reason: "not_configured" };
    // TODO(owner credentials): Google Play Developer API — OAuth with the service account, then
    // GET purchases.products.get(packageName, productId, token=req.receipt); require purchaseState === 0.
    return { valid: false, productId: req.productId, reason: "not_configured" };
  } else if (req.store === "steam") {
    // Steam DLC ownership is checked on the client with the Steamworks API (BIsDlcInstalled); no receipt here.
    return { valid: false, productId: req.productId, reason: "not_configured" };
  }
  if (!ok) return { valid: false, productId: req.productId, reason: "store_rejected" };
  await kv.put(replayKey, device, { expirationTtl: 400 * 86400 });
  return { valid: true, productId: req.productId };
}

export interface ReportRecord {
  at: number;
  [k: string]: unknown;
}

/** Reported replies newer than `since` (ms), oldest first, at most `limit`. Keys are `report:<ms>:<device>`. */
export async function listReports(kv: KvLike, since: number, limit: number): Promise<ReportRecord[]> {
  const out: ReportRecord[] = [];
  let cursor: string | undefined;
  do {
    const page = await kv.list({ prefix: "report:", cursor, limit: 1000 });
    for (const k of page.keys) {
      const at = Number(k.name.split(":")[1]);
      if (!(at > since)) continue;
      const raw = await kv.get(k.name);
      if (!raw) continue;
      try {
        out.push({ at, ...(JSON.parse(raw) as Record<string, unknown>) });
      } catch {
        // skip a corrupt record
      }
      if (out.length >= limit) return out.sort((a, b) => a.at - b.at);
    }
    cursor = page.list_complete ? undefined : page.cursor;
  } while (cursor);
  return out.sort((a, b) => a.at - b.at);
}
