/**
 * Apple: App Store Server API, Get Transaction Info.
 * https://developer.apple.com/documentation/appstoreserverapi/get-transaction-info
 *
 * Apple's own Node library does not start in workerd (its jsrsasign dependency draws random numbers at module load,
 * which Workers forbid), so the documented REST call is made here with a `jose` ES256 token. The signed transaction is
 * decoded, not re-verified: it arrives over TLS straight from Apple's host.
 */
import { decodeJwt, importPKCS8, SignJWT } from "jose";
import { isOn, origins, type Env } from "../env.ts";
import { rejected, retry, type Environment, type StoreAnswer } from "./types.ts";

export interface StoreIo {
  env: Env;
  fetch: typeof fetch;
  now: () => number;
}

export const STORE_TIMEOUT_MS = 8000;

const TRANSACTION_ID_NOT_FOUND = 4040010;
/** 400 answers that are about the id itself: InvalidTransactionIdError, AppTransactionIdNotSupportedError. */
const BAD_TRANSACTION_ID = new Set([4000006, 4000048]);
/** ASSIGNED (organisation or group) and FAMILY_SHARED are access Apple says the person has. */
const OWNERSHIP = new Set(["PURCHASED", "FAMILY_SHARED", "ASSIGNED"]);

type Lookup = { kind: "found"; info: Record<string, unknown> } | { kind: "not_found" } | { kind: "unauthorized" } | StoreAnswer;

async function lookup(io: StoreIo, environment: Environment, transactionId: string): Promise<Lookup> {
  const { env } = io;
  let token: string;
  try {
    const key = await importPKCS8(env.APPLE_PRIVATE_KEY!.replace(/\\n/g, "\n"), "ES256");
    const iat = Math.floor(io.now() / 1000);
    token = await new SignJWT({ bid: env.APPLE_BUNDLE_ID! })
      .setProtectedHeader({ alg: "ES256", kid: env.APPLE_KEY_ID!, typ: "JWT" })
      .setIssuer(env.APPLE_ISSUER_ID!)
      .setAudience("appstoreconnect-v1")
      .setIssuedAt(iat)
      .setExpirationTime(iat + 300)
      .sign(key);
  } catch {
    return retry("not_configured");
  }
  const o = origins(env);
  let res: Response;
  let body: Record<string, unknown>;
  try {
    res = await io.fetch(`${environment === "production" ? o.appleProduction : o.appleSandbox}/inApps/v1/transactions/${encodeURIComponent(transactionId)}`, {
      headers: { authorization: `Bearer ${token}`, accept: "application/json" },
      redirect: "manual",
      signal: AbortSignal.timeout(STORE_TIMEOUT_MS),
    });
    if (res.status === 401 || res.status === 403) {
      await res.body?.cancel();
      return { kind: "unauthorized" };
    }
    body = (await res.json()) as Record<string, unknown>;
  } catch {
    return retry("store_unavailable");
  }
  if (res.status === 200 && typeof body.signedTransactionInfo === "string") {
    try {
      return { kind: "found", info: decodeJwt(body.signedTransactionInfo) };
    } catch {
      return retry("store_unavailable");
    }
  }
  if (res.status === 404 && body.errorCode === TRANSACTION_ID_NOT_FOUND) return { kind: "not_found" };
  if (res.status === 400 && BAD_TRANSACTION_ID.has(Number(body.errorCode))) return rejected("unknown_transaction");
  // Apple sends Retry-After as a UNIX time in milliseconds.
  const at = Number(res.headers.get("retry-after"));
  return retry("store_unavailable", res.status === 429 && at > 0 ? (at - io.now()) / 1000 : undefined);
}

export function appleConfigured(env: Env): boolean {
  return Boolean(env.APPLE_ISSUER_ID && env.APPLE_KEY_ID && env.APPLE_PRIVATE_KEY && env.APPLE_BUNDLE_ID);
}

/**
 * Asks Apple about one transaction. A new purchase is looked up in production first and in the sandbox only after
 * production's documented not-found error. A recorded purchase (`known`) is asked about where it was found.
 */
export async function askApple(io: StoreIo, transactionId: string, known?: Environment): Promise<StoreAnswer> {
  const { env } = io;
  if (!appleConfigured(env)) return retry("not_configured");
  const sandboxAllowed = isOn(env.ALLOW_SANDBOX);
  let environment: Environment = known ?? "production";
  let r = await lookup(io, environment, transactionId);
  if (!known && sandboxAllowed) {
    if (r.kind === "not_found") {
      environment = "sandbox";
      r = await lookup(io, environment, transactionId);
    } else if (r.kind === "unauthorized" && isOn(env.APPLE_UNRELEASED_APP)) {
      // DECISION: developers report that production answers 401 until the app's first release, which would block the
      // very purchase App Review makes. This opt-in switch lets a sandbox "found" count meanwhile. Production never
      // answered, so a sandbox "not found" proves nothing and stays `retry`.
      const s = await lookup(io, "sandbox", transactionId);
      if (s.kind === "found") {
        environment = "sandbox";
        r = s;
      }
    }
  }
  if (r.kind === "unauthorized") return retry("not_configured");
  if (r.kind === "not_found") return rejected("unknown_transaction");
  if (r.kind !== "found") return r;

  const t = r.info;
  if (t.bundleId !== env.APPLE_BUNDLE_ID) return rejected("wrong_bundle");
  if (t.type !== "Non-Consumable") return rejected("wrong_product");
  const identity = t.originalTransactionId;
  const consistent =
    typeof identity === "string" && identity !== "" && typeof t.productId === "string" &&
    (t.transactionId === transactionId || identity === transactionId) &&
    t.environment === (environment === "production" ? "Production" : "Sandbox") &&
    OWNERSHIP.has(String(t.inAppOwnershipType));
  // An answer this version cannot interpret is not evidence against the player.
  if (!consistent) return retry("store_unavailable");
  return {
    kind: t.revocationDate === undefined || t.revocationDate === null ? "owned" : "revoked",
    identity,
    productIds: [t.productId as string],
    environment,
    observedAt: typeof t.signedDate === "number" ? t.signedDate : io.now(),
  };
}
