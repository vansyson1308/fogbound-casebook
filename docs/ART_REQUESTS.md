# Art Requests

Art that content needs for release but does not exist yet. The validator fails on art names with no PNG under `UnityProject/Assets/_Fogbound/Art/`, so the case JSON uses existing art as **stand-ins** until these land. When a file is delivered: drop the PNG in the folder shown, run `python tools/convert_assets.py` if it came as WebP, swap the id in the case JSON, and re-run `python tools/validate_cases.py --strings content/strings`.

Conventions (match what's already shipped):
- **Scenes**: 1536×1024 PNG, `Art/Scenes/`, `scene_<case>_<place>`. Painted watercolour-and-ink, warm gaslight against a cold fog palette. Every clue object has to be *painted*, so hotspots can sit on it.
- **Evidence**: 512×512 PNG plus a 256×256 `_256` copy, transparent background, `Art/Evidence/`, `ev_<case>_<thing>`. Single object, three-quarter view, soft shadow. The 256 copy doubles as the scene overlay sprite.
- **Portraits**: 768×1152 PNG, transparent background, `Art/Chars/`, `char_<case>_<id>_{neutral,nervous,angry,broken}` (all four expressions, same pose and crop).
- **Victim engraving**: 512×512 PNG, `Art/Engravings/`, `portrait_<case>_<id>`. Newspaper-engraving style like `portrait_c03_fenwick`.

---

## c05_christmas — "A Christmas Poisoning" (seasonal pack `xmas`, live by 20 Dec)

Christmas Eve, Wednesday 24 December 1890, at 9 Fogmoor Lane (the player's study) and the kitchen of No. 11 next door. The victim, Mr Aldous Crabtree, is a retired chronometer maker. He survives.

### Scenes

| id (to create) | Stand-in now | Brief |
|---|---|---|
| `scene_c05_study_xmas` | `scene_hub_study` | The hub study, dressed for Christmas Eve: holly and ivy on the shelves, a paper chain across the case board, candles. **Must paint:** Mrs Pell's wassail bowl and blue-and-white cups on the desk; a pudding plate (holly sprig, sixpence) in front of the typewriter; a tumbler by the mantel clock; Crabtree's coat over the green wing chair; a carol sheet on the window seat by the fern; a coal scuttle; a lady's writing case on the side table. Carollers' lanterns in the frosty street outside. |
| `scene_c05_kitchen` | `scene_c01_workshop` (the Fetter Lane workshop, used as "Crabtree's kitchen, where he keeps his chronometer bench") | No. 11's kitchen: a black range with a copper pudding pan, a dresser shelf with a labelled tin (TARTAR EMETIC), a scrubbed pudding board and knife on the table, a small grate with charred paper, a basket of brown-paper parcels, chalk tallies on the inside of the back door, a chronometer under a glass dome on a side bench, a grey shawl over a chair. Back door open on a snowy yard. Window looking onto the lane. |

Hotspot boxes in `content/cases/c05_christmas.json` were placed on the stand-in art and have to be moved when the new scenes land. Today `h_plate` (pudding plate), `h_mantel_glass` (powder glass), `h_wingchair` (coat), `h_window_seat` (carol sheet), `h_side_table` (writing case) and `h_back_door` (chalk tally) sit on *nearby* painted objects, not on the clue itself.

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

### Audio (stand-ins)

The study uses `amb_club_fire` and the kitchen uses `amb_workshop_tick`. Wanted: `amb_xmas_carols` (fire crackle with distant carollers) and `amb_kitchen_range` (range tick, kettle, ticking chronometer).

### Decision: why the suspects are not Chapter 1 characters

The brief suggested Chapter 1 guests (Lottie, Rosa, Major Dunmore, Mrs Pymm). The case is set after Chapter 1, and every Chapter 1 suspect is the convicted culprit in one variant of their own case. Putting any of them free at a Christmas party would contradict that variant for a third of players. The c05 suspects are new characters, so every Chapter 1 ending stays possible. The Chapter 1 portraits are used only as costume-matched stand-ins, listed above.
