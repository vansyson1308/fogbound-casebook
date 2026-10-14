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

## Status
- [x] Design Bible v2, research, Case 1 JSON (3 variants, validator green), prompts, proxy skeleton, tooling
- [ ] M0 Bootstrap · [ ] M1 Engine + Case 1 · [ ] M2 Live AI + voice · [ ] M3 Chapter 1 + daily · [ ] M4 Stores · [ ] M5 LiveOps
