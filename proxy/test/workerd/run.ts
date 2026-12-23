/** Starts the real Worker in workerd from wrangler.toml, with the fake services behind loopback HTTP ports. */
import { createServer, type Server } from "node:http";
import type { AddressInfo } from "node:net";
import { resolve } from "node:path";
import { unstable_startWorker } from "wrangler";
import type { Stores } from "../helpers/stores.ts";

// Local runs need no sample of Cloudflare's request metadata; do not go to the network for it.
process.env.CLOUDFLARE_CF_FETCH_ENABLED = "false";
process.env.WRANGLER_SEND_METRICS = "false";

export const ROOT = resolve(import.meta.dirname, "../..");

type Handler = (req: Request) => Promise<Response>;

export async function serve(handler: Handler): Promise<{ origin: string; server: Server }> {
  const server = createServer(async (q, s) => {
    const chunks: Buffer[] = [];
    for await (const c of q) chunks.push(c as Buffer);
    try {
      const res = await handler(new Request(`http://${q.headers.host}${q.url}`, {
        method: q.method, headers: q.headers as Record<string, string>, body: chunks.length ? Buffer.concat(chunks) : undefined,
      }));
      s.writeHead(res.status, Object.fromEntries(res.headers));
      s.end(Buffer.from(await res.arrayBuffer()));
    } catch {
      q.socket.destroy();
    }
  });
  await new Promise<void>((r) => server.listen(0, "127.0.0.1", r));
  return { origin: `http://127.0.0.1:${(server.address() as AddressInfo).port}`, server };
}

export function close(server: Server): void {
  server.closeAllConnections();
  server.close();
}

export async function fakes(stores: Stores) {
  const names = ["apple.production", "apple.sandbox", "google", "unity"] as const;
  const [a, b, g, u] = await Promise.all(names.map((n) => serve((req) => stores.handle(n, req))));
  return {
    vars: { TEST_APPLE_PRODUCTION_ORIGIN: a.origin, TEST_APPLE_SANDBOX_ORIGIN: b.origin, TEST_GOOGLE_ORIGIN: g.origin, TEST_UNITY_JWKS_ORIGIN: u.origin },
    close: () => [a, b, g, u].forEach((x) => close(x.server)),
  };
}

export async function start(env: string, vars: Record<string, string>) {
  const logs: string[] = [];
  const worker = await unstable_startWorker({
    config: resolve(ROOT, "wrangler.toml"),
    env,
    // Never read a developer's own .dev.vars into a test.
    envFiles: [],
    bindings: Object.fromEntries(Object.entries(vars).map(([k, value]) => [k, { type: "plain_text" as const, value }])),
    dev: { persist: false, inspector: false, watch: false, logLevel: "none", server: { port: 0 }, structuredLogsHandler: (l: unknown) => { logs.push(JSON.stringify(l)); } },
  });
  await worker.ready;
  const call = async (path: string, body?: unknown, headers: Record<string, string> = {}): Promise<{ status: number; body: Record<string, unknown>; headers: Headers }> => {
    const r = await worker.fetch(
      `http://worker${path}`,
      body === undefined ? { headers } : { method: "POST", headers: { "content-type": "application/json", "cf-connecting-ip": "198.51.100.1", ...headers }, body: JSON.stringify(body) },
    );
    return { status: r.status, body: (await r.json()) as Record<string, unknown>, headers: r.headers as unknown as Headers };
  };
  return { worker, logs, call };
}
