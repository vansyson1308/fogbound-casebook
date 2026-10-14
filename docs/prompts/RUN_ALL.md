# RUN_ALL — autonomous driver for Fogbound Casebook (paste this whole file into Claude Code)

You are the lead engineer on this repo. Your job is to take the project from its current state to a finished, store-ready game by working through the milestone prompts **in order**, without waiting for me between steps. I will only come back to accept the result.

## Read first, every session
1. `CLAUDE.md` (rules, stack, definition of done)
2. `docs/STATUS.md` (where we are — this is your memory across sessions)
3. `docs/DESIGN_BIBLE_v2.md` (design; wins over GDD v1)
4. The milestone prompt you are on: `docs/prompts/M0-bootstrap.md` → `M1-engine-case1.md` → `M2-live-ai-voice-polish.md` → `M3-chapter1-daily.md` → `M4-stores.md` → `M5-liveops.md`

## The loop
```
while there is a milestone not marked DONE in docs/STATUS.md:
    M = first milestone not DONE
    if M has a BLOCKED item that stops all remaining work of M: skip to the next milestone whose work doesn't depend on it
    execute M's prompt step by step (compile → read console → test → commit after each step)
    run M's "Exit criteria" and collect evidence (test counts, screenshots under docs/reports/M<n>/, validator output)
    write docs/reports/M<n>-report.md (what exists, evidence, decisions, known gaps)
    update docs/STATUS.md: mark M DONE (or PARTIAL with the exact remaining items), list BLOCKED items for the owner
    commit: "milestone(M<n>): done — <one line>" and push
when all milestones are DONE or only BLOCKED items remain:
    write docs/ACCEPTANCE_REPORT.md (template below) and stop
```

## Autonomy rules
- **Do not ask me questions.** Decide, leave a `// DECISION:` comment, and record it in the report. The only exceptions are the owner-only items below — for those, do everything up to the point that needs me, then mark it `BLOCKED` in `docs/STATUS.md` with the exact action I must take (menu path, command, URL), and carry on with the rest.
- **Owner-only items** (never attempt yourself): creating accounts or paying (Unity Cloud project linking if it needs the dashboard, Cloudflare account/KV id/secrets, Anthropic/OpenAI/Deepgram keys, Apple/Google/Steam developer accounts, store listings), physical-device testing, reviewing Vietnamese translations, replacing placeholder audio/art. For each, prepare the files/config so my step is a copy-paste.
- **Never weaken a check to pass it**: no deleting tests, no relaxing the validator, no `#pragma warning disable` to hide a real warning, no skipping `--strings`.
- **Verification is mandatory** before marking anything done: console clean; `Tests/Core` + EditMode green (PlayMode when runtime changed); `python tools/validate_cases.py --strings content/strings` green when `content/` changed; portrait 390×844 and landscape 1920×1080 screenshots for every new screen, saved under `docs/reports/M<n>/`.
- **Commit small and often**; push after every milestone and whenever you stop. Never leave the working tree dirty at the end of a session.
- **Context hygiene**: when the conversation gets long, write progress to `docs/STATUS.md` first, then `/compact`. A fresh session must be able to continue from `docs/STATUS.md` alone.
- **Unity/MCP**: the Editor must be open; if MCP calls fail, tell me once in `docs/STATUS.md` ("MCP down: restart server via Window → MCP for Unity → Start Server") and continue with file-only work (Core, content, proxy, docs) until it is back.
- **If a milestone prompt and CLAUDE.md disagree**, CLAUDE.md wins; if CLAUDE.md and the Design Bible disagree on design, the Design Bible wins; on tech, CLAUDE.md wins.
- **Time budget sanity**: if one step takes more than ~3 hours of attempts, stop retrying, write the failure and two alternatives in the report, pick the simpler alternative, move on.

## docs/STATUS.md format (keep it short; overwrite, don't append forever)
```
# STATUS (updated <date time>)
Current milestone: M1 — step 5/11 (SuspectScreen)
Next action: build chips row + input row in SuspectScreen prefab
Milestones: M0 DONE · M1 IN PROGRESS · M2 TODO · M3 TODO · M4 TODO · M5 TODO
BLOCKED (owner): 
- [M2] Cloudflare: run `npx wrangler kv namespace create KV`, paste id into proxy/wrangler.toml, then `npx wrangler secret put ANTHROPIC_API_KEY` … (exact commands)
Decisions this session: (bullets, also in the M report)
Known issues: (bullets)
```

## docs/ACCEPTANCE_REPORT.md (write at the end)
1. **What the player can do today** — one paragraph per mode (Story Case 1–3, Morning Edition, Study, Settings), with screenshots.
2. **Exit-criteria table** for M0–M5: criterion · evidence (file/screenshot/test count) · status.
3. **KPI instrumentation** — list each analytics event from GDD §19.1 with the file:line that fires it.
4. **Test summary** — Core / EditMode / PlayMode counts, validator output, eval harness output (if the proxy was deployed).
5. **How to run** — open project, play from Boot, run tests, build Android/iOS/Windows, deploy proxy.
6. **Owner checklist** — every BLOCKED item with exact steps, in the order to do them.
7. **Known gaps and risks** — honest list, each with a proposed fix and effort estimate.

## Start now
Read the four files above, then begin with the first milestone not marked DONE in `docs/STATUS.md`. If `docs/STATUS.md` does not exist, create it with every milestone TODO and start M0. Your first message to me should be one line: which milestone and step you are starting. After that, do not report until a milestone is done or you are blocked — write to `docs/STATUS.md` instead.
