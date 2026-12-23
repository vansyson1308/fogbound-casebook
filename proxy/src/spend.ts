/**
 * Daily AI spend with reservations. Every paid call reserves its worst-case cost first and settles the real cost after.
 * Methods are synchronous over SQLite inside one Durable Object, so concurrent requests cannot read the same balance.
 * A reservation that is never settled (the Worker died, or a timeout with unknown cost) stays counted at its full amount.
 */
import type { Sql } from "./sql.ts";

export class SpendCore {
  private readonly sql: Sql;
  constructor(sql: Sql) {
    this.sql = sql;
    sql.exec("CREATE TABLE IF NOT EXISTS day (day TEXT PRIMARY KEY, micro INTEGER NOT NULL)");
    sql.exec("CREATE TABLE IF NOT EXISTS reservation (id TEXT PRIMARY KEY, day TEXT NOT NULL, micro INTEGER NOT NULL)");
  }

  private spent(day: string): number {
    return Number(this.sql.exec("SELECT micro FROM day WHERE day = ?", day).toArray()[0]?.micro ?? 0);
  }

  /** Reserves `usd` under `ceilingUsd`; false when it would not fit. */
  reserve(id: string, day: string, usd: number, ceilingUsd: number): boolean {
    const micro = Math.ceil(usd * 1e6);
    if (!(micro >= 0) || !(this.spent(day) + micro <= Math.floor(ceilingUsd * 1e6))) return false;
    this.sql.exec("DELETE FROM day WHERE day < ?", new Date(Date.parse(day) - 3 * 86400_000).toISOString().slice(0, 10));
    this.sql.exec("DELETE FROM reservation WHERE day NOT IN (SELECT day FROM day) AND day <> ?", day);
    this.sql.exec("INSERT INTO reservation (id, day, micro) VALUES (?, ?, ?)", id, day, micro);
    this.sql.exec("INSERT INTO day (day, micro) VALUES (?, ?) ON CONFLICT (day) DO UPDATE SET micro = micro + excluded.micro", day, micro);
    return true;
  }

  /** Replaces a reservation with the real cost. A second call for the same id changes nothing. */
  settle(id: string, usd: number): void {
    const r = this.sql.exec("SELECT day, micro FROM reservation WHERE id = ?", id).toArray()[0];
    if (!r) return;
    this.sql.exec("DELETE FROM reservation WHERE id = ?", id);
    this.sql.exec("UPDATE day SET micro = micro + ? WHERE day = ?", Math.ceil(Math.max(0, usd) * 1e6) - Number(r.micro), String(r.day));
  }

  spentUsd(day: string): number {
    return this.spent(day) / 1e6;
  }
}
