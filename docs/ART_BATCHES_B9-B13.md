# Codex batches B9–B13 — Christmas case + Pack 1 "The Lamplighter"

Run in the same Codex session/repo as B1–B8. Use the **Master task prompt**, **STYLE BLOCK** and **AVOID BLOCK** from `source-prompts.md` (sections 1–3) and the per-group specs there. Every image prompt = STYLE BLOCK + prompt below + AVOID BLOCK. Save masters as `art_masters/<group>/<id>.png`, run `tools/process_assets.py --batch <batch>`, build the contact sheet, print the id/size/KB table.

Order: **B9 first** (Christmas must be live by 20 Dec, art needed ~20 Nov), then B10 → B11 → B12. Review each contact sheet before the next batch.

Source of truth for every row (hotspot notes, stand-ins, story context): `fogbound-unity/docs/ART_REQUESTS.md`.


---

## B9 — Christmas case "A Christmas Poisoning" (`s01_christmas`, seasonal pack, art needed by 20 Nov)

Same session/repo as B1–B8. Paste the Master task prompt once, then every image = **STYLE BLOCK + prompt below + AVOID BLOCK** (`source-prompts.md` §1–3). Save masters to `art_masters/<group>/<id>.png`, run `tools/process_assets.py --batch B9`, build `contact_sheets/B9.png`, print the id | size | KB | pass/fail table. 36 images.

### scenes — group `scenes`, 1536×1024, opaque, no people, no cat (2)

| id | Prompt |
|---|---|
| `scene_c05_study_xmas` | The same consulting detective's study as `scene_hub_study` (desk, green wing chair, fireplace, bookshelves, tall window) dressed for Christmas Eve 1890: holly and ivy along the shelves, a paper chain across the cork case-board, candles lit. Must be visible: a wassail bowl with blue-and-white china cups on the desk; a plate with a slice of dark Christmas pudding, a holly sprig and a silver sixpence in front of the typewriter; a small tumbler beside the mantel clock; a black frock coat thrown over the green wing chair; a printed carol sheet on the window seat next to the fern; a brass coal scuttle by the hearth; a lady's leather writing case on the side table. Through the window, carol-singers' lanterns glowing in a frosty gaslit street. Warm candle and firelight, cold blue night outside. |
| `scene_c05_kitchen` | A Victorian town-house kitchen (No. 11) on Christmas Eve, wide eye-level panorama: a black cast-iron range with a copper pudding pan steaming; a dresser whose shelf holds a japanned tin with a short hand-lettered label; a scrubbed wooden pudding board and knife on the table; a small grate with charred curling paper; a wicker basket of brown-paper parcels; chalk tally marks on the inside of the back door; a marine chronometer under a glass dome on a side bench; a grey wool shawl over a chair. The back door stands open on a snowy yard; a window looks onto a lamplit lane. Lamplight and range-glow, snow-light from the door. |

### chars — group `chars`, generate `_neutral` 1024×1536 transparent (processed 768×1152), then `_nervous`, `_angry`, `_broken` by IMAGE EDIT of the neutral per §6 (16)

| id (×4) | Prompt for `_neutral` | `_nervous` / `_broken` edit notes |
|---|---|---|
| `char_c05_crumb` | Mrs Hepzibah Crumb, 60, a cook-housekeeper. Stout and rosy with floury forearms, a white mob cap with a sprig of holly tucked in, a big linen apron over dark wool, holding a wooden spoon. Warm, motherly, a little flustered. Standard three-quarter portrait framing. | Nervous: spoon clutched to her chest, eyes to the side. Broken: apron lifted to her eyes. |
| `char_c05_mallow` | Mr Cyprian Mallow, 45, choirmaster of a parish church. Lean and theatrical, long dark hair swept back, a long striped muffler, an overcoat over a cassock-black suit, a rolled carol sheet held like a conductor's baton in one hand and a small carol-singer's lantern in the other. | Nervous: muffler pulled up, baton tapping his palm. Broken: muffler loosened, one hand over his eyes. |
| `char_c05_honora` | Mrs Honora Lisle, 40, a widowed niece in elegant half-mourning: grey silk with black trim, jet earrings, dark hair pinned up with a pencil forgotten behind one ear, a small beaded reticule at her wrist. Composed, intelligent, watchful. | Nervous: fingers tightening on the reticule. Broken: very still, turning her wedding ring half off her finger. |
| `char_c05_kit` | Kit Pennick, 17, a poulterer's lad from a London market: striped butcher's apron under a too-big tweed jacket, flat cap, a goose feather caught on his sleeve, a carol sheet in a mittened hand, red nose and ears from the cold. Eager, honest, out of his depth. | Nervous: cap pulled off and turned in his hands. Broken: cap crushed in both fists, head down. |

### engravings — group `engravings`, 1024×1024, opaque cream paper, cross-hatched newspaper engraving like `portrait_c01_edwin` (1)

| id | Prompt |
|---|---|
| `portrait_c05_crabtree` | Head-and-shoulders newspaper engraving of Mr Aldous Crabtree, 72, a retired jeweller: thin face, sharp nose, white mutton-chop whiskers, a jeweller's loupe hanging on a ribbon, a tasselled nightcap. Fine cross-hatching on cream newsprint, oval vignette, no caption. |

### evidence — group `evidence`, 1024×1024 transparent, single object, 3/4 view from slightly above, light from upper-left, fills ~70% (17)

| id | Prompt |
|---|---|
| `ev_c05_pudding_plate_dry` | A china plate with one slice of dark Christmas pudding whose cut faces are dry and crusted, a sprig of holly and a silver sixpence beside it. |
| `ev_c05_pudding_plate_moist` | A china plate with one slice of dark Christmas pudding, cut faces moist and glistening with suet, a sprig of holly and a silver sixpence beside it. |
| `ev_c05_wassail_cup` | A blue-and-white willow-pattern china cup with the dregs of roasted-apple wassail: a few apple pieces and spice in a little cloudy liquid. |
| `ev_c05_wassail_cup_syrup` | The same blue-and-white china cup, its dregs sitting over a layer of dark red-brown syrup clinging to the bottom. |
| `ev_c05_powder_glass` | A small plain tumbler, empty, with a chalky white ring of dried residue inside near the bottom. |
| `ev_c05_powder_glass_rinsed` | A small plain tumbler freshly rinsed and still wet, water droplets on the glass, perfectly clean inside. |
| `ev_c05_coat_pocket` | The breast pocket of a black frock coat, close-up, with three folded papers peeking out of it. |
| `ev_c05_carol_sheet` | A printed Victorian carol sheet with a decorative title line and musical staves, pencilled tempo marks in the margins, no legible words. |
| `ev_c05_carol_sheet_ring` | The same printed carol sheet with a sticky dark red-brown ring where a cup stood on it. |
| `ev_c05_spice_twist` | A twist of brown paper, opened, holding a pinch of coarse white grains, a few spilled beside it. |
| `ev_c05_cork` | A small bottle cork with a short stamped mark burnt into its top, lying on its side. |
| `ev_c05_chemist_paper` | A folded chemist's paper packet with a printed red "POISON" band and a small shop label, no other legible text. |
| `ev_c05_manuscript` | A leather writing case open on a thick handwritten manuscript, the title page in a lady's hand, text illegible, a steel-nib pen laid across it. |
| `ev_c05_emetic_tin` | A small black japanned tin with a hand-lettered paper label, lid on, dusty. |
| `ev_c05_emetic_tin_open` | The same black japanned tin open and scraped empty, a small spoon lying in it, a dusting of white powder on the rim. |
| `ev_c05_pudding_board_crumbs` | A scrubbed wooden board with a kitchen knife, dark pudding crumbs and a wedge-shaped damp print where a slice was cut. |
| `ev_c05_pudding_board_clean` | A scrubbed wooden board with a kitchen knife, perfectly clean, a folded white pudding cloth beside it. |
| `ev_c05_burnt_paper_letter` | A half-burnt scrap of a handwritten letter with charred curling edges, a faint lodging-house crest at the top, words illegible. |
| `ev_c05_burnt_paper_audit` | A half-burnt scrap of a ruled account page with columns of figures, charred curling edges, figures illegible. |
| `ev_c05_burnt_paper_will` | A half-burnt scrap of a legal document with a red wax seal fragment and a signature line, charred curling edges, text illegible. |
| `ev_c05_food_basket` | A wicker basket of brown-paper parcels tied with string, small name tags on each (no legible words), a pink sugar mouse on top. |
| `ev_c05_goose_tally` | A section of a plank door with chalk tally marks and two scrawled chalk weights, letters not legible. |

Upload the processed WebP files to `fogbound-unity/UnityProject/Assets/_Fogbound/Art/` only after converting: `python fogbound-unity/tools/convert_assets.py --src assets --skip-sm`, then tell Claude Code: "B9 landed — run tools/land_art.py".


---

## B10 — Pack 1 case 1 "The Lamplighter's Round" (`c04_lamplighter_1`)

### scenes (2 images)

Size 1536×1024, opaque, no people, no cat (Inkwell is an overlay). Same framing rules as `scene_c01_shop`.

| id | Prompt |
|---|---|
| `scene_c04_court` | A narrow cobbled Victorian court in Clerkenwell, London ("Gaslight Court"), at dawn on a frosty December morning, seen as a wide eye-level panorama. CENTRE-RIGHT, the main subject: a gas street lamp (lamp no. 7) on an ornate black iron wall bracket above a small chemist's shop. Its glass lantern is unlit, and a small brass plate on the bracket has a tiny scratched cross. Directly under the lantern is a short iron cross-arm, the ladder rest, with two tiny burnt matches laid crossed on it. A wooden lamplighter's ladder lies flat on the cobbles at the foot of the wall, its feet still set neatly against the kerb (no person). A long wooden lighting pole with a brass hook head lies along the gutter beside it. In the gutter, under the lamp, is a square cast-iron drain grating, clearly visible and empty. RIGHT: the chemist's shopfront. It has a dark green door whose glass panel holds a framed certificate with a black mourning ribbon across one corner (no legible text), a bow window displaying two tall glass show carboys of coloured water (one ruby red, one emerald green) with cut-glass stoppers, and a white-scrubbed stone step. Behind the window a gas jet is turned low. Stacked wooden bottle crates sit under a tarpaulin beside the shop, and a small iron-bound carrier's chest stands in the right foreground. LEFT-CENTRE: an iron stand-pipe (street pump) white with frost, with a milk-woman's two churns set down beside it. Near the lamp, a constable's chalk ring is drawn on the cobbles and a police bull's-eye lantern stands on the kerb. LEFT: the court's entrance arch onto a wider street, and further down the court a second gas lamp (lamp 8) still burning amber. Above the roofs, pale dawn sky and the faint dome of St Paul's in the fog. Cold pearly dawn light, frost on the cobbles, one warm glow from lamp 8. No people, no body. |
| `scene_c04_lodge` | The Lamplighters' Lodge, a small brick-walled Victorian gas company depot on St John Street, London, before dawn, seen as a wide eye-level panorama. LEFT THIRD: a long scrubbed foreman's bench with a shallow wooden tray of spare brass gas-lamp burners in neat rows, a few gaps in the rows. On the bench is a green-shaded oil lamp turned up full. Above the bench, pinned to the wall by the door, is a large printed lamp schedule with a red wax seal (illegible). CENTRE: a tall wooden rack of pigeon-holes with small name cards, each holding a battered pocket notebook (round books); one pigeon-hole at eye level holds a worn brown round book. In front of the rack, a high clerk's counter holds a large open sign-out ledger (ruled columns, no legible writing) and an inkstand. A plain round wall clock hangs above the rack, stopped. Under the rack is a low wooden chest for spare wicks. RIGHT THIRD: a row of iron coat pegs with a lamplighter's own brown overcoat on one peg, one pocket bulging with folded paper. Beside it, on its own hook, hangs a handsome hand lantern with green Company glass. A high stool stands by the counter, a pot-bellied iron stove glows in the corner, and a wicker waste-paper basket sits on the floor. Long wooden ladders are racked flat along the back wall, and a rack of lighting poles with brass hooks leans in the corner. A window looks onto the yard and a street lamp still burning in the fog. Warm stove and lamp glow inside, cool blue pre-dawn fog outside. No people. |

### chars (12 images)

Generate `_neutral` at 1024×1536 transparent (processed to 768×1152), then `_nervous`, `_angry`, `_broken` by IMAGE EDIT of the neutral PNG per section 6 of the prompt file. Standard portrait framing, ~8% headroom.

| id (×4 expressions) | Prompt for `_neutral` | Nervous / broken edit notes |
|---|---|---|
| `char_c04_skerritt` | Mr Lemuel Skerritt, 49, District Inspector of Lamps for a Victorian gas company. Neat, narrow and upright, with thinning dark hair combed flat, precise mutton-chop whiskers, small pale eyes and a disapproving mouth. He wears a dark navy frock coat with plain brass buttons (no insignia, no text), a stiff wing collar and a black stock, and a watch chain. He holds a slim leather-bound schedule book against his chest in one grey-gloved hand; the other hand is bare. Officious, punctilious, proud of the Company. | *Nervous*: squaring the edges of the schedule book that are already square. *Broken*: collar loosened, the schedule book hanging forgotten at his side. |
| `char_c04_bramwell` | Mrs Esther Bramwell, 41, widow keeping her late husband's chemist's shop. Handsome and capable, with dark hair in a firm low knot and a few grey strands, a strong straight nose and intelligent hazel eyes. She wears a black half-mourning dress with grey cuffs, a long white dispensing apron, and a small jet brooch. She holds a polished brass dispensing scale's pan in one hand and a folded paper powder in the other. Brisk, proud, warm under the starch. | *Nervous*: counting on her fingertips under her breath, eyes flicking sideways. *Broken*: apron clutched in both hands, head bowed. |
| `char_c04_alfie` | Alfie Cobb, 17, apprentice lamplighter. Wiry and gangly, with a cheeky snub-nosed face, freckles, big earnest brown eyes and tufty mouse-brown hair under a battered peaked cap. He wears a too-big brown corduroy jacket with patched elbows over a collarless shirt, a knitted red muffler and fingerless mittens, with a small brass lamp-key on a string round his neck (plain, no number). Eager, cheeky, soft-hearted, scared. | *Nervous*: twisting his cap round and round in his hands. *Broken*: cap crushed to his chest, tears on his cheeks. |

### engravings (1 images)

Newspaper engraving style like `portrait_c01_edwin`: 1024×1024, opaque cream paper, cross-hatched ink.

| id | Prompt |
|---|---|
| `portrait_c04_wren` | A Victorian newspaper wood-engraving portrait (black ink fine cross-hatching on off-white newsprint, no colour) of Josiah Wren, 54, a London lamplighter: a weathered, kindly, stubborn face, a short grizzled beard, deep crow's-feet, a flat cloth cap, the collar of a heavy work coat turned up, inside a simple engraved oval border. Head and shoulders. No text, no caption. |

### evidence (19 images)

1024×1024 transparent, single object, 3/4 view from slightly above, light from upper-left, fills ~70%, no legible text. Pipeline exports 512 + 256.

| id | Prompt |
|---|---|
| `ev_c04_ladder` | A short wooden lamplighter's ladder with two hooked iron tips at the top, lying on its side on a few frosty cobblestones, its feet set neatly against a granite kerb edge. |
| `ev_c04_pole` | A lamplighter's long wooden lighting pole, shown diagonally and cropped to the top half, with a brass hook-and-wick head dull with green verdigris and black soot. |
| `ev_c04_pole_wiped` | The same lamplighter's lighting pole, but the brass hook head is wiped bright and gleaming while the shaft below stays black with soot. A crumpled white handkerchief lies beside it. |
| `ev_c04_glove` | A gentleman's grey kid glove, wet and dark with water, lying across the bars of an iron drain grating. Tiny inked initials inside the cuff read exactly "L.S." (only that text). |
| `ev_c04_stopper` | A large heavy cut-glass stopper from a chemist's show carboy, as big as a fist, wet, its facets stained bright emerald green, lying on an iron drain grating. |
| `ev_c04_lamp_key` | A rusty iron lamp-key with a square socket end and a flat round bow stamped with the number "12" (only that text), lying across the bars of an iron drain grating. |
| `ev_c04_certificate` | A framed Victorian pharmaceutical chemist's certificate behind glass, ornate engraved border and seal, illegible copperplate lines, with a black mourning ribbon tied diagonally across one corner of the frame. |
| `ev_c04_carboys` | Two tall pear-shaped glass chemist's show carboys side by side, one filled with ruby-red water and one with emerald-green water, each closed with a large faceted cut-glass stopper, glowing as if lit from behind. |
| `ev_c04_carboys_open` | The same two chemist's show carboys, red and green, but the green carboy's neck stands open with no stopper and a drip of green water runs down its shoulder. |
| `ev_c04_scorched_slip` | A small folded slip of paper scorched brown and curled at the edges by a gas flame, with a short pencilled line of handwriting (illegible scrawl), beside a fragment of lamp glass. |
| `ev_c04_lodge_book` | A large open sign-out ledger with ruled columns of times and names in neat ink (illegible), a steel-nib pen lying in the gutter of the book, and a small brass key tag beside it. |
| `ev_c04_vestry_letter` | A folded letter in careful working-man's handwriting (illegible), with a column of tally marks in the margin and an unsealed envelope, pulled from a coat pocket. |
| `ev_c04_society_letter` | An official Victorian letter on heavy cream paper with an embossed crest of a mortar and pestle at the top (no readable text) and a red wax-sealed envelope beneath it. |
| `ev_c04_pawn_ticket` | A small Victorian pawnbroker's ticket on buff card with a perforated stub, a printed border of three balls, and a pencilled note scribbled on its back edge (illegible). |
| `ev_c04_green_lantern` | A handsome brass hand lantern with panes of deep green glass and a carrying ring, unlit, cold and dry, the wick neatly trimmed. |
| `ev_c04_green_lantern_fogged` | The same brass hand lantern with green glass, its panes beaded with fog droplets and a thin curl of smoke rising from the freshly snuffed wick. |
| `ev_c04_burner_tray` | A shallow wooden tray of brass gas-lamp burners set in neat rows, three empty places in the rows. A chalked tally on the tray's lid shows only tick marks (no numbers). |
| `ev_c04_schedule` | A printed Victorian gas company lamp schedule, a long sheet with ruled columns (illegible) and a red wax seal at the foot beside an inked signature flourish. |
| `ev_c04_round_book` | A battered pocket-sized brown leather notebook lying open, showing a handwritten list of lamps (illegible) with a few entries marked by a small scratched cross in the margin. |


---

## B11 — Pack 1 case 2 "The Gasworks Ghost" (`c05_lamplighter_2`)

### scenes (2 images)

Size 1536×1024, opaque, no people, no cat (Inkwell is an overlay). Same framing rules as `scene_c01_shop`.

| id | Prompt |
|---|---|
| `scene_c05l_retort` | The retort house of a Victorian riverside gasworks at night, wide eye-level panorama, no people, no cat. LEFT THIRD: an iron gallery with a handrail running along the upper wall, and a steep iron **gallery stair** coming down to the floor; the bottom treads are clearly visible and **empty** (a lantern overlay will sit there). Below it, a long wooden **stokers' bench** against the wall with jackets on pegs; a crumpled bundle of pale cloth is just visible behind it. CENTRE: a row of brick-arched **retort furnaces** with iron doors, one door open on a white-orange glow; a heap of fresh steaming **coke** raked out on the iron floor plates; a wooden **coke barrow** with long handles and chalk marks on its side (illegible), a small bundle of papers tucked in one handle. On the brick pier between the furnaces: a **pressure gauge board** with three round brass gauges and one **recording gauge** (a brass drum with a paper chart and a pen arm). A battered tin **tea kettle** on a ledge by the furnace. RIGHT THIRD: a tall open **yard door** onto fog, showing a small brick valve house across a wet cobbled yard and the dim drum of a gasholder beyond; a stokers' **bait table** with tin cans and a round stool. Grimy high windows with the river and a coal jetty in fog. Fierce amber furnace light against cold teal fog. **Must paint:** the gallery stair (empty bottom treads), the stokers' bench, the coke barrow with papers in the handle, the gauge board with the recording drum, the furnaces, the coke heap, the kettle, the yard door, the bait table and stool. **Do not paint:** any lantern on the stair, any ghost or figure, any readable chalk or labels. |
| `scene_c05l_valve` | The valve house of a Victorian gasworks at night, a small brick room, wide eye-level panorama, no people, no cat. LEFT THIRD: a heavy plank **door** with iron straps, a big iron lock plate with a clear **keyhole**, and a key hook on the wall beside it; the stone step is visible below. Next to it the **station governor**: a squat iron bell-tank as tall as a man, with brass pipes and a big hexagonal **inlet nut** at its side, a small brass **vent cock** with a T-handle on its domed crown, and a broad iron **base plinth** with a flat ledge at knee height (two crossed burnt matches will be overlaid there; leave the ledge clear). CENTRE: a wall of round brass **station gauges** (six or seven dials) above a sloping wooden **log desk** with a large open **night log** (ruled pages, no legible writing), a pen in an inkstand, a green-shaded oil **desk lamp** turned low, and a small wooden **sample case** with a few corked glass tubes beside a little brass test cock on a pipe. An old wooden armchair in front of the desk. RIGHT THIRD: high on the river wall, a louvred iron **ventilator** grille with fog beyond; under it a small side desk with an open cloth-bound **paybook** and a buff telegram form tucked under an inkstand; a stack of fitters' **tool chests** and a coil of hose against the wall. Warm lamp glow against cold teal fog; a faint haze in the air. **Must paint:** the door with the keyhole and key hook, the governor (inlet nut, vent cock, base ledge), the gauges, the log desk with the open night log, the sample case and test cock, the armchair, the ventilator, the side desk with the paybook and the telegram form, the tool chests. **Do not paint:** matches, a wedge, cotton waste in the vent, readable text. |

### chars (12 images)

Generate `_neutral` at 1024×1536 transparent (processed to 768×1152), then `_nervous`, `_angry`, `_broken` by IMAGE EDIT of the neutral PNG per section 6 of the prompt file. Standard portrait framing, ~8% headroom.

| id (×4 expressions) | Prompt for `_neutral` | Nervous / broken edit notes |
|---|---|---|
| `char_c05l_tallis` | Mr Ambrose Tallis, 56, works manager of a Victorian gasworks who rose from the furnace floor. Stout and broad-chested, ruddy weathered face, thick grey side-whiskers and a bald crown, shrewd small eyes. Dark brown frock coat a little tight across the middle, a checked waistcoat with a heavy steel watch-chain hung with a large iron **master key**, a bowler hat held against his chest, coal dust on his cuffs. Bluff, proud, guarded.  Signature nervous gesture: *fingering the key on his watch-chain.* `_broken`: bowler crushed in both hands, chin sunk on his chest. |  |
| `char_c05l_brannigan` | Con Brannigan, 36, London-Irish gasworks stoker and union delegate. Big and broad-shouldered, black curly hair, a short dark beard, soot on his forehead and forearms, a warm crooked grin. Collarless grey shirt with sleeves rolled to the shoulder, a leather stoker's apron, a sweat rag knotted at his neck, a small enamel union badge on his braces (no readable text), a heavy iron spanner held loosely in one big hand. Loyal, cheerful, quick-tempered.  Signature nervous gesture: *wiping his hands on his apron over and over.* `_broken`: spanner hanging forgotten, other hand over his eyes. |  |
| `char_c05l_whitcombe` | Mrs Adela Whitcombe, 39, the County Council's gas examiner, a chemist. Slim and upright, dark hair pulled back in a severe knot, sharp intelligent grey eyes behind small steel spectacles, a pale composed face. Dark grey tailored walking dress with a high white collar and neat cuffs, a black mourning band on one sleeve, a small leather case of corked glass sample tubes held at her side, a notebook in the other hand. Exact, proud, controlled.  Signature nervous gesture: *straightening her cuffs.* `_broken`: spectacles off in her hand, eyes closed. |  |

### engravings (1 images)

Newspaper engraving style like `portrait_c01_edwin`: 1024×1024, opaque cream paper, cross-hatched ink.

| id | Prompt |
|---|---|
| `portrait_c05l_hensley` | A Victorian newspaper wood-engraving portrait (black ink fine cross-hatching on off-white newsprint, no colour) of Walter Hensley, 49, a gasworks night engineer: lean, clean-shaven, a long serious face, short iron-grey hair, a plain stiff collar and dark tie, a pencil in his waistcoat pocket, inside a simple engraved oval border. Head and shoulders. No text, no caption. |

### evidence (19 images)

1024×1024 transparent, single object, 3/4 view from slightly above, light from upper-left, fills ~70%, no legible text. Pipeline exports 512 + 256.

| id | Prompt |
|---|---|
| `ev_c05l_governor_vent` | The domed iron crown of a gas governor with a small brass vent cock whose T-handle is turned fully open, a faint shimmer of escaping gas above it. |
| `ev_c05l_governor_nut` | A big hexagonal brass pipe nut on an iron gas pipe, backed off two turns so bright thread shows, fresh shiny bite marks from spanner jaws on its flats, a smear of black greasy coke dust. |
| `ev_c05l_governor_seep` | An old iron pipe joint on a gas governor, its seam stained and weeping, a chalk ring drawn round it and a short chalk scrawl beside it (illegible). Nothing disturbed. |
| `ev_c05l_door_lock` | A heavy iron lock plate on a plank door with a large keyhole, an iron key standing in the lock. |
| `ev_c05l_door_wedge` | A split oak wedge lying on a worn stone doorstep at the foot of a plank door, fresh splinters on it. |
| `ev_c05l_night_log` | A gasworks night log: a tall cloth-bound book lying open, ruled columns of pressure figures (illegible), a folded letter tucked between the pages and a handwritten list on the inside back cover (illegible). |
| `ev_c05l_ventilator_clear` | A square louvred iron ventilator grille set in brick, slats open, wisps of fog drifting through. |
| `ev_c05l_ventilator_stuffed` | The same louvred iron ventilator grille, its slats crammed with dirty oily cotton waste, a small gummed paper label caught in the fibres with two tiny initials (illegible). |
| `ev_c05l_sample_tube` | A sealed glass gas-sample tube with both ends stoppered in red sealing wax stamped with a small seal, a paper tag tied to it on a thread. |
| `ev_c05l_paybook` | A works paybook: a narrow cloth-bound account book lying open on ruled wage columns, a second separate column in a different, finer ink (illegible), coins and a small pay envelope beside it. |
| `ev_c05l_counterfoil` | A buff Victorian telegram counterfoil with a printed office stamp (illegible) and a short pencilled message (illegible), and two tiny crossed matches drawn in ink where the signature should be. |
| `ev_c05l_gauge_drop` | A brass recording pressure gauge drum with a paper chart: a level ink line that suddenly plunges straight down. |
| `ev_c05l_gauge_sag` | The same brass recording drum: an ink line that sags in one long, slow downhill curve. |
| `ev_c05l_gauge_steady` | The same brass recording drum: a perfectly level ink line all the way round. |
| `ev_c05l_lantern_brass` | A polished brass office lantern with a smoke-darkened glass chimney, lying on its side, a small engraved plate on the base (illegible). |
| `ev_c05l_lantern_tin` | A dented tin stoker's lamp lying on its side, soot round the vent, a number scratched into the base (illegible). |
| `ev_c05l_lantern_green` | A small black-japanned dark lantern with a sliding green glass shutter, lying on its side, a faint green glow. |
| `ev_c05l_coke_chits` | A bundle of small paper sale chits tied with string, chalk dust on them, a lump of grey coke beside them; tiny handwriting (illegible). |
| `ev_c05l_ghost_smock` | A crumpled workman's smock streaked white with lime, and a flour sack with two eye-holes cut in it, lying together. A homemade ghost costume, funny rather than frightening. |


---

## B12 — Pack 1 case 3 "The Last Light" (`c06_lamplighter_3`)

### chars (12 images)

Generate `_neutral` at 1024×1536 transparent (processed to 768×1152), then `_nervous`, `_angry`, `_broken` by IMAGE EDIT of the neutral PNG per section 6 of the prompt file. Standard portrait framing, ~8% headroom.

| id (×4 expressions) | Prompt for `_neutral` |
|---|---|
| `char_c06_vane` | Mr Cornelius Vane, 52, Secretary of a Victorian gas company. Thin, very upright and precise; silver-grey hair brushed flat, neat short grey side-whiskers, a long pale clever face, light grey eyes behind small gold pince-nez on a black ribbon, a faint knowing half-smile. Black frock coat, dove-grey waistcoat, high white wing collar with a black silk cravat, a black mourning ring on his left hand. He holds a small plain rectangular box of matches (no label) between long fingers. Composed, courteous, quietly amused, unreadable. Portrait framing per spec.` Signature nervous gesture: *turning the matchbox over and over in his fingers.* For `_broken`, keep a thin unrepentant smile under the dropped gaze: he is unmasked, not beaten. **He recurs in Pack 2**, so lock this face. Optional extra, not referenced by the JSON: `char_c06_vane_smile` (the reveal beat), an edit of neutral with a wider, colder smile and a lit match held up. |
| `char_c06_cecily` | Miss Cecily Kettering, 27, the gas company chairman's daughter, an amateur photographer. Bright, quick and warm; chestnut hair pinned up with a few escaping curls, hazel eyes, light freckles, a determined chin. A half-mourning evening gown of deep plum silk with black lace at the neckline, a long necklace of faceted black jet beads, long white evening gloves, the left glove pulled down at the fingertips to show a faint grey-black chemical stain. Spirited, defiant, close to tears underneath. Portrait framing per spec.` Signature nervous gesture: *twisting the jet necklace around her fingers.* |
| `char_c06_hallam` | Mr Owen Hallam, 41, a Welsh electrical engineer at a formal dinner. Big and broad-shouldered, untidy black hair, a short black beard, dark lively eyes, ruddy cheeks. A black evening tailcoat that fits badly across the shoulders, white tie knocked askew, cuffs pushed back, small pale burn scars on his fingertips, a loop of bare copper wire hanging over one hand. Restless, proud, passionate, a little reckless. Portrait framing per spec.` Signature nervous gesture: *rubbing his burnt fingertips together.* |

### scenes (2 images)

Size 1536×1024, opaque, no people, no cat (Inkwell is an overlay). Same framing rules as `scene_c01_shop`.

| id | Prompt |
|---|---|
| `scene_c06_hall` | `The banquet hall of a Victorian gas company's livery hall ("Gaslight Hall") during a grand jubilee dinner, just after the gas has been relit, seen as a wide panorama from the end of the head table. LEFT THIRD: the head table under a white cloth, close to the viewer. A carved oak chairman's chair pushed back, and beside it an empty high-backed red-leather chair with a small place card on the plate. On the cloth: a champagne coupe knocked over in a wet stain, a silver salver holding a few pinned handwritten pages, a small round tin of sweets with its lid off, a small morocco-bound photograph album at the far place, a claret decanter, an ashtray with cigar ends and spent matches. On the wall behind the chairman's chair a brass gas bracket (a single elbowed arm with a jet) and a thin wax taper lying on the cloth beneath it. CENTRE: long banquet tables receding into the hall under a huge brass gasolier with many lit jets; a marble fireplace with a low fire and a few half-burnt papers curling in the grate; above the mantel a dark oil painting of a raven. RIGHT THIRD: a service door standing ajar on a dark passage, a coil of thick black cable on the floor running out through it, and an arc lamp on a tall brass stand beside it; a small side table with an abandoned hand of playing cards; a tall window onto a foggy gaslit street. Warm amber gaslight over cold teal fog. MUST PAINT, clearly separated and readable at phone size: the empty chair, the tipped coupe, the salver of pages, the sweet tin, the album, the gas bracket and taper, the grate papers, the cable coil, the decanter, the ashtray, the raven painting, the card table, the window. No people, no body, no cat, no readable text.` |
| `scene_c06_meter_room` | `The gas meter room in the brick-vaulted cellar under a Victorian livery hall, at night, seen as a wide panorama. LEFT THIRD: a fat iron gas riser pipe coming up through the floor with a large brass wheel valve (the main cock) at shoulder height, and beside it a row of three big round drum gas meters with brass dials; a pressure recorder with a paper chart wrapped round a drum and a small pen arm; a tin candle lantern with a short fresh candle, standing on a wooden counter; on the counter a single silver coin lying on a small folded note. CENTRE: a tall oak document press (a locked cupboard with panelled doors) with a thick leather letter-copying book lying on top of it; a plain wall clock above; a battered leather trunk on the floor in front of the press, its lid closed. RIGHT THIRD: a small clerk's writing desk with a brass inkstand and a pen tray, with drawers below; a gentleman's black overcoat hanging on a wall peg beside it; a high stool; a barred grating window at pavement level showing boots and fog outside; a wire wastebasket. Low warm lantern light against cold teal shadows, damp brick, a faint haze. MUST PAINT, clearly separated and readable at phone size: the brass wheel valve, the drum meters and chart recorder, the candle lantern, the coin on the note, the document press with the copying book on top, the trunk, the desk with inkstand and pen tray and drawers, the overcoat on its peg, the clock, the grating, the wastebasket. No people, no cat, no readable text.` |

### engravings (1 images)

Newspaper engraving style like `portrait_c01_edwin`: 1024×1024, opaque cream paper, cross-hatched ink.

| id | Prompt |
|---|---|
| `portrait_c06_kettering` | `Newspaper wood-engraving portrait (same style as portrait_c01_edwin: black ink fine cross-hatching on off-white newsprint, no colour) of Sir Horace Kettering, 66, chairman of a Victorian gas company: a big, heavy-jowled, confident face, a bald dome, bushy white side-whiskers, a high collar and white tie, a broad ribbon of office across his shirt front, inside a simple engraved oval border. Head and shoulders. No text, no caption.` |

### evidence (22 images)

1024×1024 transparent, single object, 3/4 view from slightly above, light from upper-left, fills ~70%, no legible text. Pipeline exports 512 + 256.

| id | Prompt |
|---|---|
| `ev_c06_toast_glass` | `A Victorian cut-crystal champagne coupe lying on its side on a white tablecloth, empty, a few drops of pale gold champagne on the rim.` |
| `ev_c06_toast_glass_full` | `A Victorian cut-crystal champagne coupe knocked over on a white tablecloth, a wide wet stain of spilled champagne with bubbles still in it, the rim clean and unmarked.` |
| `ev_c06_toast_notes` | `A silver salver holding four cream pages of handwritten speech notes pinned together at one corner with a brass pin, the handwriting large, round and illegible.` |
| `ev_c06_toast_notes_torn` | `The same silver salver with three cream pages of illegible handwritten notes on a brass corner pin, and a ragged torn corner of a fourth page still caught on the pin.` |
| `ev_c06_pastille_tin` | `A small round enamelled tin of Victorian throat pastilles, lid off beside it, dark purple blackcurrant pastilles inside with two gaps where pieces are missing. The lid has a decorative pattern, no lettering.` |
| `ev_c06_album` | `A small red morocco-leather photograph album lying open, two oval sepia photographs of the same young man holding a box camera, a pencilled inscription below (illegible).` |
| `ev_c06_jet_bead` | `A single faceted black jet bead with a broken silk thread end, resting in the deep crease of a red leather chair cushion.` |
| `ev_c06_cable_skin` | `A curl of dark brown gutta-percha insulation stripped from an electric cable, lying on a red leather chair arm beside a smear of black engine grease.` |
| `ev_c06_place_card` | `A small gilt-edged dinner place card standing upright against an untouched white dinner plate, the name on it illegible.` |
| `ev_c06_gas_bracket` | `A Victorian brass gas wall bracket (a single elbowed arm with a small fishtail jet tap), clean and polished, with a thin unlit wax taper lying beneath it.` |
| `ev_c06_bracket_scorched` | `The same Victorian brass gas wall bracket, its elbow scorched black, with two bright fresh bite-marks in the brass where a metal clip was clamped.` |
| `ev_c06_burnt_will` | `A half-burnt sheet of heavy legal paper with a red solicitor's seal and illegible copperplate writing, the edges charred and curling, on the bars of a fire grate.` |
| `ev_c06_burnt_foreclosure` | `A half-burnt business letter on company notepaper with an embossed gas-flame crest and illegible handwriting, the edges charred and curling, on the bars of a fire grate.` |
| `ev_c06_burnt_page` | `A single half-burnt cream page of large round illegible handwriting with a small pin-hole in one corner, charred and curling, on the bars of a fire grate.` |
| `ev_c06_cable_capped` | `A neat coil of thick black india-rubber electric cable on a wooden floor, its end finished with a turned brass cap.` |
| `ev_c06_cable_clip` | `A coil of thick black electric cable whose end is stripped to bare copper strands, blackened by scorching, with a brass spring clip soldered on.` |
| `ev_c06_gas_cock` | `A large brass wheel valve on a section of iron gas pipe, the wheel turned, a small brass pointer at the "open" mark (no lettering).` |
| `ev_c06_lantern` | `A Victorian tin candle lantern with horn panes, door open, a fresh white candle inside burned down only a finger's width, the wick just blown out with a thin curl of smoke.` |
| `ev_c06_halfcrown_note` | `A silver Victorian half-crown coin (no legible lettering) lying on a small folded note of torn notebook paper with a few illegible pencilled words.` |
| `ev_c06_copybook` | `A thick black leather letter-copying book lying open, thin translucent tissue pages of faded copied writing (illegible), and on the open page a tiny inked mark of two crossed matches where a signature would be.` |
| `ev_c06_matchbox` | `A small open sliding box of Victorian safety matches (plain, no label), the wooden matches in a neat row where every second match has a burnt black head.` |
| `ev_c06_round_lists` | `Two or three ruled sheets of lamplighters' round lists in neat precise handwriting (illegible columns), a few entries marked with small pencilled crosses, a pencil lying across them.` |


---

## B13 — UI extras found in QC (3 images)

Group `ui`, 768×1152, **transparent**, same ink-and-watercolour style. These are overlays laid over a suspect portrait frame to show interrogation Pressure 1/2/3. No faces, no text.

| id | Prompt |
|---|---|
| `ui_portrait_crack_1` | A single fine hairline crack in old glass, running from the top-right corner about a third of the way across a tall rectangular pane, drawn in thin dark ink with a faint white highlight along one edge; everything else fully transparent. |
| `ui_portrait_crack_2` | Two intersecting hairline cracks in old glass spreading from the top-right corner across the upper half of a tall rectangular pane, with a few tiny branching splinters; thin dark ink with faint white highlights; everything else fully transparent. |
| `ui_portrait_crack_3` | A shattered-glass web of cracks radiating from an impact point near the top-right of a tall rectangular pane, reaching every edge, with small missing-glass notches at the corners; thin dark ink with faint white highlights; everything else fully transparent. |

Upload the WebP outputs to `fogbound-unity/UnityProject/Assets/_Fogbound/Art/<Group>/` after converting with `python fogbound-unity/tools/convert_assets.py --src assets --skip-sm`, then tell Claude Code which ids landed.
