/**
 * Player sessions for the optional AI features. The app signs in anonymously with Unity Authentication and presents
 * that access token once; the Worker checks it against Unity's published keys and answers with its own short token
 * (HS256, `jose`). The session identity is a hash of the Unity player id: no device id, and stable enough for
 * "Delete my data" to find what an earlier session stored.
 *
 * DECISION: Unity's documentation site was not reachable while this was written. The key URL and the claim names (iss,
 * exp, sub, project_id, envName, upid, idd) come from Unity's support article; the exact values of `iss` and `aud` are
 * defaults to confirm against one real token, and each can be overridden by a var (docs/release/COMMERCE_SERVER.md).
 */
import { createRemoteJWKSet, customFetch, errors, jwtVerify, SignJWT, type JWTVerifyGetKey } from "jose";
import { isKeyFetchFailure } from "./commerce/notify.ts";
import { filled, isDev, origins, type Env } from "./env.ts";
import { hmac, sameSecret } from "./http.ts";

export const SESSION_MS = 15 * 60_000;
const AUDIENCE = "fogbound-ai";
const UNITY_ISSUER = "https://player-auth.services.api.unity.com";

export type SessionResult = { player: string } | { error: "player_token_required" | "player_token_invalid"; status: 401 } | { error: "not_configured" | "unavailable"; status: 503 };

export const sessionConfigured = (env: Env): boolean => (env.SESSION_SECRET ?? "").length >= 32;

let unityKeys: { url: string; keys: JWTVerifyGetKey } | undefined;

/** Who is asking for a session. `deviceId` is honoured in development only. */
export async function identify(env: Env, token: string, deviceId: unknown, fetchFn: typeof fetch, now: number): Promise<SessionResult> {
  if (!sessionConfigured(env)) return { error: "not_configured", status: 503 };
  // Development: open while no DEV_TOKEN is set, otherwise that token (or a Unity one) is needed.
  if (isDev(env) && (env.DEV_TOKEN ? await sameSecret(token, env.DEV_TOKEN) : !token)) {
    const id = String(deviceId ?? "").replace(/[^A-Za-z0-9_-]/g, "").slice(0, 64) || "dev-device";
    return { player: await hmac(env.SESSION_SECRET!, `dev|${id}`) };
  }
  if (!token) return { error: "player_token_required", status: 401 };
  const project = filled(env.UNITY_PROJECT_ID);
  if (!project) return { error: "not_configured", status: 503 };
  const url = origins(env).unityJwks;
  if (unityKeys?.url !== url) unityKeys = { url, keys: createRemoteJWKSet(new URL(url), { [customFetch]: fetchFn }) };
  try {
    const { payload } = await jwtVerify(token, unityKeys.keys, {
      issuer: env.UNITY_ISSUER || UNITY_ISSUER,
      audience: env.UNITY_AUDIENCE || `upid:${project}`,
      algorithms: ["RS256", "ES256"],
      requiredClaims: ["exp", "sub"],
      currentDate: new Date(now),
    });
    const audiences = ([] as string[]).concat(payload.aud ?? []);
    const wrongProject = payload.project_id !== undefined && payload.project_id !== project;
    const wrongEnvironment = env.UNITY_ENVIRONMENT && !audiences.includes(`envName:${env.UNITY_ENVIRONMENT}`);
    if (!payload.sub || wrongProject || wrongEnvironment) return { error: "player_token_invalid", status: 401 };
    return { player: await hmac(env.SESSION_SECRET!, `unity|${payload.sub}`) };
  } catch (e) {
    return isKeyFetchFailure(e) ? { error: "unavailable", status: 503 } : { error: "player_token_invalid", status: 401 };
  }
}

const key = (env: Env): Uint8Array => new TextEncoder().encode(env.SESSION_SECRET);

export async function issue(env: Env, player: string, now: number): Promise<{ token: string; expiresAt: number }> {
  const exp = Math.floor((now + SESSION_MS) / 1000);
  const token = await new SignJWT().setProtectedHeader({ alg: "HS256" }).setSubject(player).setAudience(AUDIENCE).setIssuedAt(Math.floor(now / 1000)).setExpirationTime(exp).sign(key(env));
  return { token, expiresAt: exp * 1000 };
}

/** The player of a session token, or null. There is no static token here, in any environment. */
export async function authenticate(env: Env, token: string, now: number): Promise<string | null> {
  if (!sessionConfigured(env) || !token) return null;
  try {
    const { payload } = await jwtVerify(token, key(env), { audience: AUDIENCE, algorithms: ["HS256"], requiredClaims: ["exp", "sub"], currentDate: new Date(now) });
    return payload.sub ?? null;
  } catch (e) {
    if (e instanceof errors.JOSEError) return null;
    throw e;
  }
}
