/**
 * Fake Apple, Google and Unity services for tests. They check what a real one would (JWT signature and claims, OAuth
 * bearer, package name) and answer in the documented shapes. The same handler backs the unit tests (as `fetch`) and
 * the workerd tests (as a local HTTP server).
 */
import { exportJWK, exportPKCS8, generateKeyPair, jwtVerify, SignJWT, type CryptoKey } from "jose";

export const BUNDLE = "com.vansyson.fogbound";
export const PACK = "pack1_lamplighter";
export const PUSH_AUDIENCE = "https://worker.example/v1/commerce/notify/google";
export const PUSH_ACCOUNT = "push@example.iam.gserviceaccount.com";
export const UNITY_PROJECT = "11111111-2222-3333-4444-555555555555";
export const UNITY_ISS = "https://player-auth.services.api.unity.com";

export interface AppleTx {
  transactionId: string;
  originalTransactionId?: string;
  bundleId?: string;
  productId?: string;
  type?: string;
  inAppOwnershipType?: string;
  revocationDate?: number;
  environment?: string;
  signedDate?: number;
}

export type Fault = number | "timeout" | "garbage" | ((attempt: number) => Response | Promise<Response>);

const reply = (body: unknown, status = 200, headers: Record<string, string> = {}): Response =>
  new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json", ...headers } });
const googleError = (code: number, reason: string, message = reason): Response =>
  reply({ error: { code, message, errors: [{ message, domain: "androidpublisher", reason }] } }, code);

export async function createStores() {
  const [apple, google, push, unity, stranger] = await Promise.all([
    generateKeyPair("ES256", { extractable: true }),
    generateKeyPair("RS256", { extractable: true }),
    generateKeyPair("RS256", { extractable: true }),
    generateKeyPair("RS256", { extractable: true }),
    generateKeyPair("RS256", { extractable: true }),
  ]);
  const jwks = async (key: CryptoKey, kid: string) => ({ keys: [{ ...(await exportJWK(key)), kid, alg: "RS256", use: "sig" }] });

  const s = {
    apple: { production: new Map<string, AppleTx>(), sandbox: new Map<string, AppleTx>() },
    /** purchaseToken → ProductPurchaseV2 body */
    google: new Map<string, Record<string, unknown>>(),
    voided: [] as string[],
    fault: {} as Partial<Record<"apple.production" | "apple.sandbox" | "google" | "google.token" | "google.voided" | "unity" | "certs", Fault>>,
    calls: [] as string[],
    googlePackage: BUNDLE,
    /** Back to empty, same keys: the Worker caches key sets for the life of the process. */
    reset(): void {
      s.apple.production.clear();
      s.apple.sandbox.clear();
      s.google.clear();
      s.voided = [];
      s.fault = {};
      s.calls.length = 0;
    },
    count: (prefix: string): number => s.calls.filter((c) => c.startsWith(prefix)).length,
  };

  async function faulty(name: keyof typeof s.fault): Promise<Response | null> {
    const f = s.fault[name];
    if (f === undefined) return null;
    if (f === "timeout") throw new DOMException("timed out", "TimeoutError");
    if (f === "garbage") return new Response("<html>gateway</html>", { status: 200 });
    if (typeof f === "function") return f(s.count(name));
    return reply(f === 401 ? {} : { error: { code: f } }, f);
  }

  const jws = (claims: Record<string, unknown>): Promise<string> =>
    new SignJWT(claims).setProtectedHeader({ alg: "ES256", x5c: [] }).sign(apple.privateKey);

  const appleTx = (tx: AppleTx, environment: string) => ({
    originalTransactionId: tx.transactionId, bundleId: BUNDLE, productId: PACK, type: "Non-Consumable",
    inAppOwnershipType: "PURCHASED", quantity: 1, environment, signedDate: Date.now(), ...tx,
  });

  async function appleApi(env: "production" | "sandbox", path: string, auth: string): Promise<Response> {
    s.calls.push(`apple.${env} ${path}`);
    const f = await faulty(`apple.${env}`);
    if (f) return f;
    try {
      const { payload, protectedHeader } = await jwtVerify(auth.replace("Bearer ", ""), apple.publicKey, { issuer: "ISSUER", audience: "appstoreconnect-v1", typ: "JWT" });
      if (protectedHeader.kid !== "KEYID" || payload.bid !== BUNDLE || payload.exp! - payload.iat! > 3600) return new Response(null, { status: 401 });
    } catch {
      return new Response("Unauthenticated", { status: 401 });
    }
    const id = decodeURIComponent(path.split("/").pop()!);
    const tx = [...s.apple[env].values()].find((t) => t.transactionId === id || t.originalTransactionId === id);
    if (!tx) return reply({ errorCode: 4040010, errorMessage: "Transaction id not found." }, 404);
    return reply({ signedTransactionInfo: await jws(appleTx(tx, env === "production" ? "Production" : "Sandbox")) });
  }

  async function googleApi(req: Request, url: URL): Promise<Response> {
    if (url.pathname === "/oauth2/v3/certs") return (await faulty("certs")) ?? reply(await jwks(push.publicKey, "push-1"));
    if (url.pathname === "/token") {
      s.calls.push("google.token");
      const f = await faulty("google.token");
      if (f) return f;
      const form = new URLSearchParams(await req.text());
      try {
        const { payload } = await jwtVerify(form.get("assertion") ?? "", google.publicKey, { audience: "https://oauth2.googleapis.com/token", issuer: "sa@example.iam.gserviceaccount.com" });
        if (payload.scope !== "https://www.googleapis.com/auth/androidpublisher") throw new Error("scope");
      } catch {
        return reply({ error: "invalid_grant" }, 400);
      }
      return reply({ access_token: "ya29.fake", expires_in: 3599, token_type: "Bearer" });
    }
    const m = /^\/androidpublisher\/v3\/applications\/([^/]+)\/purchases\/(.*)$/.exec(url.pathname);
    if (!m || req.method !== "GET") return reply({ error: { code: 404 } }, 404);
    const voided = m[2] === "voidedpurchases";
    s.calls.push(voided ? "google.voided" : "google.product");
    const f = await faulty(voided ? "google.voided" : "google");
    if (f) return f;
    if (req.headers.get("authorization") !== "Bearer ya29.fake") return googleError(401, "authError");
    if (m[1] !== s.googlePackage) return googleError(404, "applicationNotFound", "No application was found for the given package name.");
    if (voided) {
      const from = Number(url.searchParams.get("token") ?? "0");
      const page = s.voided.slice(from, from + 2).map((purchaseToken) => ({ purchaseToken, voidedReason: 1, kind: "androidpublisher#voidedPurchase" }));
      return reply({ voidedPurchases: page, ...(from + 2 < s.voided.length ? { tokenPagination: { nextPageToken: String(from + 2) } } : {}) });
    }
    const p = s.google.get(decodeURIComponent(m[2].replace("productsv2/tokens/", "")));
    return p ? reply(p) : googleError(404, "purchaseTokenNotFound", "The purchase token was not found.");
  }

  async function handle(service: "apple.production" | "apple.sandbox" | "google" | "unity", req: Request): Promise<Response> {
    const url = new URL(req.url);
    if (service === "google") return googleApi(req, url);
    if (service === "unity") return (await faulty("unity")) ?? reply(await jwks(unity.publicKey, "unity-1"));
    return appleApi(service === "apple.production" ? "production" : "sandbox", url.pathname, req.headers.get("authorization") ?? "");
  }

  const HOSTS: Record<string, Parameters<typeof handle>[0]> = {
    "api.storekit.apple.com": "apple.production", "api.storekit-sandbox.apple.com": "apple.sandbox",
    "androidpublisher.googleapis.com": "google", "oauth2.googleapis.com": "google", "www.googleapis.com": "google",
    "player-auth.services.api.unity.com": "unity",
  };
  const fakeFetch = (async (input: string | URL | Request, init?: RequestInit) => {
    const req = new Request(input as string, init);
    const service = HOSTS[new URL(req.url).host];
    if (!service) throw new TypeError(`unexpected host ${new URL(req.url).host}`);
    return handle(service, req);
  }) as typeof fetch;

  return Object.assign(s, {
    handle,
    fetch: fakeFetch,
    secrets: {
      ENTITLEMENT_SECRET: "test-entitlement-secret-0123456789abcdef",
      LEDGER_KEY: "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=",
      SESSION_SECRET: "test-session-secret-0123456789abcdefghij",
      APPLE_ISSUER_ID: "ISSUER", APPLE_KEY_ID: "KEYID", APPLE_PRIVATE_KEY: await exportPKCS8(apple.privateKey), APPLE_BUNDLE_ID: BUNDLE,
      GOOGLE_SERVICE_ACCOUNT: JSON.stringify({ type: "service_account", client_email: "sa@example.iam.gserviceaccount.com", private_key: await exportPKCS8(google.privateKey) }),
      GOOGLE_PACKAGE: BUNDLE, GOOGLE_PUSH_AUDIENCE: PUSH_AUDIENCE, GOOGLE_PUSH_SERVICE_ACCOUNT: PUSH_ACCOUNT,
      UNITY_PROJECT_ID: UNITY_PROJECT,
    },
    /** App Store Server Notifications V2 body. */
    async appleNotification(tx: AppleTx, o: { uuid?: string; type?: string; environment?: string; bundleId?: string } = {}) {
      const environment = o.environment ?? "Production";
      return {
        signedPayload: await jws({
          notificationType: o.type ?? "REFUND", notificationUUID: o.uuid ?? crypto.randomUUID(), version: "2.0", signedDate: Date.now(),
          data: { bundleId: o.bundleId ?? BUNDLE, environment, signedTransactionInfo: await jws(appleTx(tx, environment)) },
        }),
      };
    },
    /** Pub/Sub push body around a DeveloperNotification. */
    googleNotification(n: Record<string, unknown>, messageId: string = crypto.randomUUID(), packageName = BUNDLE) {
      const data = btoa(JSON.stringify({ version: "1.0", packageName, eventTimeMillis: "1766450000000", ...n }));
      return { message: { data, messageId, attributes: {} }, subscription: "projects/p/subscriptions/s" };
    },
    pushToken: (o: { aud?: string; email?: string; verified?: boolean; iss?: string; exp?: string; forged?: boolean } = {}) =>
      new SignJWT({ email: o.email ?? PUSH_ACCOUNT, email_verified: o.verified ?? true })
        .setProtectedHeader({ alg: "RS256", kid: "push-1" }).setIssuer(o.iss ?? "https://accounts.google.com").setAudience(o.aud ?? PUSH_AUDIENCE)
        .setIssuedAt().setExpirationTime(o.exp ?? "1h").sign((o.forged ? stranger : push).privateKey),
    /** Shape from Unity's published claim names; the values of `iss` and `aud` are assumptions (COMMERCE_SERVER.md). */
    unityToken: (o: { sub?: string; aud?: string[]; iss?: string; exp?: string; project?: string; forged?: boolean } = {}) =>
      new SignJWT({ project_id: o.project ?? UNITY_PROJECT, sign_in_provider: "anonymous", idd: "idd-1" })
        .setProtectedHeader({ alg: "RS256", kid: "unity-1" }).setSubject(o.sub ?? "player-1").setIssuer(o.iss ?? UNITY_ISS)
        .setAudience(o.aud ?? ["idd:idd-1", "envName:production", "envId:e", `upid:${UNITY_PROJECT}`]).setIssuedAt().setExpirationTime(o.exp ?? "1h")
        .sign((o.forged ? stranger : unity).privateKey),
  });
}

export type Stores = Awaited<ReturnType<typeof createStores>>;

/** ProductPurchaseV2, reconstructed from the v3 discovery document (revision 20261216). */
export const googlePurchase = (state = "PURCHASED", o: { product?: string; test?: boolean; refundable?: number } = {}): Record<string, unknown> => ({
  kind: "androidpublisher#productPurchaseV2",
  purchaseStateContext: { purchaseState: state },
  productLineItem: [{ productId: o.product ?? PACK, productOfferDetails: { quantity: 1, consumptionState: "CONSUMPTION_STATE_YET_TO_BE_CONSUMED", ...(o.refundable === undefined ? {} : { refundableQuantity: o.refundable }) } }],
  ...(state === "PENDING" ? {} : { purchaseCompletionTime: "2026-12-20T10:00:00Z", orderId: "GPA.0000-0000-0000-00000" }),
  acknowledgementState: "ACKNOWLEDGEMENT_STATE_PENDING",
  regionCode: "US",
  ...(o.test ? { testPurchaseContext: { fopType: "TEST" } } : {}),
});
