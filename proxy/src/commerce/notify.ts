/**
 * Store notifications are hints. The Worker takes only the purchase identity from them, ignores purchases it has no
 * record of (a later verify asks the store anyway), and asks the store about the rest. The store's current answer
 * decides, so delivery order does not matter. An event is remembered only after it was handled, so a failed one is
 * answered 503 and redelivered: Apple V2 retries at 1, 12, 24, 48 and 72 hours, Pub/Sub until its retention ends.
 * Google's are authenticated. Apple's are not (the signature chain is not checked), so a forged one can at most cause a
 * few store questions a minute about a purchase whose transaction id the sender knows, and leaves nothing in the ledger.
 */
import { createRemoteJWKSet, customFetch, decodeJwt, errors, jwtVerify, type JWTVerifyGetKey } from "jose";
import { filled, origins } from "../env.ts";
import { hmac, json, parseJson } from "../http.ts";
import { entitlementId, ledgerConfigured } from "./identity.ts";
import { recheck, shardOf, type Commerce } from "./service.ts";
import type { Environment, StoreName } from "./types.ts";

export type NotifyOutcome = "ignored" | "duplicate" | "owned" | "revoked" | "unknown" | "retry" | "bad_request" | "unauthorized" | "not_configured";

const STATUS: Partial<Record<NotifyOutcome, number>> = { retry: 503, not_configured: 503, bad_request: 400, unauthorized: 401 };
export const notifyResponse = (o: NotifyOutcome): Response => json({ result: o }, STATUS[o] ?? 200);

async function handle(c: Commerce, store: StoreName, environment: Environment, identity: string, eventId: string, checkVoided: boolean): Promise<NotifyOutcome> {
  const id = await entitlementId(c.env.ENTITLEMENT_SECRET!, store, environment, identity);
  const shard = shardOf(c, id);
  const row = (await shard.get([id]))[0];
  if (!row) return "ignored";
  const event = await hmac(c.env.ENTITLEMENT_SECRET!, `event|${store}|${eventId}`);
  if (await shard.hasEvent(event)) return "duplicate";
  if (store === "apple" && !(await c.mayFollowHint(id))) {
    await shard.checkAt(id, c.now());
    return "retry";
  }
  const state = await recheck(c, row, { checkVoided, hinted: true });
  if (state === "retry") {
    // Do not depend on redelivery alone: the sweep picks it up too.
    await shard.checkAt(id, c.now());
    return "retry";
  }
  if (store === "google" || state !== row.state) await shard.addEvent(event, c.now());
  return state;
}

/** App Store Server Notifications V2: `{ signedPayload }`, decoded without trusting it. */
export async function notifyApple(c: Commerce, body: Record<string, unknown> | null): Promise<NotifyOutcome> {
  if (!ledgerConfigured(c.env)) return "not_configured";
  if (typeof body?.signedPayload !== "string") return "bad_request";
  try {
    const p = decodeJwt(body.signedPayload);
    const data = p.data as { bundleId?: string; environment?: string; signedTransactionInfo?: string } | undefined;
    if (!data?.signedTransactionInfo || data.bundleId !== c.env.APPLE_BUNDLE_ID) return "ignored";
    const environment = data.environment === "Production" ? "production" : data.environment === "Sandbox" ? "sandbox" : null;
    const identity = decodeJwt(data.signedTransactionInfo).originalTransactionId;
    if (!environment || typeof identity !== "string" || typeof p.notificationUUID !== "string") return "ignored";
    return await handle(c, "apple", environment, identity, p.notificationUUID, false);
  } catch (e) {
    if (e instanceof errors.JOSEError) return "bad_request";
    throw e;
  }
}

let googleKeys: { url: string; keys: JWTVerifyGetKey } | undefined;

async function pushIsAuthentic(c: Commerce, token: string): Promise<NotifyOutcome | true> {
  const audience = filled(c.env.GOOGLE_PUSH_AUDIENCE);
  const account = filled(c.env.GOOGLE_PUSH_SERVICE_ACCOUNT);
  if (!audience || !account) return "not_configured";
  const url = origins(c.env).googleCerts;
  if (googleKeys?.url !== url) googleKeys = { url, keys: createRemoteJWKSet(new URL(url), { [customFetch]: c.fetch }) };
  try {
    const { payload } = await jwtVerify(token, googleKeys.keys, {
      issuer: ["https://accounts.google.com", "accounts.google.com"],
      audience,
      algorithms: ["RS256"],
      requiredClaims: ["exp", "email"],
      currentDate: new Date(c.now()),
    });
    return payload.email === account && payload.email_verified === true ? true : "unauthorized";
  } catch (e) {
    return isKeyFetchFailure(e) ? "retry" : "unauthorized";
  }
}

/** The key set could not be fetched: our problem or the issuer's, not a bad token. */
export const isKeyFetchFailure = (e: unknown): boolean =>
  !(e instanceof errors.JOSEError) || e instanceof errors.JWKSTimeout || e instanceof errors.JWKSInvalid || e.code === "ERR_JOSE_GENERIC";

/** Real-time developer notifications: an authenticated Pub/Sub push around a base64 DeveloperNotification. */
export async function notifyGoogle(c: Commerce, token: string, body: Record<string, unknown> | null): Promise<NotifyOutcome> {
  if (!ledgerConfigured(c.env)) return "not_configured";
  const auth = await pushIsAuthentic(c, token);
  if (auth !== true) return auth;
  const message = body?.message as { data?: string; messageId?: string } | undefined;
  if (typeof message?.data !== "string" || typeof message.messageId !== "string") return "bad_request";
  let n: Record<string, unknown> | null;
  try {
    n = parseJson(new TextDecoder().decode(Uint8Array.from(atob(message.data), (ch) => ch.charCodeAt(0))));
  } catch {
    return "bad_request";
  }
  if (!n) return "bad_request";
  if (n.packageName !== c.env.GOOGLE_PACKAGE) return "ignored";
  const voided = n.voidedPurchaseNotification as { purchaseToken?: string } | undefined;
  const purchaseToken = voided?.purchaseToken ?? (n.oneTimeProductNotification as { purchaseToken?: string } | undefined)?.purchaseToken;
  if (typeof purchaseToken !== "string") return "ignored";
  return handle(c, "google", "production", purchaseToken, message.messageId, voided !== undefined);
}
