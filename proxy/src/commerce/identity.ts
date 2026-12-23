/** Entitlement ids (HMAC) and the encrypted store identity kept next to them (JWE, `jose`). */
import { CompactEncrypt, compactDecrypt } from "jose";
import type { Env } from "../env.ts";
import { hmac } from "../http.ts";
import type { Environment, StoreName } from "./types.ts";

export const ENTITLEMENT_ID = /^[A-Za-z0-9_-]{43}$/;

/**
 * Apple numbers sandbox and production separately, so the environment is part of an Apple identity. Google purchase
 * tokens are globally unique and a notification does not say whether a purchase was a test, so there it is not.
 */
export const entitlementId = (secret: string, store: StoreName, environment: Environment, identity: string): Promise<string> =>
  hmac(secret, `entitlement|v1|${store === "apple" ? `apple|${environment}` : store}|${identity}`);

function keyBytes(b64: string | undefined): Uint8Array | null {
  if (!b64) return null;
  try {
    const raw = Uint8Array.from(atob(b64.trim()), (c) => c.charCodeAt(0));
    return raw.length === 32 ? raw : null;
  } catch {
    return null;
  }
}

/** Both secrets are present and usable. Without them nothing can be granted, so callers answer `retry`. */
export const ledgerConfigured = (env: Env): boolean => (env.ENTITLEMENT_SECRET ?? "").length >= 32 && keyBytes(env.LEDGER_KEY) !== null;

export async function seal(env: Env, identity: string): Promise<string> {
  const key = keyBytes(env.LEDGER_KEY);
  if (!key) throw new Error("LEDGER_KEY");
  return new CompactEncrypt(new TextEncoder().encode(identity)).setProtectedHeader({ alg: "dir", enc: "A256GCM" }).encrypt(key);
}

export async function open(env: Env, sealed: string): Promise<string> {
  for (const b64 of [env.LEDGER_KEY, env.LEDGER_KEY_PREVIOUS]) {
    const key = keyBytes(b64);
    if (!key) continue;
    try {
      const { plaintext } = await compactDecrypt(sealed, key, { keyManagementAlgorithms: ["dir"], contentEncryptionAlgorithms: ["A256GCM"] });
      return new TextDecoder().decode(plaintext);
    } catch {
      // Not this key: try the previous one.
    }
  }
  throw new Error("LEDGER_KEY does not open a ledger row");
}
