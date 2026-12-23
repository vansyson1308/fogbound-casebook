/** Rate-limit arithmetic (pure). The Durable Object in do.ts stores the result and clears itself with an alarm. */

export interface Window {
  start: number;
  count: number;
}

export interface Hit {
  ok: boolean;
  retryAfterSec: number;
}

/** Fixed window counter: cheap enough for the global limit, one small record whatever the traffic. */
export function countHit(w: Window | undefined, limit: number, windowMs: number, now: number): { hit: Hit; next: Window } {
  const cur = w && now - w.start < windowMs ? w : { start: now, count: 0 };
  if (cur.count >= limit) return { hit: { ok: false, retryAfterSec: Math.max(1, Math.ceil((cur.start + windowMs - now) / 1000)) }, next: cur };
  return { hit: { ok: true, retryAfterSec: 0 }, next: { start: cur.start, count: cur.count + 1 } };
}

const HOUR = 3600_000;

/** Sliding limits for AI calls: at most `per12` in 12 minutes and `perHour` in an hour. */
export function slideHit(stamps: number[], per12: number, perHour: number, now: number): { ok: boolean; next: number[] } {
  const live = stamps.filter((t) => now - t < HOUR);
  if (live.length >= perHour || live.filter((t) => now - t < 12 * 60_000).length >= per12) return { ok: false, next: live };
  return { ok: true, next: [...live, now] };
}
