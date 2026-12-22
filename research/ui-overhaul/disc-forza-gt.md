# Disc-mined HUD and front-end layout reference: Forza Motorsport 4 (Xbox 360) and Gran Turismo 4 (PS2)

Slug: `disc-forza-gt`. Date: 2026-12-21. Research only; no game assets were copied into the
repository. All decoded/extracted bytes stayed in the scratch folder
`scratch/disc-forza-gt/`
(scripts `fm4p.py`, `view.py`, decoded `Fonts.zip`, `fontmap.xml`) or in the previously created
`scratch/iso-scout/fm4-d1-ui/` (decoded UI.zip, EN string tables). No images were opened with
an image-capable read tool during this slice, so no visual claim below relies on viewing an image;
everything comes from decoded layout bytes, font maps, material records and earlier local notes.
No screenshots/contact sheets were produced (so no `images/disc-forza-gt/` folder was written).

Coordinates: FM4 UI4 scenes are authored on a **1280×720 canvas with origin at centre, +x right,
+y up** (`Scene` root 0,0). Every coordinate in this report is converted to **top-left pixel
coordinates: X = 640 + x, Y = 360 − y** unless explicitly labelled "BSG/centre". `VERIFIED` means
the bytes were read in this slice; `INFERRED` means derived by arithmetic or analogy.

---

## 1. Sources and file provenance (VERIFIED)

| Source | Location | Notes |
| --- | --- | --- |
| FM4 disc 1 ISO | `../carmodels/games/forza-4/raw/fm4-disc-1.iso` (8,738,846,720 B) | XDVDFS partition 0x02080000; tree cached at `scratch/iso-scout/fm4-d1-ui/tree.json` |
| `Media/UI.zip` | ISO byte offset `0x8B9F8800`, 4,388,247 B | Already decoded to `scratch/iso-scout/fm4-d1-ui/uizip_dec/`; 141 `scenes/ui4/<name>.{bgf,bsg,fbf}` triples (423 files), all FBF version 1007 |
| `Media/UI/Fonts.zip` | ISO byte offset `0x8C856800`, 2,041,490 B | 13 members, all method 21 (XMem LZX); decoded in this slice with `carmodels/tools/forza_zip.py`; `fontmap.xml` is 25,295 B |
| `Media/StringTables/EN.zip` | decoded at `scratch/iso-scout/fm4-d1-ui/strings/EN_dec/*.str` + `en_all.json` | 91 LSB2 tables (used for names only) |
| FM4 disc 2 ISO | `../carmodels/games/forza-4/raw/fm4-disc-2.iso` | Not mined for UI in this slice: no UI.zip scene set was found in prior notes (disc 2 was previously mined only for car/parts libs under `scratch/iso-scout/fm4-d2-*`). Gap. |
| GT4 ISO | `../frankenrace/reference/gt4.iso` (5,314,478,080 B), disc id `SCUS_973.28` | `GT4.VOL` starts at ISO offset `0x0CECB800` (found with `frankenrace/tools/carmodels/gt4_iso.py:find_gt4_vol_offset`); RoFS 3.1 table has 18,561 records (209 dirs) |

Offsets quoted below for FM4 scenes are offsets inside the **decoded** FBF/BSG members (the UI.zip
member boundaries are not tracked here); scene names are the member stems in `scenes/ui4/`.

### 1.1 FM4 UI4 binary format facts re-derived (VERIFIED)

- `FBF` (version word 1007, object count) records: `kind u32, id u32, name (u32 len + bytes)`.
  - `kind 0` group root: header only.
  - `kind 1` text/style object: `f4 u32`, `s1 string`, `binding string`, `2 floats` (always
    `0.25, 0.25` in all scenes sampled), `font string`, **8 u32 words** (word 0 = font pixel size;
    words 1–3 are alignment/justify/shadow flags, e.g. 22,0,1,2), then **2 flag bytes b1,b2**, and
    **if b2 ≠ 0, 59 extra bytes** follow. This variable tail was the only reason the old
    `fm4_scene_dump.py` failed on HUD/pause/tuning/buy-car scenes; with it **all 141/141 scenes**
    parse to exact EOF (record count + trailing geometry/GPU block check).
  - `kind 4` quad: 2 floats that are really `(u32 material/submesh id, f32 alpha-or-uv)` (e.g.
    `(1.4e-45, 0.7)` = word 1, 0.7), body 8 B.
  - `kind 5` material: 104 B = **rgb floats at bytes 0,4,8, alpha at 12**, then specular/emission
    floats (e.g. material `Material_CURTIAN`: rgb 0.098,0.098,0.098, a 1.0).
  - `kind 6` light (104 B), `kind 2` camera (64 B), `kind 3` layer (24 B).
  - `kind 7` texture: `owner u32, texture path string`, 64 B matrix + 13 u32 (e.g.
    `LINE_FADE_MASK.TGA` → `GAME:\MEDIA\UI\TEXTURES\UI4\COMMON\LINE_FADE_MASK.TGA`).
- `BSG`: header 48 B (`01040000 00000018 "FGBkranA" ...`, declared=8, node count n, pool count,
  n×96 bytes), then n × 96 B nodes. Node = `parent u32, id u32, flags u32, 21 floats`:
  `v[0:3]` position (x,y,z), `v[3:6]` rotation (z in radians at ~v[5]), `v[6:9]` scale
  (unit 100×100 quad → size = scale×100), `v[12:15]`/`v[15:18]` quad corners
  (−50,−50,0)/(+50,+50,0) for quads, `v[18]` alpha (0–1), `v[19:21]` 0. Every node is
  top-left-anchored; a quad's **centre** is at its node position, so a quad at local `(50,-50)`
  with scale `(w/100,h/100)` fills its parent's box from parent origin to `(w,−h)`. Text nodes use
  the node position as anchor + explicit pixel size. Node z (`v[2]`) is draw order.
- **Animation start states**: many panels are authored with an off-canvas x-translation in the BSG
  (e.g. `x = +640`, `+638`, `+1163`, `+1803`, or `x = −525` in a sibling) and `alpha = 0` on
  optional sub-panels; the runtime slides them in. Treat stored absolute positions of such groups
  as **keyframe-0**, not rest positions. Where the rest position can be cross-checked against a
  sibling scene it is noted as INFERRED.
- **Animation durations**: no keyframe times were decoded in this slice. BGF files were only read
  as strings (bindings/contracts); the timeline block is not parsed. **Gap** — do not cite
  durations from this report.

---

## 2. FM4 fonts and type scale (VERIFIED)

`Media/UI/Fonts.zip!fontmap.xml` (ISO 0x8C856800; decoded copy in scratch `fontmap.xml`) maps
scene fontnames to 6 vector masters shipped in the same ZIP (`a/b/c/d/e/sym/boing/dg1..dg5_vector_aa.dt`):

| Scene font alias | Master | Role seen in scenes |
| --- | --- | --- |
| `d bold` | D | headings, big numbers, menu titles |
| `e bold` | E | small caps labels, body, micro labels |
| `a_swiss_721_bold_condensed bold` | A (Swiss 721 Bold Condensed) | condensed display numerals, speed/gear, stat values, tabs |
| `b_swiss_721_medium medium` | B (Swiss 721 Medium) | labels, descriptions, help text |
| `d_swiss_721_roman_condensed roman` | D? (mapped to master **A** per fontmap: `D_Swiss_721_Roman_Condensed -> A`) | table cells, slider value, list rows |
| `a_swiss_721_med_bt medium` | A (medium cut) | HUD assist tags (ABS/STM/TCS) 8 px |
| `e_helvetica67-condensedmedium medium`, `b_helvetica63-extendedmedium medium`, `a_helvetica53-extended roman` | E/B/A Helvetica aliases | post-race / menus |
| `e_italian_garamond_roman roman` | E | quest/event flavour text, car price |
| `e_endurancepro-cond`, `d_endurancepro-condsemibold`, `b_endurancepro bold`, `a_endurancepro` | Endurance alias | later-scene UI (paint car, 701 homespace) |
| `adobe caslon pro` | (not in fontmap; legacy) | one post-race label |

`fontmap.xml` also sets minimum sizes per master: `A/B min 20` (wait, `minsize="20"` for A and B,
`D/E/Sym 14`, `DG1–DG5 8`); the scenes freely use smaller rendered pixel sizes anyway, so minsize
is a raster-sampling hint, not a layout floor (INFERRED).

Measured pixel-size tiers (from FBF word 0, VERIFIED across scenes):

- **50 px** `d bold` — rotated 90° vertical screen title of the modern FM4 front-end (`TEXT_SCREEN_TITLE`
  at TL (83,66), rotated +90°, on a 117 px dark left strip; see §6/§8/§9/§10/§13).
- **76 px** `d bold` — primary race position / gate counter; **70–80 px** post-race rank; **92/120 px**
  big result rank numeral; **54–60 px** reward points; **100 px** `d bold` countdown numerals (3/2/1/GO).
- **44–48 px** condensed bold — HUD digital gear/speed; **29–41 px** `d bold` — price/PI value;
  **30 px** `d bold` — dialog titles (`Text_SCREEN_NAME`) and post-race headings;
  **34 px** `d bold` — title-bar subtitle (`TEXT_2` on top bar).
- **22 px** `d bold` — title-bar model/make (`TEXT_1/TEXT_1B`), classic pause button captions
  (`a_swiss_721_bold_condensed bold` 22 px); **24 px** condensed bold — dialogue prompt titles.
- **13–16 px** condensed/medium — list rows, slider values (`d_swiss_721_roman_condensed roman` 15 px),
  13 px table cells/rows; **11–12 px** `b_swiss_721_medium` — section headers, descriptions, table
  columns; **9–10 px** — stat-bar names/help-button labels/units; **8 px** — HUD ABS/STM/TCS tags.
- In-race HUD 947 font histogram (526 nodes): `e bold` ×43 (24 uses at 14 px, 10 at 9 px),
  `d bold` ×33 (16 uses at 16 px, 6 at 40 px, 4 at 100 px, 2 at 76/50 px), `a_swiss_721_bold_condensed bold`
  ×17 (12 px ×6, 24 px ×4), `a_swiss_721_med_bt medium` ×3 (8 px).

---

## 3. Race HUD — `947_hud` (947_hud.bsg / .fbf), 526 nodes, 804 FBF records (VERIFIED coordinates)

Full dump: scratch `layouts/947_hud.txt`, viewer `python3 -I view.py 947_hud`. All positions
below are **1280×720 top-left**. Quad boxes are `[x0,y0..x1,y1]`. Text anchor is the text node's
top-left unless its alignment flag (word 1) = 2 (right-aligned) — noted.

### 3.1 Screen-anchored blocks

| Block (node) | TL anchor / box | Content and exact values |
| --- | --- | --- |
| `PlaceBlock` [42] | (69,45) | **Position block, top-left corner.** `TEXT_PLACE_LABEL` TL (229,48), `e bold` 12 px, bind `InGame:IDS_Place`. `TEXT_PLACE` TL (68,80), `d bold` **76 px**, dark. `TEXT_PLACE_SLASH` TL (155,62), `d bold` 40 px, literal `/`. `TEXT_PLACE_MAX` TL (172,67), `d bold` 50 px. Three `ALIGN_TO*` anchors at (69,45) align the slash/max to the big numeral. |
| `EndConditionBlock` [230] | (1200,43), right-aligned | **Gate/lap counter, top-right.** `TEXT_ENDCON_UNITS` TL (1104,50) `e bold` 12 px align=2; `TEXT_ENDCON_CURRENT` TL (1149,79) `d bold` 76 px align=2; `TEXT_ENDCON_SLASH` TL (1175,60) 40 px; `TEXT_ENDCON_FINAL` TL (1211,66) 50 px. `ALIGN_TO…` at (1200,43). |
| `FEATS` [239] | (76,243) | 3 challenge rows (pitch **44 px**): `Text_FEAT_1/2/3` at TL (80,221)/(80,265)/(80,309), `e bold` 14 px; 4 progress dots per row, each quad 22×26, pitch 17 px starting x=87 (dot centres x=87,104,121,138), y = 243/287/331. |
| `GAUGE_DIGITAL` [50] | anchor BSG (1187,681) (TL), children abs | **Digital cluster, bottom-right.** `RPM_DIGITAL` at TL (1187,681): `SOLID_FILL` quad 185×88 centred TL (913,635) → box [820,591..1006,679] (alpha 0 when inactive), `SOLID_FILL_BG` 185×88 centred TL (1097,635) → box [1004,591..1190,679], `NEEDLE` 4×99 centred TL (1008,629), `SpeedLine` 34×1 centred TL (1061,621), `Grid_Fill_BG` 185×5 centred TL (1137,631) → box [1044,628..1229,633]; `Grid` 10 tick rectangles 2×5 plus `RedLine` 25×5 centred TL (1137,632) → redline box [1124..1149]. Texts: `TEXT_GEAR_DIGITAL` TL (1018,641) `a_swiss_721_bold_condensed bold` **44 px**; `TEXT_SPEED_DIGITAL` TL (1061,638) 19 px; `TEXT_SPEED_UNIT_DIGITAL` TL (1077,747) 10 px (near bottom edge); `ASSIST_ICONS` `TEXT_ABS` (1164,596)/`TEXT_STM` (1145,611)/`TEXT_TCS` (1126,624) 8 px `a_swiss_721_med_bt medium`, 16×16 shift-light quads ON/OFF at TL centre (1221,666). |
| `GAUGE_ANALOG` [90] | anchor (1126,592) | **Analog tach cluster** (alpha 0 when digital chosen). `TEXT_GEAR_ANALOG` TL (1124,575) 48 px condensed bold; `TEXT_SPEED_ANALOG` TL (1125,628) 23 px; `TEXT_SPEED_UNIT_ANALOG` TL (1029,735) `e bold` 8 px; 100×100 quad `I_HUD_Analog_BKG` box [1076,542..1176,642] behind, redline quad 102×101 box [1075,541..1177,642]; 15 hatch pivots around pivot (1126,592) at rotation steps (rz values 0, ~0.37 rad… in BSG; hatch rects 2×7), 15 mid hatches, 15 small hatches, 10 number pivots (font `e bold` 9 px, radius 66 px from pivot); needle quad 50×60 at TL (1126,552); `PIN_RING` huge 5900×5900 rotated 3.098 rad at (1126,592); `I_HUD_Analog_Fuel` 100×101 at (1127,592), fuel icon 18×18 at (1177,642). `ASSIST_ICONS`: ABS (1028,564), STM (1038,544), TCS (1050,524), shift 16×16 at (1160,577). |
| `MINIMAP` [380] | (169,591) | `I__HUD_MiniMap_Plane` quad box **[225,578..319,728]** 94×150 (centre TL (272,653)) — a tall portrait map plane, not square (94×150). |
| `I_HUD_SCORINGBLOCK` [383] | BSG (501,220) → TL (1141,140) | **Right-side standings / relative list.** Rows at TL x 1141, header row y 148: `TEXT_LINE_1_LABEL` TL (1051,148) `e bold` 14 px align=2; `TEXT_LINE_1` TL (1210,140) `d bold` 35 px align=2. Rows 2–5: `GROUP_LINE_2..5` at TL x 1141, y `225,200,180,159,138` in centre y → TL rows: LINE_1 y=140, LINE_2 y=171, LINE_3 y=191, LINE_4 y=212, LINE_5 y=233 (TL). Values: `TEXT_LINE_2..5` x=1210, `d bold` **16 px** align=2; labels x=1130, `e bold` 14 px align=2 (`InGame:IDS_Race`). 24×24 `LINE_n_ICON` quads at centre-x TL = 1091 (lines 1,3,4,5) or 931/981 (line2 penalty icon at x=931..1005). Vertical row spacing between rows 2..5 is ~20–21 px (compact 16 px table). `LINE_END` row at TL y 275 (alpha 0), `TEXT_LINE_END` 16 px. |
| `DRIFT_SCORE` [426] | TL (680,213) | `TEXT_DRIFT_SCORE` TL (640,238) `d bold` 40 px centre-aligned; `TEXT_DRIFT_LABEL` TL (705,229) `e bold` 18 px. Hidden when not drifting (alpha 0). |
| `I_HUD_MINISCOREBOARD` [431] | (104,67) | Top-left mini scoreboard: 4 rows at TL y 130/150/170/190 (pitch 20 px): place `d bold` 16 px at x=76; gamertag `e bold` 14 px at x=99; score `d bold` 16 px align=2 at x=329. Relative list `CarAhead` at TL (457,88) (label `InGame:IDS_CarAhead` 14 px at x=458, value `d bold` 16 px at x=464), `Splits` at (457,67), `CarBehind` at (457,108) — this triptych stacks above/right of the standing list (TL x 457..640, y 68..108). |
| `I_321_Go` [469] | — | **Countdown, centre.** `Text_THREE`, `Text_TWO`, `Text_ONE`, `Text_GO` all at TL **(645,339)**, `d bold` **100 px**, bindings `ingame:IDS_3/2/1/3_2_1_GO`; `Paused` at TL (643,291) `a_swiss_721_bold_condensed bold` 28 px bind `ingame:IDS_Paused`; `SYNCHRONIZING` TL (1205,664) `d bold` 18 px align=2. |
| `END_OF_RACE_COUNTDOWN` [280] | centre | `TEXT_END_OF_RACE_COUNTDOWN` TL (640,100) `d bold` 40 px centre; `TEXT_RACE_ENDS_IN` / `TEXT_RACE_STARTS_IN` TL (640,63) `e bold` 14 px bindings `InGame:IDS_Race_Ends_in` / `IDS_Race_Starts_In`. |
| `Pitting` [284] | centre | `TEXT_PITTING` TL (640,194) `e bold` 18 px `ingame:IDS_Pitting`. |
| `WrongWay` [287] | BSG (−551,−300) → TL (89,660) | 26×26 sign quad TL (89,660) (left-bottom); texture `I_HUD_WRONGWAYSIGN.TGA`. |
| `I_HUD_DAMAGE_HEAT` [289] | BSG (523,83) → TL (1163,277) | Damage silhouette panel on right: background 101×201 quad centred TL (1163,327) → box [1113,227..1214,428] alpha 0.80 (`I_HUD_Damage_BKG`, `_BKG2`), heat bg 44×112 centred TL (1163,327) → box [1141,271..1185,383] alpha 0.80; engine 25×39 centred TL (1163,237), transmission 25×33 at (1163,276), driveline 25×66 at (1163,309), shifter 19×19 at (1186,284), steering 24×15 at (1141,286), body front 84×25 at (1163,142), rear 86×29 at (1163,335) (wait: raw BKG front abs y 218 → TL 142; rear abs y −25 → TL 385; doors 13×72 at TL centres (1136,278) and (1176,278)), 4 tires 17/18×36 and brakes 5×23, shocks 10×23 per corner; heat strips 5×36 (edge/mid/edge) per tire. |
| `Mirror` [466] | (640,40) | `I_HUD_Mirror` quad 100×100 at TL (640,86) (scale 100×80 parent). |
| `Mulligan` [461] | BSG (47,−354) → TL (687,714) | Rewind prompt: `Text_Mulligan` TL (555,667) `a_swiss_721_bold_condensed bold` 12 px; `Text_Mulligan2` TL (594,667) 12 px; 32×32 button quad TL centre (575,667) (`Rect_MULLIGAN`). |
| `PLAYER_MESSAGE/MICS/NETWORK/FLAG` [477–495] | TL (66,404)… | Chat/voice lines at TL x=66, y=404/444/424/483/464/379, `e bold` 14 px; flag line `a_swiss_721_bold_condensed bold` 20 px at (66,379); 18×20 mic icon at x=116. |
| `KINECT_HEAD_TRACKING` / `FIRST_15_TUTORIAL` [496/504] | bottom sheet | Full-width footer sheet: `BG_BAR` **1280×211** box [0,528..1280,739] alpha **0.80**, top rule `LINE_H1` 1280×1 at TL y 638; title at TL (72,611) `a_swiss_721_bold_condensed bold` **24 px**; body at TL (244,611) 12 px; 32×32 button glyph quad at TL centre (276,611) (`RTrigger_F3`), steering glyph at (237,610), view `Back_Button_F3` at (291,610). |
| `PLAYER_FLAG` etc | — | `PLAYER_FLAG_MESSAGE` at TL (66,379). |
| Full-screen OVERLAY `DEUS_EX_MACHINA` [4] | — | `CURTIAN_IN/OUT` 1280×720 quad at TL centre (640,361), rot π, alpha alternates; `FOOTER_FORZALOGO_PART1/2` 256×64 + 90×70 at TL (640+81−770=?) let's list exact: Part_1 box centre TL = 640+(81−770)= −49? Wait: LOGO2 at abs (81,−5) → TL (721,365); Part_1 rel (−851,0) → abs (−770,−5) → TL (−130,365) centre, box [−258..−2]×[333..397] (256×64); Line 2×0 at TL (719,361); Part_2 90×70 centre TL (1401,365) alpha 0. In practice this is a 256×64 white footer logo texture and 90×70 block anchored just off both bottom corners (`CURTIAN` = wipe-in/out). |

### 3.2 HUD colour and material values read from FBF (VERIFIED, sRGB 0..1 floats → hex)

| Material | RGBA floats | Hex / use |
| --- | --- | --- |
| `Material_CURTIAN` | 0.098, 0.098, 0.098, 1.0 | `#191919` full-screen wipe/mask |
| `Material2519` / `Material5048` | 0.933, 0.714, 0.063, 1.0 | `#EEB610` amber (shift light / highlights) |
| `Material3669` | 0.690, 0.012, 0.008, 1.0 | `#B00302` red (redline / warnings) |
| `Material5102` | 0.251, 0.251, 0.251, 1.0 | `#404040` grey bars |
| `Material1450/432/105` | 1,1,1, 0.4 | white 40% |
| `_1___Default` | 0,0,0, 0.5 | black 50% |
| `_7___Default` | 1.0, 0.0, 0.0, 1.0 | pure red |

Textures referenced by 947_hud (names only; they live in `UI4/Common` or `UI4/HUD` inside
`Media/UI/Textures.zip`): `I_HUD_ANALOG_BKG_9.TGA`, `I_HUD_ANALOG_BKG_BAR7.TGA`,
`I_HUD_DIGITAL_FILL.TGA`, `I_HUD_DIGITAL_FILL_BG.TGA`, `I_HUD_DIGITAL_NEEDLE.TGA`,
`I_HUD_TACH_NEEDLE2.TGA`, `I_HUD_TACH_RED.TGA`, `I_HUD_FUEL_LEVEL(_DIGITAL).TGA`,
`I_HUD_SHIFTLIGHT_ON/OFF.TGA`, `I_HUD_DAMAGE*.TGA` (body front/rear/side L/R, brake, drivetrain,
engine, shifter, shock, steering, tire, transmission, bkg), `I_HUD_HEAT_*.TGA`, `I_HUD_WRONGWAYSIGN.TGA`,
`FEAT_PROGRESS_DOT/SPOT.TGA`, `NAVARROW.TGA`, `PENALTY_ICON.TGA`, `RTRIGGER_F3/L_THUMBSTICK_F3/BACK_BUTTON_F3/Y_BUTTON_F3.TGA`,
`FOOTER_FORZALOGO_PART1/2.TGA`, `LINE_FADE_MASK.TGA`, `M_LOB_MIC_FULL.TGA`, `KINECT_HEAD_TRACKING.TGA`.

### 3.3 Other race-related scenes

- `948_hud_split_screen` (456 nodes): 2-player split variant of the same grammar (two HUD subtrees).
- `926_replay_hud` (282 nodes): replay copy of the HUD — `PlaceBlock` TL (69,45), `EndConditionBlock`
  TL (1200,43), `I_HUD_SCORINGBLOCK` TL (1141,140), `I_HUD_DAMAGE_HEAT` TL (633,315), plus
  `CURRENT_PLAYER` name at TL (640,54) `e bold` 14 px centred, `PLAYER_MESSAGE` at (70,618), and a
  footer bar: `LINE_H1` 1280×1 at TL y **671**, `BG_FOOTER` 1280×68 at box [0,737..1280,805] wait
  centre TL (640,721) → box y 687..755? (raw: abs y −361 → TL 721 centre, 68 tall), `HELP_BUTTON_BAR`
  at (1194,741), `I_DVR_CONTROLS` at (75,727), `RED_BAR2` 2×110 rotated 90° at TL x 590.
- `968_telemetry` (554 nodes): telemetry overlay with top tabs (`Text_1` x 488, `Text_Tab` x 638
  active 17 px, `Text_2` x 792, `a_swiss_721_bold_condensed bold` 13/17/13 px, y 69); right column
  `General_Tab` at TL (1150,251): 7 rows of label (12 px `e bold`) + value (20 px `d bold`) at
  TL x **1201**, y 113/139 (Speed), 183/209 (Gear), 253/279 (RPM), 323/349 (Boost), 393/419 (Clutch),
  463/489 (Power), 533/559 (Torque) — **row pitch 70 px, label→value 26 px**. `BrakeMeter` at
  (123,510), `GasMeter` at (139,510) (two 16 px-wide vertical pedal bars bottom-left), `SteeringWheel`
  at (106,599), effect list `LIST_EFFECTS` at (626,79).
- `923_starting_grid` (597 nodes): modern vertical-title template: `Group_HEADER` TL (0,0) with
  `TEXT_SCREEN_TITLE` at (83,66) 50 px `d bold` rotated 90° (`screentitles:IDS_Starting_Grid`),
  `BACK_BAR` 117×722 covering x 0..117, a 3 px vertical bar at x 49..51, two 2×110 red accent bars
  around the title; `Group_STARTING_GRID` stored at TL (1280,360) (slide-in start; body list
  `STANDING_LIST` at TL (1280,94) → its own header/rows use the same 34 px row pitch and 12/13 px
  type as the post-race driver list in §5.2).
- `713_cursors` (96 nodes): cursor sprites only.
- `711_pre_race` (45 nodes) and `4_c_ini_prerace` (203 nodes): pre-race template; in 711 the
  `MENU` group is stored off-canvas (TL x −252 with two 206×266 buttons at TL x −384 and −120, icons
  164×164, captions 22 px at y 260) and alpha 0; only `Group_DIALOG` is on-canvas at TL (206,175):
  `Text_SCREEN_NAME` 30 px `d bold` at (206,176), rule 470×1 at y 225 with 5 px `BAR_H1` behind,
  vertical divider 1×31 at x=156, 2×110 red bar at x=155 y 170..280, help-bar rule 1280×1 at y=175.

---

## 4. Countdown, pause, settings and dialog chrome

### 4.1 Classic dialog chrome (VERIFIED, shared by 708_pause, 710_post_race, 711_pre_race, 705_message_box, 036_d_popup)

- Modal dark backdrop: `Darken` 1280×722 quad at TL [0,−1..1280,721] (full screen, alpha 1).
- `Group_DIALOG` at TL **(206,175)**; `Text_SCREEN_NAME` at (206,176), `d bold` **30 px**.
- Horizontal rule at **y = 225** spanning 470 px (x 21..491) built from `LINE_H2` 470×1 +
  `BAR_H1` 470×5 + `LINE_H3` + `BOTTOM_LINE` (1 px hairlines around a 5 px bar — the same
  "double-hairline with 5 px bar" motif repeats everywhere).
- Help bar: `HELP_BAR_LINE1` 1280×1 at **y = 175**, `HELP_BAR_LINE3` 1×31 at **x = 156**,
  `RED_BAR2` 2×110 (rotated 90° → actually 110×2 horizontal? raw rz=1.57 keeps 2×110 vertical)
  at x=155, y 170..280. Buttons in the help bar are **32×32** glyph quads + **10 px** `b_swiss_721_medium`
  labels (`helpbuttons:IDS_Back` etc.); `HELP_BUTTON_BAR` bottom-right at TL (~1194,673–739).
- `705_message_box` (56 nodes): same chrome at (206,175), message `Text_MESSAGE` 13 px
  `b_swiss_721_medium`, rule 735×1 at y 225 (x −161..573) with 5 px bar, two secondary rules
  470×1 and 493×1, 4 gamepad-style menu buttons `M_BUTTON_TEXT_A/B/C/X` at TL x −397,−135,132,399, y 440.
- `045_i_d_pop_up_message` (100 nodes): `Group_DIALOG` at TL **(305,264)**, backdrop Darken full
  screen; `036_d_popup` (104 nodes): `Group_DIALOG` at TL **(270,258)**, rule 740×1 at y=308
  (x −100..640) with 5 px bar, scrolling list from y=285 with 6 rows `I_LIST_ITEM_SM` at pitch **35 px**
  (y 285,320,355,390,425,460), `NAV_POSITION_INDICATOR` rotated −90° at (270,285),
  `HELP_BUTTON_BAR` at (270,536).
- `045`/`038`/`043`/`044` are the same family; `037_i_pop_dialog` did not exist under that name in
  the 141-scene set (member names: `037_i_pop_dialog` absent; present popups are `032_d_pop_message`,
  `035_d_loading`, `036_d_popup`, `036b_i_popup`, `038_d_pop_up`, `042_d_pop_rate_item`,
  `043_i_d_pop_up`, `044_d_pop_up`, `045_i_d_pop_up_message`, `046_d_multiscreen`, `050_d_pop_token`,
  `705_message_box`, `706_message_box_split`).

### 4.2 `708_pause` — classic pause strip menu (74 nodes, VERIFIED)

- `MENU` at TL (640,295), `Group_BUTTONS` top-left at TL **(505,376)**, 4 buttons side-by-side
  at TL x centres **243, 506, 768, 1036** (pitch **~262 px**), y anchor 376.
- Every button is the identical component, 206×266 hit area box `[cx−103, 219..cx+103, 486]`:
  - `HOVER_PROGRESS` group 95×92 at (cx,376) with `FILL` quad 196×0 (animated progress fill,
    height grows from 0 on hover);
  - `ICON` quad **164×164** box `[cx−82, 295..cx+82, 459]`;
  - `LINE_H1` 206×1 at y **425** (x cx−103..cx+103);
  - `KINECT_BUTTON_LG` 100×100 at box `[cx−50, 326..cx+50, 426]`;
  - `Text_BUTTON` caption at TL (cx−103, 260), `a_swiss_721_bold_condensed bold` **22 px**,
    bindings `ingame:IDS_ContinueMenu`, `IDS_RestartMenu`, `IDS_ExitMenu`, `IDS_Xbox_Guide`;
  - `HIT_AREA` 206×266 quad at z=+5.
- Chrome: title `mainmenu:IDS_Main_Menu` at (206,160) 30 px; rule 1002×1 at y **209** across
  x −245..757 with 5 px bar (x −245..757); backdrop `Darken` 1280×722; `TITLE_GRADIENT` 18×722
  vertical strip at TL x **681..699** (right-of-centre, alpha 0.70); `DEUS_EX_MACHINA` wipe overlays
  (bottom-half 1280×360 wipe at y 360..720).

### 4.3 `925_pause_menu` — modern FM4 pause/in-race screen (732 nodes, VERIFIED)

- Left vertical title strip: `Group_HEADER` at TL (0,0), `TEXT_SCREEN_TITLE` at (83,66), `d bold`
  50 px, rotated +90°, inside a 117 px-wide `BACK_BAR` (quad 117×722, alpha 0.80, spans x −8..108
  and full height), with `BAR_V` 3×722, two 2×110 red bars at y 254..364 and y 254..364 mirrored,
  1×722 hairlines at x 50 and −50 (= screen x −690? use: vertical rule at TL x 590? For Group_HEADER
  at (0,0), `Line_V1` at rel (50,−50) → quad centre TL (50,50), 1×722 → spans x 49.5..50.5 full
  height; `Line_V2` at TL centre (−50,50) → x −50.5..−49.5 off-left).
- Vertical option menu `MENU` at TL (105,165): 10 `SPLASH_MENU_BUTTON` rows at TL **(105, y)** with
  y = **50, 90, 130, 170, 210, 250, 290, 330, 370, 410** — **row pitch 40 px**; button 11 overlaps
  at y=250.
- Right: `STANDING_LIST` at TL **(365,169)** — 14 rows starting `List_Item_1` TL (365,136) then
  170,204,238,272,306,340,374,408,442,476,510,544,578 (**pitch 34 px**), columns at TL y 148:
  Pos x 375, Driver x 443, Class x 685, Car x 774, BestLap x 1003, RaceTotal x 1118
  (`a_swiss_721_bold_condensed bold` 12 px); horizontal rule 858×1 at y 219 (x −14..844); five 1×43
  vertical column dividers at x ~415; `NAV_POSITION_INDICATOR` rotated −90° at (1224,169).
- `Group_FOOTER`: rule 849×1 at y 413 (x 161..1009), centre notch 33×1 + 65×1 at (585,413),
  `HELP_BUTTON_BAR` at (1192,673).
- Hidden animation states present: `TIME_TRIALS` popup at TL (1511,360) etc. (alpha 0, off-canvas).

### 4.4 Settings (VERIFIED top-level)

- `300_i_opt_assists_difficulty` (267 nodes): modern vertical-title template; `Group_BLADE` stored
  at TL (2443,360) with `Group_MENU` at (1280,169) → both are slide-in keyframe offsets (INFERRED:
  subtract 1163 px to match sibling `830_gamma_adjust`, giving menu TL (117,169) and blade at
  (1280,360)); title `TEXT_SCREEN_TITLE` 50 px at (83,66); `TEXT_SUBMENU` at (130,19) 12 px
  condensed bold; footer rule + help bar at (1194,739); full-screen `DARKEN` 1280×722 alpha 0.
- `830_gamma_adjust` (99 nodes): title at (83,66) bind `IDS_VideoOptions`; `Group_MENU` at TL
  **(117,201)**, `BACKGROUND` panel at **(996,432)**, description panel `Description` at (1009,205),
  so options list on left (~117–) and description/help panel on the right (~996–); `TITLE_BAR_LOGO`
  modern top bar at (1280,51) with logo 132×80 box [131,70..263,150], 1×92 divider at x=1354? (raw
  at TL 1354.. because stored right-anchored), `TEXT_1/TEXT_1B` 22 px at y 87, `TEXT_2` 34 px at y 127.
- `831_c_opt_controller` (430 nodes): title at (83,66); `Group_BODY` at stored (1280,360),
  `Group_MENU` at stored (1280,125); footer; help bar at (1194,739).
- `837_i_audio_options` (171 nodes): same blade pattern as 300 (`Group_BLADE` stored (2443,360),
  `Group_MENU` (1280,169)), title `IDS_AudioOptions`; etc.

---

## 5. Results / rewards screens (VERIFIED coordinates, plus animation flags)

### 5.1 `710_post_race` — classic post-race template (518 nodes)

| Element | TL pos / box | Values |
| --- | --- | --- |
| `Text_Rank_Label` | (103,533) | `e_helvetica67-condensedmedium medium` 18 px, bind `ingame:IDS_You_Placed` |
| `Text_Rank` | (94,589) | `b_helvetica63-extendedmedium medium` **80 px** rank numeral |
| `Multiplayer_Timer` | (1215,139) | 28 px condensed medium, alpha 0 |
| `Group_DIALOG` | (206,175) | chrome from §4.1; title `screentitles:IDS_Post_Race` 30 px |
| `Group_BUTTONS` / `M_BUTTON_TEXT_RESTART`, `_CONTINUE` | button anchors TL (500,371), (762,371); off-state `_CHANGE_CAR` (1016,−111), `_CHANGE_TRACK` (1272,−110) (alpha 0) | same pause-button component: 206×266, icon 164×164, 22 px caption; pitch 262 px |
| `POST_RACE_PLACE` | (469,153) | `TEXT_MESSAGE` at (889,413) 20 px `b_swiss_721_medium` (bind `IDS_You_Placed`); `TEXT_RANK` at (882,326) `a_swiss_721_bold_condensed bold` **92 px**; two 50×1 accent rules at y=203 (x 394..444, 494..544) |
| `SHOWROOM_CHALLENGE` (alt state) | `Text_SCREEN_NAME` (298,172) 30 px `d bold`; `Manufacturer_Logo` box [189,130..409,314] **220×184**; `Text_DESCRIPTION` (883,346) 14 px `b_swiss_721_medium`; 10×10 corner ticks at (249,122),(349,122),(249,222),(349,222) framing a 100×100 logo box | |
| `DRIVER_LIST` | header row y 194; rows `List_Item_1..10` TL y **214,248,282,316,350,384,418,452,486,520** (pitch **34 px**) | columns: `Text_Place` x 210, `Text_DriverName` x 278, `Text_Class` x 520, `Text_Car` x 609, `Text_BestLap` x 838, `Text_RaceTotal` x 953 — all 12 px `a_swiss_721_bold_condensed bold`; `LINE_H` 858×1 at y 265; five 1×43 dividers; `BG` 860×354 box [−180,88..680,442] |
| `Group_TargetScore` | labels 12 px `d_swiss_721_roman_condensed roman` at x 450/630, y 180/210 | four 12 px labels |
| `Text_Next_Track`, `_Event_Discription`, `_Laps/_Race` etc | 14 px condensed medium at y 515–523 and 633 (x 371, 440, 1112, 1150, 1167) | |
| `HELP_BUTTON_BAR` | (115,668) | 7 help buttons 32×32 + 10 px labels |

### 5.2 `924_post_race` — multiplayer/full results (785 nodes)

- `DRIVER_LIST` at TL **(358,169)**; header row at y **147**: columns `Text_Place` x 368,
  `Text_DriverName` x 436, `Text_Class` x 678, `Text_Car` x 767, `Text_BestLap` x 996,
  `Text_RaceTotal` x 1111 (`a_swiss_721_bold_condensed bold` 12 px); `LINE_H` 858×1 at y **218**
  (x −21..837); five 1×43 vertical dividers at x ≈ 408; `NAV_POSITION_INDICATOR` rotated −90° at
  (1216,168).
- 14 rows `I_LIST_ITEM…14` at TL y **168, 202, 236, 270, 304, 338, 372, 406, 440, 474, 508, 542, 576, 610**
  (**pitch 34 px**), row text `Text_DRIVER_NAME` at TL x **436**, y row+17, 13 px
  `d_swiss_721_roman_condensed roman`; `Group_HEADER` per-row variants alpha 0.
- `Multiplayer_Timer` at (370,142) 20 px `d bold` alpha 0.80.
- `Group_HEADER` (modern vertical strip) at (0,0) z=+5: title 50 px rotated at (83,66),
  117×722 back bar, 3×722 `BAR_V` at x 49..51.
- Bottom: `Group_FOOTER` stored at (640,363) with rule 1091×1 at y **413**, help bar at (1197,739).

### 5.3 `920_post_race_earnings`, `911_post_race_place`, `910_post_race_level_rewards` — modern "blade" post-race screens

All three share `Group_HEADER` (vertical title strip, see §4.3) and `Group_BODY` stored at
BSG y=192 with **x = +640 (920, 911) or x = −525 (910)** — i.e. slide-in keyframe offsets
(VERIFIED raw). Using the shared top rule `LINE_H1` width **1067 px** centred at TL x=690
(box **156..1223**) and rule y **218** as the alignment constant, the intended rest offset of
`Group_BODY` is **x=0, y=192** (INFERRED). Positions relative to the group (child rel values,
VERIFIED) are therefore given as **rest TL = (640 + rel_x, 168 − rel_y)**:

| Scene | Node (rel to Group_BODY) | Rest TL (INFERRED) | Values |
| --- | --- | --- | --- |
| 920 | `Text_RANK_LABEL` rel (1069,99) | (1709,69) — right-aligned flag=2 | 12 px `b_swiss_721_medium`, bind `IDS_You_Placed`; right anchor at x=1709 → **conflict** with 1280 canvas: under the raw 640 offset it would sit at 2349; see gap note |
| 920 | `Text_RANK` rel (1069,46) | (1709,122) right-aligned | `d bold` **70 px** |
| 920 | `Text_MULTIPLAYER_TIMER` rel (119,26) | (759,142) | `d bold` 20 px alpha 0.80 |
| 920 | `LINE_H1/BAR_H1/LINE_H2` rel (50,−50): 1067×1, 1067×5, 1067×1 | box 156..1223 at y 218 | 1 px / 5 px / 1 px rule stack |
| 920 | `EARNING_LIST` rel (120,−65) | (760,233) | 6 rows at rel y (0, −42, −82, −122, −161, −205) → rest TL y **233, 275, 315, 355, 394, 438** (pitch ~40 px); each row: `Text_Label` x rel 15 (26/18/24 px `b_swiss_721_medium`), `Text_Setting` rel x 256 (12 px), `Text_Precent` rel x 473 (12 px), `Text_Points` rel x 823 (30/24 px `d bold`, right-aligned); `Text_TITLE` rel (15,22) 12 px bind `ingame:IDS_Race_Winnings`; divider `LINE_H1` 823×1 at rel y −50; `LINE_V1` 1×43 at rel x 170 |
| 920 | `TOTAL_FOOTER` rel y −? (`Group_BODY` y=192, footer abs y −190 → rel y −382) | rest TL (640, 550) | `Text_Label` right-aligned at rel x 1069 `b_swiss_721_medium` 12 px bind `IDS_You_Earned`; `Text_Points` rel (1069,−41) `d bold` **54 px** right-aligned; `Text_Setting` 12 px condensed bold; `Text_Precent` 12 px `adobe caslon pro` |
| 911 | `Text_COMPLETE` rel (1069,30) | right-aligned at (1709,138) | `d bold` **30 px** bind `IDS_TimeTrial_StopRacePopup_Title` |
| 911 | `LEVEL_REWARDS` rel (120,0) | (760,168) | 10×10 corner ticks around a frame; `WT_EventCompleteTrophy_red` **137×123** rel (438,−243) → rest box [1345,293..1483,417]? (raw view box [1603,288..1741,412]; rest = minus 258? use rel arithmetic: parent (760,168) + rel (483,−170) → centre (1243,338) → box [1174,276..1312,399]); `Text_TITLE` rel (533,−287) 36 px `d bold` bind `IDS_Tournament_Complete`; `TEXT_MESSAGE` 20 px `b_swiss_721_medium`; `TEXT_RANK` `a_swiss_721_bold_condensed bold` **120 px** |
| 910 | `LEVEL_REWARDS` rel (120,0) | stored (235,168) (on-canvas) | `Manufacturer_Logo` 220×184 box [125,126..345,310] (stored) / [650,126..870,310] if shifted; `Text_TITLE` 36 px `d bold`; `Text_MANUFACTURER` and `Text_DESCRIPTION` 14 px `b_swiss_721_medium`; `Text_RECOGNITION` `d bold` 30 px align=2; `WAIT_SPINNER` 50×50 at TL (647,415); large `Text_Rank` 80 px and `Text_Rank_Label` 18 px at (103,533)/(94,589) |
| all | `TITLE` at rel (2,0): `TITLE_GRADIENT` 18×722 strip | box x 116..134, y −2..720 | vertical gradient strip rotated π, alpha 0.70 |
| all | `BG_BODY` quad 1280×722 | box [−50,−1..1230,721] | full-screen dimmer |

**Gap / conflict flagged:** the right-aligned label columns at rel x=1069 cannot be reconciled with
a 1280-wide canvas together with the rule geometry; either (a) the runtime applies an additional
per-group horizontal anchor/offset to text nodes with alignment=2, or (b) these blade screens
use a wider scrollable body. The *relative* numbers and font sizes are VERIFIED; absolute x of the
right-aligned column is INFERRED/not trustworthy. The consistent, verified constants are the
1067×1/5/1 rule at y=218 (rest box 156..1223), row pitch 34–40 px, and the 117 px title strip.

---

## 6. Buy-car / car-select screens

### 6.1 `108_c_buy_carselect` — car browser + stats (747 nodes, VERIFIED coordinates)

| Component | TL pos / box | Exact values |
| --- | --- | --- |
| Top bar `TITLE_BAR_LOGO` | anchor (1280,51) + inner (24,0) | `LOGO` quad **132×80** box [131,70..263,150]; vertical divider 1×92 at box x 1354 (stored right-anchored, visible on-screen at x ≈ 1354−? raw box [1354,5..1354,97]); `TEXT_1` & `TEXT_1B` 22 px `d bold` at TL (289,87) and (363,87); `TEXT_2` 34 px `d bold` at (289,127) |
| Header gradient `Group_HEADER` | stored (1280,51) (slide-in keyframe; INFERRED rest x=0 → box [8,51..1173,167]) | `Header_BG` 1165×116, two 1165×1 rules at y 101 (stored box [648,43..1812,159]) |
| Info card `CAR_INFO` | TL **(116,169)** | `CAR_MASK` 880×313 quad (alpha 0), thumbnail `Car_Thumb_` 100×100 at TL centre (526,323), `THUMBNAIL_BACKGROUND` 1165×314 box [116,168..1281,482] |
| Stats column `CAR_STATS` | TL **(995,51)** | `PRICEBAR`: `BG` **286×43** box [902,81..1188,125], same-size `Wipe`; price text `TEXT_CREDITS/OWNED/INSTALLED` at TL (1010,74), `d bold` **29 px**; `TEXT_SELL_PRICE` at (980,73) 11 px `b_swiss_721_medium`; `DiscountOnly` row texts 14 px at (912,72)/(978,72) |
| Class / drivetrain `CLASS_DRIVETRAIN` | anchor (995,432) | `CLASS_LG` group at (1017,187): `CLASS_Gradient` 121×44 box [956,204..1077,248]; `CLASS` badge texture **125×49** box [992,201..1117,250]; PI numeral `TEXT_PI` `d bold` **41 px** at TL (1076,203); `TEXT_CLASS` 32 px condensed bold at (892,202); `DRIVETRAIN` 81×44 quad rotated −90° box [1004,460..1086,504]; `CAR_LEVEL` 39×39 at box [926,463..965,502]; `Bar` 285×68 box [903,448..1188,516] + 285×1 line at y 482 + 1×55 divider at x=945 |
| Performance bars `Group_PROGRESS_BAR_STATS` | anchor (1012,243) | 5 rows pitch **48 px** (group y 243, 291, 339, 387, 435): `TEXT_VALUE` 15 px `a_swiss_721_bold_condensed bold` at TL (1012,274/322/370/418/466); `TEXT_NAME` 9 px `b_swiss_721_medium` at (1012,253/301/349/397/445); fill/bkg bars **170×10** box [960,314..1130,324] then +48 px per row (y 314,362,410,458,506); static track **155×10** box [885,288..1040,298] (+48); frame **157×12** box [883,287..1040,299]; 189×1 rule box [968,193..1157,194] (+48 per row) |
| Bottom car carousel `CAR_LIST` | anchor TL **(665,549)** | 9 slots `CAR_LIST_ITEM_0..8` at TL x **−215, 5, 225, 445, 665, 885, 1105, 1325, 1545** — **pitch 220 px**; each slot: `ICON_LG` quad 220×123 box `[cx−110, 487..cx+110, 610]`, `BG` 220×123 box `[cx−110,487..cx+110,610]`, `CAR_IMAGE` 100×100 box `[cx−50,498..cx+50,598]` (child `CAR_SMALL_UV_NEW` at (cx,−718)), `Car_Lock_LG` 90×90 box [cx−45,504..cx+45,594], three 30×30 `Icon_1..3` at box [cx+35,584..cx+65,614], 28×28 loading halo at (cx,549) |
| Carousel chrome | | `HIGHLIGHT` focus brackets `BAR1`/`BAR2` **220×2** box [605,598..825,600] (around centre card 555..775 with 10 px inset? actually extends 50 px right); `Group_OVERLAY` 3 masks: `TRANS_MASK_CTR` 220×123 box [555,537..775,660] alpha 0.70, `LFT`/`RHT` 660×123 alpha 0.70 boxes [285..945] and [385..1045]; `BG` **1280×135** box [25,531..1305,666]; `LOADING_COVER` 1280×123 box [25,537..1305,660]; `SHADOWS`: two 18×124 gradient strips at x 656..674, y 437..561, rot 0/π, alpha 0.50; `NAV_POSITION_INDICATOR` at (115,610) |
| Left list-view dividers | (115,286) | five 1×123 vertical lines at x=165, y 475..598; grid-view variant `Group_LINES_GRID_VIEW` (alpha 0) at (114,173): horizontal rules 1165×1 at y 257, verticals 1×371 at x=164, 1×416, cover 101×416 |
| Tabs | — | `TAB_CONTROL` at TL (666,86) (same component as tuning §8: `BG_CTR` 240×34 box [546,19..786,53], `TAB_PREV/CUR/NEXT` at x 506/666/826, LB/RB hints x 172/1158 13 px, arrows at 140 and 1191) |
| Tutorial | `CARSELECT_TUTORIAL` at (−130,360) off-canvas | `FIRST_TIME_CONTROLLER` alpha 0; `Menu_Blade` at (−1,360) alpha 0.75 |

### 6.2 Other car screens (top-level verified)

- `114_c_buy_buycar_color` (310 nodes) and `115_c_buy_mfrselect` (377 nodes): reuse the same
  grammar — `TITLE_BAR_LOGO` top bar; `Group_MANUFACTURER_IMAGE`: `Image_LOGO` quad **882×313**
  box [115,168..997,482] + `BG` 880×313 box [−275,62..605,376] (stored slide state; rest box
  [115,169..997,482]); `Group_STATS` at (640,360) with `Group_LOCK` at (995,51) and `Group_ASST`
  text frame at (995,51): `BAR_H` **300×40** box [540,390..840,430] with `LINE_H` 300×1 at y 410
  (stored offset; raw box [895,81..1195,121] and rule at y 101 in 108); bottom
  `COMMON_LIST` at TL (665,549) with the same 220 px card pitch (see prior report §4.6);
  `NAV_POSITION_INDICATOR` at (115,610).
- `104_c_car_details` (107 nodes): panel group at TL (640,278) (see `layouts/104_c_car_details.txt`).
- `106_c_car_list` (127 nodes): list template.
- `204_c_race_info` (377 nodes): title rotated 90° at (75,51) 24 px `d_swiss_721_roman_condensed roman`;
  `SPLASH_MENU` at (107,180); `CAREER_BAR` at (1280,653); poster/info panel at (1027,226/227);
  `COVER_TOP_PIXEL` 1280×100; this is the event info/pre-race blade layout shared with
  `200_world_tour` (see §7).

---

## 7. Main menu / front-end / world tour (VERIFIED top-level)

FM4 has no single flat "main menu" scene in `UI.zip`; the front-end is the **homespace** car view
with overlay menus, plus the "World Tour" career blade screens:

- `701_homespace` (1,221-ish nodes, 752 lines): 3D homespace hotspot overlay — `TEXT_SUBTITLE` at
  TL (640,652) `a_swiss_721_med_bt medium` 24 px; `HEADER` at (640,360); pin flocks
  (`PART_SELECT_FLOCK`, `PART_ANIMATE_FLOCK`, `PART_PROXIMITY_FLOCK`); `Group_HELP` at (630,360)
  with `HOMESPACE_TUTORIAL` at (−140,360); pause-style `MENU` at (640,295) with `Group_BUTTONS` at
  (379,376) (same 206×266 button component); classic `Group_DIALOG` at (206,175) (`IDS_Pause`) +
  `Darken` backdrop. Textures: `EXTERIOR_PIN`, `PIN_RING`, `PIN_TEE`, `BACKOUT_ARROW_01..03`,
  `CIRCLEQUAD_21`, `PROGRESS_RING`, `TOP_GEAR_ICON`, etc.
- `075_showroom_homespace`: duplicate/showroom version (same overlay family, seen in prior report).
- `200_world_tour` (1,210 lines): `Layer_UI` with `TOP_PIXEL_PATCH` 1280×100; `POSTER` at (640,360)
  → `Group_POSTER` at (685,350) with `PostRace` at (1027,226), `INFO_PANEL` at (1027,227);
  `EVENT_DESCRIPTION` at (640,360) with `Group` stored at (1280,447) (slide-in); `PANELS` at
  (640,360) → `Group` at (0,360); `CAREER_BAR` stored at (1280,653) (slide-in; rest x≈0?) alpha 0;
  `SPLASH_MENU` stored at (107,180) alpha 0; `TITLE` at (643,360) → `TITLE_GRADIENT` 18×722 at
  (116,−2..134,720); `LOADING` overlay at (640,360); `Layer_MAP` → `MAP` at (640,360) with `Map`
  at (−1202,360) 15×15 and `Pin_Detail`/`V-group`; textures `WT-4X3-*`, `WT-6X8-*`
  (poster tiles), `EVENTBKGD1.TGA`, `PANEL_GRADIENT.TGA`, `L_TRK_ROADAMERICA.TGA`.
- `100_p_pre_backgroundmain` (110 lines), `120_p_pre_splash`, `801_c_profile_main` (752 lines),
  `704_kinect_main_menu` (76 lines): splash/main-menu backdrop and Kinect menu variants (not
  dissected further; see `layouts/`).
- `909_level_progress`, `203_season_status`, `202_world_tour_start`, `246_d_series_standings`,
  `207_season_list_dialog`, `208_season_end`: career wrappers around the same blade template.

---

## 8. Tuning screen — `540_i_tun_change_setup` (941 lines, 1,505 FBF records, VERIFIED)

Modern blade template: `Group_HEADER` at (0,0) with `TEXT_SCREEN_TITLE` at **(83,66)**, `d bold`
**50 px**, rotated +90°, bind `screentitles:IDS_TuneCar`, `BACK_BAR` 117×722 (x 0..117), `BAR_V`
3×722 at x 49..51, red bars 2×110, hairlines; `TITLE` at (642,360) with 18×722 strip x 116..134;
`Group_FOOTER` at (640,363): rule 1091×1 at TL y **413**, `HELP_BUTTON_BAR` at (1194,739),
`MESSAGE_BUTTON` at (179,673) with 20×12 icon box [119,667..139,679] + 32×32 icon box [113,657..145,689];
`Group_BODY` stored at TL (1278,168) (x-shifted slide keyframe) with:
`LINE_H3` **1165×1** at rule y **218** (rest box 106..1271 if x=0, INFERRED), `LINE_H2` 388×1,
`LINE_V2` 1×527 (vertical divider; raw box x=1328, y −45..481 → rest x≈688?), 1×34 ticks.

- **Tabs `TAB_CONTROL`** (VERIFIED on-screen coords, not shifted): tab strip group at TL (666,86);
  `BG_CTR` **240×34** box [546,19..786,53] with 240×1 `LINE_CTR` at y 36; three tab slots
  `TAB_PREV` x **506**, `TAB_CURRENT` x **666**, `TAB_NEXT` x **826** (50 px inside bg edges);
  LB/RB hints 13 px `a_swiss_721_bold_condensed bold` at TL (172,70) and (1158,70);
  `Arrow_TAB` sprites at x **140** and **1191** (y 69/70); labels 13 px condensed bold.
- **Category lists** `TUNING_MENU` stored at TL (1280,168) (abs BSG (640,192), i.e. +640 x
  slide-in; INFERRED rest x=0 → subtract 640 px from the TL values below, or keep **relative**
  coordinates which are independent of the offset). 8 lists:
  `LIST_TIRES` [50], `LIST_GEARING` [97], `LIST_ALIGNMENT` [269], `LIST_ROLLBARS` [407],
  `LIST_SPRINGS` [453], `LIST_DAMPING` [544], `LIST_AERO` [633], `LIST_BRAKING` [680],
  `LIST_DIFFERENTIAL` [740]. Each list is a vertical stack of slider rows; **row pitch 34 px**
  (rel y 0, −34, −68, −102, …; first row text baseline at TL y 185 in stored coords, i.e. row
  height 34, slider centre 17 px below row top).
  - Slider row component (relative to row origin): `Text_Label` rel **(287, −17)**, 11 px
    `b_swiss_721_medium medium` (90 labels of 11 px in the scene); `Text_Setting` rel **(726, −17)**,
    15 px `d_swiss_721_roman_condensed roman`, alignment right (35 occurrences); slider track
    geometry: `Slider_History` rel (488,−17) with `BAR_HISTORY` quad 100×100 centred at rel (488−172=316?)
    raw: BAR_HISTORY rel (−172,0) from group → centre rel 316? and `TUNING_SLIDER` rel (488,−17) with
    `BAR_PROGRESS` quad 100×100; `Slider_Fill` group rel (316,−17) with `Pointer` quad **3×10**
    (rel −50,0 → left end of track) and `FILL` 100×10 quads (`Progress_Bar_Mask_Gradient`,
    `Slider_Fill` 100×10); `SELECTION_BAR` group rel **(−136, 0)** with
    `SELECTION_BAR_GRADIENT` quad **372×31** centred rel (50,0) → box rel [−322..+50]×[−15.5..+15.5],
    plus two **425×2** bars `BAR`/`BAR2` centred rel (50,50) → box rel [−348..+77] at y rel +50;
    selection bar z-order above.
  - Caption rows: `CAP_UPPER`/`CAP_LOWER`/`CAP_2..5` at stored TL x 1582 / 1768 (two columns),
    y 147, 279, 411 for 3-row categories (i.e. two columns of slider rows: left column x 1582,
    right column x 1768 in stored coords → 942 / 1128 if shifted by −640): upper caption
    `Text_Label` bind `Tuning:IDS_*` 11 px `b_swiss_721_medium`; lower caption has low/high
    endpoint words (`Tuning:IDS_Low`/`IDS_High`/`IDS_Soft`/`IDS_Stiff`/`IDS_Psi`) at stored
    x 1596 and 1940, unit at x 1970. `Top_Bar` per list: `LINE_H1` **727×1** at stored box
    [967..1694] y 218, `LINE_V1` 1×44 at x 1330.
  - Row counts per list (item groups): TIRES 2 sliders (front/rear tire pressure, binds
    `Tuning:IDS_Tire_Pressure`); GEARING ~8; ALIGNMENT ~?; etc. (row counts from node spans
    98–260 etc. — exact per-row bindings not all enumerated).
  - `TUNING_HELP` at stored TL (892,168) alpha 0: `Part` illustration quad **253×161** box
    [590,493..842,655], `TransGraph` at (448,423) (`C_TUN_GRID2` at (1049,546)), description texts.
- Textures: `SELECTION_BAR_GRADIENT.TGA`, `LIST_ARROW_GRADIENT.TGA`, `MENU_BUTTON_MASK.TGA`,
  `TITLE_GRADIENT.TGA`, `L_TUN_ALIGNMENT_CASTER.TGA`, `ICON_HOME_HELPBAR.TGA`, `ICON_MESSAGE.TGA`,
  `A_BUTTON_F3/BACK_BUTTON_F3/LTRIGGER_F3.TGA`, `M_LOB_MIC_FULL.TGA`.

---

## 9. Colours drawn from FBF material records across scenes (VERIFIED)

Material records are 26 floats; bytes 0–11 = RGB, 12–15 = A (see §1.1). Sample:

| Source scene | Material | RGB(A) | Hex / note |
| --- | --- | --- | --- |
| 947_hud | `Material_CURTIAN` | 0.098,0.098,0.098,1.0 | `#191919` full-screen wipe |
| 947_hud | `Material2519/5048` | 0.933,0.714,0.063,1.0 | `#EEB610` amber |
| 947_hud | `Material3669` | 0.690,0.012,0.008,1.0 | `#B00302` red |
| 947_hud | `Material5102` | 0.251,0.251,0.251,1.0 | `#404040` grey bar |
| 947_hud | `Material1450/432/105` | 1,1,1,0.4 | white 40% |
| 947_hud | `_1___Default` | 0,0,0,0.5 | black 50% |
| any | `Material1458`, most `MaterialNNNN` | 1,1,1,1 | white tinted textured quads |
| any | `Material_Car_Logo`, `Material_Drivetrain` etc. | white/black overlays (see FBF kind 5 records) | |

Common textures used by front-end: `TITLE_GRADIENT.TGA` (18×722 vertical strip, alpha 0.70),
`SELECTION_BAR_GRADIENT.TGA` (372×31), `LINE_FADE_MASK.TGA`, `MENU_GRADIENT.TGA`,
`MENU_BUTTON_MASK.TGA` (256×64), `CLASS_GRADIENT.TGA` + `CLASS_A.TGA` (125×49 badge),
`CAR_SELECT_VIGNETTE.TGA`, `HORIZONTAL_NAV_BACK.TGA`, `MANUFACTURER_SELECT_BG.TGA`,
`RETICLE_GRADIENT.TGA`, `PURCHASED_BANNER.TGA`, `CAR_THUMBNAILS.TGA`, `L_MAN_*_LOGO.TGA`,
`DRIVETRAIN_*_TGA`, `A_COL_DLC/GARAGE/STAR.TGA`, `ICON_CAR_LVL0.TGA`, `OPT_CONTROLLER_TUTORIAL.TGA`.

---

## 10. GT4 (Gran Turismo 4) — local formats and what was reached

Time-boxed check of local projects that already read `GT4.VOL`:

- **Format reader on this machine (VERIFIED)**: `frankenrace/tools/carmodels/gt4_iso.py` implements
  ISO9660 root scan → `find_gt4_vol_offset` → `Gt4Volume` (RoFS 3.1 encrypted/XOR TOC pages,
  zlib page inflate, records with `path/stored/size/offset`), PS2Zip inflate (`ps2zip_inflate`,
  magic `PS2ZIP` + zlib raw stream), SpecDB tables (`GTDB/GTID/GTST`). Using it read-only on
  `../frankenrace/reference/gt4.iso` (disc `SCUS_973.28`),
  `GT4.VOL` starts at ISO byte **0x0CECB800**; VOL has **18,561 records (209 directories)**.
- **Exact UI asset entries found in the GT4 VOL table (VERIFIED offsets)**:

| VOL path | Kind/size | VOL offset | ISO byte offset |
| --- | --- | --- | --- |
| `race_display/gt4/US/display.gpb` | compressed, stored 67,109 B → 267,168 B; unpacked magic `gpb2` | 0x33200800 | **0x400CC000** |
| `race_display/gt4/GB/display.gpb` | compressed 67,115 → 267,168 | 0x3319D800 | 0x40069000 |
| `projects/gtmode/US/GarageRoot.gpb` | compressed 86,529 → 616,448 | 0x34D5800 | 0x103A1000 |
| `projects/gtmode/US/SettingPopup.gpb` | compressed 4,087 → 59,072 | 0x4A48800 | 0x11914000 |
| `projects/arcade/US/GarageRoot.gpb` | compressed 86,529 → 616,448 | 0x262E000 | 0x0F4F9800 |
| `projects/arcade/US/SettingPopup.gpb` | compressed 5,655 → 75,104 | 0x270B800 | 0x0F5D7000 |
| `../online/US/SettingPopup.gpb` | compressed 2,822 → 50,288 | 0x5263800 | 0x1212F000 |

  (Other `projects/gtmode/US/*.gpb`: 149 entries including `BuyCarDialog.gpb`, `BuyCarRoot.gpb`,
  `CarViewRoot.gpb`, `DealerRoot.gpb`, `ManufacturerRoot`-family, etc.; `projects/arcade/US`: 139
  entries.)
- **Menu/widget script and font assets in the GT4 VOL (paths VERIFIED; contents not decoded in
  this slice)**: `script/Prototypes.mwidget`; `script/primitive/{BlurFace,Box,Button,CarFace,CarWindow,ColorBar,ColorFace,ColorWindow,Composite,...}.mwidget`;
  `script/MenuClassDefine.adc`; `menu/pause.strb`, `menu/result.strb`, `menu/pause1..3.pmb`,
  `menu/replay_panel1/2.pmb`; fonts `font/menu.fnt`, `font/race.fnt`, `font/europe.kf`,
  `font/jis2uni.dat`, `font/cn_menu.kf`, `font/cn_race.kf`, `font/kr_system.fnt`, etc.
  `GT4.VOL` top-level folders: advertise, bgm, cameras, car, character, config, crs, description,
  dnas, eyetoy, fep, font, icon, menu, music, narration, photo, piece, pit, printer, projects,
  race, race_display, replay, rtext, script, sound, specdb, text, tire, usedcar, wheel, wing.
- **Local notes describing GT4 UI (VERIFIED that the notes exist and say this; not re-read from
  the game bytes in this slice)**:
  - `../frankenrace/specs/ui-reference-games.md` §1 (lines 7–14,
    64–67): GT4 in-race HUD = bottom-right 210° swept circular tachometer with calibrated
    major/minor ticks, crimson redline arc, needle, central digital gear (`1–6, R, N`) and
    tabular speed (`km/h`); flanking vertical throttle/brake bars; frameless top corners with
    POS/LAP plates (top-left) and CURRENT/BEST/GAP timing (top-right). Dealership: top-of-viewport
    banner (marque/origin, model, inline `Power | Weight | Drivetrain | Transmission` strip) over
    a high-density tabular car browser (`Country / Series | Year | Model`) with active-row cursor.
    Palette: stark whites, slate blacks, gunmetal neutrals; solid `#FFB000` amber selection bar
    with `#0B0C0E` text; alternating row stripes `#0E1013` / `#13161B`; brushed-steel dropdowns
    with copper-amber triangle arrows; ticked slider tracks. Decoded texture families reported
    there: `race_display/gt4/US/display.gpb` 72 textures (dial rings `0..4..9..16 ×1000 RPM`,
    segmented amber/redline arcs, curved pedal meters, ABS/TCS/oil stencil icons, 4-corner chassis
    load diagram), `GarageRoot.gpb` 21 textures, `SettingPopup.gpb` 24 textures.
  - `../frankenrace/specs/tachometer-comparison.md` (line 12):
    GT4 `display.gpb` = 271 `Tex1` textures incl. open-bottom radial tach rings, twin-pod brushed
    aluminum bezel, ABS/TCS/ASM stencil lamps, glowing red/blue LEDs, curved segmented arcs.
  - `../scratch/decomp/scus-97328/ref/gt4-staticrecomp/docs/MENUS-AND-WHEEL.md`
    (slice 151): retail GT4 menus are **Adhoc bytecode version 5** project/widget files + scripts
    inside `GT4.VOL`; no documented retail menu mod; `gt4-decomp/src/ui/` has C++ class reconstructions
    (`MWidgetReader`, `MRectangleReader`, `MTextFace`, `Ipic`, `IpicArchive`, `MColorReader`,
    `MWidgetReader`, `mWidget` etc.) — i.e. the widget file readers exist in the decomp tree at
    `../scratch/decomp/scus-97328/ref/gt4-decomp/` if numeric menu
    coordinates are needed later.
  - `../scratch/decomp/scus-97328/ref/gt4-staticrecomp/native/hw_gs/hud/`
    has a native `hw_hud` subsystem (`hw_hud_system.cpp`, `hw_hud_layer.cpp`) — HUD geometry
    reconstruction path, not parsed here.
- **GT4 gap**: no numeric GT4 pixel layout, font size, or animation duration was decoded from
  GT4 bytes in this 25-minute slice. `display.gpb` is a `gpb2` container (packed 2D texture pack);
  the layout lives in `*.mwidget`/`.adc` Adhoc scripts and `.pmb` menu projects, which are not
  yet decoded by any local tool found. The only GT4 measurements available now are the descriptive
  ones quoted from the local Frankenrace specs above (secondary sources — mark as **local spec,
  not raw-byte verified**).

---

## 11. Gaps and warnings

- **No images viewed** in this slice (no image-capable read used), so no visual comparison of
  FM4/GT4 screens against 2-5 Racer was performed; all coordinates above are from scene-graph
  bytes. Texture pixel contents (colours inside `.xds`/`.gpb`) were not sampled except material
  RGBA floats in FBF.
- **Animation durations/timelines** were not decoded (BGF animation block unparsed; Lua behaviours
  in `uizip_dec/behaviors` not examined). Only `alpha=0` hidden states, hover-progress `FILL`
  heights (0 at rest), and slide-in start translations in BSG were observed. Do not attribute
  timings to FM4 from this report.
- **Slide-in offsets**: several groups store keyframe-0 coordinates off-canvas (`x=1280`, `638`,
  `640`, `2443`, `−525`, `879`, `1803` etc.). Where rest positions were computed they are marked
  INFERRED. The relative offsets inside those groups and all text sizes are VERIFIED.
- **Right-aligned text at rel x=1069** in the 910/911/920 blade screens is inconsistent with the
  1280 canvas under a naive transform; treat its absolute x as unverified.
- **Per-tier row contents** of `540_i_tun_change_setup` (which bindings sit on which row) were
  only sampled (`IDS_Tire_Pressure`, `IDS_Springs_LC`, `IDS_Ride_Height`, `IDS_Low/High/Soft/Stiff`);
  the 35 `Text_Setting` values and all 90 labels are in `layouts/540_i_tun_change_setup.txt`.
- **Disc 2** was not re-scanned for UI archives in this slice.
- **GT4 numeric layout** not decoded (formats identified, offsets given).

---

## 12. Decisions for 2-5 Racer (normalised to 1280×720 top-left)

1. **Corner-first race HUD, not a bottom bar**: keep the four corners as the fixed anchors
   (FM4 947: position block top-left at (69,45) with 76 px numeral, 40 px slash, 50 px denominator
   and a 12 px label above at (229,48); gate/lap counter top-right ending at x=1200 with the same
   76/40/50 px cascade). On 2-5 Racer's race HUD put `P 1/3` top-left at (64,44) with the position
   numeral at 72–76 px and gate `n/9` right-aligned at x=1216,y=44, both in one condensed bold
   face. Hide the 12 px labels if they read as microtext; FM4 uses them only as whisper captions.
2. **Instrument cluster bottom-right, one dominant dial/pod**: anchor the cluster's bottom-right
   pivot at (1126,592) (FM4 analog tach centre) with outer box ~100–110 px radius, or the digital
   pod from x=913 to 1182 (269 px wide) at y=635; gear numeral 44–48 px at (1124,575) or (1018,641),
   speed 19–23 px beside/below it, unit 8–10 px, 16×16 assist/shift lamps stacked at
   (1028,564)/(1038,544)/(1050,524). In 2-5 Racer put speed as the big element (44–48 px) since
   speed+gear are the only data — e.g. speed 48 px right-aligned at x=1232,y=648, gear 44 px at
   x=1020,y=648, a 185×10 segmented RPM bar above them (FM4 `Grid_Fill_BG` 185×5 with 2×5 ticks +
   25×5 redline at the right end), and keep the pack inside x≥960, y 560..700.
3. **Countdown at exact screen centre, 100 px, one weight**: FM4 `Text_3/2/1/GO` sits at TL
   (645,339) (centre 640,360 minus ~21 px descender centre) in `d bold` 100 px; "PAUSED" 28 px
   condensed bold at (643,291). Use a single 96–100 px condensed bold numeral centred at
   (640,340) with a 24–28 px caption 48 px above; no boxes, no outlines beyond one shadow.
4. **Standings/relative list as a right-edge 16 px table**: FM4 rows at x=1130..1210, row y
   140/171/191/212/233 (~20–21 px pitch) with 14 px labels and 16 px bold right-aligned values;
   the 34 px row pitch is used by the full-page lists (post-race/standing list). For 2-5 Racer's
   3-car race, use 3 rows at 34 px pitch, y=180/214/248, right-aligned at x=1216, values 22 px
   condensed bold, place numerals 18 px; reserve 24×24 glyph column at x≈1088.
5. **Minimap bottom-left at 94×150 or larger, not a tiny square**: FM4's minimap plane is a
   portrait 94×150 quad box [225,578..319,728], i.e. bottom-left, above the bottom edge.
   Give 2-5 Racer's city/GPS map a bottom-left box at (40,500)-(300,696) (260×196) or similarly
   substantial, with the next-turn arrow as a 34×34 badge above it.
6. **Gate/next-turn prompt in a bottom sheet only when needed**: FM4 uses a 1280×211 bottom
   sheet at y=528..739 at 80% black with a 1 px top rule at y=638, title 24 px at (72,611), body
   12 px at (244,611), 32×32 button glyph. For distance-to-gate + next-turn, use a 1280×88 strip
   at y=618..706 (not 211 px tall), 80% black, 1 px rule on top, arrow 40×40 at x=64, "TURN
   RIGHT · 120 m" in 24 px condensed bold at x=120, gate count right-aligned at x=1216 24 px.
7. **Use FM4's exact three-rule + 5 px bar chrome everywhere a panel header is needed**:
   470×1 hairlines sandwiching a 470×5 bar at y=225 with title 30 px `d bold` at (206,176) and a
   full-width 1280×1 rule at y=175, 1×31 divider at x=156 and 2×110 red accent bar at x=155.
   Reproduce at 1280×720 with title 28–30 px at (56,44) or (206,176) for modal dialogs only; menus
   use the left vertical title strip instead (below).
8. **Give non-race menus FM4's modern left title strip**: a 117 px-wide dark strip (x=0..117,
   alpha 0.80) with a 3 px bar at x=49..51 and the screen title rotated +90° at (83,66), 50 px
   bold; content area starts at x≥156. This single device unifies settings, tuning, results,
   starting grid, buy-car (use for garage/dealer/customize/results); it costs 8.4% width and
   immediately looks like a shipped console menu rather than floating cards.
9. **Bottom car/part carousel = 220 px pitch, 220×123 cards, 220×2 focus brackets**: FM4 108
   centre slot at (555,487..775,610), slots every 220 px, 1280×135 bottom bar at y=531..666,
   660×123 70% edge masks, 18×124 gradient strips at alpha 0.50, 90×90 lock badge, 30×30 status
   icons at top-right of card. Reuse this exact geometry for garage and dealer car strips and
   keep it identical (pitch 220, card 220×123) across all carousels.
10. **Stat bars at 48 px pitch with 170×10 fill over 155×10 track + 157×12 frame**: FM4 buy-car
    stats at x=1012 (name 9 px, value 15 px condensed bold, bar box x 960..1130, rule 189×1,
    48 px pitch starting y=243). In 2-5 Racer make names 12–13 px (readable on a TV/monitor),
    values 18 px condensed bold, bars 240×10 with a 189–200 px rule, 44 px pitch, column at
    x=996..1236; always show the numeric value above each bar.
11. **Price/class block top-right, 286×43 price bar + 125×49 class badge**: FM4 price bar box
    [902,81..1188,125] with 29 px bold value at (1010,74), PI numeral 41 px on a 125×49 badge at
    [992,201..1117,250]. For 2-5 Racer credits in dealer/garage: value 28–30 px bold at top-right
    (right edge 1240,y=72) on a 320×44 dark bar; wins n/3 as a compact 3-pip row beneath
    (22×26 dots, 17 px pitch as in FM4 FEATS, or 3 star badges) instead of a second text block.
12. **Tuning rows: 34 px pitch, label left 13 px, value right 18 px condensed, 100×10 track with
    3×10 pointer, selection highlight 372×31 + 425×2 brackets, tabs 240×34 at x=546..786** (FM4
    540: tab slots at x 506/666/826, LB/RB hints at 172/1158, row pitch 34, slider track 100×10,
    pointer 3×10, value 15 px `d_swiss_721_roman_condensed`, label 11 px medium). For 2-5 Racer's
    workbench Tune tab use tab centre x=640 (three tabs at 460/640/820), rows 36 px pitch, label
    14 px, value 18 px, track 180×10 (FM4's 100 px track is too short for 5–6 steps), selection
    highlight 440×32, endpoint captions 11–12 px under the first row.
13. **Post-race/results uses the vertical-title blade template with a big rank numeral and a
    34 px-pitch table**: title strip x=0..117 + title rotated at (83,66) 50 px; rank label 12–18 px
    above a 80–120 px rank numeral (FM4: 92 px condensed at (882,326) in classic 710, 120 px in
    911, 70 px in 920); table rule 1067×1/5/1 at y=218, header 12 px condensed bold, rows 34 px
    pitch, cells 13 px condensed roman; accent tick marks 10×10 at panel corners (FM4 `LINES`
    ticks at 4 corners 100 px apart). For 2-5 Racer's results: title strip, rank 96 px at
    (156,120), finish time 20 px below, stat/reward rows at 36 px pitch, corner tick brackets
    around the summary panel, no cards.
14. **Dialogs use one shared modal component**: full-screen 1280×720 dimmer, dialog title 30 px
    bold at (206,176), 470 px double-hairline+5 px bar at y=225, body/label 13 px medium, two
    action buttons 206×266 with 164×164 icon, 206×1 rule at y=425 and 22 px condensed bold
    caption, pitch 262 px (FM4 708); or hockey-stick 32×32 glyph + 10 px label help bar at
    bottom-right (x≈1194..1240, y≈673). Use this for quit/confirm/sell/buy dialogs so every modal
    is identical and keyboard/gamepad hints live in the same footer line at y=413 or y=673.
15. **Material/colour tokens measured from FM4**: base near-black wipe `#191919` (0.098 linear-ish
    float triplet), amber accent `#EEB610` (0.933,0.714,0.063), red `#B00302` (0.690,0.012,0.008),
    mid-grey `#404040` (0.251), white 40% and black 50% translucent mattes, 70–80% alpha dark
    strips/bars. Adopt exactly one warm accent (amber `#EEB610`) + one alarm red (`#B00302`) on a
    `#191919` base; panels = `#191919` at 70–85% alpha (not navy cards, not neon outlines),
    hairlines = white at 40%, row stripes/panels = `#0E1013`/`#13161B` two-tone (GT4 garage
    pattern cited in local Frankenrace spec), and use typography (condensed bold display +
    medium sans labels + tabular numerals) rather than borders to separate regions.

**What NOT to copy from these donors**: FM4's Xbox-button glyphs (`A/B/X/Y/LB/RB/Back_Button_F3`,
`RTrigger_F3`, Kinect icons), Forza logos (`FOOTER_FORZALOGO_*`, `L_MAN_*` manufacturer logos),
the FM4 "DEUS_EX_MACHINA / CURTIAN" wipe plumbing, the 300+ API-filler text nodes (`IDS_*`
Forza strings), the 8 px HUD assist tags (unreadable at TV distance), the overlapping-or-offscreen
slide keyframe coordinates (a naive dump reproduces off-screen panels), GT4's real car names/logos
or `gpb2` art, and any brand-specific badge art; also do not copy FM4's inconsistent font zoo
(Helvetica/Endurance/Swiss/Garamond/Caslon mix) — keep to two families (one condensed bold
display + one medium sans) and tabular numerals.

## 13. Corrections after review

On 2026-12-21 the parent task compared the race HUD (`947_hud`) and parts of the pause and car-list screens with the
decoded layouts. The place block, gauge anchor, gear and speed sizes, countdown, minimap box and pause buttons match.
The other screens, the colours and the GT4 offsets were not re-checked. These readings override the text above:

- **The right-hand block is probably not a standings list.** `I_HUD_SCORINGBLOCK` has one 35 px line and four 16 px
  lines, each a label and a value, with no name or place fields. The four-row list with place, name and score is
  `I_HUD_MINISCOREBOARD`, top left. Decision 4 has no support as written.
- **The minimap's resting place is approximate.** Its decoded box ends at y 728, below the 720 px screen. It is
  bottom left, but the exact margin is unknown. The 260 x 196 size in decision 5 is a proposal, not a Forza value.
- **Forza makes the gear large (44 to 48 px) and the speed small (19 to 23 px).** Making speed the big figure is our
  own choice.
- **Decisions 7, 8 and 13 copy Forza's look** (sideways titles, red accent bars, corner ticks). They conflict with
  this project's brief: sideways text is slower to read, and accent bars are one of the defects being removed.

### GT4 menus are readable (corrects sections 10 and 11)

The statements above that GT4's menus are version 5 Adhoc bytecode and its layout is not decodable are wrong. `projects/gtmode/gtmode.mproject` is plain text with full coordinates, colours, fonts and image paths. See [disc-probe.md](disc-probe.md).
