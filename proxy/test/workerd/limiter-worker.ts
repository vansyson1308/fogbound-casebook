/** Test-only Worker: the real RateLimiter, plus a way to look at its storage. Never part of a deployment. */
import { RateLimiter } from "../../src/do.ts";

export class Limiter extends RateLimiter {
  async stored(): Promise<number> {
    return (await this.ctx.storage.list()).size;
  }
}

export default {
  async fetch(req: Request, env: { LIMIT: DurableObjectNamespace<Limiter> }): Promise<Response> {
    const url = new URL(req.url);
    const stub = env.LIMIT.get(env.LIMIT.idFromName("k"));
    if (url.pathname === "/count") return Response.json(await stub.count(2, Number(url.searchParams.get("ms"))));
    return Response.json(await stub.stored());
  },
};
