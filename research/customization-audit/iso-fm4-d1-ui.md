# Forza Motorsport 4 (Disc 1) — customization UI/flow, option copy, preview & QA-polish scout

Date: 2026-12-20. Research-only scout for the 2-5 Racer customization **audit/polish** pass. ISO opened read-only:
`/Users/nicolas/Documents/github/carmodels/games/forza-4/raw/fm4-disc-1.iso` (8,738,846,720 bytes). Nothing was
written to the ISO, the `carmodels` tree, or tracked repo code. Scratch extraction was confined to
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-fm4-d1-ui/` (selective string tables,
small XMLs, `UI.zip` copy; deleted after drafting).

This report **builds on** `research/customization-v3/iso-fm4-disc1-ui.md` (screen layouts, widget measurements,
camera table, texture inventory) and `research/customization-v3/iso-fm4-disc1-data.md` (DB catalogue counts and
fitting mechanism) and does not repeat their pixel-level layouts. It adds what those reports did not dig into:
option/description copy, validation/error/empty-state strings, tuning/paint presentation copy, quantified camera
framing, render-scenario settings, stress/QA hooks, and an audit rubric + concrete 2-5 Racer UI recommendations.

## 0. Sources opened for this report

| Source | Location / ISO offset | What it was used for |
| --- | --- | --- |
| Prior UI scout | `research/customization-v3/iso-fm4-disc1-ui.md` (opened, all 270 lines) | Layout, widget sizes, camera preset table, texture inventory, gap list |
| Prior data scout | `research/customization-v3/iso-fm4-disc1-data.md` (opened, all 227 lines) | DB counts, exception counts, per-car fitting evidence |
| String table archive | `/Users/nicolas/Documents/github/carmodels/games/forza-4/cars/disc1/Media/StringTables/EN.zip` (disc path `Media/StringTables/EN.zip`, 345,738 bytes, 91 LSB2 `.str` members); 17 members extracted selectively with `carmodels/tools/forza_zip.py` + parsed with `forza_names.parse_strings` (`_&token` resolution) | All quoted UI copy in §2–§5 |
| Game DB | `/Users/nicolas/Documents/github/carmodels/games/forza-4/cars/disc1/Media/db/gamedb.slt` (disc path `Media/db/gamedb.slt`, 6,515,712 bytes, SQLite opened `mode=ro`) | `UpgradeAreas`, `UpgradeTypes`, `Upgrades`, `List_Wheels`, `List_UpgradeCarBody*`, etc. |
| UI archive | ISO `Media/UI.zip`, offset 2,342,488,064, 4,388,247 bytes; extracted copy listed (453 members; 141 `scenes/ui4/*.{bgf,bsg,fbf}` triples; 13 customization-related scenes). Member `cameras.xml`, `behaviors/ui4/*.lua`, `misc/colorpicker.xml` read | Scene completeness check, UI camera list, behaviour scripts |
| Camera presets | ISO `Media/UICarTargetCameraPresets.xml`, offset 2,140,764,160, 8,870 bytes | Quantified framing table in §4 |
| Color showcase cams | ISO `Media/Camera/ColorSelectCams.xml`, offset 2,140,155,904, 20,907 bytes | Cut queue, fades, DOF/motion blur, car pose keys |
| Render scenarios | ISO `Media/RenderScenarios/UI_Car.xml` (offset 2,139,414,528), `UI_Homespace.xml` (2,139,412,480), `UI_Showroom.xml` (2,139,408,384), `UI_NoCar.xml` (2,139,410,432), each 150–212 bytes | Preview shader/damage/tiling settings |
| Photo-mode limits | ISO `Media/Camera/ShowroomPhotomode.ini`, offset 2,140,110,848, 183 bytes | Free-cam limits in the showroom |
| Livery stress config | ISO `Media/GameTunableSettings/LiveryStressOptions.xml`, offset 2,140,004,352, 2,680 bytes | QA stress-fixture evidence |
| 2-5 Racer UI code | `csharp/src/Racer.Game/Ui/GameUi.Custom.cs`, `GameUi.Bench.cs`, `GameUi.BenchPreview.cs`, `GameUi.Turntable.cs`, `GameUi.PartIcons.cs`; `csharp/src/Racer.Core/Mods.cs`, `Mods.Catalog.cs`, `Mods.Livery.cs` | Gap analysis for the "Actionable" section |

UI layout facts attributed to the prior report are cited as **[prior UI §x]**; everything else below was verified in
this pass. Items marked **inference** are interpretations not confirmed at runtime.

---

## 1. What a customization screen must communicate (observed in FM4)

1. **State before purchase is explicit and localized per card.** Upgrade Shop cards carry 30×30 corner badges:
   `stock_Icon`, `Owned_Icon` (check-mark), `Installed_Icon` (wrench), padlock, plus `CarFront_Icon` / `CarBack_Icon`
   for axle-specific parts [prior UI §1.3, §4.1]. The price bar switches its bound text between `TEXT_CREDITS` (price),
   `TEXT_OWNED`, and `TEXT_INSTALLED` [prior UI §4.1]. String tables corroborate the vocabulary:
   `OWNED`, `INSTALLED`, `REQUIRED UPGRADE`, `RECOMMENDED UPGRADE`, `PRICE`, `AVAILABLE CREDITS`, `INSUFFICIENT CREDITS`
   (`UpgradeWizard.str`, `Upgrades_flow.str`; tokens listed in §2–§5).
2. **Every action has a verb + object + price in its confirmation.** `UpgradeCar.str` members (EN.zip):
   `Do you want to purchase and install {0} for {1}?`, `Do you want to sell {0} for {1}?`,
   `Do you want to reinstall {0}?`, `Do you want to uninstall and sell {0} for {1}?`; action labels
   `INSTALL`, `BUY AND INSTALL`, `SELL`, `SELL PART`, `REMOVE AND SELL PART`. The install dialog shows
   `PREVIOUS` vs `NEW` columns for `WEIGHT`, `PEAK POWER`, `LATERAL G'S`, `CLASS` with delta arrows, plus `PRICE`
   and `AVAILABLE CREDITS` [prior UI §4.2].
3. **The car is the hero and the preview is clean.** All customization/scene render scenarios load the clean UI car
   shader with damage off: `UI_Car.xml` and `UI_Homespace.xml` set `CarShader=shaders_ui`, `CarDamage=0`,
   `CarDamageTextures=0`, `TilingScenario=0`, `UITilingScenario=0`; `UI_Showroom.xml` uses `shaders_slod` with the
   same zero damage/tiling; `UI_NoCar.xml` is tiling-only for no-car screens (all four opened from ISO, §0 table).
   The 3D car draws on the upper two-thirds of the 1280×720 canvas; shelves/panels are dark translucent bands
   occupying the top bar, upper-left info card, right stat column, and bottom ~135–170 px [prior UI §4.1, §4.4, §4.7].
4. **Keyboard/controller glyph hints always visible.** Bottom help bars are 1280×68 footers with a `HELP_BUTTON_BAR`
   of up to 7 buttons, each 32×32 logo + 10 px label [prior UI §4.4]; scene text uses LB/RB tab hints, A confirm,
   B back, X/Y help icons [prior UI §5]. `ControllerActions.str` lists 15 action labels (e.g., `Camera`, `Free Look`).
5. **Adjacent tabs peek the next category.** Shelf tabs show `TAB_PREV` / `TAB_CURRENT` / `TAB_NEXT` names with
   LB/RB arrows [prior UI §4.4, §5]; area descriptions carry contextual tips such as "Press the RB button to go to
   CONVERSION" (`UpgradeAreas.str`, token 60475/60731 in §2).

---

## 2. Option catalogue and description copy (DB + string evidence)

Counts re-verified read-only against `gamedb.slt`: `UpgradeAreas` 7 rows, `UpgradeTypes` 46, `Upgrades` 204,
`List_Wheels` 583, `List_UpgradeCarBodyFrontBumper` 1,328, `List_UpgradeRearWing` 1,190,
`List_UpgradeRimSizeFront` 1,822. The tables store localization tokens (`_&NNN`) resolved through the matching
`*.str` tables in `EN.zip` (tokens masked `& 0xFFFF`).

6. **FM4 uses a two-level explanation model.**
   - *Part-type description* (`UpgradeTypes.Description`): 46 rows, 115–454 characters, mean 235. It explains what
     the part is and what upgrading does (e.g. Front Bumper: "Front bumper upgrades range from purely cosmetic to
     fully functional and have the potential to increase load over the front wheels by adding downforce. In
     addition, downforce from Race bumpers is fully adjustable, which is useful when tuning for a specific track.").
   - *Option-level description* (`Upgrades.Description`): 204 rows, 5–370 characters, mean 127. Pattern for
     tiers: `Install a <street|sport|race> <part> to <effect>. This upgrade provides a <mild|medium|major>
     performance increase.` Examples resolved from `Upgrades` (TypeId 24/25/26/27/28):
     Stock = `Install stock front bumper.`; Street = `Install a street front bumper to improve airflow. This upgrade
     provides a mild performance increase.`; Sport = `Install a sport front bumper to increase the load over the
     front wheels. This upgrade provides a medium performance increase.`; Race = `... by adding ADJUSTABLE front
     downforce. ... major performance increase.`; Remove = `Remove the front bumper from your car.`
   - This matches FM4's UI: selecting a card updates the 400×240 part render, description, optional dyno graph,
     price/PI and stat bars [prior UI §4.1, §5]. **Takeaway:** the card carousel is cheap to scan, while the info
     card carries the *why* for the focused option; both levels of copy exist and are separate fields.

7. **The option set is deliberately uneven per part type — the catalogue tolerates missing tiers.**
   - Front Bumper / Rear Bumper / Rear Wing: levels 0–4 = Stock, Street, Sport, Race, Remove (Rear Wing's remove
     label is `Remove Wing`; rear bumper remove is `Remove Rear Bumper`).
   - Side Skirts: only 3 rows — Stock (0), Street (1), Remove (4); no Sport/Race rows in `Upgrades`.
   - Hood: only 2 rows — Stock (0), Street (1) ("Install a lightweight hood to reduce overall weight and improve
     performance."). No remove option.
   - Rim Style: 2 rows — `Alternative Rim Style` at Level −1 ("Install an alternate rim type to fit your style and
     performance goals. ... This upgrade unlocks the FRONT RIM SIZE and REAR RIM SIZE options.") and `Stock Rim
     Style` at Level 0.
   - Front Rim Size: 9 rows — Stock (0) + `Upgraded Front Rim Size` at levels 1–8, and **all eight share the same
     description text** while the actual diameter differs per row/car in `List_UpgradeRimSizeFront`
     (`FrontWheelDiameter`, 14–24 in aftermarket [prior data §"Rim-size"]). **This is a copy-quality flaw to avoid,
     not to imitate:** the UI should insert the actual value (diameter, width, offset, gap) per option.
   - Body Kit (Conversion area, TypeId 38): Stock (0) + `Wide Body Kit` (1): "Install a wide body kit to increase
     aerodynamics. Kit may include front and rear bumpers, spoilers, and side skirts." The type-level description
     warns: "Some upgrades on your car's current body will not apply to the new body kit. As a result, your car's
     handling may actually decrease. Even with a body kit you may not win races..." (`UpgradeTypes.str`
     token 502). This is a model for **honest trade-off copy** on widebody/body-kit parts.
   - In `List_UpgradeCarBody*` the stock row is not always Level 0: FrontBumper has 399 stock rows at Level 0 and
     104 at Level 3; RearWing has 395 at Level 0 and 108 at Level 3 [prior data §"Visual body-part catalogues"].
     **Inference:** UI must key "stock" off `IsStock`/`PartsStringId`, not `Level`.

8. **Area/type copy carries contextual tips and invariants.**
   - `UpgradeAreas.str` (7 areas) includes: Conversion tip "Upgrades applied to your current engine and drivetrain
     will not transfer to any new engine or drivetrain you swap into your car."; Drivetrain tip "Press the RB button
     to go to CONVERSION, where you can perform advanced drivetrain swaps."; Tires and Rims tip "Quick Upgrade will
     never change your rim style or rim size."
   - Similarly, the Quick Upgrade area description states the automatic-selection rule in `UpgradeWizard.str`
     (token 59021): "With Quick Upgrade, Forza will automatically calculate which upgrades you can afford based on
     your credit balance, and then instantly apply them to your current car."
   - **Takeaway:** each screen/category can state one invariant or tip in plain language; this doubles as an
     audit-able spec ("does the screen tell the user X?").

9. **Paint/livery copy is action-oriented and gives reasons.** `Livery.str` (116 strings, EN.zip) includes:
   `Paint Body`, `Paint Hood` ("Paint your car's hood."), `Paint Mirror` ("Paint your car's mirrors."), `Paint Rims`,
   `Paint Wing` ("Paint your car's rear wing."), `TINT OPACITY`, `COLOR FINE TUNE`, shelf names `NORMAL COLORS`,
   `METALLIC COLORS`, `SPECIAL COLORS`, `MANUFACTURER COLORS`, `PREVIOUS COLORS`, plus per-layer actions
   (`APPLY A VINYL SHAPE`, `APPLY A MANUFACTURER DECAL`, `CHANGE VINYL SHAPE`, `CHANGE MANUFACTURER DECAL`,
   `CHANGE COLOR`, `CHANGE POSITION`, `EDIT LAYER`, `NEW LAYER`, `CREATE LAYER`, `CREATE NEW LAYER GROUP`, `EDIT GROUP`,
   `UNGROUP`, `DELETE ALL LAYERS`, `COPY LAYERS`, `PASTE`, `STAMP`, `SIZE`, `SPIN`, `SKEW`, `ANGLE`, `OPACITY`,
   `COLOR FINE TUNE`, `HIGHLIGHT ALL LAYERS`, `UNHIGHLIGHT ALL LAYERS`, `EDIT SELECTED LAYERS`,
   `INSERT ALL FROM RIGHT/LEFT SIDE`, `SAVE VINYL GROUP`, `SAVE TO CURRENT CAR`, `SAVE TO DESIGN CATALOG`,
   `SAVE LAYER GROUP`, `LOAD GROUP`, `LOAD A LAYER GROUP`).
   - Car-specific availability reasons exist as full sentences (§3). UI texture inventory confirms the paintable-part
     set (Body, Rim, Hood, Caliper, Mirror, Wing + Spray) [prior UI §1.3, §2.3].
   - `Livery.str` token 55186 explains the layer model inside the UI: "Each side of the car consists of several
     layers. A single vinyl or decal represents one layer. The layers are numbered, and the higher-numbered layers
     always appear on the car over the lower-numbered layers." No layer cap is hard-coded in that string; the
     stress config uses `MaxLayers="400"` (§6).

---

## 3. Flow state, validation and error copy (QA hints)

These are resolved strings from the EN.zip tables opened in §0 (tables named in parentheses); they enumerate the
edge cases FM4 considered worth dedicated UI copy. Treat them as a ready-made **copy/validation checklist**.

10. **Preconditions and locks.**
    - Prerequisite: `{0} upgrade is required before buying the {1} upgrade.` (`UpgradeCar.str` token 14132).
    - Locked car design: "The design for this car has been locked. Opening it in the decal editor will erase the
      current design. Do you want to erase the current design and continue?" (`Livery.str` 42324); "Locked Design"
      (46810); locked vinyl group cannot be used: "You cannot use this vinyl group because it is locked. To use your
      design, choose Apply Decals and then select an empty layer." (`Livery.str` 14217); locked layers block mirroring:
      "You cannot insert and mirror all layers from the other side because it contains design groups that are locked
      and cannot be modified." (`Livery.str` 49765).
    - Setup ownership/credits: "This setup file contains an upgrade that you don't own. The cost for the upgrade is
      {0}. Unfortunately, you don't have enough credits to buy it." (`Tuning.str` 24183); similar plural variant at
      559.
11. **Car-specific unavailability gets a reason, not a dead option.**
    - "This car's hood cannot be painted." (`Livery.str` 19151)
    - "This car's rims cannot be painted because they are stock. To paint the car's rims, upgrade them to aftermarket
      rims." (`Livery.str` 24974)
    - "This car's rims cannot be painted because they are chrome. To paint the car's rims, install rims that are not
      chrome." (`Livery.str` 23921)
    - "This car's mirrors cannot be painted because they are made of chrome or plastic." (`Livery.str` 38262)
    - "This car does not have a wing or it cannot be painted." (`Livery.str` 64398)
    - DB exception tables show why these exist: `CarExceptions` has `NoMirrors` 104, `NoWindows` 4, `NoHood` 19,
      `NoPaintableWing` 0 [prior data §"Visual body-part catalogues"]; body slots are sparse per car (397/503 front
      bumper, 162/503 rear bumper, 134/503 skirts, 107/503 hood, 391/503 wing have ≥1 non-stock option) [prior data
      same section]. **Inference:** for 2-5 Racer the equivalent is "category does not apply to this car/part" with
      a human-readable reason and the prerequisite ("Fit aftermarket rims first" etc.), never a silently empty list.
12. **Destructive actions and unsaved state are confirmed.**
    - "All layers will be deleted. Do you want to continue?" (`Livery.str` 42573); "Are you sure you want to erase the
      paint and decals on this car?" (`Livery.str` 54342); "This will overwrite the current design on your car. Are
      you sure you want to apply this new design?" (`Livery.str` 48965); "This layer is already filled. Do you want to
      override its content with a new vinyl or decal?" (`Livery.str` 49554); "You have not saved your work. All
      unsaved changes will be lost. Would you like to save?" (`Livery.str` 59037).
    - Tuning: `Are you sure you want to reset to the default tuning setup?` (`Tuning.str` 52987); `SETUP CHANGED`
      (16175) + "Your current setup has been changed. Would you like to apply it now?" (48246); "Would you like to
      reset to default anyway?" (16807); success toasts `Car setup file loaded and applied successfully.` (47597),
      `Default tuning setup loaded and applied successfully` (`Tuning_new.str` 38472); error titles `LOAD FAILED`
      (62805), `SETUP FILE LOCKED` (29110), `ILLEGAL SETUP` (51646), `SETUP CHANGED` (16175).
13. **Capacity/format errors are explicit.**
    - "You need at least two layers in a group." (`Livery.str` 7392); "There are not enough layers available for
      pasting, inserting, or stamping." (`Livery.str` 16279); "You cannot save a group that includes manufacturer
      decals. Please remove all manufacturer decals before saving the group." (`Livery.str` 4290); "The vinyl group
      could not be loaded because it's invalid or corrupted." (`Livery.str` 5102); "Failed to apply design from
      design catalog." (`Livery.str` 8439); "Wrong car setup version number or bad data encountered. Please delete
      the selected car setup file." (`Tuning.str` 38301).
14. **Wizards and guided flows never dead-end silently.** `UpgradeWizard.str` (EN.zip) includes terminal and partial
    states: `Your car is already optimized for {0} class.`; `No new parts to install.`; `NO RECOMMENDED UPGRADES`;
    `You don't have enough credits to buy a part.`; `You don't have enough credits to optimize for {0} class. {1}
    {2}`; `Unable to optimize your car for {0} class. {1} {2}`; `Unable to downgrade car class from {0} to {1}.`;
    `However, you have part(s) that can be installed.`; `However, there is a part you can still buy and install.`;
    `No new upgrades found due to insufficient credits.`; `Are you sure you want to buy and install all parts found
    for {0}?`; `Are you sure you want to install stock and purchased parts found?`. Row copy uses columns
    `MANUFACTURER & SECTION`, `PRICE`, row tags `REQUIRED UPGRADE`, `RECOMMENDED UPGRADE`, `OWNED`, `DOWNGRADE`.
    Recommendation: our custom screen and Bench should likewise enumerate every terminal state ("already installed",
    "not enough cash", "prerequisite missing", "no fitting option for this car") — the current Racer `status` /
    `Prerequisite` strings are the seed for this (`GameUi.Custom.cs:32-46, 95-100`).
15. **Confirm dialogs should carry price, balance and expiry/delta.** FM4 prompts put the exact price in the sentence
    and the dialog also shows `PRICE`, `AVAILABLE CREDITS` [prior UI §4.2]. Current 2-5 Racer modal
    `DrawCustomConfirm` (`GameUi.Custom.cs:168-182`) shows price and balance after purchase and the "Owned for this
    car. Refit free." note, but no part delta (weight/power/grip/class). Bench quote modal shows job, cost, labour,
    balance and countdown (`GameUi.Bench.cs:266-278`) — closer to FM4's informative confirm.

---

## 4. Previews, camera framing and render polish

16. **Framing table computed from `Media/UICarTargetCameraPresets.xml`** (positions in metres reviewed from the
    27-preset file already transcribed in [prior UI §3]; distance/azimuth/elevation/span below were computed from
    those raw values; azimuth 0° = pure side, 90° = dead-on front/rear; elevation is camera Y above/below car origin;
    `span` = 2·dist·tan(FOV/2), the horizontal world width visible at the car centre, useful for scaling):

    | Preset | dist (m) | az from side | elev | FOV | centre span | intent |
    | --- | ---: | ---: | ---: | ---: | ---: | --- |
    | `Upgrades_Main` (also `WheelStyle`, `Engine_*`, `Drivetrain`, `Flywheel`) | 5.63 | 0.5° | −4.2° | 23.5° | 2.34 m | whole-car narrow side lens; wheels judged on silhouette |
    | `Upgrades_FrontBumper` | 4.47 | 57.1° front | −5.4° | 23.5° | 1.86 m | low front 3/4 close-up |
    | `Upgrades_Hood` | 4.26 | 53.0° front | +15.8° | 23.5° | 1.77 m | high front 3/4 looking down |
    | `Upgrades_RearBumper` | 4.75 | 49.6° rear | −5.0° | 23.5° | 1.98 m | low rear 3/4 |
    | `Upgrades_RearWing` | 4.39 | 57.5° rear | +14.5° | 23.5° | 1.83 m | high rear 3/4 |
    | `LiveryMainMenu` | 5.90 | 0.0° | +0.6° | 29.7° | 3.13 m | side intro |
    | `LiveryPaintMenu_Body` (Hood/Brakes/Mirrors/Rims/Tint/ColorSelect preset similar) | 5.97 | 0.5° | −1.9° | 36.7° | 3.97 m | paint orbit, zoom enabled, yaw limits −0.030…1.312 rad per [prior UI §3] |
    | `LiveryPaintMenu_Wing` | 4.14 | 89.8° (rear) | +29.6° | 36.7° | 2.75 m | rear-high wing view |
    | `LiveryLayerSelect_Front` / `Back` | 4.13 / 4.14 | 89.3° / 90.0° | −5.0° / −4.6° | 27.2° / 29.2° | 2.00 / 2.16 m | face-on decal projection |
    | `LiveryLayerSelect_Left` / `Right` | 5.66 / 5.44 | 0.2° / 0.3° | −2.2° / −2.4° | 32.2° / 36.7° | 3.27 / 3.61 m | side face-on |
    | `LiveryLayerSelect_Top` | 5.42 | 5.4° | +78.6° | 35.0° | 3.42 m | top face-on, no zoom |
    | `LiveryLayerSelect_Wing` | 4.43 | 89.4° | +41.3° | 28.7° | 2.27 m | wing close-up |
    | `ColorSelect` / `PhotoMode` | 3.90 / 3.99 | 0.7° / 5.0° | −2.2° / −4.6° | 45° | 3.23 / 3.31 m | wide hero views, free orbit/zoom |

    **Observations (verified numbers, framing intent inferred):**
    - Upgrade browsing uses one *narrow* 23.5° lens so the part fills ~1.8–2.3 m of center span; generic categories
      keep the whole-car side view, while each aero slot gets a dedicated preset at **≈50–57° off side** and
      **+15° elevation for hood/wing vs −5° for bumpers**. The elevation sign matches the part's location (high
      parts seen from above, low parts from below eye-level) — directly applicable to Racer's `ModFocus`
      (`Front`, `Rear`, `Top`, `Wheel` in `GameUi.Custom.cs:57-65`).
    - **WheelStyle does not move the camera** (identical to `Upgrades_Main`): rim changes are judged in context on the
      whole-car side silhouette, not zoomed into a fender [prior UI §3 confirms identical vectors].
    - **Paint browsing widens FOV from 23.5° to 36.7°, backs off to ~6 m, and enables yaw orbit + zoom** [prior UI §3
      range values]; the selected paint chip strip sits at the very bottom over a 93 px shelf while the car stays the
      bright subject in the upper canvas [prior UI §4.4].
    - **Decal placement switches to fixed face presets** (front/back/left/right/top/wing) so a projection is
      unambiguous; zoom is off for `Top` (where orbit would be disorienting) and `Wing`, on for the four sides
      [prior UI §3 table `allowZoom`]. All side/face presets restrict tilt to roughly ±60–72° [prior UI §3].
    - Framing is **stable while browsing options**: `Upgrades_Main` preset is shared by all generic areas, and the
      camera changes only when the user switches part type/area [prior UI §3]. In 2-5 Racer the existing custom
      camera already eases to `FocusAngle` with a time-constant ~0.1 s (`GameUi.Custom.cs:67-75`) and the turntable
      frames the stock silhouette so adding parts cannot make the car shrink (`GameUi.Turntable.cs:36-46`).

17. **Color showcase camera polish (separate cinematic, not browsing).** `Media/Camera/ColorSelectCams.xml`
    (`<Cams CutQueueType="Time" NumCams="10">`) is a 10-camera cut queue starting at 0 s and resetting at 77.899971 s
    (last cam `StartCut` 67.890175 s). Each `<Cam>` has `FadeInOptions`/`FadeOutOptions` with `CurveType="S"`,
    durations 1.499999–2.499998 s, black color RGBA(0,0,0,0); `<PostEffectsAnim DOFMode="Manual">` keys (e.g.
    cam 0 `MotionBlurAmount="0.150000"`, `FocalDistance=2.5`, `FocalMaxBlur=0.5–4.0`; headlight target cam has
    `FocalLength=2.75`, `FocalMaxBlur=4.55`, vignette alpha 0.504); `<CarPositioning>` keys animate car yaw/steer
    (cam 0 `CarYaw="0.541593"`, `CarSteerAngle="-0.354000"`). Cam 0 rotates CarSpace yaw −138.70°→−147.95° with FOV
    23.25°→22.45° over 15 s; cam 1 uses `RotAnimType="TargetPart" RotAnimPartToTarget="headlightL"` with FOV 13.0→11.75°.
    **Polish recipe:** slow 1–3° FOV/yaw drift, S-curve fades of 1.5–2.5 s between cuts, shallow-vignette + DOF on
    close detail shots. **Do not** use this for option browsing, where the camera must stay stable and input-latency
    must be immediate [prior UI §3].
18. **Free-cam limits in showroom/photo mode** (`Media/Camera/ShowroomPhotomode.ini`, opened from ISO):
    `CollisionSphereRadius 0.65`, `Ceiling 1.92`, `Floor 0`, `MaxDistance 5`, `MinPitch -50`, `MaxPitch 20`,
    `MinFOV 22.5`, `MaxFOV 60`, `CollisionFixIterations 2`, `CollisionPullbackNormalExtension 0.002`. Useful bounds
    when adding an inspect/orbit mode: pitch clamp asymmetric (more upward look from below) and max distance 5 m
    keeps the car on a showroom floor; prevent camera going under `Floor 0`.
19. **Preview background/lighting cues.** Upgrades/Part icon cards are greyscale 3D part renders on white→light-grey
    gradient rounded cards (220×123, LG 400×240) [prior UI §1.3, §4.1]; the 3D stage is a dark neutral showroom with
    a bright car; part-type medallions are glossy black circular badges with orange-red ring (#d04010/#c02000 range)
    and white pictogram [prior UI §4.1]. The UI archive also ships a `shlightsettings.xml` (spherical-harmonic light
    constants: SH top/bottom RGB 0.25, SH dir RGB 0.90, env-map top/bottom 1.0) and `cameras.xml` (9 fixed UI
    cameras, 176×120×−0.5 to −233×56×184-style positions) — background/skybox/UI render setup, not per-part logic.
    **Takeaway for procedural game:** generate part thumbnails from the same clean renderer with a neutral studio
    light rig and grey gradient card; that gives catalogue-grade legibility without bespoke art.

---

## 5. Paint, livery and tuning presentation details worth copying

20. **Paint picker presentation** [prior UI §4.4, built from decoded BSG/FBF]:
    - 56-chip narrow shelf strip (16×31 px colored chips, 2 px gaps, 24×39 highlight + 26×41 frame on current chip);
      chips stack primary/secondary/stripe quads so two-tone and stripe composition is visible *before* selection;
      `NAV_POSITION_INDICATOR` acts as scrollbar; 3-slot shelf tabs `Normal / Metallic / Special / Manufacturer /
      Previous Colors` with LB/RB.
    - Grid mode for custom colours: 199 chips at 45 px pitch (2 rows), with a 41×106 multi-stop grey metallic
      gradient strip `C_LIV_PaintGrid_Metallic` overlay used to preview metallic sheen.
    - Current custom chip displayed large (60×103 + stripe quad + highlight) and a `CLEAR_COLOR` slot; `misc/colorpicker.xml`
      in `UI.zip` holds 400 legacy `<Cell>` entries (241 `visible="True"` with negative ARGB ints) — legacy palette data.
    - Color fine tune: three stacked 292×18 sliders Hue (rainbow `C_LIV_Spectrum`), Saturation (spectrum + checker
      tint opacity + white overlay), Brightness (gray ramp + black overlay), each with 20 px live value readout,
      10 px label, side darkening guards, and a **slider history marker** (`Slider_History` 100×18 with 4×100 FG
      marker over 6×100 BG) showing the previous/current thumb? (marker implies a notable value; exact semantics
      unverified) [prior UI §4.5]; second tab `Tint Opacity` with checker bar; prev/current color chips shown side by
      side.
    - Testable polish rules from this: color changes must be visible on the 3D car while browsing (no opaque panel in
      upper 2/3), chips must render all channels (primary/secondary/stripe), unavailable paint-part tabs must be
      greyed with a reason (§3).
21. **Livery editor presentation** [prior UI §1.2, §4.6, §5]:
    - `508_c_liv_vinyl_select`: 8×5 grid of 100×100 tiles, each with a live 3D `CUSTREND_MODELRENDERER` preview
      (40 visible tiles), 137 px column pitch / 77 px row pitch, top tab control with LB/RB, vertical rotated
      50 px screen title, 1109×384 grid background with frame lines, focus frame `C_LIV_GRID_ITEM_FOCUS`, help bar.
    - `506_c_liv_layer_select`: clipboard panel with animated scrolling rows (layer number + live 3D vinyl preview +
      `NEW LAYER` placeholder), pagemark; exact row pixel sizes unverified [prior UI §7].
    - `507_c_liv_position`: large X / Y readouts (20 px bold values) with chevron nudges, shelf tabs.
    - Surfaces: `LEFT SIDE`, `RIGHT SIDE`, `TOP/HOOD`, `WING`, `FRONT BUMPER`, `REAR BUMPER`; higher-numbered layers
      always render above lower ones (quoted layer explanation in §2 item 9).
    - **Takeaway:** give every layer/transform a live preview in the list *and* the 3D car; expose numeric
      readouts for position; make success/failure copy explicit (§3); verify with a 400-layer stress fixture (§6).
22. **Tuning presentation** (`Tuning.str` 144 strings; `Tuning_new.str` 97; scenes `540_i_tun_change_setup`,
    `UI4/Tuning` icons in `Media/UI/Textures.zip` [prior UI §1.2–1.3]):
    - Categories/labels: `TIRES` (Tire Pressure, Tire Compound icon), `GEARING` (Final Drive, Forward Gears),
      `ALIGNMENT` (Camber, Toe, Front Caster), `ANTI-ROLL BARS` (Front/Rear), `SPRINGS` (Springs, Ride Height, Bump
      Stiffness, Rebound Stiffness), `BRAKING` (Balance, Braking Force), `AERO` (Front/Rear Downforce),
      `DIFFERENTIAL` (Accel/Decel, AWD center split). Sliders use `Tuning_Slider_BKG` 170×32 and
      `Slider_Back_Button_ON/OFF/HILITE` 85×32 [prior UI §1.3].
    - **End-point labels and qualitative anchors**: `SOFT`/`STIFF`, `NEGATIVE`/`POSITIVE`, `IN`/`OUT`, `LOW`/`HIGH`,
      `FRONT`/`REAR`, gear ordinals `1st`..`8th`, mode words `ADJUSTABLE`/`NON-ADJUSTABLE`, LSD `1-WAY`/`1.5-WAY`/
      `2-WAY`, units `PSI`, `RPM (x1000)`, `MPH`, `DOWNFORCE`, `POWER`, `TORQUE`, `SPEED`, `CORNERING`. A long
      (≈450–1000 char) explainer exists per dial/category (e.g. tire pressure 53357/55917, damping 20891/23451,
      camber 21864, toe 45846, caster 17255, final drive 41522, gear ratios 48689, downforce 29551, differentials
      50206/50334/50974). These explain trade-offs and failure modes ("too much downforce can cause excessive drag,
      which decreases maximum speed, and increases tire wear and fuel consumption").
    - **State/feedback**: `SETUP CHANGED` banner and modal "Your current setup has been changed. Would you like to
      apply it now?"; separate `RESET DEFAULT`/`RESET DEFAULT UPGRADES` with confirmation and an illegal-setup
      explanation; save/load with success toasts and failure titles; ownership cost dialog when loading a setup with
      unowned parts (§3); `ILLEGAL SETUP` for event-class restrictions.
    - **Dyno presentation**: Upgrade Shop `DynoGraph` is hidden until relevant and has `POWER (hp)` and
      `TORQUE (lb-ft)` Y axes, `RPM (x1000)` X axis, grid lines [prior UI §4.1]. 2-5 Racer's Bench already renders
      a two-curve installed-vs-preview drive-force dyno (`GameUi.BenchPreview.cs:10-41`), which matches the spirit.
    - **Takeaway:** each slider/dial should show label, value+unit, endpoints, "modified from stock/default" state,
      and a one-paragraph explainer (ideally with the audit-relevant guidance "lowering too far bottoms out").

---

## 6. QA / stress-test hints found on disc

23. `Media/GameTunableSettings/LiveryStressOptions.xml` (opened from ISO) is a shipped **livery stress-test configuration**
    for a *player/community livery* workload: `<Options MaxLayers="400" SizeMean="0" SizeStdDev="0.5">` with nested
    layer groups `<Groups Depth="1" MinChildGroups="1" MaxChildGroups="3" PercentLayersInChildGroups="90"/>`,
    `<Groups Depth="2" MinChildGroups="0" MaxChildGroups="2" PercentLayersInChildGroups="20"/>`,
    `<Groups Depth="3" MinChildGroups="0" MaxChildGroups="0" PercentLayersInChildGroups="0"/>`; plus weighted
    `VinylsToUse` and `DecalsToUse` lists (ids + probabilities + comments naming shapes/brands). **Inference:** this
    was used to generate worst-case designs for performance/memory validation. **Borrow:** add a deterministic
    "stress" fixture for 2-5 Racer that stacks max vinyl/decal layers, extreme transforms (scale/rotate/offset/opacity),
    all panel colours, and a full body kit + wheels/tyres, then renders a contact sheet and asserts no crashes,
    no missing parts, and per-frame time budget.
24. **Data exceptions make good regression fixtures.** From DB tables [prior data §"Visual body-part catalogues",
    §"Rim-size"]: cars with no hood/non-paintable parts (`CarExceptions`: 104 no-mirror, 19 no-hood, 4 no-window),
    cars with zero body options per slot (e.g., 503−397=106 without front bumper option, 396 without rear bumper,
    369 without skirts, 396 without hood, 112 without wing), 17 shared stock wheel IDs, 111 rim offset rows
    (`WheelNormOffsets` −0.065…+0.080), 30 `WheelExceptions`, 4 `BrakeDrawOffset=-0.05`, stock rows at Level 3 in
    FrontBumper/RearWing, `NoPaintableWing=0`. Every one of these is a concrete "random car" sample bias to include in
    the audit protocol (sample at least one car from each exception set, not only the 313 standard ZIP cars).
25. **Known FM4 data blemishes to avoid copying** (verified §2, §4): `List_SpecialColors` has 102 rows where display
    names are largely blank/placeholder in EN [prior UI §2.3]; all 8 upgraded rim-size descriptions are identical
    despite different diameters; `List_Colors`/`Combo_Colors` can have 1–22 factory colors per car (mean 5.9)
    [prior data §"Paint and color catalogue"]. Audit rule: **no placeholder tokens, no blank display names, no
    duplicate description text across options that differ quantitatively** — require the actual value in the copy
    (e.g., "18 in front rim (+2 in) · 225/40R18 tyre · ET +35 · arch gap 12 mm").

---

## 7. Proposed audit rubric additions (what to borrow from FM4's own UX surface)

The image-based Jev rubric in the brief covers attachment/blending fit. Add a **UX/catalog gate** alongside it so
each part×car×state is checked on what the player actually sees and reads. Proposed gates (each pass/fail per
sampled item; all are recommendations, not FM4 facts):

- **A. Applicability & copy** — For every `(car, category)`: either ≥1 selectable option, or the screen shows a
  human-readable reason (FM4 style: "This car's rims cannot be painted because they are stock…" → ours: "Fit
  aftermarket rims first"). Every category has a 1–2 sentence description; every option has its own description
  naming the concrete change/value; no blank/placeholder names; no identical copy across quantitatively different
  options; trade-off warnings on wide-body/race parts (`UpgradeTypes.str` 502 model).
- **B. State clarity** — Card/focus shows installed vs owned/refit-free vs buy-price vs locked + reason; top status
  line matches the card; confirm modal states exact price, balance after purchase, and previous-vs-new deltas; locked
  CTA cannot misleadingly look enabled; countdown/quote expiry (if kept) is visible.
- **C. Framing/preview** — For each `ModFocus`: subject part fully inside frame, not clipped by HUD panels, occupies
  a consistent target area across options, car stays clean (no damage/dirt in customization preview), stable
  silhouette framing between options (`GameUi.Turntable.cs:36-46` principle), camera transition completes smoothly
  (ease not cut), wheels judged on whole-car side like FM4 `Upgrades_WheelStyle`, low parts from slightly below and
  high parts from above (`Upgrades_*` table §4 item 16), orbit/zoom available where helpful and bounded.
- **D. Fit/attachment/blending** (core Jev image rubric; add taxonomy from FM4 edge cases) — missing/vanished part,
  floating (visible gap/shadow line), penetrating adjacent panel, z-fight shimmer, asymmetric/left-right mismatch,
  wrong variant shown for car (e.g., part sized for another body style), intersects wheel/arch/ground, colour/material
  seam mismatch. Include the sparse/no-option cars and exception cars from item 24 in sampling.
- **E. Livery/paint/tuning presentation** — Chips/layer rows/tiles show a live preview (2D chip composition and 3D
  car); slider/dial shows value+unit+endpoints+explainer; "modified from default" state and reset prompt exist; layer
  count/capacity and filled-slot/override messaging exist; invalid/corrupt save or expired quote produces explicit
  copy rather than silent no-op; success toasts explicit.
- **F. Persistence & stress** — save/reload, buy→refit free→sell/remove, quote expiry, 400-layer-style stress fixture
  (item 23), low-end resolution 800×520 (Racer already clamps sizes at `w<960`, `GameUi.Custom.cs:146`) and 1280×720.

**Sampling protocol suggestion:** stratified random sample across body types (kei, sedan, pickup, van, supercar,
off-roader, bike excluded) × the five focus cameras × categories with 3+ options and with only 1 non-stock option;
include at least 10 "no option" cars and every exception class (item 24); render a contact sheet (PartsSheet) with
matched UI chrome plus a clean pure-car crop for the Jev image pass. Regression threshold: no gate regressions
across two consecutive random seeds; critical failures (floating, vanished, occluding UI) zero tolerance.

---

## 8. Actionable for 2-5 Racer audit

Concrete gaps/opportunities found by reading the current UI code (all file:line citations below are in
`/Users/nicolas/Documents/github/2-5-racer/`):

1. **Add per-option descriptions (highest polish ROI).** `ModOption` is only `(Name, Tier, Rgb)`
   (`csharp/src/Racer.Core/Mods.cs:13`). Extend it (or add a side dictionary keyed by category+option index) with a
   short description and render it in the info area above the car on the Custom screen. Follow FM4's two-level model
   (§2 item 6): category-level explainer + option-level "what changes / mild-medium-major effect" line; for numeric
   options include the actual value (e.g., rim diameter/width/offset, panel values) rather than repeated generic text
   (§2 item 7). Write a test asserting every catalog option has a non-empty unique-when-quantitative description.
2. **Surface the lock/prerequisite reason on the card and at the action.** `Prerequisite` already returns exact
   reasons (`GameUi.Custom.cs:32-46`) and the status slab displays them (`:116-118`), but option cards only show
   name + "01" style number (`:140-147`) and Enter simply toasts (`:238`). Show a lock badge/disabled styling on the
   option card itself with the one-line reason (FM4's "cannot be painted because…" pattern, §3 item 11) and state
   the prerequisite in the confirm dialog if relevant.
3. **Replace the numeric option fallback with per-option preview icons for every category.** Only `rims`/
   `rearrims`/`spoiler` draw an option-specific silhouette (`GameUi.Custom.cs:136-144`, `GameUi.PartIcons.cs:9-73`);
   all other geometry options fall back to "01/02…" (`GameUi.Custom.cs:140-143`). Generate a small option-silhouette
   or coloured chip icon for every option (FM4's 220×123 grey-on-gradient part cards, §4 item 19) from the existing
   `CarKit` mesh/shape data; this doubles as evidence in the parts contact sheet (`PartsSheet.cs`) that each option
   is visually distinct.
4. **Upgrade the buy/confirm dialog to previous-vs-new deltas.** `DrawCustomConfirm` (`GameUi.Custom.cs:168-182`)
   shows only part name, price and balance. Add the 4-row previous → new comparison (`WEIGHT`, `POWER`, `GRIP/
   LATERAL G` or handling stat, `CLASS`/rating; FM4 §1 item 2) computed from the car's current look vs the
   previewed look (`ShownLook`/`Mods.Profile`/`Effects`). Keep the existing free-refit note and quote expiry (Bench
   modal is already close: `GameUi.Bench.cs:266-278`).
5. **Add a description/help strip to Workbench pages.** `GameUi.Bench.cs` shows row names and values but no
   explanation of what a mount, dial, brush tool or Studio control does (`:194-218`). Borrow FM4's tuning
   presentation (§5 item 22): per-dial explainer, endpoint labels (Soft/Stiff, Negative/Positive, Low/High,
   In/Out), "modified from stock/default" flag with "apply / reset" prompt, explicit capacity/limit copy (e.g.,
   decal stamps remaining is already shown at `GameUi.Bench.cs:230` — add an override/empty message when out).
6. **Keep the camera/preset work and test it as a rubric gate.** The current `FocusAngle` table and eased rotation
   (`GameUi.Custom.cs:57-75`) plus zoom-by-focus in `GameUi.Turntable.cs:54-61` already implement the FM4 idea;
   borrow the quantified framing from §4 item 16 for any tuning: front 57°/low, rear 50°/low, top high elevation,
   wheel profile with no camera move when changing rim options (current Wheel focus angle 0.16 rad stays near side;
   ensure rim option changes don't zoom/recenter differently per option). Add an automated framing check on the
   parts sheet: for each category, the focused part's projected bbox must be inside the car viewport with margins,
   not overlapped by HUD panels, and its projected area share should stay within a band across options so switching
   options never causes jarring rescale.
7. **Clean preview pipeline check.** Verify the customization preview uses the undamaged look / studio plinth only
   (Racer's `CarProjector` + `CarKit.Resolve` in `GameUi.Turntable.cs:22-46` already builds from stock look, and
   `CarProjector.Project` is separate from the world renderer) and that neon/underglow effects are previewed
   (`GameUi.Turntable.cs:75-76,81`) — an FM4-style "clean UI car" guarantee (`UI_Car.xml` §1 item 3). Add a test
   that no damage/world-only decals leak into the custom preview sprite.
8. **Adopt FM4's terminal-state and error copy as test cases.** Add explicit UI states/copy for: "Not enough cash"
   (`GameUi.Custom.cs:191`), "Can't fit that" (`:195`), "Saving unavailable" (`:198`), "Quote expired"
   (`GameUi.Custom.cs:70`), "No matching parts" (`GameUi.Bench.cs:124`), "Bin is empty"/"No open mounts match"
   (`:219`), "Choose painted bodywork" (`:151`) — these already exist; expand coverage to invalid/missing save data,
   prerequisite chains, and "already installed" no-ops. Assert every disabled/locked control has an explanatory
   string surfaced to the player (FM4 §3 items 10–14).
9. **Add a deterministic stress fixture mirroring `LiveryStressOptions.xml`.** Generate a test car with maximum
   stacked vinyl/panel/decal layers, extreme scale/rotate/mirror/opacity states, all body options, fender/roof/
   exhaust/canard combos, and a full set of wheel/stance extremes; render a parts contact sheet and compare against
   baseline. Also sample the exception cars from `CarFit.For(id)==null`/`fits==false` paths (`Mods.cs:97`,
   `GameUi.Custom.cs:17-21`) to make sure categories disappear cleanly (never blank screens or dead options).
10. **Rubric hooks to implement now.** Give `PartsSheet` (or a parallel `--custom-audit` mode) deterministic seeds
    and per-item metadata (car id, body type, category, option, focus angle, full-car vs pure-car crop, plus the
    generated description/status text) so each rendered image can be paired with the §7 gate checks (A applicability/
    copy, B state clarity, C framing, D fit/blending Jev grade, E livery/tuning presentation, F persistence/stress).
    Use FM4's edge-case taxonomy (§7 item D) as the fixed Jev failure vocabulary.
11. **Polish tokens to borrow (already in prior report, confirmed here):** dark translucent shelves with 1 px
    hairlines and one warm accent + secondary cool/violet accent; tab strip showing prev/current/next tab names so one
    input peeks adjacent categories (Racer currently shows only current path text, `GameUi.Custom.cs:91,109-114`);
    bottom info/status feedback; persistent help-button bar (Racer's footer buttons at `GameUi.Custom.cs:152-159`
    already serve this role — add explicit disabled-state colouring/reason for the locked CTA at `:158-159`); a
    stable carousel focus bracket; 3D car as hero in upper two-thirds.

---

## 9. Gaps / unverified items

- **No images were collected or decoded in this pass** (no PNG/XDS work), so the `images/<slug>/manifest.json`
  requirement is not applicable; visual style claims are from prior decoded-XDS measurements [prior UI §4] and
  scene/FBF text in `UI.zip`.
- Exact 2-5 Racer catalog counts/option volumes were not exhaustively enumerated in this pass; only the catalog
  generator source files were skimmed (`Mods.Catalog.cs`, `Mods.Livery.cs`, `Mods.Details.cs`, `Mods.Effects.cs`,
  `Mods.Wheels.cs` names/enumeration seen) and UI files listed in §0.
- FM4's `Slider_History` marker semantics (current vs previous vs default value) and the `707_paint_car` animated
  swatch-rack resting coordinates remain unverified as noted in [prior UI §4.5–4.6, §7].
- Runtime behaviour of all copy strings (whether every string is reachable in every language/region) was not tested;
  strings were read statically from `EN.zip` and `gamedb.slt`. `List_SpecialColors` placeholder names, duplicate rim-size
  descriptions and missing `Livery.str` "Paint Brakes" phrasing are reported as static data facts [prior UI §2.3, §7].
- Scratch directory `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-fm4-d1-ui/`
  (extracted `.str`, small XMLs, `UI.zip` copy) was deleted after drafting.
