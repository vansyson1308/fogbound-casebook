"""Generate the Morning Edition schedule (Remote Config key `daily_schedule`).

Rules (checked here and by Fogbound.Tests.Core.ScheduleTests):
  * one entry per UTC day, consecutive dates, only minis that ship in content/minis;
  * the same (mini, variant) never repeats within 30 days;
  * the same mini never repeats within min(30, number of minis) - 1 days — with fewer than 31 minis a full 30-day gap
    is impossible, so minis rotate in a fixed shuffled cycle and the variant advances every cycle.
Deterministic for a given start date (seeded), so re-running reproduces the published schedule.

Usage:
  python tools/make_schedule.py                      # 90 days from today (UTC), prints JSON, writes content/schedule/daily_schedule.json
  python tools/make_schedule.py --start 2026-11-01 --days 90
"""
from __future__ import annotations

import argparse
import datetime as dt
import json
import random
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
VARIANTS = ["A", "B", "C"]
PAIR_GAP = 30


def minis() -> list[str]:
    ids = []
    for p in sorted((ROOT / "content" / "minis").glob("*.json")):
        c = json.loads(p.read_text(encoding="utf-8"))
        if c.get("daily"):
            ids.append(c["id"])
    return ids


def generate(start: dt.date, days: int, pool: list[str]) -> list[dict]:
    if not pool:
        raise SystemExit("no daily minis in content/minis")
    rng = random.Random(start.isoformat())
    cycle = pool[:]
    rng.shuffle(cycle)
    out = []
    for i in range(days):
        mini = cycle[i % len(cycle)]
        rotation = i // len(cycle)
        variant = VARIANTS[(rotation + cycle.index(mini)) % len(VARIANTS)]
        out.append({"date": (start + dt.timedelta(days=i)).isoformat(), "miniId": mini, "variant": variant})
    return out


def check(schedule: list[dict], pool: list[str]) -> list[str]:
    problems = []
    mini_gap = min(PAIR_GAP, len(pool)) - 1
    last_pair: dict[tuple[str, str], int] = {}
    last_mini: dict[str, int] = {}
    prev = None
    for i, e in enumerate(schedule):
        day = dt.date.fromisoformat(e["date"])
        if prev and (day - prev).days != 1:
            problems.append(f"{e['date']}: dates not consecutive")
        prev = day
        if e["miniId"] not in pool:
            problems.append(f"{e['date']}: unknown mini {e['miniId']}")
        if e["variant"] not in VARIANTS:
            problems.append(f"{e['date']}: bad variant {e['variant']}")
        pair = (e["miniId"], e["variant"])
        if pair in last_pair and i - last_pair[pair] < PAIR_GAP:
            problems.append(f"{e['date']}: {pair} repeats after {i - last_pair[pair]} days")
        if e["miniId"] in last_mini and i - last_mini[e["miniId"]] < mini_gap:
            problems.append(f"{e['date']}: {e['miniId']} repeats after {i - last_mini[e['miniId']]} days")
        last_pair[pair] = i
        last_mini[e["miniId"]] = i
    return problems


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--start", default=dt.datetime.now(dt.timezone.utc).date().isoformat())
    ap.add_argument("--days", type=int, default=90)
    ap.add_argument("--out", default=str(ROOT / "content" / "schedule" / "daily_schedule.json"))
    a = ap.parse_args()
    pool = minis()
    schedule = generate(dt.date.fromisoformat(a.start), a.days, pool)
    problems = check(schedule, pool)
    for p in problems:
        print("[FAIL]", p, file=sys.stderr)
    if problems:
        return 1
    text = json.dumps(schedule, separators=(",", ":"))
    out = Path(a.out)
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(json.dumps(schedule, indent=1) + "\n", encoding="utf-8")
    print(text)
    print(f"{len(schedule)} days from {a.start}, {len(pool)} minis; written to {out}", file=sys.stderr)
    return 0


if __name__ == "__main__":
    sys.exit(main())
