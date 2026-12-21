# MC3 Remix ISO — UI/flow, option catalog & descriptions, preview framing, confirmations, QA

Research sub-agent report, slug `iso-mc3-ui`, 2026-12-20. Scope: what Midnight Club 3: DUB Edition Remix
(PS2, PAL `SLES_537.17`) on the disc says about **customization screen flow, option catalog text, preview
camera framing, confirmation/error states, visual chrome, and QA/validation**, and what a 2-5 Racer
MC3-style customization screen / image audit rubric should match.

Source ISO (read-only): `/Users/nicolas/Documents/github/frankenrace/reference/mc3.iso`. Prior reports read:
`research/customization-v3/iso-mc3-ui.md`, `iso-mc3-data.md`, `ref-mc3.md`. Extracted-once files from the prior
scout (`/private/tmp/iso-scout/mc3-ui/`: `extracted/small/fonts__mcstrings08.strtbl`,
`garage_pck_strings.txt`, `mcgarage_percar.json`, `sheet_ui.png`, `sheet_fonts.png`) were opened read-only.
New scratch under `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-mc3-ui/`
(716 KB of text only; no ISO bytes copied in this pass). **No code or ISO files were modified.**

Notation: **ISA** = `/ASSETS.DAT` member ordinal in the DAVE table (prior report convention); offsets in the
`.strtbl` are **file-relative**; **[DATA]** = parsed bytes, **[DERIVED]** = arithmetic over parsed data,
**[VIEWED]** = looked at the decoded atlas, **[INFERRED]** = inferred, **[GUESS]** = unverified guess.
MC3 brand names / car names below are quoted only as evidence of catalogue structure — do not reuse them.

---

## 1. String table structure and what was newly verified — [DATA]

`/fonts/mcstrings08.strtbl` (member #4982, ISO 0xcc936800, 2,987,382 B, extracted copy
`/private/tmp/iso-scout/mc3-ui/extracted/small/fonts__mcstrings08.strtbl`):

1. Header = 12 × u32 (`0x00–0x2f`): language count 10, nine block offsets starting `0x26682`, key count
   6,549 at `0x30`, key block `0x34–0x26682` (length-prefixed keys incl. NUL).
2. **English block at file 0x26682 (ISO 0xcc95ce82)**: `u32 count=6549`, then 6,549 entries. Each entry is
   `u32 hash` · `u16 size` · `u32 fontNameLen` + lowercase font name (**all 6,549 are `smallspace`**)
   · `u32 textLen` (includes trailing UTF-16 NUL) + UTF-16LE text · `f32 1.0` · `f32 1.0` · `u16 0`.
   `size` values: 6,148×`8`, 392×`15`, 7×`10`, 1×`13`, 1×`14`. Block ends at 0x9786e = next language block
   offset. (The prior report's parser started 2 bytes late on each entry, which is why it did not match hashes;
   my first pass repeated that mistake and was corrected by the public parser's field order.)
3. **Key→value pairing is now resolved — 6,549 / 6,549 keys match.** The hash is `hash_v1` in EdnessP's
   open-source `.strtbl` tool (`https://raw.githubusercontent.com/EdnessP/scripts/main/midnight-club/strtbl.py`,
   reimplemented there from function `002BE788` in MC3 Remix PS2 PAL; found via local carmodels evidence
   `/Users/nicolas/Documents/github/carmodels/research/evidence/midnight-club-3-remix/research/gh-grep.json`):
   on cp1252 bytes with signed chars, `h += s8(b); h = (h<<10)+h; h ^= h>>6`, then
   `h = (h<<3)+h; h ^= h>>11; h = (h<<15)+h` (32-bit wrap). It reproduces every entry hash exactly
   (`mcstrings08_pairs.json` in scratch). Key/value pairs below are therefore exact, not inferred.
4. 2,001 distinct non-empty English values among the 6,213 non-empty entries. **2,945 keys end in `_desc`**
   (2,944 non-empty): 641 front/rear body-part variant keys, 215 skirt/spoiler, 335 hood/taillight/exhaust/
   grille/etc., 231 decal/logo, 156 rims, 25 rim colour, 23 tyres, 33 riders, 29 level/option keys, etc.
   `_desc` is MC3's **display-string slot**: for cosmetic parts it holds the rendered name
   (`<Part> by <Brand>` or `<Year> <Model> Stock <Part>`), for colours it holds `Black Matte Paint`, for
   airbags `Airbags Lower from Back to Front` while the base key holds the short form `Back to Front`, and
   for performance levels it holds the full one-line explanation (`Level1_Engine_desc` → `Upgrade the very core
   of your car's power plant with performance camshafts, lighter pistons and high compression rings.`).
   The base key often holds a counter (`bumf8_bmx_uad156` → `7 of 20`, `splr32_kng_fullcarbon` → `8 of 20`).
   Separately, **39 `Help_*` keys** hold shop-, category- and picker-level explanatory/caveat copy (all 39
   mapped in `mcstrings08_pairs.json`; listed in §2.2).
5. `flash/garage.pck` (member #4290, ISO 0xd3239800) is a kind-6 PCK whose name pool (from
   `/private/tmp/iso-scout/mc3-ui/garage_pck_strings.txt` and my re-scan `garage_strings.txt`) holds the
   binding names for the garage movie; `SLES_537.17` (extracted copy `/private/tmp/iso-scout/mc3-ui/extracted/SLES_537.17`,
   my string scan `elf_strings.txt`) mirrors the engine-side key names. Full Flash bytecode tags were not
   decoded (same gap as prior report).

---

## 2. Option catalogue, naming and descriptions — [DATA] + [DERIVED]

### 2.1 Naming grammar (key → English value pairs verified via hash_v1)

MC3 never shows a bare internal id; every carousel string is a generated human phrase, stored in the
`<item>_desc` display slot while the base key holds a counter or short form:

| Pattern | Count (distinct values) | Verified key → value examples (entry file offset) |
|---|---:|---|
| `<Part> by <Brand>` | 240 values contain `" by "` | `bumf8_bmx_uad156` → `7 of 20`, `bumf8_bmx_uad156_desc` → `Front Bumper by Bomex`; `splr32_kng_fullcarbon_desc` → `Spoiler by König`; `hd7_vis_evo_desc` → `Hood by Vis Racing`; `Rear Upgrade by Apone Team Racing` 0x2668a; `MegaScoop w/Dual Carb by Holley` 0x27028 |
| `<Year> <Model> Stock <Part>` | 410 values contain `" Stock "` | `bumpf_stk_350z_desc` → `2004 Nissan 350z Stock Front Bumper`; `hd_stk_350z` → `Stock`; `bumr_stk_sky02_desc` → `2002 Nissan Skyline GT-R R34 V-spec Stock Rear Bumper`; `ext_g500_03_desc` → `2004 Mercedes Benz G500 Stock Exhaust` |
| `No <Part>` = stock/absent | 22 values start `No ` | `Stock_Engine_desc` → `No Engine Upgrade`; `Stock_Turbo_desc` → `No Turbo`; `SuperCharger1_desc` → `No Supercharger`; `JetKit1_desc` → `No Jet Kit.`; `No Spoiler`, `No Rear Upgrade`, `No Side Upgrade`, `No Wheelie Bars`, `No Louvers`, `No Badge`, `No Neon Lights` 0x70cc0, `No window Tint` 0x603d2, `No Airbags` 0x61f44, `No Flashing Neon` 0x5103e |
| Dimensions with units | 17 rims, 9 widths, 3 profiles | `12 Inch Rims` 0x44882 … `28 Inch Rims` 0x75882; `195 mm Tire Width` 0x4b47a … `355 mm Tire Width` 0x706c4; `Profile_1_desc` → `High Profile Tires`, plus `Low Profile Tires` 0x2e8a4, `Standard Profile Tires` 0x5daea |
| Ride-height phrases | 8 "Lower" + 5 airbag directions | `Lower One Inch` … `Lower Eight inches` (e.g. `Lower Two inches` 0x66204); `ab_same_desc` → `Airbags Lower at Same Time`, `ab_b2f_desc` → `Airbags Lower from Back to Front`, `ab_f2b_desc`, `ab_l2r_desc`, `ab_r2l_desc` (short base keys: `ab_b2f` → `Back to Front`) |
| Paint names | 53 values ending ` Paint` + 6 finish names | `blackmatte_desc` → `Black Matte Paint`, `blackgloss_desc` → `Black Gloss Paint`, `bluepinkpearl_desc` → `Royal Blue/Pink Pearlescent Paint`, `bluegreenpearl_desc` → `Orange/Yellow Pearlescent Paint`; finish names `Gloss` 0x6b214, `Metallic` 0x289c6, `Color Shift` 0x86e44, `Pearlescent` 0x8dc14, `Matte` 0x8a18e, `Enamel` 0x89f84 |
| Counter strings | 122 values match `n of N` | base keys: `bumf8_bmx_uad156` → `7 of 20`, `hd7_vis_evo` → `1 of 9`, `tl1_elgte_01` → `4 of 10`, `whl_rm_kng_verdict` → `Verdict`, `1 of 5`, `3 of 3`, `9 of 20` |
| Neon levels | 5 + off | `Flashing Neon Level 1` 0x34920 … `Level 5`; `No Flashing Neon` 0x5103e |

### 2.2 Shop-, category- and option-level help copy (all exact key → value pairs)

- **Shop help blurbs** — `Help_Shops` → `Enhance the look of your vehicle by upgrading the visuals, or tune it up with performance upgrades.`; `Help_Body` 0x4b610 → `Change the appearance of your vehicle here.  You have tons of options to choose from.  Items can be unlocked by winning Club Races.`; `Help_Paint` 0x76002 → `Paint and color the different parts of your vehicle.   Items can be unlocked by winning Career Races.`; `Help_Mechanical` 0x8f53e → `This is where you add parts to squeeze every last bit of power out of your vehicle.  Items can be unlocked by winning Career Races.`; `Help_Detail` 0x94196 → `Customize your plates, vinyls, and other cool stuff here.   Items can be unlocked by winning Career Races.`; `Help_Showroom` 0x4b224 → `Buy or test drive any vehicle you don't already own here.`; `Help_VehicleSelect` 0x7e948 → `Sell or rename your vehicles here. You can also create and delete versions of the same vehicle.`; `Help_Exit` → `Take your vehicle to the streets and see what it can do.`
- **All 39 `Help_*` keys are mapped**, including:
  - Paint/finish: `Help_Pearlescent` 0x8548a → `Pearlescent paints are two toned, allowing for a much sleeker appearance.`; `Help_ColorShift` → `This is where you separate yourself from the pack. Color shift is the most exotic paint job you'll find.`; `Help_PearlescentColorPicker` 0x5b7f8 → `Choose two colors. The first color is your base, the second is the highlight.`; `Help_ColorShiftColorPicker` 0x47c42 → `Choose up to five colors. You may want to start with a darker base color first, then work on the rest.`; `Help_RimColor` 0x84498 → `Pick your rim color here.`; `Help_RimInsertColor` 0x6b042 → `Pick your insert color here. Only rims with inserts allow you to change this value.`
  - Vinyl/decal pickers: `Help_VinylColor` 0x881c0 → `Choose a preset pair of colors to put on your vinyls or use the color picker to personalize it fully.`; `Help_VinylColorPicker` 0x49c16 → `Choose two colors for your vinyls. Use the transparency slider to change their transparency.`; `Help_VinylColorUnavailable` 0x605bc → `You must install a vinyl.  You can't change the color of certain vinyls.`; `Help_DecalColorUnavailable` 0x690fa → `You must install a decal before you change the color.`; `Help_DecalFontUnavailable` 0x5f95e → `You must install a custom decal before you change the font.`; `Help_NeonFlashUnavailable` 0x39448 → `You must install a neon glow before you change the flash rate`; `Help_NoMaterialOnDefault` 0x872b0 → `Carbon fiber and chrome materials are unavailable for stock and certain taillights.`
  - Chassis/performance: `Help_Hydraulics` → `Bounce up and down the street with hydraulics.`; `Help_Airbags` → `Raise and lower your car with an air suspension.`; `Help_Chasis` → `Adjusts suspension and sway bars.  Certain vehicles have air bags and hydraulics.`; `Help_SuspensionLevel` → `A stiffer suspension improves handling and control.`; `Help_SwayBars` → `Reduce body roll with stiffer anti-sway bars.`; `Help_PerformanceBrakes` → `Performance brakes will help you keep control when braking hard before a turn.`; `Help_PerformanceTires` → `Tires with more grip definitely help you take corners faster and maintain control.`; `Help_Turbo` → `Forced air induction boosts your engine's power.`; `Help_Intake` → `The easier it is for your engine to breathe, the more power you'll get.`; `Help_Headers` → `Headers help relieve exhaust back pressure and improve performance.`; `Help_ExhaustLevel` → `Upgrading your exhaust gives you more power and will sound more aggressive.`; `Help_Transmission` → `Superior clutch and gear kits will help you get through the gears much faster.`; `Help_Clutch` → `Quicker shifts mean faster acceleration.`; `Help_GearKits` → `Take advantage of your engine's power with new gear ratios in your transmission.`; `Help_Computer` → `Reprogramming your computer/jet kit is an easy way to get better performance.`; `Help_EngineUpgrade` → `Tune, balance, and polish the parts of your engine with a performance overhaul.`; `Help_NitrousLevel` → `Get the extra speed boost you need when you want it with a nitrous oxide system.`; `Help_AutoUpgrade` → `Have the mechanic upgrade your vehicle for you. Nitrous is first, if you can afford it. After that, everything is balanced.`
- **Per-level performance explanation strings** live in `<LevelN>_<Part>_desc` (e.g. `Level1_Engine_desc` → `Upgrade the very core of your car's power plant with performance camshafts, lighter pistons and high compression rings.`; `Level2_Engine_desc` → `Push your engine as far as it will go with bored out cylinders, polished ports, a lighter flywheel, and low friction bearings.`; `Level1_Brakes_desc` → `A set of performance brakes will help you stay in control when braking into corners.`; `Level1_Brakes_desc`/`Level1_brakes_b_desc` mirror for cars/bikes; `Stock_*_desc` → `Stock Brakes`, `No Engine Upgrade`, `Stock Exhaust System`, `No Turbo`, etc.). The extra branding line `Level1_desc` → `Eibach SPORTLINE is the extreme performance spring set…` shows brand-flavour copy is kept separate from functional text.
- **Cosmetic body parts** mostly carry display-name strings only (`Front Bumper by Bomex`, `2004 Nissan 350z Stock Front Bumper`); long explanatory copy is reserved for shops, performance upgrades, paint/vinyl picker behaviour and constraint messages. (So "every option has a description sentence" is **not** true; every option has a `_desc` display string, and explanatory help is category/condition-specific.)
- **Warning keys** (exact pairs): `WRN_RIMSIZE` 0x74cde → `Rim sizes may be limited by ride height or tire profile.`; `WRN_TIREPROFILE` 0x860ce → `Tire profile may be limited by rim size or ride height.`; `WRN_RIDEHEIGHT` 0x354ae → `Level 1 suspension is required to change vehicle height. It may also be limited by rim size and tire profile.`; `WRN_NEON` 0x5cafe → `Neon is not available for this vehicle.`; `WRN_INSERTS` 0x67836 → `Only rims with inserts can change color.`
- ELF-side format strings include `AutoUpgradeVerify` → `%s %d %s $%d.00?` (key value in strtbl: `Auto Upgrade Complete` / `Upgrade`), `partsFor`, `showsummary`, `NoAutoUpgradeAvailable` → `You are currently unable to upgrade any parts.` (ELF strings scan around `AutoUpgradeVerify`; pairs from `mcstrings08_pairs.json`).

### 2.3 State labels, confirmations and error copy (exact pairs)

- State labels: `ST_Installed` → `Installed`; `ST_Locked` → `Locked`; `ST_Purchased` → `Purchased`; `ST_Unavailable` → `Unavailable`; plus values `Stock` (0x26cc6), `Custom` (0x2a4b0). `CF_Unavailable` → `Unavailable`.
- Confirmation copy: `CF_Install_Part` 0x3c026 → `Do you want to install this part?`; `CF_Install_Color` 0x8589a → `Are you sure you want to do this?`; `CF_Purchase_Showroom` 0x8137a → `Purchase this vehicle?`; `CF_TestDrive` 0x5c1f4 → `Test Drive?`; `CF_ExitTopLevel` 0x808da → `Exit the Garage?`; `CF_Delete_Prof` 0x85f84 → `Do you want to delete this version?`; `CF_Use_Rider` 0x821d8 → `Do you want to use this rider?`; `CF_Save_Prof` → `Save this version?`; `CF_Name_Profile` → `Version Name`; `CF_Load_Prof` → `Load Vehicle`; `CF_Add_Color` → `Add/Delete Color`. (The Flash pool names `txtConfirmation_part/_color/_testdrive/_PurchaseShowroom/_exitToplevel` are the movie's bindings to these engine-side `CF_*` strings; the `txtConfirmation_*` keys themselves are not in `mcstrings08`.)
- Errors: `ID_Error_Installed` 0x4ac52 → `This part is already installed`; `ID_Error_Locked` 0x6fc02 → `This part is locked`; `ID_Error_VehicleLocked` 0x4e48a → `This vehicle is locked`; `ID_Error_GenericLocked` 0x967da → `This is locked`; `ID_Error_No_Money` 0x82c68 → `You do not have enough money`; `ID_Error_Duplicate` → `You already have a vehicle with that name.`; `ID_Error_Freeslot` → `Error! No free slots.`; `ID_Error_Owned` → `You already own this vehicle. You can create different versions in "Manage Vehicles"`; `ID_Error_Too_Many_Owned` → `You can only have 30 vehicles. Try freeing up a space in "Manage Vehicles" first`.
- Prompt legends: `PR_Accept` → `Accept`; `PR_Back` → `Back`; `PR_ToggleCamera` → `L3 button: Toggle Free Camera`; `PR_Zoom` → `R1 button / L1 button:  Zoom in / Zoom out`; `PR_HideMenus` → `R3 button:  Hide Menus`; `PR_ChangeMusic` → `START button: Change Music`; `PR_WhiteBox` → `Installed`; `PR_RedBox` → `Able to Install` (performance-shop tick legend, matching video observation `ref-mc3.md` §3.3B). Other keys in the table: `CF_*`, `CH_*` profile management (`CH_Sell_Prof` → `Sell Vehicle`, `CH_Dupe_Prof` → `Duplicate Vehicle`, `CH_Rename_Prof` → `Rename Vehicle`, `CH_Delete_Prof` → `Delete this Version`), and `namesLevel1..5` / `TopLevelNames` / `PickABrand` in the garage/ELF pools.

---

## 3. Preview cameras and framing — [DATA] + [DERIVED]

Shared constants (`tune/garage/garage.garageshared` ISA #10409, ISO 0xd2f8d3a0, read in prior report):
`CameraFOV 40.000000` (vertical assumed), `CameraTransitionTime 0.300000` s, ambient 0.13, key intensity
998.87. Per-car cameras: 95 files `/tune/garage/vp_*.mcgarage` (ISA #10410–#10505); I re-checked the parsed
dump `/private/tmp/iso-scout/mc3-ui/mcgarage_percar.json` (**n = 95 cars, 21 Look/Camera category pairs**):
93 files have all 42 keys; **`vp_g55_amg_03` and `vp_impalass_cop_s_96` have 41 keys, missing `LookFrontBumper`**;
the world-space fallback `tune/ui/en/mcgarage.mcgarage` (ISA #14401, ISO 0xfd2c8000) carries 13 categories
including `CarOverview`. (Camera files count 95 vs 94 model carriers vs 84 customdata records = a real data-
completeness mismatch to mirror in QA; prior report §6.)

**Framing geometry derived from all 95 per-car files** (`mcgarage_percar.json`; azimuth 0° = camera in front
of look along +Z, ±180° = behind, negative = camera on −X side; elevation = vertical angle above horizontal;
`filmH` = implied visible height at the look point for a 40° vertical FOV = 0.728 × distance):

| Category | n | mean elev° | mean azimuth° | mean dist m | filmH@40° | What MC3 frames |
|---|---:|---:|---:|---:|---:|---|
| FrontBumper | 93 | 4.8 | +0.9 (front, ±30) | 3.25 | 2.36 m | low straight-on nose |
| RearBumper | 95 | 7.1 | −139.6 (mostly straight rear ±20) | 3.05 | 2.22 m | low near-straight rear |
| Hood | 95 | 22.4 | −26.3 (front-right high) | 3.21 | 2.33 m | high front 3/4 over bonnet |
| Spoiler | 95 | 15.0 | ±150–109 (rear 3/4 above) | 3.10 | 2.26 m | rear quarter above deck |
| SidePanel | 95 | 10.2 | +106 (side/rear 3/4) | 3.47 | 2.53 m | side 3/4 from slightly behind |
| MiddlePanel | 95 | 10.6 | +93.5 (pure side) | 2.51 | 1.83 m | side door close |
| DoorDecals | 95 | 8.4 | +76 | 2.56 | 1.86 m | side-3/4 forward |
| FrontWheels | 95 | 4.1 | +85.5 (side, ±front bias) | 2.13 | 1.55 m | tight wheel close-up |
| Tires | 95 | 4.7 | +96.9 | 2.09 | 1.52 m | rear wheel close-up |
| AllWheels | 95 | 9.7 | +100 | 4.54 | 3.30 m | full side both axles |
| Exhaust | 95 | 5.9 | −48 mean, median −153 | 2.76 | 2.01 m | low rear, slight offset |
| TailLights | 95 | 8.2 | +129 mean, median +160 | 2.04 | 1.48 m | low rear quarter close-up |
| LicensePlate | 95 | 7.6 | −146 mean, median −177 | 1.84 | 1.34 m | rear plate close-up |
| RearBadges | 95 | 9.5 | −96.6 mean, median −174 | 1.71 | 1.24 m | rear badge close-up |
| SideBadges | 95 | 9.8 | +97.6 | 1.78 | 1.30 m | fender badge close-up |
| SideExhaust | 95 | 6.9 | +108.7 | 3.03 | 2.21 m | low side |
| FrontWindow | 95 | 21.4 | −7.0 (front-high) | 2.70 | 1.96 m | windscreen high |
| RearWindow | 95 | 19.7 | +58.8 mean, median +166.9 | 2.64 | 1.92 m | rear glass high |
| Vinyl | 95 | 20.7 | −165 mean, median −178 | 5.18 | 3.77 m | high rear 3/4 whole-car livery |
| WheelieBar | 95 | 22.2 | +149 | 3.68 | 2.68 m | rear-right above |
| RearPanel | 95 | 9.5 | +105 | 2.25 | 1.64 m | rear quarter |

- Side-family cameras are on the −X side in 95/95 files (FrontWheels, Tires, AllWheels, SidePanel,
  MiddlePanel, DoorDecals, SideBadges, RearPanel). [DERIVED]
- **Per-car adaptation**: camera-to-look distance varies 13–28% CV across cars for most categories, but
  **Vinyl is nearly constant (4.85–5.21 m, CV 2.1%)** — a fixed high rear-3/4 whole-livery framing regardless
  of body size. Front/rear camera distance scales with the car's own nose/tail: for FrontBumper the median
  distance / |look Z| ratio is 1.53 (range 0.78–5.95 across body types, e.g. 1.64 m on `vp_corvette_68`,
  5.15 m on `vp_d_fx45_05`). [DERIVED]
- **Framing implications for an audit**: with 40° FOV the film height at the focus point is ~1.2–1.6 m for
  wheel/plate/badge/taillight close-ups (wheel ~0.65 m diameter ⇒ ~42% of frame height), ~1.9–2.4 m for
  bumper/side/hood/windows (car height ~1.3 m fills 55–70% height), and ~3.3–3.8 m for full-side/vinyl
  views. Elevation is deliberately **low (4–10°) for bumpers/sides/wheels/exhaust/plate**, **15° for spoiler**,
  and **high (20–22°) for hood/windows/vinyl**. [DERIVED values; visual read in `ref-mc3.md` §5.2 matches.]

---

## 4. Flow, confirmations, states and interaction — [DATA] + [VIEWED]

- **Hierarchy**: MC3 uses five breadcrumb arrays `namesLevel1..5` in the garage pool and ELF keys
  `namesLevel1..5`, `UpgradeTypesNames/Status`, `PickABrand` — shop → group → category → option → confirm
  (prior report §2.2/§2.4). The hub (`mainMenu`) toggles `customizeRide` / manage-vehicles; `Garage`,
  `Shops`, `Showroom`, `Visual_Shop`, `Paint_Shop`, `Mechanichal_Shop`, `Detail_Shop` are the shop keys.
- **Confirmation copy in the English string table** (exact key → value; file offsets):
  `CF_Install_Part` 0x3c026 → `Do you want to install this part?`; `CF_Install_Color` 0x8589a →
  `Are you sure you want to do this?`; `CF_Purchase_Showroom` 0x8137a → `Purchase this vehicle?`;
  `CF_TestDrive` 0x5c1f4 → `Test Drive?`; `CF_ExitTopLevel` 0x808da → `Exit the Garage?`;
  `CF_Delete_Prof` 0x85f84 → `Do you want to delete this version?`; `CF_Use_Rider` 0x821d8 →
  `Do you want to use this rider?`; `CF_Save_Prof` → `Save this version?`. Generic warnings in the table:
  `Any unsaved changes will be lost, are you sure?` 0x89bc2; `Warning! Existing data in this save file will be overwritten. Do you wish to continue?`
  - Flash bindings: `txtYes`, `txtNo`, `txtOK`, `txtUpgrade`, `txtConfirmation_part/_color/_testdrive/
    _PurchaseShowroom/_exitToplevel`, `txtError_*`, `txtStatus_*`, `txtChoice_*` (movie-side bindings; the
    concrete English values are the `CF_*`/`ST_*`/`ID_Error_*` entries above). Video observation
    (`ref-mc3.md` §3.3C/§5.2): confirm is a centred dark card with the item name line, divider, question,
    stacked YES / NO with **default NO**; Accept on an unowned item opens it; stock/installed simply preview.
- **Prompt / help binding names** in the garage pool: `txtPrompt_accept`, `txtPrompt_back`, `txtPrompt_help`,
  `txtPrompt_hidehelp`, `txtPrompt_toggleCamera`, `txtPrompt_Freecamera`, `txtPrompt_HideMenus`,
  `txtPrompt_Zoom`, `txtPrompt_Music`, `txtPrompt_R2L2(_opacity/_colors)`, `txtPrompt_circlesquare`,
  `txtPrompt_L3`, `txthelp`, `helppage`, `Hidehelp`; ELF mirrors `PR_ToggleCamera`, `PR_Zoom`, `PR_ChangeMusic`,
  `PR_HideMenus`, `PR_RedBox`, `PR_WhiteBox`, `CF_TestDrive`, `Show_Help`. Localized help prompts in the
  string table: `L3 button: Toggle Free Camera` 0x72512, `R1 button / L1 button:  Zoom in / Zoom out` 0x30de6,
  `R3 button:  Hide Menus` 0x4c27a, `START button: Change Music` 0x3bf26. So **camera toggle/zoom and help are
  first-class screen prompts**, not hidden keys.
- **Flash motion/animation variables** found in the pool/strings scan (`garage_strings.txt` around
  `helpFront`, `arc_increment`, `slot1..4`): `botprompt`, `promptA/B`, `txtconf`, `arc_increment`, `homeY`,
  `initY`, `speedY`, `homeA`, `initA`, `speedA`, `friction`, `ratio`, `frictionlow`, `ratiolow`, `blink`,
  `goblink`, `helpalpha`, `stringshelp`, `txtHelp`, `helpFront`, `durationmsg`, `delayRstick`, `_xscale`.
  [INFERRED meanings]: these are spring/decay parameters for carousel slot motion, help-panel fade and
  counter/price blink; exact values are in bytecode and were not decoded. They show polish was **animated
  deliberately** (eased slot moves, help fade, blink feedback), not static screen swaps.
- **Sound hooks** (pool names): `WHOOSH_ON/OFF`, `ITEM_SCROLL`, `SND_ITEM_UP_DOWN`, `ITEM_UP_DOWN`,
  `SND_ITEM_SCROLL_STOP`, `SND_X_BUTTON`/`X_BUTTON`, `SND_TRIANGLE_BUTTON`/`TRIANGLE_BUTTON`, `ERROR_ON/OFF`,
  `MONEY_COUNT`, `MONEY_TOTAL`, `SND_TEXT_EDIT_SLOT`/`TEXT_EDIT`/`SND_TEXT_EDIT_LETTERS`, plus a per-category
  cue name (`BODY`, `BUMPER`, `RIMS`, `PAINT`, `VINYL`, `LICENSE_PLATE`, …); dedicated bank
  `audio/banks/hud_mc3_garage.td` exists (prior report §5).
- **Not decoded**: exact Flash key→camera event table, button default/cursor animation, audio trigger timing
  (bytecode gap; the `PR_*`/`CF_*` key names and video frames stand).

---

## 5. Visual polish: widget kit, typography, palette — [DATA] + [VIEWED]

- **Widget atlas** (decoded in prior pass; I re-viewed `sheet_ui.png`): all widgets are small paletted
  32×32/16×16/64×64 textures with transparent fields and white/light glyphs:
  chunky white chevrons `ui_arrowleft/right/up/down` (32×32), thin `ui_smallarrow*` (32×32, 4 mips),
  `ui_padlock` (32×32 ~14 px tall), PS2/Xbox button glyphs 16×16 (`prompt_cross/triangle/circle`,
  `prompt_a/b/y`), **golden-orange rounded 64×32 pill** `prompt_background`, 64×64 soft radial glow discs
  (`bluespot`, `orangespot`, `redspot`), `whitechip` 32×32 pure white tintable square, `backgroumd_separation`
  16×16 3-stripe divider, menu icons (`icon_garage`, `icon_warehouse`, `icon_money`, `icon_star`,
  `icon_triangle`). Palette rule: **white/grey glyphs on transparent, saturated colour only in button
  glyphs, orange pill/rings and soft glow discs** (the in-screen cobalt/cyan chrome comes from Flash drawing
  + garage lighting, prior report §4.3).
- **Fonts** (`sheet_fonts.png`, `.fonttex` descriptors): `smallspace` = thin rounded slanted geometric sans
  (all text strings name it), `smallspace_00s` = same glyphs dark with soft shadow (separate shadow page),
  `stencil` = heavy condensed oblique stencil for titles, `bigstencil` = very heavy rounded numerals/punct
  for counters/prices/headings, `navigator_large` = medium italic UI sans with lowercase. All are oblique /
  italic; the English block's per-entry font field is `smallspace` for every string, font size scale 1.0.
  Current 2-5 Racer `SpeedText` (`GameUi.Workshop.cs:187–193`) skews −0.17 rad (~9.7°, close to the atlas
  obliqueness) with +0.25 tracking; palette (`GameUi.Custom.cs:14–15`, `GameUi.Workshop.cs:9–11`) is
  Tar/Pit/Violet/Fuel/Flare/Paper/Ice/Alloy/Glass — an original dark-aubergine + amber/red palette rather
  than MC3's black glass + cyan/navy pill; the *relationship* (near-black chrome, light italic caps, one
  accent for state) is what matters for the rubric, not MC3 hexes.
- **Layout measurements** from `ref-mc3.md` §3.2 (video, not disc): top/bottom mosaic strips ~6.7%/5.8% H,
  breadcrumb bar 91% W × 6.6% H, chevron banner ~7.5% H with cyan title + `n OF N`, 5-slot carousel row at
  y 19–29% with centre slot ~2× neighbours, price pill 33.4% W × 5.2% H directly under the carousel,
  full-bleed viewport 72% H, cash bottom-right inside viewport, bottom prompt bar 8.3% H. Colour shop
  replaces the banner with a round-swatch carousel, selected disc ~2.5× with ring over a translucent band
  tinted by the selected colour, plus a rainbow CUSTOM disc with price pill.
- **Current 2-5 Racer customization screen** (`csharp/src/Racer.Game/Ui/GameUi.Custom.cs`): 3 levels
  `Department → Category → Option` (lines 9–10, 234–240), 5-slot rail with selected slot taller (`hit`
  offset 10 px) filled `Fuel` and dark label, neighbours `Pit`/`Paper` (lines 122–149), `01 / 05` counter
  in the bottom bar (line 154), big selected-item title at top-left with status slab top-right (lines
  109–118), breadcrumb slab top-left (lines 110–113), live preview via `ShownLook` (lines 24–30),
  six `ModFocus` angles and fixed elevation `.24`/`.61`/`.14` with exponential ease `dt*10` (~0.3 s
  settling) in `UpdateCustom` (lines 57–76), stock-silhouette framing in `GameUi.Turntable.cs:36–52`,
  wheel close-up zoom/center from `CarFit` (lines 54–62), confirm card only on unowned purchase
  (lines 160–182, 185–199), `V` view toggle (`cview`) and `Q/E` orbit (lines 157, 221, 273).

---

## 6. QA / test / asset-validation hints from the disc

1. **Money-format test vectors live inside the movie.** `garage.pck` pool contains literal test strings
   `$1000.00`, `Fortune`, `$123456789.56` beside `formatedmoney`, `bgmoney`, `slotMoneyNames`, `theMoneyList`,
   `MONEY_COUNT`, `MONEY_TOTAL`. ELF has `$%d.00`, `%s %d %s $%d.00?`, `partsFor`, and `TradeInvalue` /
   `GE_Sale_String`. Lesson: test the formatter and count-up with $0, small price with `.00`, 4-digit price,
   and 9-digit cash; never let separators/rounding wrap the pill. Current `GameUi.cs:55` `Cash()` uses
   `"$" + n.ToString("#,##0.###", InvariantCulture)` (no `.00` cents; decimals allowed up to 3 places) —
   audit should at least assert integer prices never display `.0` artifacts and large balances fit.
2. **Preconditions are explicit data strings, not silent disabled buttons.** `WRN_RIMSIZE` /
   `WRN_TIREPROFILE` / `WRN_RIDEHEIGHT` / `WRN_NEON` / `WRN_INSERTS`, the `Help_*Unavailable` keys and the
   condition sentences in §2.2 are all separate strings; `ID_Error_Installed` / `_Locked` /
   `_No_Money` / `_VehicleLocked` also have separate display copies. 2-5 Racer's `Prerequisite()`
   (`GameUi.Custom.cs:32–46`) already encodes the same kind of rules (kit finish needs body part, wheel
   sub-options need rims, neon mode needs neon, livery colour needs vinyl, hardware conflicts in Workbench),
   but the screen currently collapses all of them into the single word `Locked` (line 99) and only shows the
   reason in a toast when the user presses Enter (lines 238, 191, 195). Audit should require the blocked
   reason to be visible in the info/help area as soon as the option is highlighted.
3. **State machine is a named, testable set.** States `Stock / Installed / Locked / Unavailable / Purchased /
   Custom`; confirmations `CF_Install_Part / CF_Install_Color / CF_Purchase_Showroom / CF_TestDrive /
   CF_ExitTopLevel / CF_Unavailable`; errors `ID_Error_*`; choices `CH_*_Prof`. Good model for a
   state-transition test matrix: stock → preview → confirm → installed → owned-but-not-fitted → refit free →
   prerequisite-locked → price-locked/too expensive → no-money / save-failed path.
4. **Data completeness / fallback validation.** 95 camera files vs 94 carriers vs 84 customdata; 2 camera
   files missing `LookFrontBumper` (`mcgarage_percar.json`); a 13-category fallback `tune/ui/en/mcgarage.mcgarage`
   exists. Every UI lookup must tolerate a missing/malformed record and fall back to a default preset rather
   than blanking the viewport. For 2-5 Racer, the analogous check is `CarFit.For(id)` null / missing
   `Has(slot)` / cars with no geometry options (`CanCustomize`) on all 1,262 cars.
5. **Validation and error-plumbing hooks in ELF**: `CheckThisName`, `NameChecked`, `oktobuy`, `oktosell`,
   `oktodelete`, `readytoduplicate`, `readytorename`, `readytosell`, `CheckThisName`; `Show_Help`,
   `showMenus`, `showhelp`, `exitmenus`; `L3/R1/R3/START` help lines. This is a console-era example of
   **separating validation result from confirm/commit action**, and of giving every modal an explicit
   cancel/back path.
6. **Current 2-5 Racer test coverage vs what the audit needs.** `csharp/tests/Racer.Game.Tests/CustomizeTests.cs`
   already iterates all cars for bounds (`:32–48`) and distinct geometry options (`:51–81`, ≥ 1200×30 checks),
   and checks "every option visibly changes" on **7 representative cars** only (`:11`, `:121–160`) using a
   `changed < 4` pixel threshold. `PartsSheet.cs` renders rows per car for manual contact sheets. Gaps to
   close for the audit: (a) extend visibility/framing checks to a stratified random sample of all cars, not
   7; (b) assert the option's rendered pixel bbox lies inside the viewport and does not overlap the
   banner/status/carousel; (c) assert the focused part is centred / occupies a target share of the frame
   (MC3's filmH table in §3 gives target ratios); (d) screenshot-diff the whole screen per state
   (Locked / Fit free / Buy / Installed / confirm) and per focus category; (e) test blocked-option reason
   text, confirm default focus, and rapid back/confirm key paths.

---

## 7. What our MC3-style screen and audit rubric should match

| # | Audit criterion | MC3 anchor on disc / frames | Pass condition for 2-5 Racer |
|---|---|---|---|
| 1 | **Hierarchy & wayfinding** | 5-level `namesLevel1..5`, `ShopName`, breadcrumb bar (91% W × 6.6% H), banner with category + `n OF N` | From any Option view the user can read shop/department, category, option position, and selected item name without overlap; Back steps one level; top-level hub shows departments with icons; current breadcrumb/counter exist (`GameUi.Custom.cs:110–113,154`) but counter sits in the bottom bar and path omits the top-level context — move/duplicate `n / N` under the category banner. |
| 2 | **Carousel selection clarity** | 5 visible slots, centre ~2× size + full colour + white underline, neighbours dimmed/tinted; 122 `n of N` strings | 5-slot rail with clear selected state (size/fill/underline) and non-overlapping names at 800×520; verify long option names (`Active blade`, `Carbon-ceramic`, `White letters`) truncate cleanly and never collide with arrows. Current selected slot is +10 px taller and Fuel-filled (`:122–149`); consider stronger scale/dim ratio + underline. |
| 3 | **Option catalogue & descriptions** | 6,549 strings / 2,001 unique values; 2,944 non-empty `_desc` display strings; templates `<Part> by <Brand>`, `<Year> <Model> Stock <Part>`, `No <Part>`, unit-bearing dimensions; 39 mapped `Help_*` keys + shop blurbs + level explanations | Every category and option has a human name (stock = `Stock` or `No …`, not internal id), unit-bearing values where relevant (mm, inch, levels), and a visible short 1–2 sentence help/description explaining what it changes or why it is unavailable; currently `ModOption` has only `Name/Tier/Rgb` (`Mods.cs:13`) and no blurb — add and render in a help line/banner. |
| 4 | **Prerequisite & availability feedback** | `WRN_*` keys + condition sentences; `Locked`/`Unavailable`; `Help_*Unavailable`; errors `ID_Error_*` | When an option is blocked, the screen states the exact reason inline (not only a toast), distinguishes locked-by-prerequisite vs too-expensive vs unavailable-for-this-car; button disabled state matches copy; `Prerequisite()` rules all have visible messages and tests. |
| 5 | **Live preview & camera framing** | Per-car 21-category `Look`/`Camera` anchors; FOV 40°, 0.300 s blend; low 4–10° bumpers/wheels/exhaust, 15° spoiler, 20–22° hood/windows/vinyl; filmH (m) at look ≈1.2–1.6 badge/wheel/plate, ~1.9–2.4 bumper/side/hood/window, ~3.3–3.8 full-side/vinyl; side cameras −X | Each category has a dedicated view derived from the car's own fit (target point + distance/height), blends in ≈0.3 s, frames the edited part fully inside the viewport with the stock-silhouette anchor and no clipping by title/rail; preview updates immediately on rail movement; wheel categories zoom the wheel. Current has 6 `ModFocus` values and one fixed elevation `.24` for most categories (`GameUi.Custom.cs:57–76`, `GameUi.Turntable.cs:26–52`) — map categories to more focus views (hood/windows/vinyl high 3/4, plate/badge close-ups, rear-quarter exhaust) and verify all 1,241 cars. |
| 6 | **Confirmation safety & transaction copy** | `CF_Install_Part`, `txtConfirmation_part`, `Are you sure you want to do this?`, `Do you want to install this part?`; video: card with item line + question + stacked YES/NO, **default NO** | Buying an unowned option opens a confirm card naming item, price and balance after; default focus is Cancel/No (Enter must not buy accidentally); owned/installed/free-fit previews without a buy dialog; copy on the card is unambiguous. Current card (`:168–182`) is close but: Enter immediately triggers `cyes` (`:257–263`), and the line `Owned for this car. Refit free.` is shown on a Buy dialog — fix both. |
| 7 | **Status & money feedback** | `Stock/Installed/Locked/Unavailable/Purchased`; `$%d.00`; money count-up `MONEY_COUNT`; bottom-right cash; test vectors `$1000.00` / `$123456789.56` | Pill/status always matches state: Stock (option 0), Installed, Fit free (owned), cash price, Locked/Too expensive; after purchase status flips and balance updates; formatter tested on integer and large values and never shows awkward decimals; optional count-up + tick/confirm/error sound cues (current has `_app.Audio.Click()` and `_app.Audio.Buy()`). |
| 8 | **Colour-shop presentation** | Swatch carousel selected disc ~2.5× with ring over band tinted with selected colour; `CUSTOM` disc; swatch list + live repaint | Paint/colour categories show circular swatches with a clear enlarged/ringed selected swatch and a live preview; names readable; body-colour "Showroom/follow body" case distinct. Current `ShopBadge` draws swatches in the rail (`GameUi.Workshop.cs:233–280`) but does not tint a band or scale selected swatch; consider this polish without copying MC3 art. |
| 9 | **Typography & chrome polish** | `smallspace` (all entries, shadow variant), `stencil`, `bigstencil`, `navigator_large`; uppercase oblique; monochrome chrome + one state accent; white widget glyphs / orange pill + glow spots | Text is consistently uppercase/oblique with clear display/body/mono hierarchy; contrast sufficient over garage scene; selected/disabled/focus states are visually distinct; no clipping at 800×520 and 1920×1080; current `SpeedText` skew + Face set + Fuel/Flare palette are coherent; check contrast and focus ring over `Glass`/`Tar`. |
| 10 | **QA/testability hooks** | Separate validation/confirm/commit name families; fallback camera file; tests vectors in movie | Automated tests: every option visible on stratified sample of all cars, geometry bounds on all cars, every blocked-option rule message, confirm default = Cancel, state pill/action matrix, camera blend timing, money format vectors, missing-data fallback. |

---

## 8. Actionable for 2-5 Racer audit

**P0 — functional/audit correctness**
1. **Add visible help/description text per category and option** (`ModCategory` + `ModOption` in
   `csharp/src/Racer.Core/Mods.cs:13–30`): MC3 pairs every option's display-name slot with category/level
   help (`Help_*`, `LevelN_*_desc`, `WRN_*`, 1–2 plain sentences explaining what it changes / why pick it /
   caveat). Add a one-line blurb per category and per option (or per option family) and render it
   persistently in the banner/status region while browsing. Audit rule: every category and every
   constraint-bearing option has non-empty explanatory text; every prerequisite has its own wording
   (mirror MC3's `WRN_*`/`Help_*Unavailable` approach) and is visible before pressing Enter.
2. **Show blocked reason inline, not only in a toast.** `Prerequisite()` (`GameUi.Custom.cs:32–46`) returns
   the exact string; currently line 99 displays only `Locked` and line 238 toasts on Enter. Put `need` in
   the help/status line and keep the button disabled; toast only for transient errors (`Not enough cash`).
3. **Make the Buy confirm default to Cancel/No.** On opening `_confirmPart`, set `FocusVisible = true` and
   `FocusKey = "cno|"`; Enter activates the focused choice (or require explicit Tab/arrow to move to Buy);
   Esc always cancels. Fix the contradicting line `Owned for this car. Refit free.` in `DrawCustomConfirm`
   (`GameUi.Custom.cs:178`) to describe the post-purchase ownership (e.g. "Owned for this car once bought —
   refit free") or show it only when relevant. Use the same safe-default rule for the Workbench quote dialog
   (`GameUi.Bench.cs:266–278`), where Enter currently confirms immediately.
4. **Extend preview framing from 6 focus modes to per-category/per-car presets.** Compute look/camera offsets
   from `fit.json` (nose/tail Z, hood height, wheel centre/radius, width) using the measured MC3 targets:
   bumper/exhaust/wheel/plate/badge elevation 4–10°, side 10°, spoiler/window/hood/vinyl 20–22°; distances
   so the part's implied film height is roughly 1.2–1.6 m for wheel/plate/badge/taillight close-ups, 1.9–2.4 m
   for bumper/side/hood/windows, 3.3–3.8 m for full-side/vinyl; side views from the car's −X. Keep the
   current ~0.3 s exponential blend and stock-silhouette anchor (prevents car-size jitter), but include
   added-part extents when computing the top/zoom margin so tall spoilers/roof racks never clip behind the
   title/banner. Add focus views currently missing: rear-quarter exhaust/taillight/plate/badge close-ups,
   high-3/4 hood/window/vinyl overview, front/rear wheel by axle.
5. **Add an inline "n / N" counter under the category banner** (MC3 puts `n OF N` in the banner above the
   selected item; current counter is bottom-left bar `GameUi.Custom.cs:154`), keep the bottom bar for
   prompts, and add a visible help/description line (with optional hide-help, camera toggle and view keys
   already present as `V`/`Q`/`E` — surface them in the help prompt like MC3's `txtPrompt_help/toggleCamera`).

**P1 — polish & rubric-facing improvements**
6. **Strengthen carousel hierarchy without copying MC3 art**: make the selected slot noticeably larger
   (~1.3–1.8× the neighbour card height/scale, not +10 px), dim/tint neighbours, add a small underline/arrow
   marker, and keep a subtle eased slide (current `_railKick` decays at 22/s — essentially instant; an eased
   track over ~180–220 ms reads closer to MC3's friction variables `homeA/speedA`). Ensure 5 visible slots
   remain legible at 800×520.
7. **Colour shop swatch presentation**: for `cat.IsColor` categories, enlarge the selected circular swatch
   and tint a translucent banner/band behind the rail with the selected RGB (MC3's signature colour-shop
   move), and distinguish "Showroom/follow body" with a neutral/checker swatch. Keep the selected colour's
   name + RGB hex visible and ensure contrast text switches light/dark.
8. **Status vocabulary**: use `Stock` instead of `Installed` for option 0, keep `Installed` / `Fit free` /
   price / `Locked` / `Too expensive` distinct (MC3 has `Stock/Installed/Locked/Unavailable/Purchased/Custom`);
   make the status pill a consistent coloured accent per state and mirror it in the action button label.
   Add a count-up on cash change and distinct click/error cues if audio assets exist.
9. **Money format audit**: add formatter tests covering integer prices, cash up to 8–9 digits, and negative
   or zero balances; decide explicitly whether prices show `.00` cents (MC3 prices `$%d.00`, cash no cents;
   `Cash()` currently `#,##0.###` with no cents). Ensure pill/button widths fit the worst case at 800×520.

**P2 — audit test harness & regression gate**
10. **Render/audit harness**: add a headless assertion pass over all 1,241 non-bike cars (or a documented
    stratified sample ≥ 100 cars across classes/sizes) that for every fit option checks: (a) visible change
    vs stock (existing `CustomizeTests` only checks 7 representatives and a 4-px threshold); (b) rendered
    option bbox inside the viewport and clear of banner/status/rail (use the projector `Pick`/bbox data);
    (c) part pixel coverage/share and centring within tolerance (camera rubric from §3/§7 row 5); (d) no
    NaN/out-of-bounds vertices (already all-car in `CustomizeTests:32–48`); (e) every prerequisite block
    returns a non-empty inline reason and cannot be committed via keyboard; (f) confirm dialog's default
    Enter cancels; (g) missing `CarFit`/camera/mesh fallback renders an explicit state rather than a blank
    panel. Extend `PartsSheet.cs` to emit per-category contact sheets using the production `DrawShopCar`
    framing (not only `CarPreview.Render`) so the image rubric grades the actual screen, and include
    `state` / `confirm` / `locked` screenshots in the audit manifest.

---

### Scratch artifacts (outside any repo; not committed)

- `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-mc3-ui/`:
  `elf_strings.txt` (325 KB), `garage_strings.txt` (27 KB), `mcstrings08_long.txt` (58 KB),
  `mcstrings08_pairs.json` (291 KB: all 6,549 verified key → English value pairs for `mcstrings08`).
- External source opened: EdnessP/scripts `midnight-club/strtbl.py` raw file (hash function `hash_v1`,
  cited in §1 item 3); its existence in local research evidence is in
  `/Users/nicolas/Documents/github/carmodels/research/evidence/midnight-club-3-remix/research/gh-grep.json`.
- Reused read-only prior scratch: `/private/tmp/iso-scout/mc3-ui/` and `/private/tmp/iso-scout/scripts/`.
- ISO was never opened for writing; no repo code or git state was changed; only this report was written.
