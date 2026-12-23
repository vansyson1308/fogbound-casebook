/**
 * Turn logs and reported replies in KV: write, export for review, and "Delete my data".
 * Keys carry the player's hash first, so one player's records are a prefix listing and never a scan of everyone's.
 *   log:<player>:<ms>      30 days
 *   report:<ms>:<player>   90 days, time-ordered for the review export
 *   mine:<player>:<ms>     index of that player's reports, written before the report itself
 */
export interface KvLike {
  get(key: string): Promise<string | null>;
  put(key: string, value: string, opts?: { expirationTtl?: number }): Promise<void>;
  list(opts: { prefix: string; cursor?: string; limit?: number }): Promise<{ keys: { name: string }[]; list_complete: boolean; cursor?: string }>;
  delete(key: string): Promise<void>;
}

const DAY_SEC = 86400;

export const putLog = (kv: KvLike, player: string, at: number, log: unknown): Promise<void> =>
  kv.put(`log:${player}:${at}`, JSON.stringify(log), { expirationTtl: 30 * DAY_SEC });

export async function putReport(kv: KvLike, player: string, at: number, report: unknown): Promise<void> {
  await kv.put(`mine:${player}:${at}`, "1", { expirationTtl: 91 * DAY_SEC });
  await kv.put(`report:${at}:${player}`, JSON.stringify(report), { expirationTtl: 90 * DAY_SEC });
}

export interface DeleteResult {
  /** Everything found was deleted. False means: call again. */
  complete: boolean;
  /** Logs and reports deleted by this call. */
  removed: number;
  failed: number;
}

/** Bounded so that one request stays under the Worker's subrequest limit; `complete: false` when more remains. */
export const DELETE_BATCH = 300;

export async function deletePlayerData(kv: KvLike, player: string, batch = DELETE_BATCH): Promise<DeleteResult> {
  let removed = 0;
  let failed = 0;
  let more = false;
  for (const prefix of [`log:${player}:`, `mine:${player}:`]) {
    let cursor: string | undefined;
    do {
      let page: Awaited<ReturnType<KvLike["list"]>>;
      try {
        page = await kv.list({ prefix, cursor, limit: 1000 });
      } catch {
        failed++;
        break;
      }
      for (const { name } of page.keys) {
        if (removed + failed >= batch) {
          more = true;
          break;
        }
        try {
          // The report goes first and its index entry last: if the first delete fails, the next call still finds it.
          if (name.startsWith("mine:")) await kv.delete(`report:${name.slice(name.lastIndexOf(":") + 1)}:${player}`);
          await kv.delete(name);
          removed++;
        } catch {
          failed++;
        }
      }
      cursor = page.list_complete || more ? undefined : page.cursor;
    } while (cursor);
  }
  return { complete: failed === 0 && !more, removed, failed };
}

export interface ReportRecord {
  at: number;
  [k: string]: unknown;
}

/** Reported replies newer than `since` (ms), oldest first, at most `limit`. */
export async function listReports(kv: KvLike, since: number, limit: number): Promise<ReportRecord[]> {
  const out: ReportRecord[] = [];
  let cursor: string | undefined;
  do {
    const page = await kv.list({ prefix: "report:", cursor, limit: 1000 });
    for (const k of page.keys) {
      const at = Number(k.name.split(":")[1]);
      if (!(at > since)) continue;
      const raw = await kv.get(k.name);
      if (!raw) continue;
      try {
        out.push({ at, ...(JSON.parse(raw) as Record<string, unknown>) });
      } catch {
        // skip a corrupt record
      }
      if (out.length >= limit) return out.sort((a, b) => a.at - b.at);
    }
    cursor = page.list_complete ? undefined : page.cursor;
  } while (cursor);
  return out.sort((a, b) => a.at - b.at);
}
