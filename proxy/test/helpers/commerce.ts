/** The commerce service over fake stores and real ledger SQL (node:sqlite), without the Workers runtime. */
import { DatabaseSync } from "node:sqlite";
import { LedgerCore } from "../../src/commerce/ledger.ts";
import type { Commerce, LedgerPort } from "../../src/commerce/service.ts";
import type { Env } from "../../src/env.ts";
import type { Sql, SqlValue } from "../../src/sql.ts";
import type { Stores } from "./stores.ts";

export function sqlite(): Sql {
  const db = new DatabaseSync(":memory:");
  return { exec: (q: string, ...p: SqlValue[]) => {
    const rows = db.prepare(q).all(...p) as Record<string, unknown>[];
    return { toArray: () => rows };
  } };
}

export function harness(stores: Stores, vars: Partial<Env> = {}) {
  const cores = new Map<string, LedgerCore>();
  const dbs = new Map<string, Sql>();
  let offset = 0;
  const env = { ENV: "production", ALLOW_SANDBOX: "true", ...stores.secrets, ...vars } as unknown as Env;
  const c: Commerce = {
    env,
    fetch: stores.fetch,
    now: () => Date.now() + offset,
    mayFollowHint: async () => true,
    shard(name) {
      if (!cores.has(name)) {
        dbs.set(name, sqlite());
        cores.set(name, new LedgerCore(dbs.get(name)!));
      }
      const core = cores.get(name)!;
      return new Proxy({} as LedgerPort, { get: (_t, m) => async (...a: unknown[]) => (core[m as keyof LedgerCore] as (...x: unknown[]) => unknown).apply(core, a) });
    },
  };
  return {
    c, env,
    advance: (ms: number) => { offset += ms; },
    rows: () => [...dbs.values()].flatMap((d) => d.exec("SELECT * FROM entitlement").toArray()),
  };
}
