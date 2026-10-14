Apply the Definition of Done from CLAUDE.md to the current work before committing:
1. Trigger a Unity refresh via MCP and read the console — zero errors, zero new warnings.
2. Run Core/EditMode tests via MCP `run_tests` (and PlayMode if runtime code changed). Paste pass/fail counts.
3. If `content/` changed: /validate.
4. Check the touched screens in the Game view at 390×844 portrait AND 1920×1080 landscape; screenshot both.
5. Grep the diff for UI string literals (`.text = "`), and for `UnityEngine` usages inside Scripts/Core.
6. Commit with a conventional message; list any `// DECISION:` comments in the body.
