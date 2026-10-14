# STATUS (updated 2026-10-14 18:30 — by the owner's assistant, before the first Claude Code session)
Current milestone: M0 — not started
Next action: read CLAUDE.md, docs/DESIGN_BIBLE_v2.md, docs/prompts/M0-bootstrap.md; verify MCP works (console + hierarchy); verify the 12 packages added to Packages/manifest.json resolved without errors; then M0 step 2 (folders + asmdefs).
Milestones: M0 TODO · M1 TODO · M2 TODO · M3 TODO · M4 TODO · M5 TODO

Already in place (do not redo):
- Unity 6000.3.25f1 project at UnityProject/ (2D URP template), Force Text + Visible Meta Files.
- Art converted to PNG in UnityProject/Assets/_Fogbound/Art/{Brand,Chars,Engravings,Evidence,Scenes,UI}; fonts in Assets/_Fogbound/Fonts/.
- content/cases/c01_clockmaker.json (3 variants) — validator green; EN string table extracted; synced to Assets/StreamingAssets.
- Packages/manifest.json already lists Newtonsoft, Cinemachine, Addressables 2.8.1, Localization, IAP, UGS (auth/cloudsave/leaderboards/remote-config/analytics/push), MCP for Unity (CoplayDev), AI Assistant (Unity MCP).
- Git repo pushed to github.com/vansyson1308/fogbound-casebook (main). GitHub Actions currently disabled by account billing — run validators locally.

BLOCKED (owner):
- none yet

Decisions this session:
- none yet

Known issues:
- 16 hotspots in c01_clockmaker.json have placeholder coordinates (fix in M1 with the Editor hotspot tool).
