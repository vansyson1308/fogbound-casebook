# Art Requests

Art that content needs for release but does not exist yet. The validator fails on art names with no PNG under `UnityProject/Assets/_Fogbound/Art/`, so the case JSON uses existing art as **stand-ins** until these land. When a file is delivered: drop the PNG in the folder shown, run `python tools/convert_assets.py` if it came as WebP, swap the id in the case JSON, and re-run `python tools/validate_cases.py --strings content/strings`.

Conventions (match what's already shipped):
- **Scenes**: 1536×1024 PNG, `Art/Scenes/`, `scene_<case>_<place>`. Painted watercolour-and-ink, warm gaslight against a cold fog palette. Every clue object has to be *painted*, so hotspots can sit on it.
- **Evidence**: 512×512 PNG plus a 256×256 `_256` copy, transparent background, `Art/Evidence/`, `ev_<case>_<thing>`. Single object, three-quarter view, soft shadow. The 256 copy doubles as the scene overlay sprite.
- **Portraits**: 768×1152 PNG, transparent background, `Art/Chars/`, `char_<case>_<id>_{neutral,nervous,angry,broken}` (all four expressions, same pose and crop).
- **Victim engraving**: 512×512 PNG, `Art/Engravings/`, `portrait_<case>_<id>`. Newspaper-engraving style like `portrait_c03_fenwick`.

---

## s01_christmas — "A Christmas Poisoning" (renamed from c05_christmas in M6; art ids keep the `_c05_` infix) (seasonal pack `xmas`, live by 20 Dec)

Christmas Eve, Wednesday 24 December 1890, at 9 Fogmoor Lane (the player's study) and the kitchen of No. 11 next door. The victim, Mr Aldous Crabtree, is a retired chronometer maker. He survives.

### Scenes

| id (to create) | Stand-in now | Brief |
|---|---|---|
| `scene_c05_study_xmas` | `scene_hub_study` | The hub study, dressed for Christmas Eve: holly and ivy on the shelves, a paper chain across the case board, candles. **Must paint:** Mrs Pell's wassail bowl and blue-and-white cups on the desk; a pudding plate (holly sprig, sixpence) in front of the typewriter; a tumbler by the mantel clock; Crabtree's coat over the green wing chair; a carol sheet on the window seat by the fern; a coal scuttle; a lady's writing case on the side table. Carollers' lanterns in the frosty street outside. |
| `scene_c05_kitchen` | `scene_c01_workshop` (the Fetter Lane workshop, used as "Crabtree's kitchen, where he keeps his chronometer bench") | No. 11's kitchen: a black range with a copper pudding pan, a dresser shelf with a labelled tin (TARTAR EMETIC), a scrubbed pudding board and knife on the table, a small grate with charred paper, a basket of brown-paper parcels, chalk tallies on the inside of the back door, a chronometer under a glass dome on a side bench, a grey shawl over a chair. Back door open on a snowy yard. Window looking onto the lane. |

Hotspot boxes in `content/cases/s01_christmas.json` were placed on the stand-in art and have to be moved when the new scenes land. M6: clues the stand-in art does not paint now carry stand-in overlays so the box sits on a visible clue — `h_mantel_glass` (`ev_c02_glass_cloudy_256` / `ev_c03_port_glass_256` in C), `h_window_seat` (`ev_c03_form_256` as the carol sheet), `h_side_table` (`ev_c01_letter_256` as the manuscript); the facts use the same icons. `h_plate` (desk where the plate goes), `h_wingchair` (the chair the coat hangs on) and `h_back_door` (the door the tally is chalked on) sit on the clue's place. Remove the overlays and stand-in icons when the painted scenes and `ev_c05_*` icons land.

### Suspect portraits (4 expressions each)

None of the four suspects is a Chapter 1 character (see the decision note below). Each one borrows a Chapter 1 portrait whose costume fits the role. **These stand-ins must be replaced before release**: Chapter 1 players will recognise the faces.

| id (to create) | Stand-in now | Brief |
|---|---|---|
| `char_c05_crumb` | `char_c01_pymm` | Mrs Hepzibah Crumb, 60, Crabtree's cook-housekeeper. Stout, rosy, floury forearms. Mob cap with a holly sprig, a big apron over dark wool, a wooden spoon. *Broken*: apron to her eyes. |
| `char_c05_mallow` | `char_c02_ashby` | Mr Cyprian Mallow, 45, choirmaster of St Ursula's. Lean and theatrical. Long muffler, an overcoat over his cassock-black suit, a rolled carol sheet held like a baton, a carol-singer's lantern. *Broken*: muffler loosened, hand over his eyes. |
| `char_c05_honora` | `char_c03_clara` | Mrs Honora Lisle, 40, Crabtree's widowed niece. Elegant half-mourning (grey and black), jet earrings, a pencil behind one ear she has forgotten about, a reticule. *Broken*: very still, wedding ring half off. |
| `char_c05_kit` | `char_c03_prentice` | Kit Pennick, 17, poulterer's lad from Leadenhall Market. Striped butcher's apron under a too-big jacket, flat cap, a feather on his sleeve, carol sheet in a mittened hand, red nose and ears. *Broken*: cap crushed in both hands. |
| `portrait_c05_crabtree` (engraving) | none (`victimPortrait` left out) | Mr Aldous Crabtree, 72. Thin, sharp-nosed, mutton-chop whiskers, a jeweller's loupe on a ribbon, a nightcap. Newspaper engraving. |

Optional festive variants of the recurring cast for the case intro and outro: `char_hattie_xmas` (paper crown, medical bag) and `char_gully_xmas` (an off-duty muffler). Not referenced by the JSON.

### Evidence icons (512 + `_256`)

| id (to create) | Fact | Stand-in now | Brief |
|---|---|---|---|
| `ev_c05_pudding_plate` | `f_plate` | none | Plate with a dark Christmas-pudding slice, a holly sprig, a silver sixpence. The variant art needs the slice's cut sides **dry and crusted** in A and **moist** in B/C. Use `iconByVariant`, or one icon if the art can stay neutral. |
| `ev_c05_wassail_cup` | `f_cup` | `ev_c01_cup` (a white cocoa cup) | Blue-and-white china cup with roasted-apple wassail dregs. A B-variant icon should show a dark red-brown syrup under the dregs. |
| `ev_c05_powder_glass` | `f_glass` | none | Small tumbler with a chalky white ring (A/B). For C: the same tumbler rinsed and wet, droplets. |
| `ev_c05_coat_pocket` | `f_coat` | none | Black frock coat breast pocket with folded papers peeking out. |
| `ev_c05_carol_sheet` | `f_carols` | none | Printed carol sheet, 'God Rest You Merry, Gentlemen', with pencilled tempo marks. B variant: a sticky red-brown cup ring. |
| `ev_c05_scuttle_find` | `f_scuttle` | none | Per variant (`iconByVariant`): A a twist of brown spice paper with white grains; B a cork stamped VIN. ANTIM.; C a folded chemist's paper, TARTAR EMETIC — POISON — Pellow & Son, Strand. Suggested ids `ev_c05_spice_twist`, `ev_c05_cork`, `ev_c05_chemist_paper`. |
| `ev_c05_manuscript` | `f_manuscript` | none | Writing case open on a handwritten manuscript titled 'The Plum-Pudding Poisoner, by A Lady'. |
| `ev_c05_emetic_tin` | `f_tin` | none | Japanned tin, hand-lettered TARTAR EMETIC. A: open and scraped empty, with a spoon. B/C: lid on, dusty. |
| `ev_c05_pudding_board` | `f_board` | none | Wooden board and knife. A: crumbs and a wedge-shaped print. B/C: scrubbed clean, pudding cloth. |
| `ev_c05_burnt_paper` | `f_grate` | `ev_c03_ash_paper` (generic charred handwritten paper; a fair match) | Optional: three variant scraps (a Bath lodging letter, an organ fund audit page, a draft will) so `iconByVariant` can tell them apart. |
| `ev_c05_food_basket` | `f_basket` | none | Wicker basket of brown-paper parcels labelled with children's names, a sugar mouse on top. |
| `ev_c05_goose_tally` | `f_slate` | none | Chalk tally on a door plank: "Goose 14 lb / 10 lb 2 oz!! Tell master?" |

Also wanted: Christmas pudding and goose props, if the board or store art needs them (`ev_c05_goose`, `ev_c05_pudding_whole`). These are pack-thumbnail candidates and are not referenced by the JSON.


### B9 concrete ids (authoritative for `tools/land_art.py`; supersedes the evidence table above)
Scenes: `scene_c05_study_xmas` (stand-in `scene_hub_study`), `scene_c05_kitchen` (stand-in `scene_c01_workshop`). Portraits: `char_c05_crumb`←`char_c01_pymm`, `char_c05_mallow`←`char_c02_ashby`, `char_c05_honora`←`char_c03_clara`, `char_c05_kit`←`char_c03_prentice`. Engraving: `portrait_c05_crabtree`.
Evidence (fact → icon): `f_plate` → iconByVariant A `ev_c05_pudding_plate_dry`, B/C `ev_c05_pudding_plate_moist` · `f_cup` → A/C `ev_c05_wassail_cup`, B `ev_c05_wassail_cup_syrup` · `f_glass` → A/B `ev_c05_powder_glass`, C `ev_c05_powder_glass_rinsed` · `f_coat` → `ev_c05_coat_pocket` · `f_carols` → A/C `ev_c05_carol_sheet`, B `ev_c05_carol_sheet_ring` · `f_scuttle` → A `ev_c05_spice_twist`, B `ev_c05_cork`, C `ev_c05_chemist_paper` · `f_manuscript` → `ev_c05_manuscript` · `f_tin` → A `ev_c05_emetic_tin_open`, B/C `ev_c05_emetic_tin` · `f_board` → A `ev_c05_pudding_board_crumbs`, B/C `ev_c05_pudding_board_clean` · `f_grate` → A `ev_c05_burnt_paper_letter`, B `ev_c05_burnt_paper_audit`, C `ev_c05_burnt_paper_will` · `f_basket` → `ev_c05_food_basket` · `f_tally` → `ev_c05_goose_tally`. (Fact ids are the ones in `s01_christmas.json`; if a name differs, match by meaning and fix the mapping here.)

### Audio (stand-ins)

The study uses `amb_club_fire` and the kitchen uses `amb_workshop_tick`. Wanted: `amb_xmas_carols` (fire crackle with distant carollers) and `amb_kitchen_range` (range tick, kettle, ticking chronometer).

### Decision: why the suspects are not Chapter 1 characters

The brief suggested Chapter 1 guests (Lottie, Rosa, Major Dunmore, Mrs Pymm). The case is set after Chapter 1, and every Chapter 1 suspect is the convicted culprit in one variant of their own case. Putting any of them free at a Christmas party would contradict that variant for a third of players. The c05 suspects are new characters, so every Chapter 1 ending stays possible. The Chapter 1 portraits are used only as costume-matched stand-ins, listed above.

---

## Pack 1 — "The Lamplighter" (`pack1`, cases `artPending: true` — the shop hides the pack until every row below lands)
Story bible: `docs/PACK1_ARC.md`. The Christmas case already uses `*_c05_*` art ids, so Pack 1 case 2 uses the `c05l` infix.

### Art Requests: c04_lamplighter_1, "The Lamplighter's Round"

Pack 1 "The Lamplighter" (`pack1`), case 1 of 3. Monday 1 December 1890, dawn, Clerkenwell. Josiah Wren, lamplighter of the St John's round, is found dead at the foot of his ladder under lamp no. 7 in Gaslight Court. The second scene is the Lamplighters' Lodge on St John Street, the depot where the lamplighters sign out.

The case ships with `"artPending": true`, and every art id in `content/cases/c04_lamplighter_1.json` currently points at a Chapter 1 **stand-in** (see the tables). When a file lands:
1. Drop the PNG in the folder shown. Run `python tools/convert_assets.py` if it came as WebP.
2. Swap the id in the case JSON.
3. Move the hotspots listed for that scene (Editor hotspot tool, or edit `shape` and check by drawing the boxes over the art).
4. Re-run `python tools/validate_cases.py --strings content/strings`.
5. Set `artPending` to false once nothing in this file is still a stand-in.

Conventions are in `docs/ART_REQUESTS.md`. The Codex procedure (master task prompt, STYLE BLOCK, AVOID BLOCK, expression edits, technical specs) is in `../art_direction/source-prompts.md`. **Every prompt below is pasted as: STYLE BLOCK + prompt + AVOID BLOCK.** Scenes contain no people and no cat. Portraits use the standard framing and the four expression edits in section 6 of that file.

---

#### Scenes (1536×1024, opaque, `Art/Scenes/`)

| id (to create) | Size | Stand-in now | Hotspots to move when it lands | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|---|
| `scene_c04_court` | 1536×1024 | `scene_c02_stairs` (Lark Stairs. The wall lamp is used as lamp 7, its scroll bracket as the ladder rest, the stage door as the chemist's door, the red curtain as the shop window, the brass handrail as the ladder, the drain-pipe as the pole, the mooring ring on the kerb as the gutter grating) | `h_lamp7`, `h_ladder_rest` (arc), `h_pole`, `h_ladder`, `h_gutter` (variant overlays sit here), `h_shop_door`, `h_shop_window`, `h_standpipe`, `h_step`, `h_chalk`, `h_crates`, `h_skyline`, `h_cat_court` (inkwell) | A narrow cobbled Victorian court in Clerkenwell, London ("Gaslight Court"), at dawn on a frosty December morning, seen as a wide eye-level panorama. CENTRE-RIGHT, the main subject: a gas street lamp (lamp no. 7) on an ornate black iron wall bracket above a small chemist's shop. Its glass lantern is unlit, and a small brass plate on the bracket has a tiny scratched cross. Directly under the lantern is a short iron cross-arm, the ladder rest, with two tiny burnt matches laid crossed on it. A wooden lamplighter's ladder lies flat on the cobbles at the foot of the wall, its feet still set neatly against the kerb (no person). A long wooden lighting pole with a brass hook head lies along the gutter beside it. In the gutter, under the lamp, is a square cast-iron drain grating, clearly visible and empty. RIGHT: the chemist's shopfront. It has a dark green door whose glass panel holds a framed certificate with a black mourning ribbon across one corner (no legible text), a bow window displaying two tall glass show carboys of coloured water (one ruby red, one emerald green) with cut-glass stoppers, and a white-scrubbed stone step. Behind the window a gas jet is turned low. Stacked wooden bottle crates sit under a tarpaulin beside the shop, and a small iron-bound carrier's chest stands in the right foreground. LEFT-CENTRE: an iron stand-pipe (street pump) white with frost, with a milk-woman's two churns set down beside it. Near the lamp, a constable's chalk ring is drawn on the cobbles and a police bull's-eye lantern stands on the kerb. LEFT: the court's entrance arch onto a wider street, and further down the court a second gas lamp (lamp 8) still burning amber. Above the roofs, pale dawn sky and the faint dome of St Paul's in the fog. Cold pearly dawn light, frost on the cobbles, one warm glow from lamp 8. No people, no body. |
| `scene_c04_lodge` | 1536×1024 | `scene_c03_telegraph` (the night telegraph office. The pigeonhole wall is used as the round-book rack, the clipboards as the lamp schedule, the paper stack by the tape machine as the sign-out book, the telegraph keys as the burner tray, the coat on its hook as Wren's coat, the right-hand green lamp as the Inspector's lantern) | `h_round_book` (arc), `h_schedule`, `h_lodge_book`, `h_burners`, `h_coat`, `h_lantern`, `h_clock`, `h_rack`, `h_stool`, `h_window`, `h_lodge_lamp`, `h_basket`, `h_cat_lodge` (inkwell) | The Lamplighters' Lodge, a small brick-walled Victorian gas company depot on St John Street, London, before dawn, seen as a wide eye-level panorama. LEFT THIRD: a long scrubbed foreman's bench with a shallow wooden tray of spare brass gas-lamp burners in neat rows, a few gaps in the rows. On the bench is a green-shaded oil lamp turned up full. Above the bench, pinned to the wall by the door, is a large printed lamp schedule with a red wax seal (illegible). CENTRE: a tall wooden rack of pigeon-holes with small name cards, each holding a battered pocket notebook (round books); one pigeon-hole at eye level holds a worn brown round book. In front of the rack, a high clerk's counter holds a large open sign-out ledger (ruled columns, no legible writing) and an inkstand. A plain round wall clock hangs above the rack, stopped. Under the rack is a low wooden chest for spare wicks. RIGHT THIRD: a row of iron coat pegs with a lamplighter's own brown overcoat on one peg, one pocket bulging with folded paper. Beside it, on its own hook, hangs a handsome hand lantern with green Company glass. A high stool stands by the counter, a pot-bellied iron stove glows in the corner, and a wicker waste-paper basket sits on the floor. Long wooden ladders are racked flat along the back wall, and a rack of lighting poles with brass hooks leans in the corner. A window looks onto the yard and a street lamp still burning in the fog. Warm stove and lamp glow inside, cool blue pre-dawn fog outside. No people. |

Notes:
- In variant B the green carboy in the chemist's window **has lost its stopper**. The scene is shared by all variants, so paint both carboys stoppered. The variant difference lives on the card and icon (`ev_c04_carboys_open`, below). If the art team prefers, add `overlayByVariant` on `h_shop_window` with that `_256` sprite.
- The gutter grating must stay **empty**. The variant items (glove / stopper / lamp-key) are overlay sprites from the evidence icons (`overlayByVariant` on `h_gutter`).
- The two crossed matches on the ladder rest are the arc clue (`f_arc_match`) and **must be painted**: small, but readable at phone size.

#### Suspect portraits (768×1152 processed, generated 1024×1536, transparent, `Art/Chars/`, 4 expressions each)

Generate `_neutral` from the prompt, then `_nervous`, `_angry` and `_broken` as image edits from the neutral image (section 6 of `source-prompts.md`). The JSON references the base id (`"portrait": "char_c04_<id>"`). **The stand-ins are Chapter 1 faces and must be replaced before release.**

| id (to create) | Size | Stand-in now | Codex prompt for `_neutral` (prefix STYLE BLOCK, suffix AVOID BLOCK) | Nervous gesture / broken note |
|---|---|---|---|---|
| `char_c04_skerritt` (`_neutral`, `_nervous`, `_angry`, `_broken`) | 1024×1536 → 768×1152 | `char_c01_crane` | Mr Lemuel Skerritt, 49, District Inspector of Lamps for a Victorian gas company. Neat, narrow and upright, with thinning dark hair combed flat, precise mutton-chop whiskers, small pale eyes and a disapproving mouth. He wears a dark navy frock coat with plain brass buttons (no insignia, no text), a stiff wing collar and a black stock, and a watch chain. He holds a slim leather-bound schedule book against his chest in one grey-gloved hand; the other hand is bare. Officious, punctilious, proud of the Company. Portrait framing per spec. | *Nervous*: squaring the edges of the schedule book that are already square. *Broken*: collar loosened, the schedule book hanging forgotten at his side. |
| `char_c04_bramwell` (`_neutral`, `_nervous`, `_angry`, `_broken`) | 1024×1536 → 768×1152 | `char_c03_clara` | Mrs Esther Bramwell, 41, widow keeping her late husband's chemist's shop. Handsome and capable, with dark hair in a firm low knot and a few grey strands, a strong straight nose and intelligent hazel eyes. She wears a black half-mourning dress with grey cuffs, a long white dispensing apron, and a small jet brooch. She holds a polished brass dispensing scale's pan in one hand and a folded paper powder in the other. Brisk, proud, warm under the starch. Portrait framing per spec. | *Nervous*: counting on her fingertips under her breath, eyes flicking sideways. *Broken*: apron clutched in both hands, head bowed. |
| `char_c04_alfie` (`_neutral`, `_nervous`, `_angry`, `_broken`) | 1024×1536 → 768×1152 | `char_c03_prentice` | Alfie Cobb, 17, apprentice lamplighter. Wiry and gangly, with a cheeky snub-nosed face, freckles, big earnest brown eyes and tufty mouse-brown hair under a battered peaked cap. He wears a too-big brown corduroy jacket with patched elbows over a collarless shirt, a knitted red muffler and fingerless mittens, with a small brass lamp-key on a string round his neck (plain, no number). Eager, cheeky, soft-hearted, scared. Portrait framing per spec. | *Nervous*: twisting his cap round and round in his hands. *Broken*: cap crushed to his chest, tears on his cheeks. |

#### Victim engraving (512×512 processed, generated 1024×1024, opaque cream, `Art/Engravings/`)

| id (to create) | Size | Stand-in now | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|
| `portrait_c04_wren` | 1024×1024 → 512×512 | `portrait_c01_edwin` (the Chapter 1 clockmaker; replace before release) | A Victorian newspaper wood-engraving portrait (black ink fine cross-hatching on off-white newsprint, no colour) of Josiah Wren, 54, a London lamplighter: a weathered, kindly, stubborn face, a short grizzled beard, deep crow's-feet, a flat cloth cap, the collar of a heavy work coat turned up, inside a simple engraved oval border. Head and shoulders. No text, no caption. |

#### Evidence icons (512×512 + `_256`, transparent, `Art/Evidence/`)

Generated at 1024×1024 transparent. Single object, centred, three-quarter view from slightly above, light from upper left. The `_256` copy doubles as the scene overlay sprite.

| id (to create) | Fact | Size | Stand-in now | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|---|
| `ev_c04_ladder` | `f_ladder` | 512 + 256 | `ev_c02_scuffs` | A short wooden lamplighter's ladder with two hooked iron tips at the top, lying on its side on a few frosty cobblestones, its feet set neatly against a granite kerb edge. |
| `ev_c04_pole` | `f_pole` (B/C) | 512 + 256 | `ev_c02_hook` | A lamplighter's long wooden lighting pole, shown diagonally and cropped to the top half, with a brass hook-and-wick head dull with green verdigris and black soot. |
| `ev_c04_pole_wiped` | `f_pole` (A) | 512 + 256 | `ev_c02_hook` | The same lamplighter's lighting pole, but the brass hook head is wiped bright and gleaming while the shaft below stays black with soot. A crumpled white handkerchief lies beside it. |
| `ev_c04_glove` | `f_gutter` (A) | 512 + 256 | `ev_c01_glove` | A gentleman's grey kid glove, wet and dark with water, lying across the bars of an iron drain grating. Tiny inked initials inside the cuff read exactly "L.S." (only that text). |
| `ev_c04_stopper` | `f_gutter` (B) | 512 + 256 | `ev_c03_stopper_lavender` | A large heavy cut-glass stopper from a chemist's show carboy, as big as a fist, wet, its facets stained bright emerald green, lying on an iron drain grating. |
| `ev_c04_lamp_key` | `f_gutter` (C) | 512 + 256 | `ev_c01_yard_door` | A rusty iron lamp-key with a square socket end and a flat round bow stamped with the number "12" (only that text), lying across the bars of an iron drain grating. |
| `ev_c04_certificate` | `f_cert` | 512 + 256 | `ev_c03_form` | A framed Victorian pharmaceutical chemist's certificate behind glass, ornate engraved border and seal, illegible copperplate lines, with a black mourning ribbon tied diagonally across one corner of the frame. |
| `ev_c04_carboys` | `f_shop_window` (A/C) | 512 + 256 | `ev_c01_bottle` | Two tall pear-shaped glass chemist's show carboys side by side, one filled with ruby-red water and one with emerald-green water, each closed with a large faceted cut-glass stopper, glowing as if lit from behind. |
| `ev_c04_carboys_open` | `f_shop_window` (B) | 512 + 256 | `ev_c01_bottle` | The same two chemist's show carboys, red and green, but the green carboy's neck stands open with no stopper and a drip of green water runs down its shoulder. |
| `ev_c04_scorched_slip` | `f_arc_slip` (arc) | 512 + 256 | `ev_c01_fragment` | A small folded slip of paper scorched brown and curled at the edges by a gas flame, with a short pencilled line of handwriting (illegible scrawl), beside a fragment of lamp glass. |
| `ev_c04_lodge_book` | `f_lodge_book` | 512 + 256 | `ev_c01_ledger` | A large open sign-out ledger with ruled columns of times and names in neat ink (illegible), a steel-nib pen lying in the gutter of the book, and a small brass key tag beside it. |
| `ev_c04_vestry_letter` | `f_coat_paper` (A) | 512 + 256 | `ev_c02_letter` | A folded letter in careful working-man's handwriting (illegible), with a column of tally marks in the margin and an unsealed envelope, pulled from a coat pocket. |
| `ev_c04_society_letter` | `f_coat_paper` (B) | 512 + 256 | `ev_c03_brother_wire` | An official Victorian letter on heavy cream paper with an embossed crest of a mortar and pestle at the top (no readable text) and a red wax-sealed envelope beneath it. |
| `ev_c04_pawn_ticket` | `f_coat_paper` (C) | 512 + 256 | `ev_c01_cab_ticket` | A small Victorian pawnbroker's ticket on buff card with a perforated stub, a printed border of three balls, and a pencilled note scribbled on its back edge (illegible). |
| `ev_c04_green_lantern` | `f_lantern` (B/C) | 512 + 256 | `ev_c01_tallow_candle` | A handsome brass hand lantern with panes of deep green glass and a carrying ring, unlit, cold and dry, the wick neatly trimmed. |
| `ev_c04_green_lantern_fogged` | `f_lantern` (A) | 512 + 256 | `ev_c01_tallow_candle` | The same brass hand lantern with green glass, its panes beaded with fog droplets and a thin curl of smoke rising from the freshly snuffed wick. |
| `ev_c04_burner_tray` | `f_burner_tray` | 512 + 256 | `ev_c01_smudge_tallow` | A shallow wooden tray of brass gas-lamp burners set in neat rows, three empty places in the rows. A chalked tally on the tray's lid shows only tick marks (no numbers). |
| `ev_c04_schedule` | `f_schedule` | 512 + 256 | `ev_c03_wire_carbon` | A printed Victorian gas company lamp schedule, a long sheet with ruled columns (illegible) and a red wax seal at the foot beside an inked signature flourish. |
| `ev_c04_round_book` | `f_arc_book` (arc) | 512 + 256 | `ev_c03_ledger` | A battered pocket-sized brown leather notebook lying open, showing a handwritten list of lamps (illegible) with a few entries marked by a small scratched cross in the margin. |

`f_arc_match` already uses the final shared icon `ev_arc_matches`, so it needs no new art.

Once the variant icons land, switch the facts to `iconByVariant`: `f_pole` A to `ev_c04_pole_wiped` and B/C to `ev_c04_pole`; `f_gutter` A/B/C to `ev_c04_glove`, `ev_c04_stopper` and `ev_c04_lamp_key` (and the `_256` versions in `h_gutter.overlayByVariant`); `f_shop_window` A/C to `ev_c04_carboys` and B to `ev_c04_carboys_open`; `f_coat_paper` A/B/C to the letter, the Society letter and the pawn ticket; `f_lantern` A to `ev_c04_green_lantern_fogged` and B/C to `ev_c04_green_lantern`.

#### Audio (stand-ins)

The court uses `amb_river_dawn` and the Lodge uses `amb_telegraph_tick`. Wanted: `amb_court_dawn` (frosty hush, a distant milk-cart, a hissing gas lamp, one early sparrow) and `amb_lodge_stove` (stove tick and crackle, a ladder knocking on brick, keys on hooks).

### c05_lamplighter_2 — "The Gasworks Ghost" (Pack 1 `pack1`, case 2 of 3)

Night of Saturday 6 December 1890, Nine Elms Gasworks on the Thames (Metropolitan Gaslight & Coke Company). The night engineer, Mr Walter Hensley, is found dead of gas in the valve house at 2:15 am. The stokers swear the works ghost walked the retort-house gallery at 1:30 with a lantern. The case JSON (`content/cases/c05_lamplighter_2.json`) has `"artPending": true` and uses the stand-ins below until this art lands.

**Prefix.** The Christmas case (`s01_christmas`) already uses `*_c05_*` art ids, so every id here uses the prefix **`c05l`**.

**Codex prompts.** Build each prompt as **STYLE BLOCK + the asset prompt + AVOID BLOCK**, as in `../art_direction/source-prompts.md` §2–§3. Sizes and framing follow §3b of that file: scenes 1536x1024 opaque, portraits 1024x1536 transparent, engravings 1024x1024 opaque cream, evidence 1024x1024 transparent. For evidence, put this line in front of each prompt: *"Single object, centred, 3/4 view from slightly above, isolated on a transparent background, no text."* Portrait expressions are image edits of `_neutral` using the §6 edit prompts. The signature nervous gesture for each suspect is given below.

When a file lands: drop the PNG in the folder shown, swap the id in the case JSON, re-place the hotspots listed, and re-run `python tools/validate_cases.py --strings content/strings`. Then set `artPending` to `false` once every row is done.

#### Scenes (`Art/Scenes/`, 1536x1024)

| id (to create) | Stand-in now | Hotspots to move when it lands | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|
| `scene_c05l_retort` | `scene_c01_workshop` (the Fetter Lane workshop: the stove stands in for the furnace, the wicker basket for the coke barrow, the wall clock for the pressure gauge, the windowsill oil lamp for the ghost's lantern, the blanket-draped chair for the stokers' bench) | **All of them.** Evidence: `h_gauge_board` (on the wall clock now), `h_gallery_stair` (on the windowsill oil lamp now), `h_coke_barrow` (wicker basket), `h_stokers_bench` (grey blanket on the chair). Flavour: `h_furnace`, `h_coke_heap`, `h_yard_door`, `h_tea_kettle`, `h_retort_window`, `h_bait_table`. Inkwell: `h_cat_retort`. When the empty gallery stair is painted, give `h_gallery_stair` an `overlayByVariant` with the three lantern `_256` sprites below. | The retort house of a Victorian riverside gasworks at night, wide eye-level panorama, no people, no cat. LEFT THIRD: an iron gallery with a handrail running along the upper wall, and a steep iron **gallery stair** coming down to the floor; the bottom treads are clearly visible and **empty** (a lantern overlay will sit there). Below it, a long wooden **stokers' bench** against the wall with jackets on pegs; a crumpled bundle of pale cloth is just visible behind it. CENTRE: a row of brick-arched **retort furnaces** with iron doors, one door open on a white-orange glow; a heap of fresh steaming **coke** raked out on the iron floor plates; a wooden **coke barrow** with long handles and chalk marks on its side (illegible), a small bundle of papers tucked in one handle. On the brick pier between the furnaces: a **pressure gauge board** with three round brass gauges and one **recording gauge** (a brass drum with a paper chart and a pen arm). A battered tin **tea kettle** on a ledge by the furnace. RIGHT THIRD: a tall open **yard door** onto fog, showing a small brick valve house across a wet cobbled yard and the dim drum of a gasholder beyond; a stokers' **bait table** with tin cans and a round stool. Grimy high windows with the river and a coal jetty in fog. Fierce amber furnace light against cold teal fog. **Must paint:** the gallery stair (empty bottom treads), the stokers' bench, the coke barrow with papers in the handle, the gauge board with the recording drum, the furnaces, the coke heap, the kettle, the yard door, the bait table and stool. **Do not paint:** any lantern on the stair, any ghost or figure, any readable chalk or labels. |
| `scene_c05l_valve` | `scene_c01_shop` (the clockmaker's shop: the long-case clock stands in for the governor, the front door for the valve-house door, the counter's open ledger for the night log, the frosted window for the river-wall ventilator, the wooden box on the counter for the sample case, the paper and the sealed envelope on the side desk for the paybook and the counterfoil, the wall of clocks for the station gauges) | **All of them.** Evidence: `h_governor` (clock pendulum case now), `h_door` (shop front door), `h_log_desk` (open ledger), `h_ventilator` (frosted window), `h_sample_case` (small box on the counter), `h_paybook` (paper on the side desk), `h_counterfoil` (sealed envelope on the side desk). Arc: `h_governor_crown` (on the clock plinth now; must sit on the governor's base). Flavour: `h_station_gauges`, `h_desk_lamp`, `h_tool_chests`. Inkwell: `h_cat_valve`. Optional: add `overlayByVariant {"C": "ev_c05l_ventilator_stuffed_256"}` on `h_ventilator` and `{"C": "ev_c05l_door_wedge_256"}` on `h_door` if the painted vent and door stay neutral. | The valve house of a Victorian gasworks at night, a small brick room, wide eye-level panorama, no people, no cat. LEFT THIRD: a heavy plank **door** with iron straps, a big iron lock plate with a clear **keyhole**, and a key hook on the wall beside it; the stone step is visible below. Next to it the **station governor**: a squat iron bell-tank as tall as a man, with brass pipes and a big hexagonal **inlet nut** at its side, a small brass **vent cock** with a T-handle on its domed crown, and a broad iron **base plinth** with a flat ledge at knee height (two crossed burnt matches will be overlaid there; leave the ledge clear). CENTRE: a wall of round brass **station gauges** (six or seven dials) above a sloping wooden **log desk** with a large open **night log** (ruled pages, no legible writing), a pen in an inkstand, a green-shaded oil **desk lamp** turned low, and a small wooden **sample case** with a few corked glass tubes beside a little brass test cock on a pipe. An old wooden armchair in front of the desk. RIGHT THIRD: high on the river wall, a louvred iron **ventilator** grille with fog beyond; under it a small side desk with an open cloth-bound **paybook** and a buff telegram form tucked under an inkstand; a stack of fitters' **tool chests** and a coil of hose against the wall. Warm lamp glow against cold teal fog; a faint haze in the air. **Must paint:** the door with the keyhole and key hook, the governor (inlet nut, vent cock, base ledge), the gauges, the log desk with the open night log, the sample case and test cock, the armchair, the ventilator, the side desk with the paybook and the telegram form, the tool chests. **Do not paint:** matches, a wedge, cotton waste in the vent, readable text. |

#### Suspect portraits (`Art/Chars/`, 768x1152 processed; `_neutral`, `_nervous`, `_angry`, `_broken`)

None of the three suspects comes from Chapter 1 or the Christmas case. Each one borrows a portrait whose costume fits the role. **Replace these before release**: Chapter 1 players will recognise the faces.

| id (to create) | Stand-in now | Codex prompt for `_neutral` (prefix STYLE BLOCK, suffix AVOID BLOCK), then the §6 edits |
|---|---|---|
| `char_c05l_tallis` | `char_c01_crane` | Mr Ambrose Tallis, 56, works manager of a Victorian gasworks who rose from the furnace floor. Stout and broad-chested, ruddy weathered face, thick grey side-whiskers and a bald crown, shrewd small eyes. Dark brown frock coat a little tight across the middle, a checked waistcoat with a heavy steel watch-chain hung with a large iron **master key**, a bowler hat held against his chest, coal dust on his cuffs. Bluff, proud, guarded. Portrait framing per spec. Signature nervous gesture: *fingering the key on his watch-chain.* `_broken`: bowler crushed in both hands, chin sunk on his chest. |
| `char_c05l_brannigan` | `char_c02_reek` | Con Brannigan, 36, London-Irish gasworks stoker and union delegate. Big and broad-shouldered, black curly hair, a short dark beard, soot on his forehead and forearms, a warm crooked grin. Collarless grey shirt with sleeves rolled to the shoulder, a leather stoker's apron, a sweat rag knotted at his neck, a small enamel union badge on his braces (no readable text), a heavy iron spanner held loosely in one big hand. Loyal, cheerful, quick-tempered. Portrait framing per spec. Signature nervous gesture: *wiping his hands on his apron over and over.* `_broken`: spanner hanging forgotten, other hand over his eyes. |
| `char_c05l_whitcombe` | `char_c01_lottie` | Mrs Adela Whitcombe, 39, the County Council's gas examiner, a chemist. Slim and upright, dark hair pulled back in a severe knot, sharp intelligent grey eyes behind small steel spectacles, a pale composed face. Dark grey tailored walking dress with a high white collar and neat cuffs, a black mourning band on one sleeve, a small leather case of corked glass sample tubes held at her side, a notebook in the other hand. Exact, proud, controlled. Portrait framing per spec. Signature nervous gesture: *straightening her cuffs.* `_broken`: spectacles off in her hand, eyes closed. |

#### Victim engraving (`Art/Engravings/`, 512x512 processed)

| id (to create) | Stand-in now | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|
| `portrait_c05l_hensley` | none (`victimPortrait` is left out of the case JSON, as `s01_christmas` does; `portrait_c01_edwin` would be recognised by Chapter 1 players). Add `"victimPortrait": "portrait_c05l_hensley"` to `public` when it lands. | A Victorian newspaper wood-engraving portrait (black ink fine cross-hatching on off-white newsprint, no colour) of Walter Hensley, 49, a gasworks night engineer: lean, clean-shaven, a long serious face, short iron-grey hair, a plain stiff collar and dark tie, a pencil in his waistcoat pocket, inside a simple engraved oval border. Head and shoulders. No text, no caption. |

#### Evidence icons (`Art/Evidence/`, 512x512 + `_256`)

| id (to create) | Fact | Stand-in now | Codex prompt (prefix the evidence line + STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|
| `ev_c05l_governor_vent` | `f_governor` (A, `iconByVariant`) | `ev_c01_smudge_beeswax` | The domed iron crown of a gas governor with a small brass vent cock whose T-handle is turned fully open, a faint shimmer of escaping gas above it. |
| `ev_c05l_governor_nut` | `f_governor` (B) | `ev_c01_smudge_tallow` | A big hexagonal brass pipe nut on an iron gas pipe, backed off two turns so bright thread shows, fresh shiny bite marks from spanner jaws on its flats, a smear of black greasy coke dust. |
| `ev_c05l_governor_seep` | `f_governor` (C) | `ev_c01_smudge_snuff` | An old iron pipe joint on a gas governor, its seam stained and weeping, a chalk ring drawn round it and a short chalk scrawl beside it (illegible). Nothing disturbed. |
| `ev_c05l_door_lock` | `f_door` (A and B; `iconByVariant`, or `icon` if the wedge is an overlay) | `ev_c01_yard_door` | A heavy iron lock plate on a plank door with a large keyhole, an iron key standing in the lock. |
| `ev_c05l_door_wedge` | `f_door` (C) | `ev_c01_yard_door` | A split oak wedge lying on a worn stone doorstep at the foot of a plank door, fresh splinters on it. |
| `ev_c05l_night_log` | `f_logbook` | `ev_c01_ledger` | A gasworks night log: a tall cloth-bound book lying open, ruled columns of pressure figures (illegible), a folded letter tucked between the pages and a handwritten list on the inside back cover (illegible). |
| `ev_c05l_ventilator_clear` | `f_air_grate` (A and B) | `ev_c02_scuffs` | A square louvred iron ventilator grille set in brick, slats open, wisps of fog drifting through. |
| `ev_c05l_ventilator_stuffed` | `f_air_grate` (C) | `ev_c02_rope` | The same louvred iron ventilator grille, its slats crammed with dirty oily cotton waste, a small gummed paper label caught in the fibres with two tiny initials (illegible). |
| `ev_c05l_sample_tube` | `f_sample` | `ev_c02_chloral` | A sealed glass gas-sample tube with both ends stoppered in red sealing wax stamped with a small seal, a paper tag tied to it on a thread. |
| `ev_c05l_paybook` | `f_paybook` (arc) | `ev_c03_ledger` | A works paybook: a narrow cloth-bound account book lying open on ruled wage columns, a second separate column in a different, finer ink (illegible), coins and a small pay envelope beside it. |
| `ev_c05l_counterfoil` | `f_counterfoil` (arc) | `ev_c03_form` | A buff Victorian telegram counterfoil with a printed office stamp (illegible) and a short pencilled message (illegible), and two tiny crossed matches drawn in ink where the signature should be. |
| `ev_c05l_gauge_drop` | `f_gauge_chart` (A, `iconByVariant`) | `ev_c01_clocks` | A brass recording pressure gauge drum with a paper chart: a level ink line that suddenly plunges straight down. |
| `ev_c05l_gauge_sag` | `f_gauge_chart` (B) | `ev_c01_clocks` | The same brass recording drum: an ink line that sags in one long, slow downhill curve. |
| `ev_c05l_gauge_steady` | `f_gauge_chart` (C) | `ev_c01_clocks` | The same brass recording drum: a perfectly level ink line all the way round. |
| `ev_c05l_lantern_brass` | `f_lantern` (A, `iconByVariant`; the `_256` copy doubles as the scene overlay) | `ev_c01_tallow_candle` | A polished brass office lantern with a smoke-darkened glass chimney, lying on its side, a small engraved plate on the base (illegible). |
| `ev_c05l_lantern_tin` | `f_lantern` (B) | `ev_c01_tallow_candle` | A dented tin stoker's lamp lying on its side, soot round the vent, a number scratched into the base (illegible). |
| `ev_c05l_lantern_green` | `f_lantern` (C) | `ev_c01_tallow_candle` | A small black-japanned dark lantern with a sliding green glass shutter, lying on its side, a faint green glow. |
| `ev_c05l_coke_chits` | `f_coke` | `ev_c01_cab_ticket` | A bundle of small paper sale chits tied with string, chalk dust on them, a lump of grey coke beside them; tiny handwriting (illegible). |
| `ev_c05l_ghost_smock` | `f_smock` | `ev_c02_scarf` | A crumpled workman's smock streaked white with lime, and a flour sack with two eye-holes cut in it, lying together. A homemade ghost costume, funny rather than frightening. |

The crossed matches use the shared `ev_arc_matches`, so no new art is needed for them.

#### Audio (stand-ins)

The retort house uses `amb_workshop_tick` and the valve house uses `amb_clocks_rain`. Wanted: `amb_retort_roar` (furnace roar, shovels, iron doors, a distant shout) and `amb_valve_hiss` (a low gas hiss, a ticking gauge, river fog outside).

### Art Requests — c06_lamplighter_3 "The Last Light" (Pack 1 finale, `pack1`)

Saturday 13 December 1890, evening. The jubilee dinner of the Metropolitan Gaslight & Coke Company at Gaslight Hall,
Horseferry Road. At the chairman's toast the gas is cut for two minutes, by the printed programme. When it is relit,
Sir Horace Kettering is dead at the head table. The scenes are the banquet hall and the meter room under it.

Conventions follow `docs/ART_REQUESTS.md`. The case ships `"artPending": true` until every row below has landed. When a
file arrives, drop the PNG in the folder shown, run `python tools/convert_assets.py` if it came as WebP, swap the id in
`content/cases/c06_lamplighter_3.json`, move the listed hotspots onto the painted objects (draw the boxes over the art
to check), and re-run `python tools/validate_cases.py --strings content/strings`.

**Codex prompts.** Each prompt below is the asset line from `../art_direction/source-prompts.md` §1. Build the image
prompt as **STYLE BLOCK (§2) + the prompt + AVOID BLOCK (§3)**, at the generation size given. Portraits: generate
`_neutral` first, then make `_nervous`, `_angry` and `_broken` as image edits of the neutral PNG with the §6 expression
prompts, using the signature nervous gesture given here.

**AVOID-block exception.** Mr Hallam's arc lamp is an 1890 carbon-arc lamp, not a light bulb. Where a prompt asks for
it, add this to the asset line: "the arc lamp is a period carbon-rod arc lamp in an open glass globe on a brass stand,
unlit — not a glass light bulb".

---

#### Scenes (1536×1024, `Art/Scenes/`)

| id (to create) | Size | Stand-in now | Hotspots to move when it lands | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|---|
| `scene_c06_hall` | 1536×1024 (gen 1536x1024, opaque) | `scene_c03_club` (Ravensgate smoking room, standing in for the banquet hall) | **All 14**: evidence `h_glass`, `h_salver`, `h_tin`, `h_album`, `h_chair`, `h_bracket`, `h_grate`, `h_cable` (also delete its `overlay` once the cable is painted); flavour `h_decanter`, `h_ashtray`, `h_painting`, `h_window`, `h_cardtable`; inkwell `h_cat_hall`. Today they sit on stand-in look-alikes: the wing chair is the Lord Mayor's chair, the left wall sconce is the gas bracket, a small wooden box is the pastille tin, a book stack is the album, the salver with an envelope holds the toast notes, and the cable is an overlay sprite (`ev_c02_rope_256`). | `The banquet hall of a Victorian gas company's livery hall ("Gaslight Hall") during a grand jubilee dinner, just after the gas has been relit, seen as a wide panorama from the end of the head table. LEFT THIRD: the head table under a white cloth, close to the viewer. A carved oak chairman's chair pushed back, and beside it an empty high-backed red-leather chair with a small place card on the plate. On the cloth: a champagne coupe knocked over in a wet stain, a silver salver holding a few pinned handwritten pages, a small round tin of sweets with its lid off, a small morocco-bound photograph album at the far place, a claret decanter, an ashtray with cigar ends and spent matches. On the wall behind the chairman's chair a brass gas bracket (a single elbowed arm with a jet) and a thin wax taper lying on the cloth beneath it. CENTRE: long banquet tables receding into the hall under a huge brass gasolier with many lit jets; a marble fireplace with a low fire and a few half-burnt papers curling in the grate; above the mantel a dark oil painting of a raven. RIGHT THIRD: a service door standing ajar on a dark passage, a coil of thick black cable on the floor running out through it, and an arc lamp on a tall brass stand beside it; a small side table with an abandoned hand of playing cards; a tall window onto a foggy gaslit street. Warm amber gaslight over cold teal fog. MUST PAINT, clearly separated and readable at phone size: the empty chair, the tipped coupe, the salver of pages, the sweet tin, the album, the gas bracket and taper, the grate papers, the cable coil, the decanter, the ashtray, the raven painting, the card table, the window. No people, no body, no cat, no readable text.` |
| `scene_c06_meter_room` | 1536×1024 (gen 1536x1024, opaque) | `scene_c03_telegraph` (telegraph office, standing in for the meter room) | **All 12**: evidence `h_cock`, `h_lantern`, `h_note`, `h_press`, `h_coat`, `h_drawer`; arc `h_inkstand`; flavour `h_meter`, `h_clock`, `h_grating`, `h_wastebasket`; inkwell `h_cat_cellar`. Today the wall pipes stand in for the main cock, the green oil lamp for the lantern, the pigeonholes for the document press, the tape machine for the meter recorder, and the street window for the pavement grating. | `The gas meter room in the brick-vaulted cellar under a Victorian livery hall, at night, seen as a wide panorama. LEFT THIRD: a fat iron gas riser pipe coming up through the floor with a large brass wheel valve (the main cock) at shoulder height, and beside it a row of three big round drum gas meters with brass dials; a pressure recorder with a paper chart wrapped round a drum and a small pen arm; a tin candle lantern with a short fresh candle, standing on a wooden counter; on the counter a single silver coin lying on a small folded note. CENTRE: a tall oak document press (a locked cupboard with panelled doors) with a thick leather letter-copying book lying on top of it; a plain wall clock above; a battered leather trunk on the floor in front of the press, its lid closed. RIGHT THIRD: a small clerk's writing desk with a brass inkstand and a pen tray, with drawers below; a gentleman's black overcoat hanging on a wall peg beside it; a high stool; a barred grating window at pavement level showing boots and fog outside; a wire wastebasket. Low warm lantern light against cold teal shadows, damp brick, a faint haze. MUST PAINT, clearly separated and readable at phone size: the brass wheel valve, the drum meters and chart recorder, the candle lantern, the coin on the note, the document press with the copying book on top, the trunk, the desk with inkstand and pen tray and drawers, the overcoat on its peg, the clock, the grating, the wastebasket. No people, no cat, no readable text.` |

#### Suspect portraits (768×1152, `Art/Chars/`, 4 expressions each)

Each suspect borrows a Chapter 1 portrait whose costume fits the role. **These stand-ins must be replaced before
release**: players will recognise the faces, and `char_c03_clara` and `char_c02_ashby` already stand in for the
Christmas case. Swap the `portrait` field. The portrait framing has no hotspots, so nothing else moves.

| id (to create) | Size | Stand-in now | Hotspots to move | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|---|
| `char_c06_vane_{neutral,nervous,angry,broken}` | 768×1152 (gen 1024x1536, transparent) | `char_c01_crane` | none | `Mr Cornelius Vane, 52, Secretary of a Victorian gas company. Thin, very upright and precise; silver-grey hair brushed flat, neat short grey side-whiskers, a long pale clever face, light grey eyes behind small gold pince-nez on a black ribbon, a faint knowing half-smile. Black frock coat, dove-grey waistcoat, high white wing collar with a black silk cravat, a black mourning ring on his left hand. He holds a small plain rectangular box of matches (no label) between long fingers. Composed, courteous, quietly amused, unreadable. Portrait framing per spec.` Signature nervous gesture: *turning the matchbox over and over in his fingers.* For `_broken`, keep a thin unrepentant smile under the dropped gaze: he is unmasked, not beaten. **He recurs in Pack 2**, so lock this face. Optional extra, not referenced by the JSON: `char_c06_vane_smile` (the reveal beat), an edit of neutral with a wider, colder smile and a lit match held up. |
| `char_c06_cecily_{neutral,nervous,angry,broken}` | 768×1152 (gen 1024x1536, transparent) | `char_c03_clara` | none | `Miss Cecily Kettering, 27, the gas company chairman's daughter, an amateur photographer. Bright, quick and warm; chestnut hair pinned up with a few escaping curls, hazel eyes, light freckles, a determined chin. A half-mourning evening gown of deep plum silk with black lace at the neckline, a long necklace of faceted black jet beads, long white evening gloves, the left glove pulled down at the fingertips to show a faint grey-black chemical stain. Spirited, defiant, close to tears underneath. Portrait framing per spec.` Signature nervous gesture: *twisting the jet necklace around her fingers.* |
| `char_c06_hallam_{neutral,nervous,angry,broken}` | 768×1152 (gen 1024x1536, transparent) | `char_c02_ashby` | none | `Mr Owen Hallam, 41, a Welsh electrical engineer at a formal dinner. Big and broad-shouldered, untidy black hair, a short black beard, dark lively eyes, ruddy cheeks. A black evening tailcoat that fits badly across the shoulders, white tie knocked askew, cuffs pushed back, small pale burn scars on his fingertips, a loop of bare copper wire hanging over one hand. Restless, proud, passionate, a little reckless. Portrait framing per spec.` Signature nervous gesture: *rubbing his burnt fingertips together.* |

#### Victim engraving (512×512, `Art/Engravings/`)

| id (to create) | Size | Stand-in now | Hotspots to move | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|---|
| `portrait_c06_kettering` | 512×512 (gen 1024x1024, opaque cream) | `portrait_c03_fenwick` (`public.victimPortrait`) | none | `Newspaper wood-engraving portrait (same style as portrait_c01_edwin: black ink fine cross-hatching on off-white newsprint, no colour) of Sir Horace Kettering, 66, chairman of a Victorian gas company: a big, heavy-jowled, confident face, a bald dome, bushy white side-whiskers, a high collar and white tie, a broad ribbon of office across his shirt front, inside a simple engraved oval border. Head and shoulders. No text, no caption.` |

#### Evidence icons (512×512 + `_256`, `Art/Evidence/`)

Generate at 1024x1024 with a transparent background. Processing makes the 512 file and a `_256` copy, which doubles as
the scene overlay sprite. Swap `icon` / `iconByVariant` on the fact named. `ev_arc_matches` already exists and is used
for `f_arc_match`; it needs nothing new.

| id (to create) | Size | Fact | Stand-in now | Hotspots to move | Codex prompt (prefix STYLE BLOCK, suffix AVOID BLOCK) |
|---|---|---|---|---|---|
| `ev_c06_toast_glass` | 512 + `_256` | `f_glass` (A, B) | `ev_c03_port_glass` | none (`h_glass` moves with the scene) | `A Victorian cut-crystal champagne coupe lying on its side on a white tablecloth, empty, a few drops of pale gold champagne on the rim.` |
| `ev_c06_toast_glass_full` | 512 + `_256` | `f_glass` (C) | `ev_c03_port_glass` | none | `A Victorian cut-crystal champagne coupe knocked over on a white tablecloth, a wide wet stain of spilled champagne with bubbles still in it, the rim clean and unmarked.` |
| `ev_c06_toast_notes` | 512 + `_256` | `f_notes` (A, B) | `ev_c02_letter` | none | `A silver salver holding four cream pages of handwritten speech notes pinned together at one corner with a brass pin, the handwriting large, round and illegible.` |
| `ev_c06_toast_notes_torn` | 512 + `_256` | `f_notes` (C) | `ev_c02_letter` | none | `The same silver salver with three cream pages of illegible handwritten notes on a brass corner pin, and a ragged torn corner of a fourth page still caught on the pin.` |
| `ev_c06_pastille_tin` | 512 + `_256` | `f_pastilles` | `ev_c01_bottle` | none | `A small round enamelled tin of Victorian throat pastilles, lid off beside it, dark purple blackcurrant pastilles inside with two gaps where pieces are missing. The lid has a decorative pattern, no lettering.` |
| `ev_c06_album` | 512 + `_256` | `f_album` | `ev_c03_foxglove` | none | `A small red morocco-leather photograph album lying open, two oval sepia photographs of the same young man holding a box camera, a pencilled inscription below (illegible).` |
| `ev_c06_jet_bead` | 512 + `_256` | `f_chair` (A) | `ev_c02_button` | none | `A single faceted black jet bead with a broken silk thread end, resting in the deep crease of a red leather chair cushion.` |
| `ev_c06_cable_skin` | 512 + `_256` | `f_chair` (B) | `ev_c02_string` | none | `A curl of dark brown gutta-percha insulation stripped from an electric cable, lying on a red leather chair arm beside a smear of black engine grease.` |
| `ev_c06_place_card` | 512 + `_256` | `f_chair` (C) | `ev_c01_cab_ticket` | none | `A small gilt-edged dinner place card standing upright against an untouched white dinner plate, the name on it illegible.` |
| `ev_c06_gas_bracket` | 512 + `_256` | `f_bracket` (A, C) | `ev_c02_hook` | none (`h_bracket` moves with the scene) | `A Victorian brass gas wall bracket (a single elbowed arm with a small fishtail jet tap), clean and polished, with a thin unlit wax taper lying beneath it.` |
| `ev_c06_bracket_scorched` | 512 + `_256` | `f_bracket` (B) | `ev_c02_hook` | none | `The same Victorian brass gas wall bracket, its elbow scorched black, with two bright fresh bite-marks in the brass where a metal clip was clamped.` |
| `ev_c06_burnt_will` | 512 + `_256` | `f_grate` (A) | `ev_c03_ash_paper` | none (`h_grate` moves with the scene) | `A half-burnt sheet of heavy legal paper with a red solicitor's seal and illegible copperplate writing, the edges charred and curling, on the bars of a fire grate.` |
| `ev_c06_burnt_foreclosure` | 512 + `_256` | `f_grate` (B) | `ev_c03_ash_paper` | none | `A half-burnt business letter on company notepaper with an embossed gas-flame crest and illegible handwriting, the edges charred and curling, on the bars of a fire grate.` |
| `ev_c06_burnt_page` | 512 + `_256` | `f_grate` (C) | `ev_c03_ash_paper` | none | `A single half-burnt cream page of large round illegible handwriting with a small pin-hole in one corner, charred and curling, on the bars of a fire grate.` |
| `ev_c06_cable_capped` | 512 + `_256` | `f_cable` (A, C) | `ev_c02_rope` (and overlay `ev_c02_rope_256`) | `h_cable`: remove the `overlay` once the scene paints the cable | `A neat coil of thick black india-rubber electric cable on a wooden floor, its end finished with a turned brass cap.` |
| `ev_c06_cable_clip` | 512 + `_256` | `f_cable` (B) | `ev_c02_rope` | same as above | `A coil of thick black electric cable whose end is stripped to bare copper strands, blackened by scorching, with a brass spring clip soldered on.` |
| `ev_c06_gas_cock` | 512 + `_256` | `f_main_cock` | `ev_c01_yard_door` | none (`h_cock` moves with the scene) | `A large brass wheel valve on a section of iron gas pipe, the wheel turned, a small brass pointer at the "open" mark (no lettering).` |
| `ev_c06_lantern` | 512 + `_256` | `f_lantern` | `ev_c01_tallow_candle` | none | `A Victorian tin candle lantern with horn panes, door open, a fresh white candle inside burned down only a finger's width, the wick just blown out with a thin curl of smoke.` |
| `ev_c06_halfcrown_note` | 512 + `_256` | `f_hallam_note` | `ev_c01_letter` | none | `A silver Victorian half-crown coin (no legible lettering) lying on a small folded note of torn notebook paper with a few illegible pencilled words.` |
| `ev_c06_copybook` | 512 + `_256` | `f_arc_copybook` (arc) | `ev_c03_ledger` | none (`h_press` moves with the scene) | `A thick black leather letter-copying book lying open, thin translucent tissue pages of faded copied writing (illegible), and on the open page a tiny inked mark of two crossed matches where a signature would be.` |
| `ev_c06_matchbox` | 512 + `_256` | `f_arc_matchbox` (arc) | `ev_arc_matches` | none | `A small open sliding box of Victorian safety matches (plain, no label), the wooden matches in a neat row where every second match has a burnt black head.` |
| `ev_c06_round_lists` | 512 + `_256` | `f_arc_rounds` (arc) | `ev_c03_wire_carbon` | none | `Two or three ruled sheets of lamplighters' round lists in neat precise handwriting (illegible columns), a few entries marked with small pencilled crosses, a pencil lying across them.` |

#### Audio (stand-ins)

The hall uses `amb_club_fire` and the meter room uses `amb_telegraph_tick`. Wanted: `amb_banquet_hall` (a large hall
after the shock: low murmur, the hiss of many gas jets, a chair scraping) and `amb_meter_cellar` (meters ticking, the
gas riser's hum, a slow drip, boots passing the grating).

#### Story notes for the artist

- Mr Vane recurs in Pack 2. He is the Lamplighter's agent in every ending, so lock his face and props: pince-nez on a
  ribbon, mourning ring, matchbox.
- Draw the crossed matches (`ev_arc_matches`) exactly as in Chapter 1: two burnt matches in an X.
- Keep it cozy. The hall shows the moment after the lights come back: guests' chairs pushed back, napkins dropped. No
  body, nobody slumped, nothing frightening.
