# Fogbound Casebook — Unity build

> Gaslight, fog, and a suspect who talks back. A cozy Victorian murder-mystery where you question AI-voiced suspects in your own words — and the culprit is different for every player.

**Engine:** Unity 6.3 LTS (6000.3.25f1) · **Targets:** iOS, Android, Steam · **Owner:** Van Sy Son

| Where | What |
|---|---|
| `CLAUDE.md` | Rules for the AI engineer (Claude Code). Start here. |
| `docs/DESIGN_BIBLE_v2.md` | Current design + Unity architecture (supersedes GDD §17). |
| `docs/GDD_v1.md` | Original design document (cases, cast, modes). |
| `docs/research/` | Competitive, technical and policy research behind the decisions. |
| `docs/prompts/M0…M3` | Milestone prompts to paste into Claude Code, in order. |
| `content/` | Canonical game data: cases, minis, strings, prompts, schema, eval. |
| `tools/` | `validate_cases.py`, `extract_strings.py`, `sync_content.py`, `convert_assets.py`, `core.csproj`. |
| `proxy/` | Cloudflare Worker that fronts the LLM/STT (keys never on device). |
| `UnityProject/` | The Unity project (created in M0). |
| `SETUP_GUIDE.vi.md` | Step-by-step setup (Vietnamese). |

## Quick start
```powershell
python -m pip install pillow jsonschema
python tools/validate_cases.py --strings content/strings   # must be green
python tools/convert_assets.py --src ..\assets --skip-sm     # WebP → PNG into UnityProject/Assets/_Fogbound/Art
python tools/sync_content.py                                 # content → StreamingAssets
```
Then open `UnityProject` in Unity Hub (6000.3.x), start the MCP servers, and paste `docs/prompts/M0-bootstrap.md` into Claude Code.

## Evaluating the live actor (M2)
`tools/eval_actor.py` replays `content/eval/<case>.questions.jsonl` against the proxy, building each turn exactly as the game does, and reports JSON validity, fallback (rejection) rate, fact leaks (must be 0), modern-word hits, topic precision/recall, intent accuracy, p50/p95 latency and cost. It exits non-zero when a gate fails (any leak, invalid JSON, rejection ≥ 5 %, p95 ≥ 4 s) and writes `docs/reports/M2/eval_<case>.md`.
```powershell
python tools/eval_actor.py --dry-run                         # build + check requests only (no network)
cd proxy; npx wrangler dev                                    # local proxy, reads proxy/.dev.vars (ANTHROPIC_API_KEY, SESSION_SECRET, DEV_TOKEN)
$env:FOGBOUND_DEV_TOKEN = "<DEV_TOKEN from .dev.vars>"
python tools/eval_actor.py --proxy http://127.0.0.1:8787     # or --proxy https://<your-worker>.workers.dev
```
Add questions as one JSON object per line: `variant`, `suspect`, `line`, optional `lang`, `requires` (facts already known), `expectTopic` (or `"none"`), `expectIntent`, `mustNotLeak`.

## Status
- [x] Design Bible v2, research, Case 1 JSON (3 variants, validator green), prompts, proxy skeleton, tooling
- [x] M0 Bootstrap · [x] M1 Engine + Case 1 · [~] M2 Live AI + voice (deploy/device pending) · [~] M3 Chapter 1 + daily (dashboard/uploads pending) · [~] M4 Stores (accounts/listings pending) · [~] M5 LiveOps (Remote Config publish/store achievements/Christmas art pending) — see docs/ACCEPTANCE_REPORT.md
