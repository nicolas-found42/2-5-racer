# Iteration 1 cosmetics review — post-iteration research/review agent (2026-12-19)

## Scope, method, and live-tree caveat

Reviewed:
- C# builders: `csharp/src/Racer.Game/Render/CarKit*.cs` (`Front`, `Skirts`, `Rear`, `Hood`, `Spoiler`, `Shape`, `Mesh`, `CarKit.cs`), `csharp/src/Racer.Core/Parts.cs`, `Street.cs`, `Ui/GameUi.Parts.cs`, `Platform/PartsSheet.cs`, affected tests.
- Fitter/schema: `tools/car_fit.py`, `csharp/src/Racer.Core/Assets/fit.json`.
- Iteration-1 sheets: `research/cosmetics-v2/iterations/iter1/{front,skirts,rear,hood,spoiler,kit}.png` (8 cars: 49_coupe, ford_gt, f150, 350z, golf83, skyline, alfa, daihatsu), plus zoomed QA tiles in `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/qa-*.png` and 2x crops I made in temp space.
- Quantitative check: per-style changed-pixel fraction vs stock in the 380x285 sheet cells (identical pose/framing for slots that do not change `MaxZ`; spoiler style4 can trigger preview rescaling via `CarProjector.Preview`), plus voxel-vs-`TopSurf` checks against `data/cars/*.bin`.
- Web check: GT wing dimensions from Voltex/GT48/APR listings (see Sources) to sanity-check swan-neck proportions.

**Live-tree caveat:** `tools/car_fit.py` and `fit.json` were rewritten while this review ran (mtimes 05:07). Current `fit.json` has 1,262 total cars: 21 `body=="bike"` (13 catalog bikes + 8 newly excluded micro/novelty vehicles such as Mercedes Patent Motor Wagen, Daimler Motor Carriage, Cugnot-style Cuevito? Actually Chingon/Cuevito/Delegance/Duc Smart/Kwz Cop/Lux; slots empty), 18 pickup (Explorer Sport Trac now pickup), 256 hatch, 967 trunk. The iter1 sheets were rendered from the earlier fit (13 bikes, 1,249 non-bike). I also saw `Spoiler.cs` already contains some short-car scaling. Items below that this refresh likely already touches are explicitly flagged **[refresh check]**.

Metric baseline (iter1 sheets, % of cell pixels changed >12 RGB vs stock; same camera except tall-spoiler rescale):

| Slot | s1 | s2 | s3 | s4 | s5 |
|---|---|---|---|---|---|
| Front avg (med) | 2.59 (0.72) | 1.64 (0.50) | 2.04 (0.78) | 2.03 (0.69) | **0.32 (0.20)** |
| Skirts avg | 0.60 | 0.49 | 0.73 | 0.37 | 0.81 |
| Rear avg (med) | 1.24 (0.14) | 0.97 (0.05) | 0.68 (0.06) | 2.41 (0.16) | 0.70 (0.07) |
| Hood avg (med) | 2.17 (0.53) | 0.60 (0.53) | 1.71 (0.58) | 3.82 (2.24) | 0.57 (0.59) |
| Spoiler avg (med) | 5.14 (4.56) | 7.33 (7.88) | 9.64 (12.0) | 13.51 (14.4) | 10.39 (13.0) |

Rear is low largely because the "rear" QA sheet still renders from a front 3/4 camera (see #8). Front style 5, utility skirts 2/4, and pickup spoilers 1/2/3/5 are genuinely tiny/occluded even accounting for camera.

---

## Prioritized iteration-2 fixes (max 12, highest visual impact/risk first)

### 1. Pickup spoilers are anchored to the bed floor instead of the bed rail/tailgate top; styles 1/2/3/5 are buried or invisible
**Files/functions:** `tools/car_fit.py` (`_sample_top`, `fit_car`, `TailGrid`/new tail-top fields), `Parts.cs` (`CarFit`), `CarKit.Spoiler.cs` (`PickupSpoiler`, `TruckWing`, `SpanWedge`).
**Evidence:**
- F-150 (`f150`): `TopAt(tail, yc)` at x≈7 is **32.2** (outer y≈37.5); `TopSurf` adds +0.9 => 33–38, while actual voxels in the tail 8-x slice top out at **z=47** across the width (tailgate/bed walls). `TopGrid` first stations are `[36,35,35,36,35]` / `[29,29,29,29,40]`, missing the tall tailgate. 95th-percentile actual tail z exceeds `TopSurf+0.9` by **+14.0** on F-150, +22/+16 on F-100s, +24 on Explorer/F-150 '04/Lightning, +13 to +20 on Ram/PowerStroke/Tacoma.
- Visually in `iter1/spoiler.png`: F-150 styles 1/2/3/5 changed only **644 / 999 / 1121 / 1072 px** of ~108k cell pixels (0.6–1.0%), all confined to the tail (x243–346, y30–149), and read as stock. Only style4 (GT swan-neck) rises above the 47-vox rail (10.4% cell diff, including preview rescale). Midget II is identical: `TopAt` 23 vs actual tail 30; styles 1/2/3/5 = 0.7–1.1%, style4 = 11.8%.
- 12 of 18 pickups have actual p95 tail z > `TopSurf+0.9` by >6 vox. Root cause: `TopAt/TopSurf` is a low-resolution centre/80th-percentile grid; on an open bed the centre is floor and the outer rails/tailgate are under-sampled; `SpanWedge` then drapes downward into the bed and `TruckWing` non-swan starts near z≈38–40, below the 47-vox rail.
**Exact fix:**
- Add measured pickup tail-top geometry to `fit.json` (keep <2MB; only 18 pickups need it): e.g. `tailz` = p95 of z over `x <= x0+max(6, 0.06L)`, and `railz` = p90 of z over `x <= x0+0.18L, |y-yc| in [0.58,0.88]hw`; optionally a 5-column `tg` outer top sample using p95 instead of p80. Expose `TailTop`/`RailZ` on `CarFit`.
- In `PickupSpoiler`: set base reference `zBase = max(TopSurf(...), fit.TailTop)` for gate/lip/cap; use `fit.RailZ` for pylon feet and `baseZ` in `TruckWing` (`Math.Max(..., f.RailZ + 0.8)`). `SpanWedge` needs either a per-y anchor grid that honors rails or a pickup-specific band: gate lip sits across the tailgate top face (width `TailW*0.9`, x `X0+0.5..X0+chord`), not draped over bed floor. Lift `TruckWing` non-swan gap from `Clamp(.085*f.H, 5,7)` (≈5.9 on F-150) to `Math.Max(8.0, 0.12*f.H)` so style3 clears the rails; style4 is already above.
- Give styles 1/2/5 visibly different cap profiles: lip `ht≈3.0–3.8`, ducktail `ht≈6.0–7.2` with a swept trailing kick, tailgate cap + low blade post height 4–5 over `TailTop`.
**Verify:** render all 18 pickups from a true rear 3/4 camera; require each style to change ≥2–3% of cell pixels and have distinct bounding boxes; add a voxel burial test: for each pickup tail accessory, top-surface samples must sit ≥0 above nearest body voxel max-z (not below rail/tailgate by >1 vox).

### 2. Front slot barely readable on normal cars; non-utility style 5 "Bull bar" is effectively invisible
**Files/functions:** `CarKit.Front.cs` (`FrontLip`, `FrontSplitter`, `FrontCanards`, `FrontVented`, `FrontBullBar`), `CarKit.Shape.cs` (`FrontPatch`, `FrontWrap`), `CarKit.Mesh.cs` (palette).
**Evidence:**
- Front style5 changed **0.0% (Ford GT), 0.1% (Golf/Alfa), 0.2% (350Z/Skyline), 0.3% (49 coupe)** vs 0.7–1.0% on utility pickups. On 49/Alfa/350Z/Golf the stock bumper/grille visually absorbs it; on Ford GT it disappears into shadow.
- Styles 1–4 median changed pixels are only 0.5–0.8% per cell; F-150 all styles except style5 are ≤0.5%; Golf/Skyline ≤0.9%. `FrontLip` non-utility height is 2.8 vox with proud 1.4; `FrontBullBar` non-utility tubes are radius 0.78 at `yHalf=min(.23W,.5Hw)` in `Dark` (#1c1d22). At 3/4 view, 1–2 vox proud merges with the existing bumper and dark shadow.
- On utility trucks, style3 "Dive planes" actually builds round lamp pods/guards (FrontCanards utility branch) — label mismatches geometry; lamps read as two yellow dots rather than dive planes.
**Exact fix:**
- Scale/wrap: non-utility `FrontLip` height `2.8→4.0`, proud `1.4→2.6`, foot `1.8→2.8`, utility `3.2→4.0`, proud `0.9→1.8`; `FrontSplitter` `p` add +1.0 (cap 6.4→7.2) and keep endplates; `FrontCanards` chord `Clamp(.05L,5,8)→Clamp(.06L,7,10)`, `yTip=hw+2.2→hw+3.2`, rise `2.3/1.7→3.1/2.3`; `FrontVented` height `Clamp(.16*(Hz-Nz)+1.8,4.4,6.2)→Clamp(.20*(Hz-Nz)+2.4,6.0,8.2)`; raise `z0`/keep above bumper lip.
- Bull bar (non-utility): tube radius `0.78→1.15`, `yHalf=min(.23W,.5Hw)→min(.30W,.56Hw)`, proud values +1.0 (`1.8,1.25,.75→2.8,2.2,1.7`), change `barRgb` from `Dark` to `CarbonHi` (#474c58) for non-muscle (keep Chrome for muscle), add 2 small lamp pods outward as in utility branch. Add a body-colour or CarbonHi top highlight strip to lip/splitter so silhouette edges survive dark lighting.
- For utility style3 either keep and rename ("Corner guards + lamps") or make actual canard flicks on bumper corners; don't silently reuse lamp pods under "Dive planes".
**Verify:** fixed-camera 380x285 front sheet: target ≥2.5% changed pixels for every non-stock style on 49_coupe/350Z/Golf/Skyline/Ford GT; world-scale 33px car render must show ≥1px silhouette/extent change; visually check no overlap with headlights/plate/wheels.

### 3. Carbon/Dark/Deeper palette merges parts into the backdrop and shadows
**Files/functions:** `CarKit.Mesh.cs` line 23 constants; `CarKit.Hood.cs` (CarbonHi/CarbonDark/Mouth); `Parts.cs` `Colors`; `CarKit.cs` Compose/Skin.
**Evidence:** backdrop cell is RGB(40,44,56)=`#282c38`. `Carbon=#262830` is literally darker than the backdrop and same hue; `Dark=#1c1d22` and `Deeper=#0f1013` collapse into wheel/shadow. This drives invisible bull bars, utility skin/step rails, diffusers, wing endplates, and black-on-black style contrasts (e.g., Daihatsu rock sliders and Pickup style4 read as one dark slab; Golf style4 skirt only reads via its body-colour end dabs).
**Exact fix:** lift palette: `Carbon 0x262830→0x3a3f4b`, `Dark 0x1c1d22→0x242832`, `Deeper 0x0f1013→0x15171d`; keep `CarbonHi 0x474c58` for highlights/edge strips. Ensure every silhouette-defining part has at least one `CarbonHi`/`Steel`/body-colour face. Make `Parts.Colors["Carbon"]` match the new Carbon or use a slightly lighter carbon `0x404654` so selecting Carbon doesn't erase two-tone contrast.
**Verify:** luminance/contrast check (part vs backdrop and vs shadow box ≥1.5:1 for at least the top/outer face); re-render sheets; confirm no style gains silhouette only from shadow, and swap color chips to verify Carbon/White/Red still produce readable two-tone.

### 4. Hatch spoiler routing skips the dedicated hatch path on ~62% of hatch-class cars
**Files/functions:** `CarKit.Spoiler.cs` `Spoiler()` dispatch line ~10; `HatchSpoiler`/`RoofVisor`.
**Evidence:** dispatch requires `f.IsHatch && f.RoofX >= f.X0 + Math.Max(8.0, 0.10*f.L)`. Pre-refresh fit: only **96/257** hatch cars reach `HatchSpoiler`; **160/257** fall through to `TrunkSpoiler`, including Golf IV GTI/R32, Golf V GTI, Focus, Civic 3-door, Yaris, Supra, Viper GTS-R, Mazda Demio. *(Refresh check: 256 hatch now; re-count after refresh and after any short-car spoiler scaling in `Spoiler.cs`.)* Those cars use deck anchors (`xAnchor = X0+max(2.4,min(.045L,7.2))`, `Dx`-clamped feet) and never get the roof-crown visor/hatch path. Even if the resulting wing happens to sit near the tail, this is untested body-type inconsistency and guarantees hatch styles 1/2 aren't the designed roof visor/ducktail on most hatches.
**Exact fix:** branch on `if (f.IsHatch) HatchSpoiler(...)` unconditionally; inside `HatchSpoiler`/`RoofVisor`/`LowActiveWing(roofAnchor:true)`, handle roof edges near the tail: clamp `xFront = Math.Clamp(f.RoofX + 1.2, f.X0 + 3.5, f.X1 - 1.2)`, clamp `xRear = Math.Max(f.X0 - 2.5, xFront - chord)` and taper/reduce chord when `xFront - xRear < chord` so it doesn't overhang past the pad; for \(RoofX \le X0+4\) anchor to measured tail/roof top (`max(TopSurf, TailTop)` from #1).
**Verify:** run spoiler contact sheet specifically on 8 hatch cars with `RoofX <= X0+max(8,.1L)` (Golf IV GTI, Focus, Civic, Yaris, Supra) from rear 3/4; assert no wing/chord clamps past `X0-8`, and style 1/2 sit flush on roof/tailgate top.

### 5. Spoiler style 3 "Sport wing" and style 5 "Active blade" are near-duplicates in silhouette, colour, and price story (plus style5 on short cars)
**Files/functions:** `CarKit.Spoiler.cs` `TrunkSpoiler` cases 3 and 5, `LowActiveWing`, `WingAssembly`; `Parts.cs` `StyleTier`/prices.
**Evidence:**
- 350Z (L157, H47, Hw34.5): style3 `chord=8.8`, span `.88Hw`, `gap=3.1`, `thick=1.94`, `tanA=.145`, body-colour blade + carbon endplates; style5 `chord=9.1`, span `.92Hw`, `gap=3.1`, `thick=1.8`, `tanA=.07`, body-colour blade + carbon endplates + a small plinth. Difference is ~0.3 vox chord, 0 gap, 2 vox span, and blade angle; both read as "body-colour wing on two pylon feet" in the 350Z/49/GT sheet. 49 coupe style3 vs style5 look near-identical in silhouette; style5 only sits slightly higher on its plinth.
- Style5 costs 2.2x tier vs style3 1.6x (`StyleTier=[0,1,1.3,1.6,1.9,2.2]`) — paying 37.5% more for the same read. *(Refresh check: short-car spoiler scaling may alter widths/heights but not the shared construction/color.)*
- Style4 swan-neck real-world sizes are actually within spec (chord ~9.2–13 vox = 256–361mm vs real 250–355mm; stand ~5.8–10 vox = 161–278mm vs real 225–275mm), so don't shrink style4 globally. Style4 just dwarfs pickups because other pickup styles are buried (#1).
**Exact fix:** make style5 a genuinely low, single-element active blade: `gap=Clamp(.025*f.H,1.8,2.6)`, `tanA=.04`, `chord=Clamp(.050*f.L,6.5,8.5)`, `thick=1.45`, span `.95Hw`, remove the bulky plinth (or reduce to 0.6-vox lip), paint blade `CarbonHi` with body-colour endplate accents + centre actuator pod; keep style3 as the taller pedestal body-colour wing (`gap=3.4–4.5`, `tanA=.145`). On hatch, do the same for `LowActiveWing(roofAnchor:true)` (or make it a roof-edge split flap). Update `StyleNames[4][4]` only if the construction no longer matches "Active blade"; adjust `StyleTier` if needed.
**Verify:** pairwise silhouette pixel-diff matrix among styles 1–5 per slot (target >2% between every pair on 350Z/49/Golf); visual check from rear 3/4.

### 6. Hood parts read as bolted-on blocks/stickers; power dome and gills are weak or off-label
**Files/functions:** `CarKit.Hood.cs` (`HoodMound`, `HoodScoop`, `HoodTwinVents`, `HoodDome`, `HoodCarbon`, `HoodGills`, `HoodLouverVent`).
**Evidence (zoom QA + hood crops):**
- Scoop (style1) is a straight-sided body-colour box with vertical sides and flat top on 49/350z/Golf/Daihatsu; reads as a small crate, not a blended scoop.
- Power dome (style3) is subtle to the point of vanishing on 350Z/Golf/49 (hood sheet changed 0.4–0.9% for styles 2/3/5; 350Z style3 ≈0.9%, Golf ≈0.4%); 49/350Z show a small rectangular pad, not a dome.
- Twin vents (style2) are two detached matte-black rectangular grilles raised above the hood (Golf/49/Daihatsu), reading as stickers/grids rather than recessed vents.
- Gill louvers (style5) on non-muscle/non-utility cars are three identical detached rectangular louver boxes stepped diagonally (Golf/350z); no swept/chevron gill shape and no shared recess; on long-hood muscle `HoodGills` correctly switches to one wide panel but label stays "Gill louvers".
- Carbon hood (style4) is the most visible hood style (avg 3.82%, med 2.24%) and reads, but is a matte black rectangle covering ~`0.63*hHalf=0.45Hw` half-width (49/F150 leaves a worn-looking painted border).
**Exact fix:**
- `HoodMound`: add bevel/lateral rings — use `ny=9` with cosine side falloff over outer 25% and one lower skirt ring at `TopSurf - 0.3`, taper x ends over 12% length (currently `Smooth(Min(t,1-t)/.07)`); cap vertical side step to ≤0.8 vox.
- `HoodScoop`: change `rearRatio .70→.55` (narrower rear / wider forward mouth), reduce relief peak near rear, flare mouth base skirt 1.2 vox into hood; keep height `hs` but lower boxy shoulder.
- `HoodDome`: `amp=Clamp(muscle?.115H:Utility?.10H:.085H, 3.6, 5.6)` (min 2.4→3.6), widen `maxHalf=hHalf*(muscle?.48:.54)` (currently .40–.44), lengthen `len` factor `.42→.48`, and add a second crease ring; move/emphasize two extractor slots on the rear slope.
- `HoodLouverVent`: lower frame height `lift+1.02→lift+0.55`, use body-colour outer bezel (`b.Skin`) instead of all Carbon; for 3-gill branch, make each gill a swept parallelogram slat set (x shift `+2.2*s` over lateral width, 35% taper, single dark recessed tray underneath) instead of three identical boxes; `HoodTwinVents` `wv .145→.125*hHalf`, `sep .285→.31*hHalf`, lower `lift`.
- `HoodCarbon`: widen `wmax .63→.74*hHalf` (muscle .68→.76, utility .66→.74) and extend `pa/pb` to `HoodArea` edges minus 1.0, with CarbonHi spine already present; keep dark but ensure border reads as panel edge seam.
**Verify:** hood zoom crops on 49/350Z/Golf/F150/Daihatsu; target min changed-pixel per style ≥1.2% (styles 2/3/5 currently ~0.57–0.60 avg) and visual check that parts hug `TopSurf` (hood mid burial only 2/1241 cars at >3 vox, so anchoring is fine — change shape/read, not anchor).

### 7. Utility skirts 2 & 4 nearly invisible; non-utility style4 winglets read as detached dabs
**Files/functions:** `CarKit.Skirts.cs` (`SkirtStepped`, `SkirtVented`, `SkirtWinglet`, `SkirtPods`, `SkirtSide`, `SideLoft`).
**Evidence:**
- On F-150 utility (skirt sheet): style1 0.5% changed pixels, style2 **0.1%**, style3 0.1%, style4 **0.1%**, style5 0.3%; on Daihatsu: style2 0.1%, style4 0.1%. In 2x crops, utility style2/4 appear as thin dark dotted rail/pads lost in shadow; style1/3 running boards read, style5 rock slider reads only faintly.
- Non-utility style4 (`SkirtWinglet`) adds separate `b.Skin` slabs at `x0+0.1` and `x1-0.1` with `y` spanning `surf-0.6..surf+3.25` and `Slab` depth `down` along x; on 49/Golf crops these show as isolated body-colour/light dabs near the wheels, separated visually from the dark blade. `SkirtStepped` uses a thin `CarbonHi` strip (`SideLoft(... lx0+1, lx1-1, 7, CarbonHi...)`) that becomes intermittent tiny pixels on 49/Golf.
**Exact fix:**
- Utility `SkirtStepped`: raise rail radius `1.35→1.8`, make pads continuous tread strips or enlarge pad half-length `2.6→4.0` and add a continuous `Steel` top strip along rail; lift `zPad`/rail so top is visible above sill shadow (rail `zl-1.1→zl-0.5`, pad height 1.0→1.4; brackets `Box` width 0.7→1.1). Utility `SkirtWinglet`: tube radius `1.4→1.8`, replace small pad boxes with 3 clear `Steel` tread plates `5.8×4.0×0.6` on top and thicker bracket legs.
- Non-utility `SkirtWinglet`: integrate winglets into blade ends (extend blade upper surface to `surf+3.2`, make endplate flush at `x0+1.4/x1-1.4`, height `zl-2.6..zl+2.4`, accent `CarbonHi`/body-colour rim) instead of separate outboard slabs; `SkirtStepped` accent strip thickness/outboard `(-0.4..2.74)→(0.0..2.9)` and height 0.8 so it stays continuous.
- Keep non-utility style1/3/5 as-is (they read integrated in 49/Golf crops).
**Verify:** side 3/4 crops + fixed-angle skirt sheet changed-pixel fraction ≥1.0% per style (utility F-150 styles 2/4 ≥0.8%); inspect for detached pixel islands near wheels; ensure no vertex enters wheel arch (`xsx0+1.4..sx1-1.4`).

### 8. Rear QA sheet does not show the rear; rear parts have low contrast/read in the real view
**Files/functions:** QA process (`PartsSheet.Run`, Program `--angle`), `CarKit.Rear.cs` (`RearSpatLip`, `RearSharkFins`, `RearGt3Diffuser`, `RearVented`, `RearBar`), palette.
**Evidence:** `iter1/rear.png` is rendered from the same front 3/4 camera as `front.png` (headlights/grille face the camera on 49/F150/Golf/Ford GT); rear faces are occluded. Changed-pixel medians are 0.05–0.16% for styles 1/2/3/5 and 0.16% for style4 (only 350Z/49 style4/alfa style4 reach 4.6–9.2% because wide rear parts peek around the flank or trigger rescale). Visually, rear bumper changes are unassessable from iter1 sheets; code also uses `Dark/Deeper` on dark underbody for `RearSharkFins`/diffusers (same issue as #3).
**Exact fix:** add a rear 3/4 mode/angle to `PartsSheet` / QA loop (negative/rear angle so rear face is toward camera) and render rear zoomed rows for all 8 samples + pickups/hatches/SUVs; then fix real rear visibility: lighten `RearSharkFins` outer plates (`Carbon/Dark → Carbon/CarbonHi` alternating), add a body-colour or Steel edge/fence highlight across the top of `RearGt3Diffuser` tray and `RearSpatLip` brow, and make `RearVented` slats `CarbonHi`/Steel >1.0 vox high so they read at 33px. Keep `RearBar` utility guard robust.
**Verify:** visual rear 3/4 sheet; changed-pixel fraction from rear camera ≥2% per style per car; confirm no rear parts intersect exhaust/plate/lamps visually.

### 9. Color-kit model is confusing: "Carbon" duplicates fixed Carbon trim; color changes only b.Skin subset
**Files/functions:** `CarKit.cs` `Resolve/Compose` (color), `Parts.cs` `Colors`, all builders using `b.Skin` vs hardcoded `Carbon/Dark`.
**Evidence:** `Parts.Colors = [Body, Carbon 0x262830, White, Red]`. Choosing Carbon sets `b.Skin=Carbon`, the same value as all fixed `Carbon` parts, so style distinctions that rely on body-colour blade/winglets/mounds (style4/5 wings, hood scoop/dome, winglets) become monochrome dark and vanish. Choosing White/Red changes only skin-coloured accents (wind splits, scoop, dome, blade, skirts etc.) while Carbon portions stay black; UI labels only "Body/Carbon/White/Red" without saying which elements change. This also interacts with #3.
**Exact fix:** separate palette tokens: use new carbon skin `CarbonSkin≈0x3f4552` and a `b.Skin` accent always distinct from `Carbon`; in `Parts.Colors`, rename to clearer labels or make color apply only to accent parts consistently; add a small UI hint "Accent colour" instead of ambiguous "Parts" chips if color only affects skin elements; keep `Body` following `body` paint (already keyed by body in cache).
**Verify:** render every style with each of 4 colors on 49/350Z/Golf; assert each style remains distinguishable from stock (changed-pixel % and visual) and Carbon choice is not all-black.

### 10. Preview rescaling/jump when a tall part is installed; garage sheet hash/size is fine but framing isn't normalized
**Files/functions:** `CarProjector.cs` `Preview` (line 196 scale uses `mesh.Cells` bounds including part shadow boxes), `CarKit.cs` `Compose` (`Sz = max(model.Sz, ceil(MaxZ)+1)`), `CarPreview.Render`.
**Evidence:** `Preview` computes scale from all cell bounds (`b[0]`) so installing tall style4 GT wing or hood scoop enlarges `Sz`/cell bounds and shrinks/offsets the entire car in the turntable; spoiler style4 cell diff jumps to 10–12k pixels (full-car shift/rescale) while style1–3/5 change only ~1k pixels. This makes side-by-side garage comparison and contact-sheet pixel metrics inconsistent, and buyers see the car zoom out when selecting a wing.
**Exact fix:** make preview framing use stock body bounds (exclude `Pad` and part shadow cells above stock `model.Sz`, or compute bounds from those cells with `x,y,z <= stock Sx/Sy/Sz`) and/or clamp preview `Sz` growth; parts may extend outside the safe frame only slightly, or add fixed top margin. Do not change world rendering scale.
**Verify:** garage screenshot before/after selecting style4 spoiler: car body bounding box/scale must stay constant; contact sheet cells become directly comparable.

### 11. Fitter validation misses tail/rail burial and fit schema is unversioned for new keys
**Files/functions:** `tools/car_fit.py` `problems()`, `fit_car()`, `CarFit` in `Parts.cs`; `RenderTests.GeneratedPartsStayInsideThePaddedBoundsOnEveryCar`, `EveryNonBikeCarGetsFiveDistinctStylesInEverySlot`.
**Evidence:** `problems()` only checks finite/range/count; it never detects that `TopSurf` is >6 vox below real body at the tail on 124 cars (12 pickups, 86 trunk, 26 hatch pre-refresh). No sanity check that style geometry stays outside body / inside expected clearances; no minimum visible pixel test. Current refresh already excludes non-car bodies and fixes Explorer pickup (good; keep those checks).
**Exact fix:** add fitter invariants: for each car, sample `TailGrid`/tail top p95 vs `TopSurf` at tail anchor and fail if gap >4 vox; validate `railz >= max(tg centre at tail)` for pickups; for spoilers verify foot x is inside `[X0, Dx]` and pylon base z at least local surface -1; assert `fit.json` size <2MB (already).
**Verify:** `python3 tools/car_fit.py --check` and iterate until intentional exceptions documented.

### 12. Test/QA/UI gaps: weak distinctness test, no rear/edge-case coverage, misleading labels/unused params
**Files/functions:** `RenderTests.cs`, `PartsSheet.cs`, `Program.cs`, `Parts.cs` StyleNames, `CarKit.Rear.cs` (`SharkFins` has unused `yEdge` and `column ...` no effect), `CarKit.Front.cs` (unused `color` param all slots).
**Evidence:**
- `EveryNonBikeCarGetsFiveDistinctStylesInEverySlot` only compares `(Vertices,Indices,Boxes,MinX,MaxX,MinY,MaxY,MaxZ)`; near-duplicate styles (#5), buried pickup parts (#1), and invisible bull bars (#2) all pass. No rendered-pixel/diff threshold; no rear 3/4 screenshot test; sheets use one fixed front 3/4 angle, paint 0, color 0.
- Style names are hardcoded per slot and do not adapt to utility variants: `Front Canards` builds lamps/guards on utilities; `Gill louvers` builds a single wide panel on long-hood muscle/utility; hatch `Deck lip`/`Ducktail` names vs roof visor geometry. At minimum document/rename or return per-car names if cheap.
- Minor dead code (`yEdge` unused in `RearSharkFins`; `color` unused params in slot builders) is harmless; clean only if touching those files.
**Exact fix:** add a render-diff check for 8 representative cars × 5 slots × 5 styles at fixed camera: fail if a style changes <1.5% of pixels or if two styles in the same slot differ <1.5%, and add a rear-camera variant. Add pickup/hatch/tiny-body rows to default QA list (include F-150, Midget II, Golf83, Golf IV, Explorer, 49_Coupe, 350Z, Ford GT, Alfa) and generate rear 3/4 crops. Add `--angle` presets to `PartsSheet` (front 3/4, side, rear 3/4).
**Verify:** test intentionally fails on pre-fix iter1 metrics (e.g., front style5 / pickup spoilers) and passes after fixes.

---

## What is actually fine — do not churn

- **Hood surface anchoring:** `TopAt` + `TopSurf` matches actual hood voxels well: only 2 of 1,241 non-bike cars had actual mid-hood z > `TopSurf` by >3 vox on the no-refresh check; 0 had `TopSurf` >4 vox above actual. Don't rebuild `TopGrid` for hoods; fix part shapes/visibility (#6), not anchor math.
- **Trunk spoilers style 1 Deck lip / style 2 Ducktail / style 4 GT swan-neck:** good reads on 49, 350Z, Ford GT, Alfa; swan-neck proportions match real products (see Sources below: 250–355mm chord, 225–275mm stands; our 9.2–13 vox chord ≈ 256–361mm and 5.8–10 vox stand ≈ 161–278mm). Don't globally shrink style4; just make the rest of the pickup styles visible (#1) and keep padding/bounds tests.
- **Front splitter (style2)** is the one front style consistently visible on trunck/hatch/exotic; **Ford GT/350Z/49 spoiler cover** works. Keep shape, just scale contrast of siblings.
- **True-hatch path on Golf83 (`RoofX=15.3`):** `RoofVisor`/`Ducktail` on Golf read well and fit roofline; the defect is the 160 hatch cars that never reach this path (#4), not the path itself.
- **Non-utility skirts style1 Aero blade / style3 Vented / style5 Pods** read as integrated lower sills on 49/Golf; keep them, only fix style2 accent continuity and style4 winglets (#7).
- **Carbon hood style4** is the strongest hood style (avg 3.82% changed pixels); keep concept, just widen/refine edge, don't replace.
- **New exclusion of 8 tiny non-cars** (Benz Patent Motor Wagen, Daimler Motor Carriage, Chingon, Cuevito, Delegance, Duc Smart, Kwz Cop, Lux) and Explorer→pickup: correct; do not add 5-slot support back for them. The remaining tiny pickup (`gt4_daih0005` Midget II) should keep slots but benefit from #1.
- **Bounds/shadow-box safety:** tests for finite vertices, pad bounds, box counts, and cache eviction are solid; don't weaken them. `PartsSheet` `onlyStyle`/kit mode is a good base, just add camera presets.

## Sources checked (web)

- Keenable search, 2026-12-19: "GT wing swan neck height typical chord length mm roof line"; results:
  - Voltex Type 12.5 Swan Neck GT Wing (https://voltexracing.com/product/voltex-racing-type-12-5-swan-neck-gt-wing-wet-carbon): widths 1420–1670mm, depth 265mm, brackets 225/245/275mm.
  - GT48 Universal Carbon Rear Wing (https://gt48.com/product/universal-carbon-fiber-rear-wing): recommend 250mm chord / 1400–1600mm span typical, 400mm/1800–2000mm GT3.
  - Voltex Type 10 (https://bulletproofautomotive.com/product/voltex-type-10-swan-neck-gt-wing): 270mm depth, 1400/1500mm width, 225/245/275mm stands.
  - APR GT-250 (https://shop.aprperformance.com/products/universal-fitment-gt-250-71-swan-neck-wing-w-pedestals): 254mm chord, 1549–1981mm span, 762mm pedestal option.
- Access date: 2026-12-19. These support keeping style4's chord/stand ratio; our dimensions are realistic for a universal wing, so the issue is relative visibility on buried pickup/short-car variants, not absolute size.

## Honest limits

- Rear geometry was visually under-sampled because the supplied rear sheet camera shows the front 3/4; rear-specific geometry critiques rely on code + limited side views and should be re-checked with a true rear sheet (#8).
- Iter1 sheets predate the 05:07 fit refresh; counts/evidence for cars affected by the 8 exclusions or spoiler scaling should be re-run on the new build/sheets. No builds/tests were run (per instruction), so fixes are proposed, not applied.
