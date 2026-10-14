# M6 — QC fixes, Vietnamese fonts, visual polish, Pack 1 content

Independent QC (15 Oct 2026) re-ran everything on a clean copy: Core 328/328, EditMode 62/64 (2 skipped: non-Android target), PlayMode 15/15 (1 intentional skip), proxy 12/12, validator 25 files green, schema green. Code and content are accepted. This milestone fixes what QC found and finishes the items that were "built but not finished". Work in the RUN_ALL loop; update docs/STATUS.md; commit per step.

## 1. Vietnamese fonts (blocks the VI release)
New OFL fonts with full Vietnamese coverage are already in `Assets/_Fogbound/Fonts/`:
- `PlayfairDisplaySC-Regular.ttf`, `PlayfairDisplaySC-Bold.ttf` — titles (replaces IM Fell English SC for VI; keep IM Fell as the EN primary and Playfair SC as its fallback, or switch both locales to Playfair SC if the mixed look is worse — decide by screenshot and record the decision).
- `Lora-Variable.ttf`, `Lora-Italic-Variable.ttf` — body/chat (fallback for Libre Baskerville).
- `IBMPlexMono-Regular.ttf`, `IBMPlexMono-Bold.ttf` — typewriter cards/transcript (fallback for Special Elite).
- `Lexend-Variable.ttf` — easy-read toggle (fallback for Atkinson Hyperlegible).
Wire them in `FontAssetBuilder`: each TMP font asset gets the VI face in its fallback list; generate SDF atlases with the Vietnamese character set (Unicode ranges 0x1EA0–0x1EF9 plus Latin-1/Latin Extended-A/B, combining marks 0x0300–0x036F); remove LiberationSans from fallbacks. Add an EditMode test that renders a string containing "ấ ờ ữ Đ ệ" through every font asset and asserts no missing glyphs (`TMP_FontAsset.HasCharacters`). Screenshot the Suspect, Casebook and Verdict screens in VI, portrait and landscape, into `docs/reports/M6/`.

## 2. Visual bugs seen in the M1/M3 screenshots
- Top bar case title wraps mid-word ("The Clockmaker' / s Last Hour"). Make it single-line: NoWrap + auto-size min 14 or ellipsis overflow; verify with the longest title (c05) in VI.
- Suspect portrait sits on a flat dark navy rectangle. Portraits are transparent PNGs — give them a parchment/vignette backing (`ui_paper_tile` with a soft radial mask) and the card frame edge; no flat colour box.
- The Scene tutorial bubble ("Tap anything that looks out of place") still shows on the Board tab. Tutorial beats must dismiss when their condition is met or the tab changes; re-check every beat's dismissal.
- Deduction toast overlaps the tutorial bubble; stack toasts above tutorials, never both in the same band.
- Patience teacups: confirm Pressure cracks render on the portrait frame at 1/2/3 (no screenshot showed them). Add a screenshot at Pressure 3.

## 3. UI chrome polish (Design Bible §15.3)
Buttons are currently flat orange rectangles. Apply the visual language once in `UiFactory` so every screen inherits it: paper texture on panels, ink borders, brass gradient on primary buttons, **wax seal** (`ui_wax_seal`) on the Accuse confirm, pins (`ui_pin`) on Board cards, masthead on Morning Edition (exists), subtle gaslight flicker on the Title (exists; keep "Reduce motion" behaviour). Keep contrast ≥ 4.5:1 for body text. Before/after screenshots of Title, Case screen, Accusation.

## 4. Finish the "built but not finished" list from ACCEPTANCE_REPORT §7
- Casebook card detail view (tap a card → full text, source, suspect, linked deductions, star, "show to…").
- Game Center / Play Games achievement hooks (UGS-independent; use the platform SDK wrappers behind `IAchievements`; mock in Editor).
- Pack bundles for iOS and Windows (not only Android) via `BuildScripts` — one command per platform.
- Hotspots in c05_christmas that "sit next to their clue": move them onto the clue with the hotspot tool; validator warning-free.

## 5. Pack 1 content now, art later
Write `c04_lamplighter_1`, `c05_lamplighter_2`, `c06_lamplighter_3` (rename c05_christmas → `s01_christmas`, keep the seasonal flag) following `docs/CASE_AUTHORING.md`: 3 variants each, the crossed-matches arc advancing, finale unmasking a Lamplighter agent (GDD §10.2). Validator + strings EN/VI green, chips-only playthrough tests. Delete `c04_sample`. For every new scene/portrait/icon, add a row to `docs/ART_REQUESTS.md` with the exact asset id, size, and a Codex prompt in the style of `art_source/` prompts, so the owner can generate the art in one batch. Until art lands, point the ids at stand-in assets and mark the pack `"artPending": true` so the shop hides it.

## 6. Eval harness dry run
`tools/eval_actor.py` must run offline against the mock actor (`--mock`) so CI can exercise it; keep the live mode for the deployed proxy.

## Exit criteria
Tests all green (Core/EditMode/PlayMode) incl. the new glyph test; VI screenshots show correct diacritics on every screen; before/after polish screenshots; Pack 1 cases validator-green with ART_REQUESTS complete; STATUS.md BLOCKED list reduced to accounts/art/device items only.
