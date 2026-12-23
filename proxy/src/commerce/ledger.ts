/**
 * The entitlement ledger: one row per (store, original transaction), keyed by the entitlement id.
 *
 * Runs inside a Durable Object, where every method is synchronous over SQLite: two deliveries of the same purchase are
 * serialised and the primary key keeps one row. A row holds no account, device, address, price, order number or
 * receipt. The store's identifier is kept only as ciphertext, because asking the store again needs it.
 */
import type { Sql } from "../sql.ts";
import type { Environment, StoreName } from "./types.ts";

export interface EntitlementRow {
  id: string;
  store: StoreName;
  productId: string;
  environment: Environment;
  state: "owned" | "revoked";
  /** Google listed the purchase as voided: final, a later "purchased" answer does not undo it. */
  voided: boolean;
  /** JWE of the store identity. */
  sealed: string;
  /** When the store made the statement in this row. */
  observedAt: number;
  createdAt: number;
}

export interface RecordInput {
  id: string;
  store: StoreName;
  productId: string;
  environment: Environment;
  state: "owned" | "revoked";
  sealed: string;
  observedAt: number;
  now: number;
  voided?: boolean;
  /** Ask again sooner than usual (a notification said something the store does not show yet). */
  checkSoon?: boolean;
}

export interface RecordResult {
  created: boolean;
  state: "owned" | "revoked";
  productId: string;
  environment: Environment;
}

const DAY = 86400_000;
export const EVENT_RETENTION_MS = 30 * DAY;
export const REVOKED_RETENTION_MS = 400 * DAY;

/** Refunds and chargebacks cluster in the first months; after that the sweep only needs to be occasional. */
export const nextCheckDelay = (ageMs: number): number => (ageMs < 120 * DAY ? 7 * DAY : 60 * DAY);

export class LedgerCore {
  private readonly sql: Sql;
  constructor(sql: Sql) {
    this.sql = sql;
    sql.exec(`CREATE TABLE IF NOT EXISTS entitlement (
      id TEXT PRIMARY KEY, store TEXT NOT NULL, product_id TEXT NOT NULL, environment TEXT NOT NULL,
      state TEXT NOT NULL CHECK (state IN ('owned','revoked')), voided INTEGER NOT NULL DEFAULT 0, sealed TEXT NOT NULL,
      observed_at INTEGER NOT NULL, created_at INTEGER NOT NULL, state_since INTEGER NOT NULL, next_check_at INTEGER NOT NULL) WITHOUT ROWID`);
    sql.exec("CREATE INDEX IF NOT EXISTS entitlement_due ON entitlement (next_check_at)");
    sql.exec("CREATE TABLE IF NOT EXISTS event (id TEXT PRIMARY KEY, at INTEGER NOT NULL) WITHOUT ROWID");
  }

  /** Applies one store statement. An older statement that arrives late never replaces a newer one. */
  record(r: RecordInput): RecordResult {
    const result = this.apply(r);
    if (!r.voided) return result;
    this.markVoided([r.id], r.now);
    return { ...result, state: "revoked" };
  }

  private apply(r: RecordInput): RecordResult {
    const old = this.get([r.id])[0];
    const createdAt = old?.createdAt ?? r.now;
    const nextCheck = r.now + (r.checkSoon ? 3600_000 : nextCheckDelay(r.now - createdAt));
    if (!old) {
      this.sql.exec(
        "INSERT INTO entitlement (id, store, product_id, environment, state, voided, sealed, observed_at, created_at, state_since, next_check_at) VALUES (?, ?, ?, ?, ?, 0, ?, ?, ?, ?, ?)",
        r.id, r.store, r.productId, r.environment, r.state, r.sealed, r.observedAt, r.now, r.now, nextCheck,
      );
      return { created: true, state: r.state, productId: r.productId, environment: r.environment };
    }
    // Same instant, different answers: the revocation wins, a later check corrects it if needed.
    const newer = r.observedAt > old.observedAt || (r.observedAt === old.observedAt && r.state === "revoked");
    const state = newer && !old.voided ? r.state : old.state;
    if (newer) {
      this.sql.exec(
        "UPDATE entitlement SET state_since = CASE WHEN state = ? THEN state_since ELSE ? END, state = ?, sealed = ?, observed_at = ?, next_check_at = ? WHERE id = ?",
        state, r.now, state, r.sealed, r.observedAt, nextCheck, r.id,
      );
    }
    return { created: false, state, productId: old.productId, environment: old.environment };
  }

  get(ids: string[]): EntitlementRow[] {
    return ids.flatMap((id) => this.sql.exec("SELECT * FROM entitlement WHERE id = ?", id).toArray().map(toRow));
  }

  /** Marks purchases Google lists as voided. Ids without a row are ignored. Returns how many changed. */
  markVoided(ids: string[], now: number): number {
    let changed = 0;
    for (const row of this.get(ids)) {
      if (row.voided) continue;
      this.sql.exec("UPDATE entitlement SET state_since = CASE WHEN state = 'revoked' THEN state_since ELSE ? END, state = 'revoked', voided = 1, observed_at = MAX(observed_at, ?) WHERE id = ?", now, now, row.id);
      changed++;
    }
    return changed;
  }

  due(now: number, limit: number): EntitlementRow[] {
    return this.sql.exec("SELECT * FROM entitlement WHERE next_check_at <= ? AND voided = 0 ORDER BY next_check_at LIMIT ?", now, limit).toArray().map(toRow);
  }

  checkAt(id: string, at: number): void {
    this.sql.exec("UPDATE entitlement SET next_check_at = ? WHERE id = ?", at, id);
  }

  hasEvent(event: string): boolean {
    return this.sql.exec("SELECT 1 FROM event WHERE id = ?", event).toArray().length > 0;
  }

  addEvent(event: string, now: number): void {
    this.sql.exec("INSERT INTO event (id, at) VALUES (?, ?) ON CONFLICT (id) DO NOTHING", event, now);
  }

  purge(now: number): void {
    this.sql.exec("DELETE FROM event WHERE at < ?", now - EVENT_RETENTION_MS);
    this.sql.exec("DELETE FROM entitlement WHERE state = 'revoked' AND state_since < ?", now - REVOKED_RETENTION_MS);
  }
}

function toRow(r: Record<string, unknown>): EntitlementRow {
  return {
    id: String(r.id), store: r.store as StoreName, productId: String(r.product_id), environment: r.environment as Environment,
    state: r.state as "owned" | "revoked", voided: Number(r.voided) === 1, sealed: String(r.sealed),
    observedAt: Number(r.observed_at), createdAt: Number(r.created_at),
  };
}
