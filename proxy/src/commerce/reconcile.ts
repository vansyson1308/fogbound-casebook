/**
 * Hourly sweep for what notifications missed. Work per run is bounded: 8 of the 64 ledger shards (all of them every 8
 * hours), at most RECONCILE_MAX_CHECKS store questions, and a few pages of Google's voided list.
 */
import { num } from "../env.ts";
import { listVoided, VOIDED_LOOKBACK_MS } from "./google.ts";
import { entitlementId, ledgerConfigured } from "./identity.ts";
import { recheck, SHARDS, type Commerce } from "./service.ts";

const HOUR = 3600_000;
const SHARDS_PER_RUN = 8;

export interface ReconcileReport {
  checked: number;
  revoked: number;
  failed: number;
  voided: number;
}

export async function reconcile(c: Commerce): Promise<ReconcileReport> {
  const report: ReconcileReport = { checked: 0, revoked: 0, failed: 0, voided: 0 };
  if (!ledgerConfigured(c.env)) return report;
  const now = c.now();
  const hour = Math.floor(now / HOUR);

  // Google: three days back every hour, the full window once a day.
  const list = await listVoided(c, now - (hour % 24 === 4 ? VOIDED_LOOKBACK_MS : 72 * HOUR), 5);
  const byShard = new Map<string, string[]>();
  for (const token of new Set(list?.tokens ?? [])) {
    const id = await entitlementId(c.env.ENTITLEMENT_SECRET!, "google", "production", token);
    byShard.set(id[0], [...(byShard.get(id[0]) ?? []), id]);
  }
  for (const [name, ids] of byShard) report.voided += await c.shard(name).markVoided(ids, now);

  const perShard = Math.max(1, Math.floor(num(c.env.RECONCILE_MAX_CHECKS, 40) / SHARDS_PER_RUN));
  const first = (hour * SHARDS_PER_RUN) % SHARDS.length;
  const down = new Set<string>();
  for (const name of SHARDS.slice(first, first + SHARDS_PER_RUN)) {
    const shard = c.shard(name);
    await shard.purge(now);
    for (const row of await shard.due(now, perShard)) {
      // A store that just failed will fail for the next row too: leave its rows due and stop asking.
      if (down.has(row.store)) continue;
      const state = await recheck(c, row);
      report.checked++;
      if (state === "retry") {
        report.failed++;
        // Behind the other due rows next time, so one bad row cannot hold up its shard.
        await shard.checkAt(row.id, now + HOUR);
        down.add(row.store);
      } else if (state === "revoked" && row.state === "owned") report.revoked++;
    }
  }
  return report;
}
