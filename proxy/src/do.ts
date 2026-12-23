/** Durable Objects: thin shells over the tested cores. This is the only module that needs the Workers runtime to load. */
import { DurableObject } from "cloudflare:workers";
import { LedgerCore, type EntitlementRow, type RecordInput, type RecordResult } from "./commerce/ledger.ts";
import type { Env } from "./env.ts";
import { countHit, slideHit, type Hit, type Window } from "./limiter.ts";
import { SpendCore } from "./spend.ts";
import type { Sql } from "./sql.ts";

/** One of 64 shards, chosen by the first character of the entitlement id. */
export class EntitlementLedger extends DurableObject<Env> {
  private readonly core: LedgerCore;
  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    this.core = new LedgerCore(ctx.storage.sql as unknown as Sql);
  }
  async record(input: RecordInput): Promise<RecordResult> {
    return this.ctx.storage.transactionSync(() => this.core.record(input));
  }
  async get(ids: string[]): Promise<EntitlementRow[]> {
    return this.core.get(ids);
  }
  async markVoided(ids: string[], now: number): Promise<number> {
    return this.ctx.storage.transactionSync(() => this.core.markVoided(ids, now));
  }
  async due(now: number, limit: number): Promise<EntitlementRow[]> {
    return this.core.due(now, limit);
  }
  async checkAt(id: string, at: number): Promise<void> {
    this.core.checkAt(id, at);
  }
  async hasEvent(event: string): Promise<boolean> {
    return this.core.hasEvent(event);
  }
  async addEvent(event: string, now: number): Promise<void> {
    this.core.addEvent(event, now);
  }
  async purge(now: number): Promise<void> {
    this.core.purge(now);
  }
}

/** Single instance: the day's AI spend. */
export class SpendLedger extends DurableObject<Env> {
  private readonly core: SpendCore;
  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    this.core = new SpendCore(ctx.storage.sql as unknown as Sql);
  }
  async reserve(id: string, day: string, usd: number, ceilingUsd: number): Promise<boolean> {
    return this.ctx.storage.transactionSync(() => this.core.reserve(id, day, usd, ceilingUsd));
  }
  async settle(id: string, usd: number): Promise<void> {
    this.ctx.storage.transactionSync(() => this.core.settle(id, usd));
  }
  async spentUsd(day: string): Promise<number> {
    return this.core.spentUsd(day);
  }
}

/** One instance per limited key (hashed address, hashed player, or "global"). Empties itself once the window is over. */
export class RateLimiter extends DurableObject<Env> {
  async count(limit: number, windowMs: number): Promise<Hit> {
    const now = Date.now();
    const { hit, next } = countHit(await this.ctx.storage.get<Window>("w"), limit, windowMs, now);
    if (hit.ok) await this.keep("w", next, next.start + windowMs);
    return hit;
  }
  async slide(per12: number, perHour: number): Promise<boolean> {
    const now = Date.now();
    const { ok, next } = slideHit((await this.ctx.storage.get<number[]>("t")) ?? [], per12, perHour, now);
    if (ok) await this.keep("t", next, now + 3600_000);
    return ok;
  }
  private async keep(key: string, value: unknown, until: number): Promise<void> {
    await this.ctx.storage.put({ [key]: value, until });
    if ((await this.ctx.storage.getAlarm()) === null) await this.ctx.storage.setAlarm(until);
  }
  async alarm(): Promise<void> {
    const until = (await this.ctx.storage.get<number>("until")) ?? 0;
    if (until > Date.now()) await this.ctx.storage.setAlarm(until);
    else await this.ctx.storage.deleteAll();
  }
}
