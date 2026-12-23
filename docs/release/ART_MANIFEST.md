# Art manifest - what is missing, and where today's art, fonts and sound come from

State on 2026-12-23. The missing lists come from `python tools/land_art.py --missing md` (which reads `docs/ART_REQUESTS.md` and the `Art/` folder); run it again after each delivery. The prompt for each picture is in `docs/ART_BATCHES_B9-B13.md`, and `--missing` prints it next to the id.

| | Assets | Pictures to make | Files in the project | Blocks |
|---|---|---|---|---|
| **Pack 1, launch** (c04, c05l, c06) | 78 | 105 | 165 | Selling `pack1_lamplighter` (`artPending: true` on all three cases) |
| Christmas case | 29 | 41 | 63 | Nothing in the first release; needed before a seasonal sale |
| Glass cracks on the portrait | 3 | 3 | 3 | Nothing; the game draws hairlines until they exist |

Nothing has been delivered: there is no `../assets` folder next to the repository. "Pictures to make" is lower than "files" because the 256 px copy of each evidence icon is made from the 512 px picture.

By type, Pack 1 needs 6 scenes, 36 portraits (9 suspects, 4 expressions each), 3 victim engravings and 60 evidence icons.

## How to land a delivery

1. Put the files in `../assets/<group>/<id>.webp` (or `.png`) and list them in `../assets/manifest.json`. The format is at the top of `tools/land_art.py`.
2. `python tools/land_art.py --dry-run`, then the same without `--dry-run`. In Unity: Fogbound > Land Art.
3. Move the hotspots it lists onto the painted objects.
4. `python tools/land_art.py --hotspots-confirmed`. When everything is in place this prints `pack1 ready for sale`.

`--undo` puts the last landing back. A pack stays off sale while any stand-in is left, a file has no provenance or usage rights in the manifest, hotspots are unconfirmed, or the validator is red.

## 1. Missing for launch: Pack 1 (78 assets, 165 files)

### c04_lamplighter_1 (25 assets, 53 files)

| Id | Files | Size | Destination | Used by | Stand-in now |
|---|---|---|---|---|---|
| `scene_c04_court` | 1 | 1536x1024 | `Scenes/` | scene | `scene_c02_stairs` |
| `scene_c04_lodge` | 1 | 1536x1024 | `Scenes/` | scene | `scene_c03_telegraph` |
| `char_c04_skerritt` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c01_crane` |
| `char_c04_bramwell` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c03_clara` |
| `char_c04_alfie` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c03_prentice` |
| `portrait_c04_wren` | 1 | 512x512 | `Engravings/` | victim | `portrait_c01_edwin` |
| `ev_c04_ladder` | `ev_c04_ladder`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_ladder` all | `ev_c02_scuffs` |
| `ev_c04_pole` | `ev_c04_pole`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_pole` B/C | `ev_c02_hook` |
| `ev_c04_pole_wiped` | `ev_c04_pole_wiped`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_pole` A | `ev_c02_hook` |
| `ev_c04_glove` | `ev_c04_glove`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_gutter` A | `ev_c01_glove` |
| `ev_c04_stopper` | `ev_c04_stopper`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_gutter` B | `ev_c03_stopper_lavender` |
| `ev_c04_lamp_key` | `ev_c04_lamp_key`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_gutter` C | `ev_c01_yard_door` |
| `ev_c04_certificate` | `ev_c04_certificate`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_cert` all | `ev_c03_form` |
| `ev_c04_carboys` | `ev_c04_carboys`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_shop_window` A/C | `ev_c01_bottle` |
| `ev_c04_carboys_open` | `ev_c04_carboys_open`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_shop_window` B | `ev_c01_bottle` |
| `ev_c04_scorched_slip` | `ev_c04_scorched_slip`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_arc_slip` all | `ev_c01_fragment` |
| `ev_c04_lodge_book` | `ev_c04_lodge_book`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_lodge_book` all | `ev_c01_ledger` |
| `ev_c04_vestry_letter` | `ev_c04_vestry_letter`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_coat_paper` A | `ev_c02_letter` |
| `ev_c04_society_letter` | `ev_c04_society_letter`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_coat_paper` B | `ev_c03_brother_wire` |
| `ev_c04_pawn_ticket` | `ev_c04_pawn_ticket`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_coat_paper` C | `ev_c01_cab_ticket` |
| `ev_c04_green_lantern` | `ev_c04_green_lantern`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_lantern` B/C | `ev_c01_tallow_candle` |
| `ev_c04_green_lantern_fogged` | `ev_c04_green_lantern_fogged`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_lantern` A | `ev_c01_tallow_candle` |
| `ev_c04_burner_tray` | `ev_c04_burner_tray`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_burner_tray` all | `ev_c01_smudge_tallow` |
| `ev_c04_schedule` | `ev_c04_schedule`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_schedule` all | `ev_c03_wire_carbon` |
| `ev_c04_round_book` | `ev_c04_round_book`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_arc_book` all | `ev_c03_ledger` |

### c05_lamplighter_2 (25 assets, 53 files)

| Id | Files | Size | Destination | Used by | Stand-in now |
|---|---|---|---|---|---|
| `scene_c05l_retort` | 1 | 1536x1024 | `Scenes/` | scene | `scene_c01_workshop` |
| `scene_c05l_valve` | 1 | 1536x1024 | `Scenes/` | scene | `scene_c01_shop` |
| `char_c05l_tallis` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c01_crane` |
| `char_c05l_brannigan` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c02_reek` |
| `char_c05l_whitcombe` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c01_lottie` |
| `portrait_c05l_hensley` | 1 | 512x512 | `Engravings/` | victim | - |
| `ev_c05l_governor_vent` | `ev_c05l_governor_vent`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_governor` A | `ev_c01_smudge_beeswax` |
| `ev_c05l_governor_nut` | `ev_c05l_governor_nut`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_governor` B | `ev_c01_smudge_tallow` |
| `ev_c05l_governor_seep` | `ev_c05l_governor_seep`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_governor` C | `ev_c01_smudge_snuff` |
| `ev_c05l_door_lock` | `ev_c05l_door_lock`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_door` A/B | `ev_c01_yard_door` |
| `ev_c05l_door_wedge` | `ev_c05l_door_wedge`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_door` C | `ev_c01_yard_door` |
| `ev_c05l_night_log` | `ev_c05l_night_log`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_logbook` all | `ev_c01_ledger` |
| `ev_c05l_ventilator_clear` | `ev_c05l_ventilator_clear`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_air_grate` A/B | `ev_c02_scuffs` |
| `ev_c05l_ventilator_stuffed` | `ev_c05l_ventilator_stuffed`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_air_grate` C | `ev_c02_rope` |
| `ev_c05l_sample_tube` | `ev_c05l_sample_tube`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_sample` all | `ev_c02_chloral` |
| `ev_c05l_paybook` | `ev_c05l_paybook`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_paybook` all | `ev_c03_ledger` |
| `ev_c05l_counterfoil` | `ev_c05l_counterfoil`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_counterfoil` all | `ev_c03_form` |
| `ev_c05l_gauge_drop` | `ev_c05l_gauge_drop`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_gauge_chart` A | `ev_c01_clocks` |
| `ev_c05l_gauge_sag` | `ev_c05l_gauge_sag`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_gauge_chart` B | `ev_c01_clocks` |
| `ev_c05l_gauge_steady` | `ev_c05l_gauge_steady`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_gauge_chart` C | `ev_c01_clocks` |
| `ev_c05l_lantern_brass` | `ev_c05l_lantern_brass`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_lantern` A | `ev_c01_tallow_candle` |
| `ev_c05l_lantern_tin` | `ev_c05l_lantern_tin`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_lantern` B | `ev_c01_tallow_candle` |
| `ev_c05l_lantern_green` | `ev_c05l_lantern_green`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_lantern` C | `ev_c01_tallow_candle` |
| `ev_c05l_coke_chits` | `ev_c05l_coke_chits`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_coke` all | `ev_c01_cab_ticket` |
| `ev_c05l_ghost_smock` | `ev_c05l_ghost_smock`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_smock` all | `ev_c02_scarf` |

### c06_lamplighter_3 (28 assets, 59 files)

| Id | Files | Size | Destination | Used by | Stand-in now |
|---|---|---|---|---|---|
| `scene_c06_hall` | 1 | 1536x1024 | `Scenes/` | scene | `scene_c03_club` |
| `scene_c06_meter_room` | 1 | 1536x1024 | `Scenes/` | scene | `scene_c03_telegraph` |
| `char_c06_vane` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c01_crane` |
| `char_c06_cecily` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c03_clara` |
| `char_c06_hallam` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c02_ashby` |
| `portrait_c06_kettering` | 1 | 512x512 | `Engravings/` | victim | `portrait_c03_fenwick` |
| `ev_c06_toast_glass` | `ev_c06_toast_glass`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_glass` A/B | `ev_c03_port_glass` |
| `ev_c06_toast_glass_full` | `ev_c06_toast_glass_full`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_glass` C | `ev_c03_port_glass` |
| `ev_c06_toast_notes` | `ev_c06_toast_notes`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_notes` A/B | `ev_c02_letter` |
| `ev_c06_toast_notes_torn` | `ev_c06_toast_notes_torn`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_notes` C | `ev_c02_letter` |
| `ev_c06_pastille_tin` | `ev_c06_pastille_tin`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_pastilles` all | `ev_c01_bottle` |
| `ev_c06_album` | `ev_c06_album`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_album` all | `ev_c03_foxglove` |
| `ev_c06_jet_bead` | `ev_c06_jet_bead`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_chair` A | `ev_c02_button` |
| `ev_c06_cable_skin` | `ev_c06_cable_skin`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_chair` B | `ev_c02_string` |
| `ev_c06_place_card` | `ev_c06_place_card`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_chair` C | `ev_c01_cab_ticket` |
| `ev_c06_gas_bracket` | `ev_c06_gas_bracket`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_bracket` A/C | `ev_c02_hook` |
| `ev_c06_bracket_scorched` | `ev_c06_bracket_scorched`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_bracket` B | `ev_c02_hook` |
| `ev_c06_burnt_will` | `ev_c06_burnt_will`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_grate` A | `ev_c03_ash_paper` |
| `ev_c06_burnt_foreclosure` | `ev_c06_burnt_foreclosure`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_grate` B | `ev_c03_ash_paper` |
| `ev_c06_burnt_page` | `ev_c06_burnt_page`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_grate` C | `ev_c03_ash_paper` |
| `ev_c06_cable_capped` | `ev_c06_cable_capped`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_cable` A/C | `ev_c02_rope` |
| `ev_c06_cable_clip` | `ev_c06_cable_clip`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_cable` B | `ev_c02_rope` |
| `ev_c06_gas_cock` | `ev_c06_gas_cock`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_main_cock` all | `ev_c01_yard_door` |
| `ev_c06_lantern` | `ev_c06_lantern`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_lantern` all | `ev_c01_tallow_candle` |
| `ev_c06_halfcrown_note` | `ev_c06_halfcrown_note`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_hallam_note` all | `ev_c01_letter` |
| `ev_c06_copybook` | `ev_c06_copybook`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_arc_copybook` all | `ev_c03_ledger` |
| `ev_c06_matchbox` | `ev_c06_matchbox`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_arc_matchbox` all | `ev_arc_matches` |
| `ev_c06_round_lists` | `ev_c06_round_lists`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_arc_rounds` all | `ev_c03_wire_carbon` |

Shared art that is already final: `ev_arc_matches` and the cat overlays `char_inkwell_*`.

## 2. Not needed for launch

### s01_christmas (29 assets, 63 files)

| Id | Files | Size | Destination | Used by | Stand-in now |
|---|---|---|---|---|---|
| `scene_c05_study_xmas` | 1 | 1536x1024 | `Scenes/` | scene | `scene_hub_study` |
| `scene_c05_kitchen` | 1 | 1536x1024 | `Scenes/` | scene | `scene_c01_workshop` |
| `char_c05_crumb` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c01_pymm` |
| `char_c05_mallow` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c02_ashby` |
| `char_c05_honora` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c03_clara` |
| `char_c05_kit` | `_neutral`, `_nervous`, `_angry`, `_broken` | 768x1152 | `Chars/` | suspect | `char_c03_prentice` |
| `portrait_c05_crabtree` | 1 | 512x512 | `Engravings/` | victim | - |
| `ev_c05_pudding_plate_dry` | `ev_c05_pudding_plate_dry`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_plate` A | - |
| `ev_c05_pudding_plate_moist` | `ev_c05_pudding_plate_moist`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_plate` B/C | - |
| `ev_c05_wassail_cup` | `ev_c05_wassail_cup`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_cup` A/C | - |
| `ev_c05_wassail_cup_syrup` | `ev_c05_wassail_cup_syrup`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_cup` B | - |
| `ev_c05_powder_glass` | `ev_c05_powder_glass`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_glass` A/B | - |
| `ev_c05_powder_glass_rinsed` | `ev_c05_powder_glass_rinsed`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_glass` C | - |
| `ev_c05_coat_pocket` | `ev_c05_coat_pocket`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_coat` all | - |
| `ev_c05_carol_sheet` | `ev_c05_carol_sheet`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_carols` A/C | - |
| `ev_c05_carol_sheet_ring` | `ev_c05_carol_sheet_ring`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_carols` B | - |
| `ev_c05_spice_twist` | `ev_c05_spice_twist`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_scuttle` A | - |
| `ev_c05_cork` | `ev_c05_cork`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_scuttle` B | - |
| `ev_c05_chemist_paper` | `ev_c05_chemist_paper`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_scuttle` C | - |
| `ev_c05_manuscript` | `ev_c05_manuscript`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_manuscript` all | - |
| `ev_c05_emetic_tin_open` | `ev_c05_emetic_tin_open`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_tin` A | - |
| `ev_c05_emetic_tin` | `ev_c05_emetic_tin`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_tin` B/C | - |
| `ev_c05_pudding_board_crumbs` | `ev_c05_pudding_board_crumbs`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_board` A | - |
| `ev_c05_pudding_board_clean` | `ev_c05_pudding_board_clean`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_board` B/C | - |
| `ev_c05_burnt_paper_letter` | `ev_c05_burnt_paper_letter`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_grate` A | - |
| `ev_c05_burnt_paper_audit` | `ev_c05_burnt_paper_audit`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_grate` B | - |
| `ev_c05_burnt_paper_will` | `ev_c05_burnt_paper_will`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_grate` C | - |
| `ev_c05_food_basket` | `ev_c05_food_basket`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_basket` all | - |
| `ev_c05_goose_tally` | `ev_c05_goose_tally`, `_256` | 512x512 + 256x256 | `Evidence/` | `f_slate` all | - |

### Not tied to a case (3 assets, 3 files)

| Id | Files | Size | Destination | Used by | Stand-in now |
|---|---|---|---|---|---|
| `ui_portrait_crack_1` | 1 | 768x1152 | `UI/` | Pressure overlay | - |
| `ui_portrait_crack_2` | 1 | 768x1152 | `UI/` | Pressure overlay | - |
| `ui_portrait_crack_3` | 1 | 768x1152 | `UI/` | Pressure overlay | - |

**Change the prompt for `ui_portrait_crack_3` before generating it.** It asks for cracks "reaching every edge", which would run across the suspect's face, and `land_art.py` rejects that. Use instead: "... cracks radiating from an impact point at the top-right corner, staying in the right third and the top-right corner of the pane; the centre of the pane is fully transparent". The checked area is x 31-69 %, y 5-32 % of the pane, where every Chapter 1 head sits.

Mentioned in the briefs but not used by any case: `char_hattie_xmas`, `char_gully_xmas`, `ev_c05_goose`, `ev_c05_pudding_whole`.

**Sound that was asked for and does not exist:** `amb_court_dawn`, `amb_lodge_stove`, `amb_retort_roar`, `amb_valve_hiss`, `amb_banquet_hall`, `amb_meter_cellar` (Pack 1) and `amb_xmas_carols`, `amb_kitchen_range` (Christmas). No `amb_*` file exists for any case, Chapter 1 included, so scenes have no ambience at all.

## 3. Provenance of what ships today

"Proven" means the repository itself shows it. Anything else is unknown until the owner fills it in.

| What | Files | Origin | Usage rights |
|---|---|---|---|
| Brand (logo, key art, icons, share card) | 9 | **Unknown.** Added 2026-10-14 (commit `7fa1863`) as converted files | **Unknown** |
| Characters | 50 | **Unknown.** Same | **Unknown** |
| Victim engravings | 3 | **Unknown.** Same | **Unknown** |
| Evidence icons | 88 | **Unknown.** Same | **Unknown** |
| Scenes | 8 | **Unknown.** Same | **Unknown** |
| Painted UI (card frames, badges, stamps, textures, seal, pin, masthead) | 17 | **Unknown.** Same | **Unknown** |
| UI icons and teacups | 12 | SVG sources in `art_source/ui_svg/`, turned into PNG by `tools/rasterize_icons.py`. The GDD calls them hand-coded; the author is not recorded | Not recorded |
| UI chrome (`ui_btn_brass`, `ui_btn_paper`, `ui_panel_frame`, `ui_vignette_radial`) | 4 | **Proven.** `tools/make_ui_chrome.py` makes the same pixels again. `ui_btn_paper` is based on `ui_paper_tile`, whose origin is unknown | Project's own, except the paper texture |
| Generated (`ui_glow`, `ui_scrim`) | 2 | `ui_glow` **proven** (`tools/make_placeholders.py`, same pixels); `ui_scrim` is made by `M0ScreenBuilder.cs` | Project's own |
| Sound effects | 5 | **Proven.** `tools/make_placeholders.py` makes byte-identical files. They are synthesized placeholders | Project's own |
| Fonts | 13 + LiberationSans | Copyright and licence text inside each font file | See section 4 |

So 175 of 193 pictures have no recorded origin or terms. The GDD (section 22) says their ids "match the Codex asset prompt file", which suggests they were generated from prompts, but no tool, date, account or terms are recorded, and the prompt file is not in the repository.

**Owner, before submission:** for those 175 pictures, state who or what made them, when, and on what terms a commercial game may use them. The store answers on AI-made content depend on this (`docs/store/disclosure.md`, section 3). New art is recorded automatically: `land_art.py` keeps it in `art_source/manifest.json`.

## 4. Font licences

| Font | Licence | Licence file in the repo |
|---|---|---|
| Atkinson Hyperlegible | SIL OFL 1.1 | `OFL-Atkinson.txt` |
| IBM Plex Mono | SIL OFL 1.1 | `OFL-IBMPlexMono.txt` |
| IM Fell English SC | SIL OFL 1.1 | `OFL-IMFell.txt` |
| Lexend | SIL OFL 1.1 | `OFL-Lexend.txt` |
| Libre Baskerville | SIL OFL 1.1 | `OFL-LibreBaskerville.txt` |
| Lora | SIL OFL 1.1 | `OFL-Lora.txt` |
| Playfair Display SC | SIL OFL 1.1 | `OFL-PlayfairDisplaySC.txt` |
| Special Elite | Apache 2.0 | `LICENSE-SpecialElite.txt` |
| LiberationSans (TextMesh Pro default, in `Resources`, so it ships) | SIL OFL 1.1 | `TextMesh Pro/Fonts/LiberationSans - OFL.txt` |

All nine licence texts are in the repository. **They do not ship.** They are loose text files outside `Resources` and `StreamingAssets`, nothing refers to them, so Unity leaves them out of the build, and the game has no credits or licences screen. The OFL asks for the copyright notice and licence with every copy, and Apache 2.0 asks for a copy of the licence.

**To do before submission:** add a "Licences" entry in Settings that shows these texts (and the notices of the third-party packages), or copy them to `StreamingAssets/licences/` and link to them.
