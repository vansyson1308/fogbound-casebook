# LiveOps runbook — Fogbound Casebook

> **Read first:** for the first release, `store_sale_enabled` (default `true`) stops new sales; live AI is off in the build itself, so `ai_enabled` has no effect; only `pack1_lamplighter` can be sold, whatever Remote Config says. See [`release/ROLLBACK_RUNBOOK.md`](release/ROLLBACK_RUNBOOK.md).

Everything here changes the live game **without an app update**, through Unity Gaming Services Remote Config
(cloud.unity.com → project → Remote Config → environment `production`). The game reads keys at boot (3 s timeout) and
falls back to the in-build defaults in `Fogbound.Services.RemoteKeys` when offline.

## Remote Config keys

| Key | Type | Default (in build) | What it does |
|---|---|---|---|
| `daily_schedule` | JSON array `[{date,miniId,variant}]` | `[]` → date-hash fallback | Morning Edition for each UTC date. Unknown minis/dates fall back to the hash, so a bad entry never breaks the daily. |
| `ai_enabled` | bool | `true` | Kill switch for live AI (cost emergency, provider outage). Off → suggested questions only; nothing is charged. |
| `ai_model_class` | string `quick`/`standard` | `quick` | Forwarded to the proxy and logged per turn (A/B readout). The model itself is pinned in the proxy (`wrangler.toml` `MODEL_PRIMARY`). |
| `cdn_base` | string URL | `https://cdn.REPLACE_WITH_DOMAIN/fogbound` | Root for pack bundles (`<cdn_base>/<platform>/…`). See `tools/publish_pack.md`. |
| `hint_price` | int | `1` | Reserved for an in-game currency hint price (hints are sold as `hints_10` today). |
| `interrogation_cap` | int | `0` mobile, `200` Steam | Live questions per app session (0 = unlimited). Shown in Settings when > 0. |
| `interrogation_cap_per_pack` | int | `50` | Extra live questions per owned pack/DLC. |
| `seasonal_sale` | string pack id | `""` | Seasonal case on sale (e.g. `xmas`). Empty = not listed for non-owners; owners always keep it. |
| `show_art_pending` | bool | `false` | QA only: list packs whose cases are still `artPending` (stand-in art). Never on in production. |
| `stt_cloud` | bool | `false` | Cloud voice (Deepgram via proxy) on phones without an on-device recogniser. Needs `DEEPGRAM_API_KEY` on the proxy. |

Create each key once with the default above (Remote Config → Add key). Use **Campaigns/Overrides** for A/B or regional
changes; never delete a key the client reads (it would fall back to the build default, which may differ from live).

## The Morning Edition schedule

1. `python tools/make_schedule.py --start YYYY-MM-DD --days 90` (start = first UTC date of the period).
   - Rules: consecutive days; a (mini, variant) pair never repeats within 30 days; a mini repeats only after a full
     rotation (≥ minis − 1 days). Deterministic per start date. It also writes `content/schedule/daily_schedule.json`
     (checked by `Fogbound.Tests.Core.ScheduleTests`).
2. Copy the printed JSON into Remote Config `daily_schedule` (type JSON) → Publish.
3. Check: the Morning Edition screen shows the scheduled headline for today (Editor: set DevConfig remote config entry
   `daily_schedule` to the same JSON).
4. Refill before day 75 of the current schedule. Never edit a date that has already passed (players' history and the
   daily leaderboard bucket are keyed by date).

**Edition numbers** count from 2026-11-01 UTC (`DailyScheduler.Epoch`). The edition flips at 00:00 UTC everywhere.

## Weekly minis

New minis ship **in the app** (StreamingAssets) — they need a release. Workflow: `/new-mini <premise>` in Claude Code
(`.claude/commands/new-mini.md`) → validator green → `python tools/sync_content.py` → release → regenerate the schedule
so new minis enter the rotation. 20 minis × 3 variants = 60 unique editions before any repeat.

## Seasonal: "A Christmas Poisoning"

- Ships as pack `xmas` (product `seasonal_xmas`, non-consumable; remote bundle like any pack).
- **Sale window:** set `seasonal_sale` = `xmas` on 1 December, back to `""` on 6 January. Outside the window the case
  is hidden from non-owners (shop and case select); buyers keep it forever.
- Art still needed before sale: `docs/ART_REQUESTS.md`.

## Kill switches and incidents

| Situation | Action |
|---|---|
| AI spend spike | `ai_enabled` = false (instant); then lower `interrogation_cap`; check proxy `DAILY_BUDGET_USD` |
| Provider outage | Nothing to do: the proxy serves fallback lines and the client stays chips-only for 60 s per failure |
| Bad reply reported | `GET /v1/reports?since=<ms>` with `Authorization: Bearer <ADMIN_TOKEN>`; fix the persona text in the case JSON (next release) or tighten `proxy/src/turn.ts` filters (deploy) |
| Broken daily | Put a known-good (mini, variant) on today's date in `daily_schedule` and publish |
| Pack download failing | Check `cdn_base`, bucket CORS/HTTPS, and that `ServerData/<platform>` was uploaded for the app's catalog version |

## Analytics

Dashboard queries for the KPIs: `docs/TELEMETRY.md`. Achievement store mapping: `docs/ACHIEVEMENTS.md`.
