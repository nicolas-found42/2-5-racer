# Midnight Club: Los Angeles (Complete Edition) — customization UI, option catalog, camera and QA hints (disc scout)

Research sub-agent report, 2026-12-20. Read-only follow-up to `research/customization-v3/iso-mcla-ui.md` and
`iso-mcla-data.md`, for the 2-5 Racer **customization audit** (rubric design, UI polish, validation checks).
No game asset is copied here; labelled strings are short UI labels from the disc's localization table and
short identifiers from XML/tuning files. Any statement marked **(inferred)** is a reading, not an executable fact.

## 0. Scope, sources, provenance

- ISO (read-only, never modified): `Midnight Club - Los Angeles - Complete Edition (USA, Europe).iso`.
- All MCLA data below lives in `xarchive_cache.rpf` on that ISO. I read the already-extracted scratch tree
  made by the prior UI scout (`/private/tmp/iso-scout/mcla-ui/raw/tune/...`, `.../loc.json`,
  `.../decompressed/garage.xsf.bin`, plus name map `name_recovery.json`), and the prior reports' cache
  indices / ISO offsets. No large files were extracted by this pass; my scratch dir
  `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-mcla-ui/` is empty.
- Disc archive entry → scratch path mapping used throughout:
  - `xarchive_cache.rpf:tune/ui/garage/main.sc.xml` (idx 19440, ISO `0x70369000`) = `raw/tune/ui/garage/main.sc.xml`
  - `xarchive_cache.rpf:tune/ui/garage/0x800ba57e` (wheels.sc.xml, idx 19446) = `raw/tune/ui/garage/0x800ba57e`
  - `xarchive_cache.rpf:tune/ui/garage/elements/0xd43d707c` (parttype.sc.xml) and
    `.../elements/0xc23d7e1b` (rim.sc.xml), `.../elements/0x0491a3cf` (DLC_Rim) = same paths under `raw/`
  - `xarchive_cache.rpf:resources/ui/garage/garage.xsf` (idx 1938, ISO `0xCF340000`, 6,922,240 B after LZX) =
    `decompressed/garage.xsf.bin`
  - `xarchive_cache.rpf:ui/0xa4c1e8fa` (idx 21936, ISO `0x6BB88000`, localization v11) = `loc.json`
  - `xarchive_cache.rpf:tune/garage/<hash>` (1,544 entries) = `raw/tune/garage/<hash>`; named entries below are
    the exact hash filenames I opened.
- Implementation skimmed for contrast: `csharp/src/Racer.Game/Ui/GameUi.Custom.cs`,
  `GameUi.Turntable.cs`, `GameUi.Workshop.cs`, `GameUi.Bench.cs`, `csharp/src/Racer.Core/Mods.Catalog.cs`,
  `Mods.cs`, `csharp/src/Racer.Game/Render/CarKit.cs`, `csharp/src/Racer.Game/Platform/PartsSheet.cs`.

---

## 1. Option catalog: labels, descriptions, row data

1. **There are no per-part prose descriptions in MCLA.** The 4,018-key English localization table has
   category labels (`bumper_front` "FRONT BUMPERS", `skirts` "SIDESKIRTS", `steer_whl` "STEERING WHEELS",
   …), option labels, prices and error/confirm copy, but the only `_EXPLAIN` tooltips are the four special
   abilities (`G_ZONE_EXPLAIN`, `G_AGRO_EXPLAIN`, `G_ROAR_EXPLAIN`, `G_PULSE_EXPLAIN`). GFx has a
   `fs_description` / `ShowDescription` field (`garage.xsf` strings; `raw/tune/ui/garage/main.sc.xml`
   `INSTALL_CONF_MENU`), and SCXML only binds it to the paint/vinyl unlock dialog
   (`Confirm_Buy_Paint_For_1000`, `Confirm_Buy_Vinyl_For_1000`) and Rate My Ride — **not** to part rows.
   *Source:* `raw/tune/ui/garage/main.sc.xml` L714–736; `loc.json`; `decompressed/garage.xsf.bin` strings
   `fs_description`, `ShowDescription`. *Inferred:* part rows are name + state, no blurb.

2. **Body/interior/exhaust options are mostly numbered placeholders, not descriptive names.**
   English labels in `loc.json`: `bumper_f_0..4` = "STOCK", "1 OF 4" … "4 OF 4"; the widebody families use
   `_ex` ("1 OF 2", "2 OF 2"); `spoiler_5` = "NO SPOILER"; `scissor_door` uses `sd_0`="STOCK",
   `sd_1`="SCISSOR"; `body_0/1` = "STOCK"/"WIDEBODY"; `intercooler_0_stk`/`intercooler_1_stk` =
   "NO INTERCOOLER"/"STOCK"; `blower_1..3` = "1 OF 3"…; `seats_f_1..5` and `steer_whl_1..5` = "n OF 5";
   `exhaust_1..5` = "n OF 5"; `bike_cowl/tank/tail` = "1 OF 2"/"2 OF 2". Only **rims, tyres and brakes**
   have real product-name strings (`whl_am_tenzo_passion5` "PASSION 5", `whl_am_5zigen_5zr` "HYPER 5ZR",
   `tir_car_pir_p0_nero` "PZERO NERO", `brk_car_brembo_drilled` "3 OF 4", etc.).
   *Source:* `loc.json` (`raw/ui/0xa4c1e8fa`). *Takeaway:* a rubric must not require marketing copy per
   procedural part; MCLA itself grades the look, not adjectives.

3. **Each option row's data contract is four fields in per-car table files.** Example
   `tune/garage/0xb8a2ceae` (1,470 B): `<!-- bumper_front -->` / `5` / rows
   `bumper_f_0, 35, 0, 0` / `bumper_f_1, 0, 800, 1` … `bumper_f_4, 0, 2000, 4`; the second section
   `<!-- spoiler -->` has rows in order `spoiler_0 idx0`, `spoiler_1 idx1`, `spoiler_2 idx3`, `spoiler_3 idx2`,
   `spoiler_4 idx4` (prices 0/105/190/900/1000). Field 2 is zero on most aftermarket rows and non-zero
   (e.g. 22, 68, 27, 74, 75, 35 on stock) on others; field 3 = price; field 4 = an index. *Inferred:*
   field 2 is a tier/level gate (the prior report's reading); UI template symbols `t_level`, `Level :`,
   `t_locked`, `t_owned`, `fs_level`, `fs_lock`, `fs_price` (`garage.xsf` strings) and localization keys
   `G_Level` "LEVEL", `G_locked` "Locked", `G_owned` "Owned", `G_available` "Available", `G_StockPart`
   "Stock" confirm that rows carry level/lock/owned/price state. *(The exact meaning of field 2 is still not
   proven by an opened source; treat as inferred.)*

4. **The option menu is a list (not a horizontal rail): `fs_template 5`, `fs_type 3`, `fs_iconID 10`,
   `fs_name 'Part'`, list rows built by `elements/PartType.sc` count 6** (`main.sc.xml` L687–712; the
   element file `raw/tune/ui/garage/elements/0xd43d707c` sets `fs_text2`, `index`, `fs_text3`=12, `mfr`,
   `boneid` and runs `garage.ChangeGeomPart()` on row entry). That tells us **highlighting a row previews the
   part immediately**, before any confirmation. `garage.xsf` also holds `fs_Headers1..7`, `headers_col1..7`,
   `typeList_simple/twocolums/threecolums/fourcolums`, `list_intercol_all` — the prior report's guess that
   the part template can render multi-column option lists is consistent with these strings.
   *Source:* `raw/tune/ui/garage/main.sc.xml` L687–712; `raw/tune/ui/garage/elements/0xd43d707c`;
   `decompressed/garage.xsf.bin`.

5. **Row order ≠ key suffix ≠ label rank.** In `0xb8a2ceae`, `steer_whl` rows are listed `0,2,3,4,5,1` and
   `seats_f` rows `0,1,3,2,4,5`; in my scan of 70 multi-option catalogue files:
   - 792 multi-option blocks; **254 blocks** have their index column out of ascending order in file order.
   - The index column equals the option-name suffix in **2,837 / 3,235** option rows.
   - The static "n OF m" labels are **not monotonically ordered by price** in 7 catalogue files
     (e.g. `0x0e6807b5` exhaust: `exhaust_1` 180, `exhaust_2` 180, `exhaust_3` 330, `exhaust_4` 330,
     `exhaust_5` 192 despite label "5 OF 5"; `0x3259461a` side exhaust 175/230/185/320 vs labels 1..4;
     `0x82ea249c` spoiler 332/560/685/595; `0xb8a2ceae` hood 800/660/800/800; `0x1834e01a` bumper 100/2).
   *Source:* scan of `raw/tune/garage/*` against `loc.json`. *Implication:* don't build labels/ordering from
   ids or row position; MCLA ships exactly this inconsistency, so our audit should check that what is
   displayed is internally ordered/consistent per car.

6. **Outlier record.** `tune/garage/0x1834e01a` replaces numeric fields with brand strings
   (`Rockstar`, `ZEX`) and includes zero-price non-stock rows; it is the only such catalogue row
   (`Rockstar` has no localization key). Treat it as a reward/special-car record, **(inferred)**; it is a
   cautionary example of a special row leaking into a normal list if QA does not validate every car.

---

## 2. Flow, hierarchy and confirmations

7. **Shipped hierarchy (deeper than 2-5 Racer's):** GARAGE → CUSTOMIZATION (6 departments) → VEHICLE
   EXTERIOR (8-area horizontal carousel) → part category (2–5 per area, data-driven per vehicle) → option
   list (3–6 items; 113 rims) → "ADD TO CART?" → CART → checkout. **2-5 Racer is 3 levels**
   (`ShopLevel.Department → Category → Option`, `GameUi.Custom.cs` L9, L201–247) which is a deliberate,
   simpler fit; keep the flat path but make the breadcrumb explicit. Current code already renders
   `dept / cat` and a section slab (L91, L109–115) and `01 / n` (L154).
   *Source:* `raw/tune/ui/garage/main.sc.xml`; prior `iso-mcla-ui.md` §4; `GameUi.Custom.cs`.

8. **Preview-on-highlight, then confirm-to-cart, with restore on cancel.** `PartMenu` enters with
   `garage.SetShop(1)`, `garage.SetPartAreaPrompt()`, row on-enter calls `garage.ChangeGeomPart()` (preview),
   `action_pressed` plays `UI_MENU_SELECT` and goes to `INSTALL_CONF_MENU`; `INSTALL_CONF_MENU` is
   template 42, `desc="INSTALL_CONF_MENU"` → "ADD TO CART?". YES calls `garage.AddPartToShoppingCart()` and
   `stackPop(2)` (stays in the list, preview remains); NO pops one; cancel/B in `PartsSubMenu` calls
   `garage.ReplaceOriginalPart()` and cancels back to the area menu. `X` inside `PartMenu` toggles
   `garage.SwapCarbonFiber()` ("CARBON FIBER ON/OFF"). Cancelling out of `Exterior_Cust_Choice_Menu` runs
   `garage.CheckShoppingCart()` so staged purchases are not silently lost.
   *Source:* `raw/tune/ui/garage/main.sc.xml` L668–752, L124–140; `loc.json`.

9. **Confirmation / error copy patterns (exact English, `loc.json`):**
   - Install: heading `INSTALL_CONF_MENU` = "ADD TO CART?"; body key `G_DoYouWantToInstallThisPart` =
     "Are you sure you want to install this part?" (the body data line is commented out in SCXML but the
     string exists and `fs_description` is the field).
   - Cart removal: state `desc="CartRemovalConfirmation"` = **"Remove?"**; empty-cart confirmation uses
     `G_RemoveItemsFromCart` "REMOVE ITEMS" with YES/NO; cart checkout has label `G_Pay_And_Checkout`
     "PAY AND CHECK OUT", `G_Cart` "CART:", `G_ShoppingCartTotal` "TOTAL"; performance checkout asks
     `G_DoYouWantToCheckout` "Are you sure you want to checkout?".
   - Paid one-off unlocks: `Confirm_Buy_Paint_For_1000` "Purchase access to the paint shop for $1,000?",
     `Confirm_Buy_Vinyl_For_1000` "Purchase access to the vinyl shop for $1,000?"; insufficient funds
     `G_PurchaseError` "NOT ENOUGH MONEY" / `G_YouDontHaveEnoughMoney` "You don't have enough money for
     this purchase"; unlock variant `G_YouNeed1000ToPurchase` "You don't have enough money for this
     purchase. Cost:  $1,000.".
   - Mutual exclusion: `G_WideBodyError` "INSTALLATION ERROR" / `G_YouMustUninstallWidebodyFirst`
     "You must uninstall the Widebody first." (Y = `G_SwapCarbonFiber` style uninstall-first pattern).
   - Exit: state `desc="G_exit"` "EXIT" + YES/NO (`GARAGE_EXIT_CONF_MENU`); leaving for good goes through
     `RepairBeforeExiting` / `RepairBeforeCustomizing` gates.
   *Source:* `raw/tune/ui/garage/main.sc.xml` L562–596, L714–752, L878–1110; `loc.json`.

10. **2-5 Racer already has a good equivalent, with concrete gaps to audit.** `DrawCustomConfirm`
    (`GameUi.Custom.cs` L168–182) shows "Buy part?", `cat / option`, "Owned for this car. Refit free.",
    "Balance after purchase", Cancel / "Buy $price". Good: it shows post-purchase balance and separates
    owned/refit. Gaps to check in the audit/polish pass:
    - The confirm is only shown for unowned purchases (`CustomCommit` L185–199); owned refits apply
      immediately. MCLA still asks on every install (ADD TO CART?) — at minimum make `Fit` vs `Buy` labels
      and toasts unmistakable, and ensure accidental Enter never buys when focus is not on the primary button.
    - No visible "staged/preview vs installed" state: `ShownLook` previews the highlighted option
      (`L24–30`) and `installed[cat]` drives the "Installed" pill, but a highlighted non-installed option
      looks like the car's new look with no marker distinguishing *previewing* from *already fitted*.
      Recommend an "UNSAVED PREVIEW" / "STAGED" treatment on the status pill and on the option card.
    - Locked prerequisites show as a pill and a disabled action, but pressing Enter only toasts
      (`L233–242`). MCLA hides inapplicable rows entirely (bike checks) and uses modal errors for
      exceptions; make the lock reason visible on the card and improve contrast (see §5).
    - Leaving the screen while previewing never loses a purchase (purchases are immediate here), so no
      cart state to reconcile — a positive simplification; do not copy MCLA's cart.

---

## 3. Preview camera, framing and panel anchoring

11. **MCLA authors one camera preset per part area, and the 2D menu panel transform is part of the same
    preset.** From `tune/garage/0x76ba5a57` (the single part-focused garage rig; 169 numeric fields,
    `camTransDuration 0.8`; 152 other rigs have 25 presets, this one has 14): each of `Frontbumper`,
    `RearBumper`, `SideSkirt`, `Hood`, `Spoiler` has 13 fields (Height, Dist, Azimuth, Incline, Roll,
    InterestOffsetX/Y/Z, MenuRotation, MenuOffsetX/Y/Z) — **no FOV or MenuScale fields** (unlike the regular
    rigs, e.g. `tune/garage/0xbf38576e` has `RotateFOV 35`, `MenuScaleX/Y`), so the engine must fall back
    or the preset is only a delta **(inferred)**.

    | Preset (`0x76ba5a57`) | Height | Dist | Azimuth (rad) | Incline | Roll | Interest offset X/Y/Z | Menu offset X/Y/Z |
    | --- | ---: | ---: | ---: | ---: | ---: | --- | --- |
    | Frontbumper | 0.55 | 4.80 | −2.818 | −0.025 | −0.140 | 0.28 / 0.08 / −0.86 | **+1.4** / 2.6 / −1.4 |
    | RearBumper | 0.80 | 5.10 | 0.320 | −0.025 | 0.100 | −0.22 / 0 / −0.04 | **−1.7** / 2.7 / −0.6 |
    | SideSkirt | 0.85 | 5.50 | 2.020 | 0.075 | 0.040 | −0.16 / 0 / 0 | **−1.6** / 2.6 / −0.6 |
    | Hood | 0.65 | 4.60 | 2.742 | **0.315** | 0.120 | −1.20 / 0 / −0.24 | **−1.6** / 2.4 / −1.0 |
    | Spoiler | 0.80 | 5.10 | −0.260 | 0.180 | −0.060 | −0.04 / 0.02 / −0.04 | **+1.2** / 2.5 / −1.5 |
    | Rotate (this rig) | 0.55 | 5.70 | 2.520 | 0.135 | 0 | 0 / 0 / 0 | −1.8 / 2.6 / −0.6 |

    Reading: all part cameras are **closer (4.6–5.5 m vs 5.7 m orbit)**, aim at a **part-specific look-at
    offset** (front bumper 0.86 m toward the nose, hood 1.2 m sideways), hood is the only high down-angle
    (`Incline 0.315`), and the **menu anchor flips left/right opposite the camera side** (front bumper and
    spoiler menu on +X, rear/side/hood on −X). *Source:* `raw/tune/garage/0x76ba5a57` (full file read);
    `raw/tune/garage/0xbf38576e` for the regular `RotateFOV 35`/`MenuScale` comparison. **Caveat:** the prior
    report's table for `0xbf38576e` showed `RotateHeight 0.40`; the 131-file layout I sampled
    (`0x01d16e9e`) and `0x76ba5a57` have `RotateHeight 0.55`, so per-rig values vary.

12. **2-5 Racer's current framing is category-aware but coarse.** `FocusAngle` (`GameUi.Custom.cs`
    L57–65) returns Front 1.04, Rear −1.04, Side 0.08, Top 0.56, Wheel 0.16; `DrawShopCar`
    (`GameUi.Turntable.cs` L24–62) uses elevation 0.61 for Top, 0.14 for Wheel, 0.24 otherwise, takes the
    wheel close-up only from `CarFit.WheelAt(axle)` with zoom based on wheel radius, and frames everything
    else to the **stock silhouette** (`_shopMin/_shopMax` computed from `source.Vertices`, L36–46, then
    `zoom` L52). That stock-silhouette framing is a deliberate anti-jitter choice and should be kept in the
    rubric ("car must not rescale/jump while browsing options at a fixed angle").
    Concrete polish opportunities from the MCLA rig:
    - add a **category look-at pan** and a small zoom-in for body slots (currently only Wheel pans/zooms),
      derived from `car.Sx/Sy/Sz` and the slot anchor, not hard-coded car dimensions;
    - align the camera transition smoothly when the category changes (current `_ang` lerp at `dt*10`;
      MCLA blends over 0.7 s regular / 0.8 s part rig);
    - keep the **UI rail/panel out of the framed part**: because our rail is a bottom band, Top focus
      shows more roof while Front/Rear focus sits at lower elevations; verify the part target sits in the
      clear 3D viewport rect, not behind the header slab (`top = 71..99+size`, `GameUi.Custom.cs` L108–109);
    - for side skirts the MCLA camera is only 0.85 m high / 5.5 m away with a slight 0.075 incline: a
      lower, flatter angle than our 0.24 elevation at Side focus; consider a lower elevation for `Side`.

13. **Inspect mode is already there and correct.** `V` toggles `_inspect` and `Q/E` orbit by ±0.26 rad
    (`GameUi.Custom.cs` L221, L273; `_inspect ? null : cat` passes the full look at L108). `UpdateCustom`
    L71 returns early when `_inspect` is true, so radar/auto-focus rotation pauses while the user orbits;
    the bottom bar swaps the View button caption to "Q / E Orbit" (L157). Good place to polish: show a
    small "Orbiting — V to exit" hint and a subtle orbit icon while inspect is on.

---

## 4. Rim shop hierarchy (concrete data to mirror/validate)

14. **Per-vehicle rim catalogue = 113 rows: 35 stock `whl_stk_*` + 78 aftermarket `whl_am_*`.** All 72
    car catalogue files are byte-identical in content (1 unique of 72). None of the 35 stock rim ids has
    a localization key (stock rim names reuse car names, inferred); 99 `whl_*` display-name keys exist in
    total (`whl_am_tenzo_passion5` = "PASSION 5", etc.).
    *Source:* `raw/tune/garage/*` scan; `raw/tune/garage/0xb14050af` sample.

15. **UI rim picker elements do not equal the per-car catalogue.** `elements/rim.sc.xml`
    (`raw/tune/ui/garage/elements/0xc23d7e1b`) has 15 make states with 2–10 entries each (5Zigen 2,
    dpstr 10, iforg 8, momo 3, tis_m 5, tis 6, volk 7, works 8, asnti 5, konig 4, lexan 7, tenzo 4,
    davin 4, amer 10, bbs 4) = **87 entries**; each has `fs_template 47`, `fs_iconID 10`,
    `fs_List_max 4`, `fs_mfr`, `cur_tab 1..15`, rows with `fs_text1` id, `fs_text2 0`, `price 0`, `index`
    160+. DLC element `elements/0x0491a3cf` adds 5 makes / **15 `whld_am_*` entries** (none in a sample
    car's catalogue, none localized). For sample catalogue `0xb14050af`: **76 of 87** UI ids match,
    **11 UI ids are absent** from that car's catalogue (`whl_am_asnti_roma2`, four `whl_am_bbs_*`,
    `whl_am_dpstr_ds01a/ds02a/ds03a`, …), and **2 aftermarket entries in the catalogue are missing from
    the UI element** (`whl_am_ggrames_57`, `whl_am_ggrames_rays99b`). *Inferred:* the UI filters by the
    car's catalogue at runtime; the mismatches are exactly the kind of drift our audit should detect before
    it reaches a screen.
    *Source:* `raw/tune/ui/garage/elements/0xc23d7e1b`, `.../0x0491a3cf`, `raw/tune/garage/0xb14050af`,
    `loc.json`.

16. **Rim tabs correction.** `wheels.sc.xml` (`raw/tune/ui/garage/0x800ba57e`, `RimSelectMenu`) sets
    `nav.setFlashArray('tabs', 0..15, …)` with **16 entries** (values 1, 11, 19, 22, 72, 28, 30, 33, 58,
    60, 61, 64, 66, 67, 78, 78) — not 4 tab groups as the prior report's summary said. `cur_tab` matches
    state order 1..15 and `fs_mfr` matches the values 1, 11, 19, 22, 72, 28, 30, 33, 58, 60, 61, 64, 66, 67,
    78 in order (two commented-out stale lines at index 2 and 11 remain in the file). Bike picker sets
    `tabs[0]=80`, `tabs[1]=79`. `garage.xsf` contains `tabs_mc`, `tab1..tab25`, `tabs_count`, `cur_tab`,
    `ShowGarageTabs`, `AnimateGarageTabs`. *Source:* `raw/tune/ui/garage/0x800ba57e` L239–258;
    `decompressed/garage.xsf.bin`. *Rubric:* per-make grouping must have visible active tab, correct count
    badge, and working wrap; our 16 rim families could use the same brand-tab treatment.

17. **Wheel dimensions:** 5 horizontal categories (`Axle_Menu` Front/Rear/Both, `RimSize`, `TireProfile`,
    `TireWidth`, `RideHeight`) in `wheels.sc.xml`, template 42, prompt 102. Data files (`tune/garage`):
    70 of 72 dimension files share the standard layout (rim size 15–22; profiles 55,60,65,70,75 plus 3 bad
    tokens; widths 225–285 + `tw_100`), 1 file lists profiles 55–75 only, and 1 file (`0x4bc2259f`) is the
    17-size (12–28) / 14-profile / 17-width (195–355) / 15-ride-height superset. **Only the superset contains ride height**
    (`rh+600` … `rh_800`), and 70 files use the placeholder tire-profile tokens `_20`, `tp_25`, `_30` and
    `tw_100` with **no localization keys** (`loc.json` has none of these; profiles otherwise display as
    bare "55", "60"… and widths as `tw_225`→"225"). Localization has `rim_12..28`, `tw_195..355`,
    `rh+100..rh+600`, `rh_600..rh_800`, `rh_0`="STOCK"; duplicate display values exist: `rh_1`="-1" and
    `rh_100`="-1", `rh_2` and `rh_200` both "-2". *Source:* scan of `raw/tune/garage/*` against `loc.json`;
    `raw/tune/garage/0x019bda0c`. *QA takeaway:* token→display-text coverage must be 100 %; no raw
    `_20`/`tw_100` on screen.

---

## 5. Visual style, state telegraphing and polish

18. **Semantic palette, not ad-hoc colours.** GFx colour slots declared in `garage.xsf`: `col_headers`,
    `col_title`, `col_item`, `col_item_locked`, `col_item_sel`, `col_item_sel_locked`, `col_desccription`
    (sic), `col_prompts`, `col_default_hilight`, `col_default_text`, `col_white/black/blue/red/grey`.
    State is expressed by **row colour + state column** (GFx strings `fs_level`, `fs_lock`-family state
    fields `t_level`, `Level :`, `t_owned`, `t_locked`, `level`, `price`, `headers1..7`, `description`).
    2-5 Racer's palette is already semantic (`Ice #69E6FF`, `Alloy`, `Glass`, `Fuel`, `Flare`, `Paper`,
    `Tar`, `Pit`, `Violet` in `GameUi.Custom.cs` L14–15 and `GameUi.Workshop.cs` L9–11), and uses
    `Fuel` for the selected card, `Pit` for inactive, `Ice` for fitted/owned, `Paper` for locked reason
    (`GameUi.Custom.cs` L99–100, L116–118, L131). Audit should verify these roles never collide (e.g.
    Flare accent is also used on every primary button and on badges), and check legibility of the 14–17 px
    option captions over `Fuel` (`Tar` on `Fuel`) and `Pit` (`Paper` on `Pit`).

19. **Tabs/heights/levels are visible chrome in MCLA.** Besides list rows, the GFx movie has
    `template_position`, `template_confboxTabs`, `template_MenuBlades`, `template_Menu_short`,
    `ps_level_meter_mc`, `FillPsmenu_level`, `ShowHeaders`, `ShowDescription`, `ShowTabs`,
    `ShowGarageTabs`, `AnimateGarageTabs`, `fs_measure_*`; `mcForm` files (89 in `tune/ui`) carry per-menu
    `Template`, `CameraIndex`, `Icon`, `ItemHeight` 6/8/11/15, `TopMost 1` confirmations, `SlowMotion`
    0.01. *Inferred:* MCLA animates tab strips and shows a level meter in the performance shop; our
    simpler bench equivalent is the dyno graph in `GameUi.BenchPreview.cs`. For audit/polish: the
    "preview vs installed" two-curve legend (Alloy/Ice) in the dyno is a good pattern to reuse on the
    custom screen for "preview look vs installed look".

20. **Typography / layout facts worth matching.** Condensed bold all-caps labels; 3 type tiers in panel
    (title, row, small print); title/header/item/description/prompt colours separate; prompts in a
    context strip; tiny control glyphs (LS click sound, navigation tick, select click, back softer click).
    2-5 Racer already has a clear type scale (`Face.Disp900/Body700/Body600/Pix` in `GameUi.Custom.cs`
    L107–115, L141–159) and a 5-card horizontal rail. Audit shots should test smallest supported window
    (the code clamps sizes: `size = Clamp(h*.081, 36, 72)`, option font `w<960 ? 14 : 17`, L105–107,
    L146) and long car/option names (`Text.Fit` truncation, L107, L147).

---

## 6. Validation / QA hints found in shipped data

21. **Missing localization references.** Of 193 keys referenced by garage SCXML/elements (desc + quoted
    literals), 32 are absent from English `loc.json`: `G_ChooseRims_DLC` (DLC RIMS tab label),
    `PartSubMenu`, `SCISSORDOOR_MENU`, `G_Brand`, `Exterior Parts`, `FullFixConfirm*`/`EXIT_GARAGE_YES`
    (engine-side?), 15 `whld_am_*` DLC rim display names, plus internal placeholders (`text2`, `' '`).
    `CartRemovalConfirmation` **is** localized = "Remove?"; `Perf_OverBudget_UndoAndExit` =
    "REMOVE PARTS AND EXIT". *Source:* cross-check of `raw/tune/ui/garage/**` vs `loc.json`. *Rubric rule:*
    every visible string token must resolve to non-empty display text; a raw hash/token must fail the shot.

22. **Shipped data bugs to use as failure taxonomy examples:**
    - static "n OF m" labels inconsistent with price order (7 files, §1.5);
    - placeholder option tokens with no loc key in 70/72 tire-dimension files (`_20`, `tp_25`, `_30`,
      `tw_100`, §4.17);
    - catalogue blocks with rows out of index order (254/792), option-key suffix differing from the
      index column in 398/3,235 rows, and static "n OF m" label order disagreeing with price order in
      7 files (§1.5);
    - special-car catalog `0x1834e01a` with string fields (`Rockstar`/`ZEX`) in numeric columns and
      zero-price non-stock rows;
    - 2 aftermarket rims in the car catalogue missing from the UI element and 11 UI element rims absent
      from that car catalogue (§4.15);
    - DLC rims (15) unlocalized (§4.21);
    - camera preset completeness: 4 rig field-count families (376×131, 375×11, 372×10, 169×1) and the
      part rig omits `FOV`/`MenuScale` on all presets (§3.11);
    - dead/commented states still in `main.sc.xml` (`CustomizationAreaMenu` count 16, `PBrandMenu`,
      `Time Of Day`, `Show Off`) and commented `setFlashArray('tabs',…)` lines (`wheels.sc.xml`), evidence
      that copy-pasted shop tables drift.
    *Sources:* measured scans over `raw/tune/garage/*`, `raw/tune/ui/garage/*`, `loc.json`; files cited above.
    *Inferred:* none of these prove the engine failed to guard them; they are what a QA pass should catch
    before display.

23. **How to audit 2-5 Racer's rendered parts without MCLA-style authored meshes.** MCLA fits every car
    with authored per-car part meshes on named anchor bones and a unit wheel space (rims radius 0.5,
    width 0.5, show face −X; see `iso-mcla-data.md` §5.2–5.3) — it does **not** provide a generic fit
    algorithm to copy. For 2-5 Racer's procedural generators, the audit rubric should therefore combine:
    (a) **structural checks** (part exists/bounds intersect body anchor, symmetric left/right, no gap between
    part root and carrier surface, no unintended penetration through neighbouring panels, wheel/arch/ground
    clearance, contact shadow/occlusion present) and (b) **rendered checks at the actual shop cameras**
    plus independent 3/4, side, top, rear angles. Use the UI's own `FocusAngle`/elevation and wheel
    close-up as one mandatory view per category so "good in the rubric but cropped/occluded in the shop"
    cannot pass. Current `PartsSheet.cs` renders rows × options at one angle `--angle`, with `StreetKit`/
    `FullKit` presets and a `baseLook` (L11–15, L21–47) but **no captions/IDs in the image** — add a
    machine-readable manifest (car id, category, option, angle, pass/fail) when using it for the audit.

---

## Actionable for 2-5 Racer audit

1. **Adopt a 5-axis UI rubric (MCLA-benchmarked):** (i) *Hierarchy/context*: breadcrumb, `n / N`, car
   name, credits visible; back/Esc steps exactly one level; unavailable groups/categories hidden via
   `Mods.Fits` not greyed; (ii) *Option readability*: name + price/owned/locked/installed state legible at
   smallest window, no truncation/overlap, consistent order; (iii) *Live preview & framing*: highlight
   immediately previews; part is inside the clear 3D viewport (not under header/rail); category camera
   pans/zooms to the part; car size does not jump across options at fixed angle; inspect/orbit works and
   pauses auto-turn; (iv) *Commit/confirm*: unowned shows item + price + balance-after + Cancel/Buy;
   owned refit is unmistakeable; insufficient-cash and prerequisite locks are visible before pressing Enter
   (not only a toast); no accidental Buy via Enter; (v) *Polish*: semantic colour roles consistent
   (installed/owned = Ice, primary/affordable = Fuel, locked = muted with reason, alert = Flare), hover +
   focus + selected states distinct, no raw enum ids/tokens in any label.
2. **Fix the preview-vs-installed ambiguity** found in `GameUi.Custom.cs`: mark a highlighted-but-not-
   fitted option as "PREVIEW" (and the pill as "Previewing — Enter to fit/buy") while "Installed" stays
   reserved for `installed[cat]`. Keep the stock-silhouette framing in `GameUi.Turntable.cs` (good
   anti-jitter property) and add it as a regression check.
3. **Add per-category framing presets** rather than one global elevation: data table per `ModCategory`/
   `ModFocus` with {angle, elevation, zoom factor, look-at offset} (MCLA part rig: 4.6–5.5 m, front-low
   −0.025 incline, hood high 0.315, side 0.075 low, rear/spoiler mild incline, part-specific look-at
   offsets; panel anchor flips opposite the camera). Start with lowering `Side` elevation and a modest
   front/rear zoom/pan derived from `CarFit`; keep Wheel axle close-up.
4. **Label & catalog validation in CI** (cheap, catches MCLA-class bugs): every option/category id displayed
   has non-empty text; no duplicate names per category; option order is stable and labels not derived
   from a static rank when prices vary; every option index reachable and wrapping; rim-family/tire/tyre
   counts match catalog; zero-price/placeholder options flagged. Generate a per-car `customization`
   manifest from `Mods` + `CarFit` and diff against UI-visible lists.
5. **Extend `--parts` (`PartsSheet.cs`) for rubric evidence:** emit a JSON/TXT manifest alongside the PNG
   with car id, category, option index/name, angle/elevation, seed, and the shop camera used; add one
   sheet rendered at exact `FocusAngle`/elevation per category, and one 4-view sheet (3/4, side, rear,
   top) for fit grading; never grade uncaptioned cells by position alone.
6. **Audit-shot coverage:** sample across body types (kei, sedan, pickup, van, supercar, off-roader, bike),
   include cars with missing slots to prove hidden rows, include cheapest/most expensive options, paint
   swatches at both ends of `PaintColors` (39 entries incl. Showroom, `Mods.Catalog.cs` L10–24; MCLA uses
   40-swatch grids + 2D picker), and rim families with distinct widths/offsets. Reference target: MCLA ships ~3–6 options
   per body slot and ~113 rims per car — 2-5 Racer's 5 body styles + 16 wheel families is in the right
   depth band; do not chase more categories, polish the existing ones.
7. **Copy patterns to reuse, not strings:** confirm title/body (item + price + balance), explicit
   insufficient-funds message with cost, mutual-exclusion message (e.g. widebody vs kit parts / workshop
   hardware "Size set in Workbench"), "Remove?" for destructive removal, and a one-line special-ability
   style explainer only where a concept needs it. Do **not** add filler descriptions to every part; MCLA
   does not, and the screen is already dense.
