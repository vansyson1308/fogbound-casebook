/**
 * Google Play: Android Publisher API v3, `purchases.productsv2.getproductpurchasev2`, the method Google's one-time
 * product guide now names (it takes the token alone and reports named states). Read-only: this Worker never
 * acknowledges and never consumes.
 * https://developer.android.com/google/play/billing/lifecycle/one-time
 */
import { importPKCS8, SignJWT } from "jose";
import { isOn, origins, type Env } from "../env.ts";
import { STORE_TIMEOUT_MS, type StoreIo } from "./apple.ts";
import { rejected, retry, type StoreAnswer } from "./types.ts";

interface ServiceAccount {
  client_email: string;
  private_key: string;
}

/** Access tokens by service account, for the life of the isolate. Only finished tokens are shared between requests. */
const tokens = new Map<string, { value: string; expiresAt: number }>();
export const forgetGoogleTokens = (): void => tokens.clear();

function serviceAccount(env: Env): ServiceAccount | null {
  try {
    const a = JSON.parse(env.GOOGLE_SERVICE_ACCOUNT ?? "") as Partial<ServiceAccount>;
    return a.client_email && a.private_key ? { client_email: a.client_email, private_key: a.private_key } : null;
  } catch {
    return null;
  }
}

export const googleConfigured = (env: Env): boolean => serviceAccount(env) !== null && /^[a-zA-Z]\w*(\.[a-zA-Z]\w*)+$/.test(env.GOOGLE_PACKAGE ?? "");

type Reply = { ok: true; body: Record<string, unknown> } | { ok: false; status: number; reasons: string[]; answer: StoreAnswer };

async function accessToken(io: StoreIo): Promise<string | StoreAnswer> {
  const account = serviceAccount(io.env);
  if (!account) return retry("not_configured");
  const cached = tokens.get(account.client_email);
  if (cached && cached.expiresAt - 60_000 > io.now()) return cached.value;
  let assertion: string;
  try {
    const key = await importPKCS8(account.private_key, "RS256");
    const iat = Math.floor(io.now() / 1000);
    assertion = await new SignJWT({ scope: "https://www.googleapis.com/auth/androidpublisher" })
      .setProtectedHeader({ alg: "RS256", typ: "JWT" })
      .setIssuer(account.client_email)
      .setAudience("https://oauth2.googleapis.com/token")
      .setIssuedAt(iat)
      .setExpirationTime(iat + 3600)
      .sign(key);
  } catch {
    return retry("not_configured");
  }
  try {
    const res = await io.fetch(`${origins(io.env).googleOAuth}/token`, {
      method: "POST",
      headers: { "content-type": "application/x-www-form-urlencoded" },
      body: new URLSearchParams({ grant_type: "urn:ietf:params:oauth:grant-type:jwt-bearer", assertion }).toString(),
      redirect: "manual",
      signal: AbortSignal.timeout(STORE_TIMEOUT_MS),
    });
    if (!res.ok) {
      await res.body?.cancel();
      return retry(res.status >= 500 || res.status === 429 ? "store_unavailable" : "not_configured");
    }
    const t = (await res.json()) as { access_token?: string; expires_in?: number };
    if (!t.access_token) return retry("store_unavailable");
    tokens.set(account.client_email, { value: t.access_token, expiresAt: io.now() + (t.expires_in ?? 0) * 1000 });
    return t.access_token;
  } catch {
    return retry("store_unavailable");
  }
}

async function call(io: StoreIo, path: string): Promise<Reply> {
  const token = await accessToken(io);
  if (typeof token !== "string") return { ok: false, status: 0, reasons: [], answer: token };
  try {
    const res = await io.fetch(`${origins(io.env).googleApi}/androidpublisher/v3/applications/${encodeURIComponent(io.env.GOOGLE_PACKAGE!)}/purchases/${path}`, {
      headers: { authorization: `Bearer ${token}`, accept: "application/json" },
      redirect: "manual",
      signal: AbortSignal.timeout(STORE_TIMEOUT_MS),
    });
    if (res.status === 200) return { ok: true, body: (await res.json()) as Record<string, unknown> };
    // The token may have been revoked before its expiry: do not reuse it.
    if (res.status === 401) tokens.clear();
    const e = (await res.json().catch(() => null)) as { error?: { errors?: { reason?: string }[] } } | null;
    const reasons = (e?.error?.errors ?? []).map((x) => String(x?.reason ?? ""));
    const quota = reasons.some((r) => /quota|ratelimit/i.test(r));
    const config = (res.status === 401 || res.status === 403) && !quota;
    return { ok: false, status: res.status, reasons, answer: retry(config ? "not_configured" : "store_unavailable", Number(res.headers.get("retry-after")) || undefined) };
  } catch {
    return { ok: false, status: 0, reasons: [], answer: retry("store_unavailable") };
  }
}

/**
 * Asks Google about one purchase token. `checkVoided`: a notification said the purchase was voided, so the voided list
 * is read too when the purchase still looks paid.
 */
export async function askGoogle(io: StoreIo, purchaseToken: string, checkVoided = false): Promise<StoreAnswer> {
  if (!googleConfigured(io.env)) return retry("not_configured");
  const askedAt = io.now();
  const r = await call(io, `productsv2/tokens/${encodeURIComponent(purchaseToken)}`);
  if (!r.ok) {
    // Only reasons that are clearly about this token are final. A bare 400/404 is not: a wrong package name in our own
    // settings also answers 404 (applicationNotFound), and that must never cost a player a purchase.
    if (r.reasons.includes("purchaseTokenDoesNotMatchPackageName")) return rejected("wrong_bundle");
    if (r.reasons.includes("purchaseTokenNotFound") || r.reasons.includes("purchaseTokenNoLongerValid")) return rejected("unknown_transaction");
    if (r.status === 400 && r.reasons.length === 1 && r.reasons[0] === "invalid") return rejected("unknown_transaction");
    return r.answer;
  }
  const state = (r.body.purchaseStateContext as { purchaseState?: string } | undefined)?.purchaseState;
  const lines = (Array.isArray(r.body.productLineItem) ? r.body.productLineItem : []) as { productId?: string; productOfferDetails?: { refundableQuantity?: number } }[];
  const productIds = lines.map((l) => l?.productId).filter((p): p is string => typeof p === "string");
  if (productIds.length === 0 || (state !== "PENDING" && state !== "CANCELLED" && state !== "PURCHASED")) return retry("store_unavailable");
  const environment = r.body.testPurchaseContext ? "sandbox" : "production";
  if (environment === "sandbox" && !isOn(io.env.ALLOW_SANDBOX)) return rejected("sandbox_not_allowed");
  const statement = { identity: purchaseToken, productIds, environment, observedAt: askedAt } as const;
  if (state === "PENDING") return { kind: "pending", ...statement };
  if (state === "CANCELLED") return { kind: "revoked", ...statement };
  // PURCHASED but refunded: productsv2 only hints at it (nothing left to refund), and a refund without "revoke" leaves
  // the player the product. The voided list is where Google says that access should end.
  if (checkVoided || lines.every((l) => l?.productOfferDetails?.refundableQuantity === 0)) {
    const voided = await listVoided(io, askedAt - VOIDED_LOOKBACK_MS, 3);
    if (!voided) return retry("store_unavailable");
    if (voided.tokens.includes(purchaseToken)) return { kind: "revoked", voided: true, ...statement };
  }
  return { kind: "owned", ...statement };
}

/** Google keeps the list for 30 days; a little less avoids an out-of-range start time. */
export const VOIDED_LOOKBACK_MS = 29.5 * 86400_000;

/** Purchase tokens Google lists as voided since `startTime`, at most `maxPages` pages. Null when Google did not answer. */
export async function listVoided(io: StoreIo, startTime: number, maxPages: number): Promise<{ tokens: string[]; complete: boolean } | null> {
  if (!googleConfigured(io.env)) return null;
  const found: string[] = [];
  let page = "";
  for (let i = 0; i < maxPages; i++) {
    const q = new URLSearchParams(page ? { token: page } : { startTime: String(Math.floor(startTime)) });
    const r = await call(io, `voidedpurchases?${q}`);
    if (!r.ok) return null;
    for (const v of (Array.isArray(r.body.voidedPurchases) ? r.body.voidedPurchases : []) as { purchaseToken?: string }[]) {
      if (typeof v?.purchaseToken === "string") found.push(v.purchaseToken);
    }
    page = (r.body.tokenPagination as { nextPageToken?: string } | undefined)?.nextPageToken ?? "";
    if (!page) return { tokens: found, complete: true };
  }
  return { tokens: found, complete: false };
}
