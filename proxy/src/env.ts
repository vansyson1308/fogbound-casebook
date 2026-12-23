/** Worker environment: bindings, secrets and vars, plus the few helpers that decide what an environment may do. */
import type { EntitlementLedger, RateLimiter, SpendLedger } from "./do.ts";

export interface Env {
  KV: KVNamespace;
  RATE: DurableObjectNamespace<RateLimiter>;
  LEDGER: DurableObjectNamespace<EntitlementLedger>;
  SPEND: DurableObjectNamespace<SpendLedger>;

  /** "dev" | "staging" | "production". Anything else, including unset, gets production rules. */
  ENV?: string;

  // ---- commerce ----
  /** HMAC key of entitlement ids. Never rotate it: ids already stored on devices depend on it. */
  ENTITLEMENT_SECRET?: string;
  /** Base64 of 32 random bytes: encrypts store identities at rest. Rotate through LEDGER_KEY_PREVIOUS. */
  LEDGER_KEY?: string;
  LEDGER_KEY_PREVIOUS?: string;
  ALLOW_SANDBOX?: string;
  APPLE_ISSUER_ID?: string;
  APPLE_KEY_ID?: string;
  APPLE_PRIVATE_KEY?: string;
  APPLE_BUNDLE_ID?: string;
  /** "true" only before the first App Store release; see apple.ts. */
  APPLE_UNRELEASED_APP?: string;
  GOOGLE_SERVICE_ACCOUNT?: string;
  GOOGLE_PACKAGE?: string;
  GOOGLE_PUSH_AUDIENCE?: string;
  GOOGLE_PUSH_SERVICE_ACCOUNT?: string;
  COMMERCE_PER_IP_10_MIN?: string;
  COMMERCE_GLOBAL_10_MIN?: string;
  RECONCILE_MAX_CHECKS?: string;

  // ---- player session ----
  SESSION_SECRET?: string;
  UNITY_PROJECT_ID?: string;
  UNITY_ISSUER?: string;
  UNITY_JWKS_URL?: string;
  UNITY_AUDIENCE?: string;
  UNITY_ENVIRONMENT?: string;
  /** Static bearer for local development. Ignored unless ENV is "dev". */
  DEV_TOKEN?: string;

  // ---- optional AI ----
  AI_ENABLED?: string;
  ANTHROPIC_API_KEY?: string;
  OPENAI_API_KEY?: string;
  DEEPGRAM_API_KEY?: string;
  MODEL_PRIMARY?: string;
  MODEL_FALLBACK?: string;
  MAX_TOKENS?: string;
  THINKING?: string;
  EFFORT?: string;
  DAILY_BUDGET_USD?: string;
  STT_USD_PER_MIN?: string;
  CALLS_PER_12_MIN?: string;
  CALLS_PER_HOUR?: string;
  AI_GATEWAY_BASE?: string;
  /** Bearer for GET /v1/reports (moderation review export). Unset = export disabled. */
  ADMIN_TOKEN?: string;

  // ---- local fakes, honoured only with ENV=dev and a loopback address ----
  TEST_APPLE_PRODUCTION_ORIGIN?: string;
  TEST_APPLE_SANDBOX_ORIGIN?: string;
  TEST_GOOGLE_ORIGIN?: string;
  TEST_UNITY_JWKS_ORIGIN?: string;
}

export const isDev = (env: Pick<Env, "ENV">): boolean => env.ENV === "dev";
export const isOn = (v: string | undefined): boolean => v === "true";

/** A var the owner has filled in, or "" while it still holds its placeholder. */
export const filled = (v: string | undefined): string => (v && !v.startsWith("REPLACE_WITH_") ? v : "");

/** A positive number from a var, or the fallback when it is missing or not a number. */
export function num(v: string | undefined, fallback: number): number {
  const n = Number(v);
  return v !== undefined && v !== "" && Number.isFinite(n) && n >= 0 ? n : fallback;
}

export interface Origins {
  appleProduction: string;
  appleSandbox: string;
  googleApi: string;
  googleOAuth: string;
  googleCerts: string;
  unityJwks: string;
}

const LOOPBACK = /^http:\/\/(127\.0\.0\.1|localhost)(:\d{1,5})?$/;

/** Where the stores live. A fake origin needs both ENV=dev and a loopback URL, so production cannot be redirected. */
export function origins(env: Env): Origins {
  const pick = (test: string | undefined, real: string): string => (isDev(env) && test && LOOPBACK.test(test) ? test : real);
  const unity = pick(env.TEST_UNITY_JWKS_ORIGIN, "");
  return {
    appleProduction: pick(env.TEST_APPLE_PRODUCTION_ORIGIN, "https://api.storekit.apple.com"),
    appleSandbox: pick(env.TEST_APPLE_SANDBOX_ORIGIN, "https://api.storekit-sandbox.apple.com"),
    googleApi: pick(env.TEST_GOOGLE_ORIGIN, "https://androidpublisher.googleapis.com"),
    googleOAuth: pick(env.TEST_GOOGLE_ORIGIN, "https://oauth2.googleapis.com"),
    googleCerts: pick(env.TEST_GOOGLE_ORIGIN, "https://www.googleapis.com") + "/oauth2/v3/certs",
    unityJwks: unity ? `${unity}/.well-known/jwks.json` : env.UNITY_JWKS_URL || "https://player-auth.services.api.unity.com/.well-known/jwks.json",
  };
}
