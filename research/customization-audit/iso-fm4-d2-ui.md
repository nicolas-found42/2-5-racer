# Forza Motorsport 4 Disc 2 — customization UI/flow, catalog copy, livery & preview scouting

Scope: read-only scouting of `/Users/nicolas/Documents/github/carmodels/games/forza-4/raw/fm4-disc-2.iso`
(8,738,846,720 B; XDVDFS volume descriptor at `0x02090000`, partition base `0x02080000`) for the 2-5 Racer
customization audit. The ISO and retained extracts were never modified. Scratch files live under
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-fm4-d2-ui/`
(only small decoded previews and XML/string excerpts are kept; the 51 MB `media/` extraction is deleted after
writing). No code, tests, commits or git state were touched.

Prior reports read: `research/customization-v3/iso-fm4-disc2-libs.md` and `iso-fm4-disc2-parts.md`; brief:
`research/customization-audit/BRIEF.md`. Current implementation files skimmed: `csharp/src/Racer.Game/Render/CarKit*.cs`,
`csharp/src/Racer.Game/Ui/GameUi.Custom.cs`, `GameUi.Workshop.cs`, `GameUi.Bench*.cs`, `GameUi.Turntable.cs`,
`csharp/src/Racer.Core/Mods*.cs`, `csharp/src/Racer.Game/Platform/PartsSheet.cs`.

## 0. Headline

**Disc 2 is an install/DLC disc, not a customization-UI disc.** Its outer tree has no UI screen layouts, no
customization/livery editor scenes, no option catalog tables, and no preview-framing rules: those live in Disc 1's
shared `Media/` tree (`Media/UI.zip`, `Media/UI/`, `Media/db/gamedb.slt`; see prior `iso-fm4-disc2-libs.md` §1).
Disc 2 does carry a small, inspectable set of UI/presentation assets: an insert-disc splash (`background.xds` +
18 localized one-string tables), 12 content-pack cards, 4 marketplace photo cards + 4 identical thumbnail badges,
a 10-role font atlas system with 168 per-language SD scaling rules, CJK font packs and a 6.6 MB fallback TTF, and
four string-bearing DLC packages. The most transferable material for our audit is (a) **store-card copy and
card-art composition**, (b) **per-car livery projection masks** in all 188 standard DLC cars, and (c) **Autovista
pack 4's preview/framing data** — 21 cars with camera tours, 3D-anchored callout panels and 1,069 POI icons.
Most of what follows is therefore evidence about **content/UI contract and presentation patterns**, not a full
Forza customization screen teardown (which the Disc 1 scout covers).

## 1. What is (and is not) on Disc 2

Evidence: `/private/tmp/iso-scout/fm4-d2-libs/d2-tree.txt` (or direct `xdvdfs.py ls/tree` on the ISO); full
`media/` extraction (56 files, 53,779,349 B) into scratch; PIRS reader `carmodels/tools/forza_discs.py`
(`PirsPackage`, verifying STFS hash tree) over the four packages at absolute offsets
`3,625,064,448 / 4,369,448,960 / 3,045,275,648 / 5,210,243,072`.

1. Outer Disc 2 has 94 files: 4 PIRS/STFS packages under
   `content/0000000000000000/4d530910/00000002/4d5309100000000{1..4}` (package sizes 730,218,496 / 840,794,112 /
   579,788,800 / 854,151,168 B), 56 files under `media/`, and `$SystemUpdate/` + `default.xex`/`hash.manifest`/`nxeart`.
2. `media/ui/textures/` has **21 textures only**: `background.xds` (1 file), `contentpacks/*.tga` (12 files) and
   `marketplace/*.xds` (8 files). There are **no XUI/XUR layouts, no `.fx`/scene files, no livery-editor layouts,
   no option icons/descriptions** in the XDVDFS tree. All GUI screens on Disc 2 are limited to those assets plus
   the four packages' string tables.
3. `media/ui/fonts/` has 15 CJK files (`{cht,jp,kor}.{ini,tex,abc,sbm}` + `{chtb,jpb,korb}_charlist.ini`) +
   `media/ui/fonts.zip` (2,041,490 B); `media/xui/xarialuni.ttf` (6,608,540 B).
4. Each package's extra files are only audio banks (`.fsb`/`.fev`), a 3-byte `Media/N.puboffer` (`20 0d 0a`, i.e.
   whitespace), `Media/DLCZips/000N_pri_65.zip`, `Media/DLCZips/StringTables_pri_15N.zip` (709,924 B for pack 1,
   719,102 B for packs 2–4) and `Media/DLCZips/zipmount.xml` (132 B). No UI metadata exists outside these.
5. **DLC ZIPs contain only `media/cars/` and `media/wheels/` members** (prior report + central-directory check):
   packs 1/2/3 hold 63/69/56 car dirs and 63/68/44 wheel dirs, pack 4 holds 21 `*_SLOD` car dirs and 24 wheel dirs.
   No livery editor scripts/layouts, no catalog option descriptions, no UI screens are in them.

## 2. Insert-disc splash and localization contract

6. `/media/ui/textures/background.xds` (3,768,372 B, header 1280×720, format 50, decoded 1280×720 RGBA) is the
   only full-screen UI background on Disc 2. Decoded composition (scratch `decoded/background.png`): dark
   cinematic road/car imagery on the left, large diagonal black shards/panels across the frame, the red/white
   Forza Motorsport 4 logo lockup in the upper centre-right, and the small light-grey line
   `PLEASE INSERT DISC 1` at bottom-right. (Observation from decoded texture; whether the runtime redraws that
   line from the string table or leaves the English bake is inferred.)
7. `/media/stringtables/<locale>/disc2strings.str` exists in **18 locales** (`br,cht,cz,de,dev,en,es,fr,gb,hu,it,jp,ko,loc,mx,nl,pl,ru`;
   the prior libs report's count of 19 is corrected by the tree/extraction), each 106–148 B and holding **one
   string**, token `IDS_InsertDisc1`:
   - 17 files are LSB2 binary tables (`br`..`ru` minus `loc`), e.g. `en`/`dev` → `"Please Insert Disc 1"` under
     key ID `10259`, while the other 15 LSB2 locales (e.g. `gb` → `"PLEASE INSERT DISC 1"`, `de` →
     `"Bitte legen Sie Disc 1 ein"`, `jp` → `"DISC 1 を挿入してください"`, `fr` → `"VEUILLEZ INSÉRER LE DISQUE 1"`)
     use key ID `64019`.
   - `loc/disc2strings.str` (128 B) is plain UTF-16LE text: `[Strings]\r\nIDS_InsertDisc1 = "Disc2Strings:IDS_InsertDisc1"`.
   - Takeaway: even a one-string screen is keyed by token name and localized to 18 locales; key IDs differ
     between `en`/`dev` and the other locales, so lookups must be name/token based (QA hint, §7).
8. UI copy is fully separated from art: no localized text is baked into the decoded `background.xds`, card TGAs or
   marketplace thumbnails that I could see; card copy comes from string tables in §4.

## 3. Store cards, marketplace tiles and fonts

9. `/media/ui/textures/contentpacks/*.tga` contains 12 uncompressed 822×367 RGBA textures (1,206,740 B each;
   2.24:1). Grouped by alpha bounds (decoded via Pillow):
   - **8 car-pack cards** (`asiancarpack`, `europeancarpack`, `usaandbritcarpack`, `hyundaicarpack`, `racecarpack`,
     and code-named `4d53084d0ccf0030/0035/0040`) put the artwork in a lower **white strip** (`alpha bbox` x 0–822,
     y 170–363/353/348, about 193 px high) with **two overlapping hero cars** on the right/centre; the upper part
     is transparent for UI copy/title. Background is a white card shape (`RGB` white, alpha 0 outside the strip).
   - **4 track/environment cards** (`amalfi`, `fujimi`, `nurburgring`, `4d53084d0ccf0045`) fill a full-width
     photo in `alpha bbox` x 0–822, y 0–277 (no car cut-outs).
   - The decoded card sheet shows no baked titles/logos on the cars (scratch `decoded/contentpack_sheet.png`).
   - The code `4d53084d0ccf003x` names have the same `…0ccf00xx` offer-ID form seen on Disc 1 content offers
     (prior libs report lists `4D5309100CCF…` IDs), but these four TGAs do not match the four package filenames —
     an identifier/catalog drift to be aware of.
10. `/media/ui/textures/marketplace/` has 4 large `_lg.xds` (3,895,348 B each, decoded 922×654 RGBA) and 4 small
    `_sm.xds` (159,796 B each, decoded 220×124 RGBA) for `1950_2000`, `2001_2005`, `2006_2011`, `autovista`:
    - `_lg` are motion/action car photographs placed in a horizontal band (decoded bright-content bbox y 198–549
      at 922×654); no text/logo overlay baked in.
    - All four `_sm.xds` files are byte-identical (raw SHA-1 `fb9687bff580…`; decoded PNG SHA-1 `92d2099888…`): a generic 220×124 orange/red ring
      badge with a white car-on-a-road silhouette, not a per-category badge.
    - Content packs and track packs share the same 822×367 card slot, i.e. one template for car and track DLC.
11. Typography is a compact role-based system:
    - `media/ui/fonts.zip!fontmap.xml` (25,295 B, extracted; 13 ZIP entries = 12 `*_vector_aa.dt` atlases + XML)
      maps 34 font aliases onto 10 targets: text faces **A, B, D, E** (+ `Sym`/`ForzaSymbol`) and digital gauge
      faces **DG1–DG5**. Alias families include `A_Swiss_721_Bold_Condensed`, `B_Swiss_721_Medium`,
      `D_Swiss_721_Roman_Condensed`, `E_Italian_Garamond_Roman`, `A_Helvetica`, `A_Trade`, `*_Endurance`,
      `DG*_arial/lcd/moire/pf_ronda/quartz`. Minimum sizes declared: A/B 20 px, D/E/Sym 14 px, DG1–5 8 px.
    - `fontmap.xml` carries **168 `scale` rules** for Standard Definition TVs (`tv_res="SD"` across 12 languages:
      EN/RU/CZ/DE/ES/FR/HU/IT/PL/CHT/KO/JP, 14 sizes each), factors from **1.06 to 1.33** for small sizes
      12–15 px — i.e. explicit per-locale legibility compensation rather than relying on one shrink factor.
    - CJK bitmap font packs (`media/ui/fonts/{cht,jp,kor}.{tex,abc,sbm}` + `.ini` tying `euroabc`/`eaabc` to
      the same `.abc/.sbm`, e.g. `cht.ini` `baselineshift=0.06`) and `media/xui/xarialuni.ttf` provide Asian
      glyph coverage. Total Disc 2 font assets ≈ 2 MB fontmap ZIP + 10.5 MB CJK font files + 6.6 MB TTF.
12. Takeaway for our UI: Disc 2 uses small fixed type roles, symbol/gauge faces, and explicit size floors +
    locale-specific scaling, not auto-shrinking everything. Our `GameUi.Custom.cs` uses `Text.Fit(...)` with a
    minimum floor only implicitly; long localized option names/copy are the risk area (especially CJK/RU and
    narrow 16:9 windows).

## 4. Catalog/offer copy: title + one-line description

13. `StringTables_pri_152/153/154.zip!EN/ContentOffers.str` (each 958 B LSB2, identical SHA-1 `7eade2634e…`)
    holds exactly 8 strings = 4 titles + 4 one-line descriptions:
    - `2001-2005 Model Year Car Pack`, `2006-Current Model Year Car Pack`, `1950-2000 Model Year Car Pack`,
      `Autovista Car Pack`
    - `Cars exclusive to Autovista.`, `2006 through current model year cars.`, `2001 through 2005 model year cars.`,
      `1950 through 2000 model year cars.`
    - `StringTables_pri_151.zip` has **no** `ContentOffers.str` (36 members = 18 locales × Data_Car/Subtitles),
      whereas packs 2–4 have 54 members (×3 including ContentOffers). Missing/variable table in a package is a
      real-world packaging variance.
14. `StringTables_pri_151..154.zip!EN/Data_Car.str` (66,191 B, 1,006 strings) and `EN/Subtitles.str` (69,759 B,
    403 strings; 377 non-empty, 64–160 chars, mean 68.6) are byte-identical across all four packages.
    - `Data_Car.str` is car names only (e.g. `Audi R8 4.2`, `#007 Aston Lola`, `Bertone Mantide`); keyword search
      finds **no** paint/vinyl/livery/wheel/rim/spoiler/bumper/upgrade/design descriptions.
    - `Subtitles.str` is Autovista narration/subtitle copy (e.g. `"It also has a carbon fiber body."`,
      `"This is what happens when you tell Lexus engineers to stop making quiet dull saloons for people who play golf."`).
    - Disc 2 has **no option descriptions** for parts, finishes, rims or vinyls anywhere in its archives. The
      closest catalog-writing pattern on the disc is §4.13: **Title Case name + short sentence-case functional
      description ending in a period** (3–7 words: what it is + what it contains/who it suits), with localized
      text carried separately from the card art.
15. On the 2-5 Racer side, `csharp/src/Racer.Core/Mods*.cs` defines `ModOption(string Name, double Tier=1, int Rgb=-1)`
    (`Mods.cs:13`) with **no description/blurb fields**, and `GameUi.Custom.cs` displays only option name, badge,
    index, price/owned/installed status (`DrawCustom`, lines 94–158). There is no option description line on the
    customization screen today; the offer-copy pattern is a cheap polish win (add a one-line description per
    category/option or per focused option in the rail/status strip, consistent with the real generated part).

## 5. Livery projection data and editor constraints (per-car masks)

16. Although Disc 2 has no livery shape library or editor UI, all **188 standard cars** in packs 0001–0003 carry
    `media/cars/<CODE>/liverymasks/masks.xml` (1,075–1,254 B) + 5–6 `liverymasks/*.tga` in the DLC ZIPs. I decoded
    all 188 `masks.xml` files (and sample TGAs) directly from the ZIPs:
    - `masks.xml` lists six panel entries — `Front, Back, Top, Left, Right, Wing` — each with `valid`, `xorigin`,
      `yorigin`, `top`, `bottom`, `left`, `right`, `xAxis`, `yAxis`, `xScale`, `yScale`, `rotation`.
    - Validity counts across 188 cars: **Front 186 valid (2 invalid), Back 183 (5 invalid), Top/Left/Right 188
      valid, Wing 116 valid (72 invalid)**. Central-directory `wing.tga` count is 34+42+40 = **116**, exactly
      matching `Wing valid="true"` — metadata and asset existence agree here.
    - Common transforms: **Left** = `xAxis="-z" yAxis="+y" rotation="0"` on all 188; **Right** = `xAxis="-z"
      yAxis="-y" rotation="180"` on 184 (4 use rotation 0 with `xScale="-1"`, `yAxis="+y"`), i.e. right side is
      normally the mirrored/rotated Left panel; **Top** = `-z`/`+x`, rotation 0 on all 188; **Front** mostly
      `-x`/`+y` rot 0 (181) with 2 invalid, 2 rot 90, 1 rot 270, 2 `xScale="-1"`; **Back** mostly `+x`/`+y` rot 0
      (180), 5 invalid, 3 rot 90; **Wing** is heterogeneous (97 rot 90, 8 rot 180, 6 rot 0, 5 rot -90, 1 invalid/
      mixed axes) — wing needs per-car axis/orientation, not a fixed convention.
    - Example `NIS_SilviaSpecR_00/liverymasks/masks.xml`: Front origin (46.5,258), region x −114..207, y 212..304;
      Back origin (361,263), x 232..490 y 204..322; Top origin (52,−144.5), x −387..491 y −315..26; Left/Right
      ~840 px wide × ~226 px high; Wing origin (340.5,−146), x 316..365 y −259..−33, rot 90. Panel regions vary
      per car (e.g. Top width median 868.5 px, range 664–1023; height median 339.5, range 266–721).
    - Mask textures are **1024×1024 RGBA TGAs** (decoded samples, e.g. `NIS_SilviaSpecR_00/liverymasks/left.tga
      89,486 B` and `wing.tga 90,000 B`). For the Silvia left mask, RGB is non-zero on 134,460 pixels (bbox
      x164..994, y829..991) while alpha is non-zero on 92,300 pixels; wing RGB 11,350 vs alpha 8,646 (bbox
      x828..878, y545..772). RGB and alpha therefore carry different silhouette support (exact runtime use of
      RGB vs alpha is inferred — likely mask plus alpha/feather or cut-out channel).
17. Implication for our Livery Studio (`GameUi.Bench.cs` Studio page: Panel/Tool/Colour/Across/Height/Size/Rotate/
    Flip; `Mods.Livery.cs` 17 vinyls): Forza's livery editing is **panel-projected onto per-car silhouette masks**,
    with panels explicitly disabled when a car has no valid region (e.g. 72/188 cars have no wing panel; the
    Saleen S331 has no `wing.tga` per prior parts report). Our Studio currently lets the user paint any Panel
    regardless of whether that region has usable geometry, and computes panel mappings generically. Per-car
    panel validity, correct side mirroring/rotation (Right rotated 180 vs Left), and disabling/omitting invalid
    panels (especially Wing/Spoiler when absent) are directly borrowable and testable.

## 6. Preview/framing, hotspots and 3D callouts — Autovista pack 4

Pack `0004_pri_65.zip` (2,722 members, 21 `*_SLOD` cars) is Disc 2's Autovista exploration content. It is the only
Disc 2 material that shows how Forza frames/inspects cars in motion around a hero car, and it includes explicit
customization/paint/livery/material showcase camera tours.

18. **POI / hotspot vocabulary** (`media/cars/<CODE>_SLOD/carpointsofinterest.xml`, decoded for all 21 cars):
    - 21 files total **1,069 `PointOfInterest` entries**, 42–70 per car (mean 50.9; 55 for
      `AST_One77_10_SLOD`). **121** are `Type="Space"` spatial prompts; the rest are passive/actionable
      look-at hotspots (948).
    - `IconPath` appears on 715 POIs; 354 have empty icon. Distinct icons (count across 1,069): `ShowoffFeature_Pin`
      177, `Ani_TopOpen_Pin` 74, `Ani_TopClose_Pin` 74, `Active_Pin` 45, `GetInCar_Pin` 44, `MagnifyIn_Pin` 32,
      `Ani_LeftOpen_Pin` 30, `Ani_LeftClose_Pin` 30, `Ani_RightOpen_Pin` 29, `Ani_RightClose_Pin` 29,
      `ShowoffCar_Pin` 23, `GetOutOfCar_Pin` 22, `GetOutRightOfCar` 22, `StartCar_Pin` 21, `StopCar_Pin` 21,
      **`PaintCar_Pin` 16**, `drive_icon_64px` 16, `Drive_Pin` 3, `Ani_BottomOpen_Pin` 2, `Ani_BottomClose_Pin` 2,
      plus one-offs (`GetInRightCar_Pin`, `ShowoffCar_Pin_AMG`, `Drive_pin`). That is a consistent semantic
      pin-icon set for interactive actions/looks, reused across 21 different cars.
    - `PaintCar` on 16 cars: `IconPath="PaintCar_Pin" IsActionable="1"`, e.g. One77 visibility at Pos
      (−0.93, 0.74, −1.528), directional Axis Yaw 254°/Pitch 54°, Apex Yaw 140°/Pitch 167°, radii
      Near/Mid/Far = 9.999994 / 10.049981 / 10.100043; its Action contains only `Audio Accept` (the paint UI
      trigger is external, so Disc 2 does not show the paint menu layout). Named showcase POIs trigger camera
      + callout scenes: `Design`, `Materials`, `Livery`, `PaintInfo`, `WheelsInfo`.
    - POIs carry `PreConditions`/`PostConditions` on game state (`InsideCar`, `HoodClosed`, `LeftDoorClosed`,
      `InAnyEngineView`, etc.) — a clean state-machine guard that hides hotspots when inapplicable (e.g., no
      engine view when hood closed). Our inspect mode could similarly show part callouts only when they exist
      (slot fitted, car has wing, etc.).
19. **3D-anchored callout labels** (`AST_One77_10_SLOD/carpointsofinterest.xml`, `LeftFrontWheel` POI):
    - Action launches `Camera Name="CamAnim_Wheel"` (with 1.5 s S-curve fade from black) and
      `UIScene Name="AST_One77_10_BRAKES_TIRES"` containing four `Panel`s:
      Origin (−1.219, 0.264, −1.956) / Yaw −79° / Scale 0.791; Origin (−2.182, 0.455, −1.197) / Yaw −105° /
      Scale 0.632; Origin (−1.138, 0.144, −0.794) / Yaw −88.5° / Roll 2.25° / Scale 1.028; Origin
      (−2.275, 0.210, −1.441) / Yaw −94.25° / Scale 0.492. Timed `Event s POI_01_ON 1.5 s / POI_01_OFF 5.5 s`,
      `POI_02_ON 1.0 / OFF 5.5`, `POI_03_ON 2.0 / OFF 5.5`, `POI_04_ON 0.0 / OFF 5.5` — labels stagger on/off in
      3D around the car while the camera performs a dedicated shot. `Design` similarly uses a `PRODUCTION` UIScene.
    - Takeaway for our `inspect`/orbit mode (`KeyV` in `GameUi.Custom.cs`): currently inspection only orbits the car
      and hides the category focus; 3D-anchored part callouts with staggered fade and a per-category close-up shot
      would make "is the part attached/fitted?" much easier to judge for both humans and rubric reviewers.
20. **Preview camera framing statistics** (decoded all 21 cars' `camanim_exterior_tour.xml` and
    `camanim_wheel.xml`; positions are car-space metres, FOV in degrees):
    - `camanim_exterior_tour.xml`: 20–44 cams per car (median 31), last cut starts at median 76.4 s, FOV
      **0.5°–65.2°, median 23.2°**; mixes wide establishing angles with very tight long-lens detail shots.
    - `camanim_wheel.xml`: 4–9 cams per car (median 5), last cut median 11.3 s, FOV **5.4°–60.0°, median 23.2°**.
      Example `AST_One77_10_SLOD/camanim_wheel.xml`: cam 1 pos (−3.355, 0.227, 1.449), Yaw 97.75°, FOV 41.7°,
      6.2 s; cam 2 pos (−1.43, 0.085, 2.43), Yaw 156.6°, FOV 27.0°, 3.2 s, manual DOF focal distance 3.45,
      focal length 2.2, max blur 4.0, exposure +0.3, motion blur 0.15.
    - Dedicated customization/paint/livery/material showcase tours exist per car and use deliberate cut mixes:
      | Car / file (in `0004_pri_65.zip`) | Cams / keys | FOV min/median/max | Cam distance min/median/max | Sum of key spans |
      |---|---|---:|---:|---:|
      | `BUG_Veyron_09_SLOD/camanim_customization.xml` | 6 / 12 | 15.4 / 32.5 / 47.4° | 1.36 / 2.08 / 8.09 m | 19.9 s |
      | `BUN_Warthog_10_SLOD/camanim_paint.xml` | 10 / 18 | 8.8 / 16.0 / 45.8° | 2.50 / 8.74 / 9.76 m | 54.5 s |
      | `SPY_C8LM85_10_SLOD/camanim_livery.xml` | 6 / 10 | 6.9 / 13.8 / 20.3° | 2.79 / 3.69 / 8.78 m | 31.2 s |
      | `DEL_DMC12_82_SLOD/camanim_materials.xml` | 8 / 14 | 3.0 / 22.4 / 23.6° | 1.94 / 3.17 / 13.68 m | 28.9 s |
      | `LAM_Reventon_08_SLOD/camanim_materials.xml` | 5 / 8 | 17.5 / 26.7 / 44.8° | 1.98 / 2.42 / 7.31 m | 33.0 s |
      | `TVR_Sagaris_05_SLOD/camanim_paintinfo.xml` | 4 / 6 | 5.3 / 28.6 / 28.6° | 1.71 / 3.65 / 12.44 m | 26.4 s |
      Examples of shots: `camanim_livery.xml` includes a high 3/4 top-down shot Pos (−1.56, 2.40, 0.39), Yaw 91.8°,
      Pitch 42.9°, FOV 13.8°, and a low front close-up Pos (0.013, 0.441, −3.084), FOV 6.89°; `camanim_materials.xml`
      opens from a high rear 3/4 (1.451, 1.707, −2.600), pitch 38.6°, FOV 22.4° and cuts closer to
      (0.992, 0.966, −1.945) then rear (1.291, 0.517, 2.600), FOV 23.6°; `PaintInfo` starts from a far
      long-lens (dist 12.44 m, FOV 5.84°) and moves to close/top views.
    - Compare with our current framing (`GameUi.Custom.cs:FocusAngle` = Front 1.04, Rear −1.04, Side .08, Top .56,
      Wheel .16; `GameUi.Turntable.cs` elevation .24, Top .61, Wheel .14, scale 510/hypot; wheel zoom =
      min(h·.24/wheel.R, p.W·.22/wheel.R); `GameUi.BenchPreview.cs` fixed 0.26 elevation/scale 480). Borrow:
      dedicated category shots with long-lens close-ups and top-down/ground-level variety, plus framing the stock
      silhouette (already done — good) and optional subtle DOF/vignette only in preview mode.
21. **Narration/timing**: 20 of the 21 SLOD cars (all except `BUN_Warthog_10_SLOD`) have `subtitles/<locale>/subtitles.xml`
    (16 locale dirs: `br,cht,cz,de,dev,es,fr,gb,hu,it,jp,ko,mx,nl,pl,ru`; e.g.
    `AST_One77_10_SLOD/subtitles/gb/subtitles.xml`) with 11–21 timed `SubtitleN Start="…"` cues (last start median
    70.3 s, range 48.2–108.0 s), paired with the 403-line `EN/Subtitles.str`. These are explanatory one-liners tied
    to camera beats (useful as a model for optional one-line "what you are looking at" captions in inspect mode,
    not as shipped copy).
22. **Material/finish variance**: DLC car archives carry `shadersettings.xml` / `colorshadersettings*.xml`
    overrides (e.g. `media/cars/DOD_StealthTurbo_96/colorshadersettings3.xml` sets body `PaintScale=0.7`,
    `SpecularAmount2=1.0`; `PAG_ZondaC12_99/colorshadersettings4.xml` sets `SpecularAmount2=5.0`,
    `SpecularAmount3=4.5`; `FER_FXX_05/colorshadersettings6.xml` 2,975 B overrides PaintColor, PaintScale 0.8,
    SpecularColor 2.0, Fresnel/Cube/Livery params; 14 `colorshadersettings*` files across packs 1–3 and 26 SLOD
    variants in pack 4). Finish/paint response is per-car tuned, not a single global preset — our audit should
    judge finish/material continuity per car/body style, and UI copy should avoid promising identical sheen across
    bodies. (Runtime effect of each parameter is inferred from names/values; exact rendering not run.)

## 7. Validation / QA hints observed on Disc 2

23. **Positive cross-check — panels vs assets:** `liverymasks/masks.xml` `Wing valid="true"` count (116) exactly
    matches `wing.tga` file count (116) across 188 standard cars. This is the kind of consistency gate worth
    automating in our code (offer a Studio panel/style only if the corresponding generated mask/mesh is non-empty;
    the current Studio exposes all panels regardless).
24. **Content vs metadata drift:** `ContentOffers.str` names four year-range/Autovista offers (2001–2005,
    2006–current, 1950–2000, Autovista), while Disc 2's actual packages are regional DLC packs + Autovista/placeholders
    (prior libs report; central directory confirms 0001–0003 are regional cars, 0004 is 21 SLOD Autovista cars).
    Similarly `contentpacks/` mixes 5 car packs with 3 track packs, and 4 code-named TGAs don't map to package names.
    Audit should compare displayed catalog copy/ids against actual packaged/available content, as prior parts
    report already found DB `Wingz` options with no matching geometry.
25. **Localization key IDs are not a stable join:** `disc2strings.str` `en`/`dev` use key ID 10259 for
    `IDS_InsertDisc1` while 15 other LSB2 locales use 64019; `loc` is a placeholder reference string. Resolve UI
    strings by token name, and include a localization smoke test that every locale resolves every visible key
    (and check casing/truncation, e.g. `PLEASE INSERT DISC 1` vs sentence case in other languages).
26. **Optional files vary:** `StringTables_pri_151.zip` lacks `ContentOffers.str` (packs 2–4 have it);
    Data_Car/Subtitles tables are duplicated identically in all four packages (~136 KB uncompressed each ×4).
    Build/dependency metadata can also under-report optional assets: `NIS_SilviaSpecR_00/last_nis_silviaspecr_00.xml`
    (2,047 B) lists `liverymasks/{back,front,left,right,top}.tga` dependencies and **not** `wing.tga`, although the
    archive contains `wing.tga` (90,000 B) and masks.xml marks Wing valid. Treat manifests as advisory and verify
    existence from the actual asset list.
27. **Build reports are provenance links only:** e.g. `cars_nis_silviaspecr_00_build_report.html` (914 B) contains
    only a BuildTracker URL (`ID=121658`) and a contentlogs share path; `versiondata.xml` records
    `ContentBuildNumber="469141.NIS_SilviaSpecR_00.RTTURNTEN14"`, `ToolsLabel=Tools_4.11.07.18.459112.inc_Main`,
    `MostRecentChangeListInLabel=459123` and tool DLL revisions. No built-in visual QA/warning channel is present
    on Disc 2 — our audit must supply its own contact-sheet/rubric evidence.
28. **Autovista POI data quality:** all 21 SLOD cars have POI/camera files; POI counts vary 42–70, `Views` vary per
    car (LeftSeatView 18, RightSeatView 18, EngineView 13, EngineViewLeft/Right 7 each, unique Turret/HeatManagement
    views), and `Visibility` radii are mostly a tight 10.0/10.05/10.10 band (34 use 1.5/1.7/3.0). Some POI names
    differ in casing/typo (`Drive_Pin` vs `drive_icon_64px`/`Drive_pin`; `GetOutRightOfCar` vs `GetOutOfCar_Pin`),
    a reminder to keep an enum/normalized icon table rather than free-text asset names.

## 8. What our screen and audit rubric should borrow

### Screen / polish borrowings

1. **One-line option description + status strip.** Add a concise, factual description for each category and focused
   option (e.g. "Box flares · bolt-on overfenders clear 245 tyres" or "Gold metallic · clear-coat base") shown near
   the selected name in `DrawCustom`; keep the price/installed/owned/locked action line separate. Follow Disc 2's
   card copy grammar: Title Case name, sentence-case 3–7 word description ending in a period; localize via string
   keys with token names, never ID joins.
2. **Single-template cards with art-only assets.** Keep option/department badges on a single layout; don't bake
   text into art; target card art at a fixed aspect (Disc 2 uses one 822×367 slot for both car and track packs) and
   leave clean copy space. Our current rail uses colored badges and 5 cards; give every category/department one
   consistent pictogram (like `ShowoffFeature_Pin`, `PaintCar_Pin`, `Active_Pin`, `MagnifyIn_Pin` semantics) and a
   distinct installed/owned/locked state mark (the small owned tick at `GameUi.Custom.cs:142–143` is a start).
3. **Curated camera presets, not one orbit angle per focus.** For each category focus use a deliberate shot pair:
   a 3/4 establishing view plus a tight long-lens detail (Forza's showreel FOVs taper to 6–15° for paint/livery/
   material inserts; top-down ~43° pitch for livery; low front/rear; wheel 3/4 low elevation). Interpolate both
   angle and elevation when changing focus (currently only angle lerps in `UpdateCustom`, `GameUi.Custom.cs:72–75`;
   elevation is discrete in `DrawShopCar`), and keep the stock-silhouette framing so parts don't rescale the car
   while browsing (already implemented in `GameUi.Turntable.cs:36–47`).
4. **Inspect mode with 3D callouts & clean label-on demand.** Use `inspect` (`KeyV`) to show a focused part close-up
   and staggered, fade-in 3D callout label(s) anchored to its fit position (like Autovista `UIScene` Panels with
   timed ON/OFF events), conditionally visible only when the part/panel exists; provide an "all parts" overview
   vs single-part focus. This also serves as the human review mode for the audit.
5. **Livery Studio panel validity & orientation.** Derive per-car panel availability from `fit.json`/mask coverage;
   hide or disable absent panels (especially Wing/Spoiler when no spoiler or no wing surface); enforce mirror
   conventions (Right panel rotated 180°/X-mirrored, Wing per-car orientation); show the projection mask/outline
   while placing shapes so users can see clipping at panel edges; keep the 1024² mask-like crispness in preview.
6. **Typography/localization floors.** Test the customization rail/status/buttons at the current small sizes
   (14–24 px) against long German/Russian and CJK labels; add a locale-aware scale floor (Forza's SD rules run
   1.06–1.33× for 12–15 px text) and keep a single bold-condensed display face vs body face hierarchy; preserve
   `Text.Fit` but never shrink below a legible floor or clip status/action text. Ensure CJK fallback glyphs render
   (Skia font fallback list / bundled CJK coverage).

### Audit rubric borrowings (image grading + automated checks)

7. **Multi-view requirement per part/option.** Grade every sampled part at minimum: front 3/4, rear 3/4, side, top
   (for hood/roof/spoiler/fender/skirt), and wheel/fit close-up (for rims/tyres/brakes/stance). Forza's own preview
   uses long-lens detail inserts and top-down livery shots because floating gaps, poke-through and symmetry errors
   are invisible at one 3/4 angle. Extend `PartsSheet.cs` (currently one angle per sheet) to produce these standard
   views/higher cell size or paired close-ups.
8. **Failure taxonomy to score explicitly (0/1 per item):** (a) floating gap (visible background/shadow between part
   and body); (b) penetration/poke-through (stock body faces visible through or cutting through overlay); (c)
   z-fighting/shimmer/occlusion seams; (d) proportion misscale (width/height/overhang vs wheels/arches/roofline);
   (e) material/seam continuity (paint follows body, trim/carbon zones deliberate, bevel/edge reads as one panel);
   (f) L/R symmetry & axle consistency; (g) clearance/contact (wheels/arches/ground/opposite body panels); (h)
   "bolted-on box" or "vanished into body" extremes; (i) livery/panel alignment & mask clipping (if applicable).
   Add explicit UI criteria: (j) displayed option name/description matches the rendered part; (k) preview frames/
   focuses the changed part and doesn't rescale the car; (l) status/price/action/prerequisite text is legible and
   correct; (m) panels/options unavailable for a car are not shown as selectable.
9. **Random sampling protocol.** Pre-register N cars stratified by body class (kei/hatch/sedan/coupe/pickup/van/
   supercar/off-roader/bike) and per slot option; render the full standard view set per cell; grade with Jev
   using the binary taxonomy above + short rationale; keep fixed-seed sampling and record car id/slot/option/body
   class in the manifest. Include negative controls: stock car and a deliberately floating part should fail the
   relevant criteria; a correctly fitted known car should pass — calibrate thresholds before scoring.
10. **Deterministic pre-gates before image grading:** assert every offered slot/option/panel produces a non-empty
    mesh or mask and has valid bounds (mirrors Forza's Wing valid ↔ wing.tga pairing); check symmetry of mirrored
    parts; bounding-box/gap checks against `fit.json` (no part below ground/wheel clearance, no part exceeds body
    mask); check no option is listed without a generator case; check every visible UI string resolves in every
    locale and fits at minimum width (mirrors §7.23–25). Fail gates block the sheet build and report per-car/per-slot.
11. **Regression thresholds:** lock baseline pass rates per criterion/body class and view; any drop in seam/gap or
    clearance scores fails; record deliberate changes as reviewed sheet diffs (contact sheet + per-cell metadata).

## 9. Actionable for 2-5 Racer audit

- **Do not treat Disc 2 as a source of Forza customization-screen layouts or option descriptions** — it has none.
  Borrow the *patterns* it does carry: card template + Title Case name + one-line sentence-case description
  (`ContentOffers.str`), explicit token-name localization + locale size floors (`fontmap.xml`, 1.06–1.33× SD
  scales), semantic pin icons (POI icons), 18-locale coverage, and art/text separation.
- **Add one-line descriptions to `Mods` options/categories** (`ModOption` currently has only Name/Tier/Rgb) and
  display the focused description in `GameUi.Custom.cs`; audit the copy against rendered geometry/materials
  (Forza's own `Wingz`/offer-name drift is the counter-example).
- **Borrow the livery projection contract:** per-car panel validity/mask for Front/Back/Top/Left/Right/Wing (188
  cars, 1024² RGBA masks; 72/188 no wing panel), disable absent panels in `GameUi.Bench` Studio, handle Right/
  Wing rotation/orientation per car, and add a livery rubric item for mask-clipped, correctly oriented decals.
- **Elevate preview framing using §6 numbers:** add category-specific camera presets (long-lens 6–15° detail
  inserts, top-down livery shot, low front/rear, low 3/4 wheel close-up; FOV/dolly mixes like the customization/
  paint/livery/material tours), interpolate elevation+angle, and implement inspect-mode 3D callout labels with
  staggered fade anchored to fitted parts (Autovista UIScene panels).
- **Upgrade `PartsSheet` / audit sheet to multi-view per cell** (3/4 front, 3/4 rear, side, top, detail close-up)
  with a fixed stock-silhouette frame, and grade with the binary/1–5 rubric failure taxonomy in §8.7–11 (floating,
  penetration, z-fight, proportion, material seam, symmetry, clearance, box/vanishing, livery alignment, copy/
  framing/status UI checks). Calibrate Jev with stock + deliberate-defect controls; require deterministic
  pre-gates (every option maps to non-empty geometry/mask, mirrored pairs symmetric, clearance bounds, all option
  panels valid, all locale strings resolve/fit) before grading.
- **Optional polish:** add a small localized "part/material note" caption line or inspect-mode one-liner (modeled
  on Autovista's timed POI captions, not its copy), using our own concise factual text about what changed and how
  it fits; ensure CJK/RU/long-string rendering and minimum text sizes.

## 10. Evidence index / scratch artifacts (all read-only)

- ISO: `/Users/nicolas/Documents/github/carmodels/games/forza-4/raw/fm4-disc-2.iso` (never modified).
- Direct XDVDFS extraction to scratch (later deleted): `media/stringtables/*/disc2strings.str` (18), `media/ui/fonts/*`
  (15), `media/ui/fonts.zip`, `media/ui/textures/background.xds`, `media/ui/textures/contentpacks/*.tga` (12),
  `media/ui/textures/marketplace/*.xds` (8), `media/xui/xarialuni.ttf`.
- Retained DLC archives (read-only): `/Users/nicolas/Documents/github/carmodels/games/forza-4/cars/disc2/Media/DLCZips/StringTables_pri_151..154.zip`
  and `0001..0004_pri_65.zip`; package paths under `content/0000000000000000/4d530910/00000002/4d5309100000000{1..4}/`.
- Scratch kept (small): `research-iso-fm4-d2-ui/decoded/` (background + card/marketplace sheets),
  `.../strings/` (EN LSB2 extracts), `.../fonts_zip/fontmap.xml`, `.../masks/` (188 masks.xml + 2 sample mask PNGs),
  `.../av/` (21 POI XMLs, 21 exterior_tour + 21 wheel XMLs, 6 customization tour XMLs, subtitle timing XMLs),
  `.../meta/` (sample Silvia/One77/attrs XMLs, build report, versiondata).
- Read-only parsers reused: `carmodels/tools/forza_discs.py` (STFS/PIRS reader), `forza_zip.py` (XMem LZX/central
  dir), `forza_names.py` (LSB2), `forza_texture.py` (XDS), `/private/tmp/iso-scout/fm4-d2-libs/scripts/xdvdfs.py`.
- Caveats / inferred items: runtime behavior of `background.xds` text overlay, livery mask RGB vs alpha channel
  roles, `PaintCar` external UI hand-off, per-car `colorshadersettings*` visual effect, and content-offer naming
  origin are inferred from static data, not runtime observation. Disc 2's shared UI screens/database views
  (layout, livery editor, catalog descriptions if any) were not claimed here because they are absent from Disc 2;
  see the Disc 1 UI scout for that material.
