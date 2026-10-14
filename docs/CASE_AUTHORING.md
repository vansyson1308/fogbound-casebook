# Case Authoring — one page

How to write a story case (`content/cases/<id>.json`) that the engine can trust. Reference implementations: `c01_clockmaker.json` (tutorial) and `c02_violinist.json` (present-evidence case). Schema: `content/schema/case.schema.json`. Design rules: Design Bible v2 (§2.1 bundle lock, §2.2 Pressure, §2.4 Casebook, §2.5 hunches) and GDD §8.

## 1. Start from the story, then cut it into slots
Write the three true accounts (A/B/C) first: who, why, how, minute by minute. A different culprit per variant; from Case 2 on, a different method too. Then find the **variant slots**: one clue *place* whose *content* changes per variant, so the scene looks the same but means something else.
- Same id, different meaning: use `variantText` + `variantCardText` + `clueTokensByVariant`, and `iconByVariant` (and `overlayByVariant` on the hotspot when the object is not painted in the scene art).
- Typical slots: the object at the body (c02 `f_stair_item`: scarf / button / hook), the motive paper (c02 `f_letter`), the surgeon's detail that fixes the method (c02 `f_cause`), the thing on the glass (c02 `f_glass`).
- Constant clues (`text`/`cardText`) keep the variants honest: everyone sees the empty violin case and the crossed matches.
- Testimony that only exists in one variant gets `"variants": ["B"]`; a topic's `answer`/`reveals` can be per variant (`{"A": [...], "B": [...]}`).

## 2. Red herrings
Every innocent needs a secret that *looks* guilty and is satisfying to crack: flag the fact `herring: true`, give it a trigger (Pressure +1) and make their `breakLine` for the variants where they are innocent confess the herring (c01 Lottie's designs; c02 Rosa's cut E string, Ashby's affair, Reek hiding the violin he found). A herring may never be a deduction with `suspect` set — the validator fails any deduction that names an innocent in that variant. Null-suspect deductions (c02 `d_drugged`, `d_held_under`) explain *how* without naming *who*.

## 3. Pressure paths (Design Bible §2.2)
Pressure rises only on deterministic events: presenting a card that is a trigger for that suspect in that variant (+`pressure`), and confronting with a culprit deduction. Rules of thumb:
- The culprit must reach **Pressure ≥ 3 in every variant** from chips-reachable cards (validator check). Aim for 5–6 so players have several routes.
- Give each innocent ~3 Pressure of herring triggers so they can break too (the culprit breaking must not be the only break).
- **Make lies breakable by evidence.** The culprit's cover story is a `LIE:`; at least one trigger on a scene card collapses it and `reveals` an admission (c02 `x_ashby_scarf` → `f_ashby_stairs`, `x_rosa_button` → `f_rosa_button_claim`). That admission then pairs on the Board into a culprit deduction. Put a trigger on the culprit deduction card too (confronting is the payoff).
- One `(suspect, card, variant)` → one trigger. Split by variant when the reaction differs.

## 4. Topics and aliases
Each suspect gets 5–7 chips: alibi, about the victim, enemies, the key object, plus evidence-gated ones (`requires` / `requiresAny`). Use `repeatAnswer` + `revealsOnRepeat` for "ask twice" secrets. `aliases` feed the local intent matcher (Design Bible §2.3): lower-case phrases a player would actually type, EN **and** VI (matching is diacritic-insensitive), whole phrases beat word overlap, so prefer 2–4-word phrases ("where were you", "tối qua", "your boat"). Reuse shared alias lists for the common chips so every suspect answers "where were you" the same way.

## 5. Clue tokens and Vietnamese alternates
`clueTokens` are the words the player reasons with; the validator checks every token appears in the **card** text of every language. Numbers and times (`6:10`, `12:30`, `3000`) and proper names (`Lark Stairs`, `Countess`, `J.A.`) must appear literally in both languages. For words give the VI alternative with `|` (`"midnight|nửa đêm"`, `"hook|móc"`) and make sure the VI card uses exactly that spelling (watch `khoá`/`khóa`). Keep cards short (one line) and keep names in English.

## 6. Hotspot placement
Open the scene PNG and place each `shape {x,y,w,h}` (0..1, origin top-left) over the object actually painted; never ship `placeholder: true`. Avoid overlapping evidence boxes; flavour hotspots can be large. If a clue is not painted (c02 glasses, stair item), add an `overlay`/`overlayByVariant` with the `_256` evidence sprite on a plausible surface. One `inkwell` hotspot per scene (`char_inkwell_sleep|sit|peek|walk`), and one `arc` hotspot (crossed matches, `f_arc_match`, empty `clueTokens`) per Chapter 1 scene set — never needed for the solution. Check by drawing the boxes over the art before committing.

## 7. Author marks — the true account never reaches the model
`coverStory` per variant starts with `TRUE:` or `LIE:`. For a lie, write what the suspect *says*, then the truth in `(In truth …)`. The engine strips the prefix and the parenthesised truth before building the actor prompt, so the LLM only ever plays the cover story; facts the model may mention are only those the engine says are revealable. `tells` describe behaviour in the variants where the suspect lies. Never put the culprit's true account in `personality`, `speechStyle`, `fallbackLines` or topic answers. Scripted lines (`answer`, `reaction`, `breakLine`, `confession`) are shown verbatim and are never sent to the model as truth.

## 8. Proof and reveal
`proof` lists every card that legitimately proves the case (≥ 2; the player picks two). Include the culprit deductions and the decisive scene/testimony cards, not the herrings. `reveal.<V>` is 4–6 storyboard lines, each citing reachable cards. Motive and method options are shared by all variants (4 + 4), so add one decoy each that a careless player would pick (c02 `m_envy`, `x_string`).

## Checklist
- [ ] 3 variants, a different culprit each; method/motive per variant; story timeline consistent across all three.
- [ ] Every evidence icon mapped to a fact (`icon` / `iconByVariant`); scene/portrait art names exist.
- [ ] Each variant: culprit has ≥ 1 breaking deduction, reachable Pressure ≥ 3, no deduction names an innocent.
- [ ] Each innocent has a herring with trigger(s) and a herring `breakLine` for every variant they are innocent in.
- [ ] Every `required` fact and `proof` card reachable with chips + scene + presenting + Board only.
- [ ] Cover stories marked `TRUE:`/`LIE:`; lies carry `(In truth …)`; `tells` for the liar.
- [ ] Hotspots placed on the art, no `placeholder`; one `inkwell`, one `arc`.
- [ ] `python tools/extract_strings.py content/cases/<id>.json`, then `--lang vi`, translate every `TODO:` (address the detective as "ngài").
- [ ] `python tools/validate_cases.py --strings content/strings content/cases/<id>.json` → **0 failures, 0 warnings**.
