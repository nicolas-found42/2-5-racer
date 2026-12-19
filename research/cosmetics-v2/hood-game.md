# Hoods — video-game & 3D-asset research (cosmetics v2)

Research agent: `hood-game` · Category: **Hood** · Access date: **2026-12-19**
Repo: `/Users/nicolas/Documents/github/2-5-racer` · Corpus: `research/cosmetics-v2/images/hood-game/` · Manifest: `images/hood-game/manifest.json`

Scope: how games (NFS Underground 1/2, Most Wanted, Carbon, Forza, Gran Turismo, Midnight Club 3, GTA Online, CarX) and real-time 3D assets present selectable hoods; validated against real OEM/aftermarket/motorsport hood photos; five implementable aftermarket styles for our voxel generator.

---

## TL;DR for the parent

- **Replace the current 3 hood styles** (`Scoop`, `Twin vents`, `Carbon panel`) with five geometric styles that are distinct in **plan view, relief, and colour blocking**:
  1. **Rally Scoop** — one conforming center scoop, forward-facing dark mouth.
  2. **Twin NACA** — two flush, dark, recessed extractor slots (paired slits), low/no raised box.
  3. **Carbon GT** — conforming central carbon-look panel (seam + facets + extractor pair), not a body-coloured slab.
  4. **Shark Gill Louvers** — 3–4 staggered dark slots / louver blades forming a chevron across the hood.
  5. **Power Dome** — body-coloured conforming center dome (raised 3–6 voxels) with two recessed dark nostrils or one wide mouth.
- **Hard measured facts from all 1,249 non-bike cars (`fit.json` + voxel cells):**
  - `hz` is a **mid-hood average**, not a surface: cowl top is **+5 voxels** above `hz` median (+4…+6 IQR, +7 p90; 1,023/1,249 ≥ +4); nose top near `x1-2` is **−9.5 voxels** below `hz` median (−8…−11 IQR; 1,227/1,242 ≤ −4). Every horizontal slab is therefore buried at the cowl and floating ~7–10 voxels at the nose.
  - Hood length is **0.25–0.36 L** (p10–p90, median 0.31); hood-zone upper half-width is **0.88–1.00 Hw** (median 0.94 Hw). The code's `w = Hw * 0.55` is only ~58% of the available half-width.
  - Longitudinal drop from cowl+12% to nose−7% is **5–7 voxels** (median 6); average hood slope is 0.30 voxel z per x (p10–p90 0.23–0.44).
- **Feature minimums for our renderer:** dark pockets must be **≥4 voxels wide × ≥9 long × ≥2 deep**; relief/bevels **1 voxel**; scoop/dome peaks **5–6 voxels** (cap ≤0.14 H, ≤0.55 wheel radius). At ~33 px car length (0.208 px/voxel) only a 4–6 voxel dark block or a 5+ voxel silhouette bump survives.

---

## 1. Scout diagnosis — what the current hood generator gets wrong

Files read: `csharp/src/Racer.Game/Render/CarKit.cs` (Hood at lines 222–242, Ramp 127–155, Compose 64–110), `csharp/src/Racer.Core/Parts.cs`, `tools/car_fit.py` (hood detection 95–103, end scan 138–155), `research/cosmetics-v2/scout/scout-slot3.png` (viewed full + zoomed rows 2, 4, 5, 6).

Current code, in one line: `Hood()` uses `len = X1 - HoodX`, `w = Hw * 0.55`, and one constant `hz = HoodZ`. Style 1 is a single closed `Ramp` (floor `hz-3`; top rises `hz+1.5 → hz+7.5` toward the nose); style 2 is `for k=0..2` two `Pair`ed solid `Dark` boxes (six 1.5-voxels-high bricks, floor `hz-3`, top `hz+2.5`); style 3 is a big `Box` (`hz-6 → hz+1.5`) from `hx+.06 len` to `x1-.04 len` plus a second box (`hz+1 → hz+3.5`).

| # | Defect | Code / data evidence | What the scout sheet + measurements show | Impact |
|---|---|---|---|---|
| D1 | **Wrong primitive: closed axis-aligned boxes, no cutout / mouth / louver** | `CarKit.cs:222-241`; `Ramp` / `Box` 124–155 | `scout-slot3.png` col 2 = small solid wedge; col 3 = **six black LEGO-like bricks** in 3 rows; col 4 = 2-tier rectangular slab. NFSU2/MW hoods are whole-panel re-skins with recessed cutouts; real vents are recessed 2+ voxels or louver bezels. | Toy-like, not aftermarket; no openings or depth read. |
| D2 | **One flat `hz` plane ignores hood slope** | `hz` scalar from `car_fit.py:103`; base at `hz-3`, `hz-6` | Over 1,249 cars: cowl is median **`hz`+5** (97% ≥ +3), nose−2 is median **`hz`−9.5** (99% ≤ −4), 5–7 voxel total drop. Style 1's front top (`hz+7.5`) towers ~12–17 voxels above the nose surface; style 3 floats ~6–10 voxels at the front and is buried at the cowl. | Floating or half-buried on **almost every car**; worse on wedge exotics, trucks, pickups. |
| D3 | **Wrong width & lateral placement basis** | `w = Hw * 0.55`; style 2 uses `0.28w..0.62w`; style 3 uses `±0.8w` | Actual hood-zone half-width median 0.94 Hw (IQR 0.91–0.97). `0.55 Hw` is ~58% of that; style 3 panel is 88% Hw wide ≈ **47–53% of hood width** (centre strip only). Style 2 vents sit within ±0.34 Hw ≈ **35–38% of hood width**, clustered around centreline instead of spanning the hood like real twin slits (Camaro, Porsche). | Leaves fender-width shoulders unused; looks like a narrow box, not an integrated hood. |
| D4 | **No material separation / colour blocking** | `CarKit.cs:47, 120, 164`; `Parts.cs:59` | Single `Rgb` per style: style 2 hardcodes `Dark=0x1c1d22` for vents even if kit colour is White/Red; **"Carbon panel" renders body colour unless the user separately picks Carbon**; no dark recess, no carbon facet tones, no lip/seam. Viewed: orange coupe col 4 is a tan "wooden plank"; red striped car col 4 is a body-colour rectangle cutting the stripes; style 1 blends into body and vanishes. | Styles don't read as distinct products; "Carbon panel" fails its name; stripes/liveries are interrupted by a body blob. |
| D5 | **Over-thick floors, bloated shadow volume, wrong scale** | floors `hz-3` / `hz-6`; `Compose` fills every `Boxes` AABB `floor..hi` (`CarKit.cs:85-97`) | Every style extends 3–6 voxels below `hz` inside the hood and registers a full rectangular shadow prism. Lift heights 2.5–7.5 voxels are either tiny in the world (0.5–1.6 px) or a blocky cliff in the garage. | Invisible at race distance or absurd up close; shadow footprint larger than the visible part. |
| D6 | **Hood detection breaks on wedges and clamps many cars** | `car_fit.py:96-102` (`ref = median nose top`, `top > ref + .16*h`) | **57/1,249** cars get `hoodLen/L ≤ 0.22` (e.g. Diablo `0.18`, Gallardo `0.18`, Zonda `0.18`, XJ220 `0.20`); **116** cars hit the `.62L` floor; 9 cars use fallback wheels (`wheels=False`; wheel `r` max 53.6 vs median 11.2). | Style anchors (fractions of `len`) start in the wrong place on supercars; profile plan must not trust `hx` blindly. |

---

## 2. Evidence table (28 references; all viewed via contact sheets or full-res)

| # | Reference / source URL | Type | What it shows (viewed) | Geometry / implementation lesson |
|---|---|---|---|---|
| 1 | [NFSU2 Body Shop/Hoods gallery](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Body_Shop/Hoods) — `game_nfsu2_*.png` (12 in corpus) | game | 22 regular hood styles (+ CF variants) on the same red car: Beast (tall center scoop), Colix (kidney-shaped slot), Double-V, Eraser (twin wide slots), Formula-Style, Fusion (V+slot), G-Force (trapezoid intake), Slingshot, Speed, Speedline, Tri-Slot, Tsunami. | Whole-panel replacements with real recesses/relief; shapes read as **graphic cutout patterns** (1 center, 2 slots, V, 3 slots, wide scoop) — exactly 5 archetypes we can mirror. |
| 2 | [NFSU2 Split Hoods](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Car_Specialties_Shop/Split_Hoods) — `game_nfsu2_split_*.png` | game | Gull-wing split hoods: Copperhead/Gato/Cobra triple claws, Velocity/Trap center slot. | Deep dark cut lines on body paint read strongly even at small scale; carbon is a material variant, not a shape. |
| 3 | [NFS Most Wanted (2005)/Hoods](https://nfs.fandom.com/wiki/Need_for_Speed:_Most_Wanted_(2005)/Hoods) — `game_mw_*.png` (8) | game | 17 styles, all available in CF trim, on a red 911: Colix, Double-V, Eraser, Fusion (3+3 louvers), Overdial, Speedline, Trident, Tri-Slot. | Tighter, cleaner than NFSU2: 2–3 slots and low scoops; carbon = same shape in dark material; shape contrast dominates. |
| 4 | [Midnight Club 3 DUB tuner body upgrades](https://midnightclub.fandom.com/wiki/Midnight_Club_3:_DUB_Edition/Body_Upgrades/Tuner) — `game_mc3_hood1..8.png` | game | 8 hood previews (Hood 1–9 exist; 8–9 unlock late) on a blue tuner in the garage: low twin vents, center slot, widemouth, raised scoop, plain-carbon variants. | Subtle variants are hard to tell apart; strongest signal is dark slot count/width + one raised option. |
| 5 | [NFS Carbon Redux customization screen](https://www.reddit.com/r/needforspeed/comments/1e8x0gc/nfs_carbon_redux_extended_customization_problem/) — `game_nfs_carbon_redux_ui.png` | game UI | Parts menu over a blue car: category selector + part name + material toggle (Carbon / Stock / etc.). | UI convention: one category, previewed on-car, material toggle independent of shape. Good model for our 5 styles + colour option. |
| 6 | [NFS Carbon Xbox in-game content: Aftermarket Hoods Bundle](https://news.xbox.com/en-us/2006/12/07/need-for-speed-carbon-various-in-game-content) (web) | game (text) | “unlock all the Hoods… From contours to vents”; Carbon also had AutoSculpt hood sliders (forum refs). | Games cover both **preset vents** and **contour/sculpt**; our styles should vary both plan cutouts and surface relief. |
| 7 | [GTA Online Progen Itali GTB Custom – gtaboss](https://gtaboss.gg/gta-5-online/vehicles/progen-itali-gtb-custom) + [Benny's screenshot](https://www.reddit.com/r/GTA5Online/comments/1tetxbd/hi_can_someone_please_explain_bennys_upgrades/) — `game_gta_bennys_reddit.png` | game UI + web | 14 hood options: Stock, Custom Instep, Black/Chrome Stripe, Carbon, Carbon Instep, Drop Vented, Large Vent, Carbon Large Vent, Carbon Raised Vent, Street Racer, Triple Vented, Extreme Racing, Ultra Racing + hood catches. Screenshot shows hood-up garage modifier. | GTA mixes **material**, **stripe**, **vent count** and **raised vent** as separate named styles; hood catches are tiny and invisible at distance — skip micro-detail. |
| 8 | [Forza Horizon 5 engine cover vent / hood discussion](https://codexery.com/forza/e/powers/engine-cover-vent) + [FH6 customization preview](https://www.reddit.com/r/ForzaHorizon/comments/1ryea96/forza_horizon_6_deep_dive_customization/) — `game_forza_fh6_deepdive.png` | game (text + UI) | FH5: hood parts per-car, many cars have only 1 hood/vent; engine-cover vents are usually one angled pair or twin scoop; FH6 preview shows layered body/livery UI. | Validates **twin angled opening pair** as a universal, low-risk default style; universal 5-style systems are rarer than NFS suggests, so our generator has an advantage. |
| 9 | [GT Auto / GT7 Tuning Shop screenshot](https://arstechnica.com/gaming/2022/02/everything-we-do-and-dont-know-about-gran-turismo-7/) — `game_gt7_tuningshop.jpg`; [GT Auto wiki](https://gran-turismo.fandom.com/wiki/GT_Auto) | game UI | GT7 GT Auto shop grid of aero/body parts (front/ side/ rear parts); GT7 offers hood pins, grilles, wings, liveries — **not** universal hood styles. | Hood identity in GT7 comes from livery + pins; reinforces that dark/carbon colour blocking + a few sculpted parts carry the look. |
| 10 | [CarX Drift Racing Online Steam page](https://store.steampowered.com/app/635260/CarX_Drift_Racing_Online/) — `game_carx_steam.jpg` | game | Yellow drift coupe in garage with livery, custom hood graphic, wheels, wide body. | At game scale, hood livery/panel contrast and one vent motif read first; fine weave/bolts do not. |
| 11 | [Alexander Jesse — 3D Stylised Car Models](https://alex_p_jesse.artstation.com/projects/Xn1r5L) — `asset_artstation_stylized_wire.jpg` | 3D asset wire | Grey clay low-poly car + wireframe overlay; clean quad flow over hood/cabin/fenders. | Planar hood surfaces stay near-planar quads; details belong in separate add-on islands, not welded dense topology. |
| 12 | [Modular Racing Cars wireframe sheet](https://ithappystudios.com/props/modular-racing-cars/) — `asset_modular_racing_wire.png` | 3D asset wire | 20+ low-poly race cars in wireframe top/3-4 view; wedge noses, separate hood/roof panels. | Low-poly cars read by 3–4 feature lines on hood; 2,000–4,000 tris total leaves ~100–400 tris for a hood part. |
| 13 | [Roblox Low Poly Car Mesh](https://devforum.roblox.com/t/low-poly-car-mesh/1335097) — `asset_roblox_lowpoly_mesh.jpg` | 3D asset wire | Wedge supercar with large flat planar hood, fender creases, wire edges. | Hood is a large low-curvature panel between two fender creases; conforming overlay needs only 9×5 sampled grid, not a block. |
| 14 | [Sketchfab Low-Poly Sedan](https://sketchfab.com/models/aeb2699532b4402e8b75ec8888b800b9) + tag sheets — `asset_sketchfab_*.jpg` | 3D asset | Blue boxy sedan sedans/coupe: flat hood, chamfered edges, single dark windshield strip. | Chamfered top edges and strong dark/body separation sell low-poly cars; copy same 1-voxel bevel language for hood parts. |
| 15 | [Superhive Procedural Cars](https://superhivemarket.com/products/procedural-cars-low-poly-3d-model) — `asset_superhive_procedural_cars.png`; [Procedural Cars](https://www.renderhub.com/7ka/low-poly-cars) | 3D asset | Generators produce compact low-poly cars from parameters with consistent hood/cabin language across body types. | Parameterised archetypes + shared profile sampler is the correct architecture (same as our planned fit profiles). |
| 16 | [Seibon CW carbon WRX hood installed](https://subimods.com/products/seibon-cw-style-carbon-fiber-hood-2015-2019-wrx-2015-2019-sti) — `real_wrx_seibon_cw_carbon_hood.png` | real | Blue WRX: full dark-carbon hood with wide center scoop opening + side vents; carbon panel meets body paint at fender seams; scoop/cowl area frames the opening. | Whole-panel carbon + one big body-colour contrast zone; scoop opening dark with visible lip; rear edge follows cowl curve. |
| 17 | [2015–21 WRX STI 3D carbon scoop overlay](https://www.etsy.com/listing/1731805069/2015-2021-subaru-wrx-sti-3d-carbon-hood) · [Noble RD painted scoop](https://www.importimageracing.com/products/noble-rd-style-paint-matched-hood-scoop-c7p-lightning-red-2015-2021-subaru-wrx) — `real_wrx_*` | real | Close-ups of WRX scoop: trapezoid plan, wide forward mouth with recessed dark interior, body-paint or carbon shell, thin lip; sits mid-hood, ~1/3 hood width. | Style 1 reference: shell follows hood, front face opens into dark cavity; do not make a solid ramp. |
| 18 | [Ford Performance F-150 Raptor carbon hood vent trim](https://www.ford.com/product/f150-raptor-carbon-fiber-hood-vent-trim-gloss-p2764976152) — `real_raptor_ford_carbon_vent_trim.jpg` | real (on-car close-up) | Dark blue Raptor hood: carbon rectangular bezel near cowl (~60% hood width, ~25–30% hood length) containing three clusters of vertical black strakes; 1–2 voxel raised rim, deep black slots, bright edge highlight. | Style 4 / louver bezel reference: one unified frame + multiple dark exits + strong rim; looks nothing like loose cubes. |
| 19 | [Apollo Off-Road Raptor carbon scoop](https://apollooffroad.com/products/ford-f-150-raptor-r-hood-trim-scoop-carbon-fiber-pp-2x2) · [Raptor R trim scoop](https://premiumautostyling.com/products/ford-f-150-raptor-r-hood-trim-scoop-carbon-fiber) — `real_raptor_*.png` | real | White/silver Raptor hoods with a wide black carbon insert/scoop near the cowl; large readable dark block against light paint; louver texture inside. | On bright trucks a large dark bezel reads at distance; scale increases with hood size (≈45–55% hood width). |
| 20 | [Zeta Composites Mustang GT500 carbon hood](https://zetacomposites.com/products/2015-2023-mustang-carbon-fiber-gt500-hood) · [American Muscle GT500 carbon vent installed](https://www.americanmuscle.com/mustang-hood-vent-carbon-fiber-vent-387-bkcf.html) — `real_gt500_*.png` | real | Close-ups of exposed-carbon vented hood: 3–4 deeply recessed slanted extraction slots in the rear/mid hood; complex molded recess, raised carbon lip; carbon weave gloss. | Recess depth is obvious (dark walls), outer skin is flush, vents are **in** the panel not stuck on top. Style 3/4 target. |
| 21 | [Cervinis Challenger Shaker hood kit installed](https://www.cervinis.com/08-12challenger-rt-srt-shaker-blk.html) — `real_challenger_cervinis_shaker_installed.jpg` | real (on-car) | Matte-black shaker scoop protruding through a hood cutout above a 392 HEMI; rounded rectangular top, forward opening/side reliefs, wide base flange with bolts. | Shaker is a strong silhouette option for muscle; our generic **Power Dome + mouth** emulates it without needing real engine bay. |
| 22 | [Porsche 991 GT3 RS NACA hood](https://us.sforza.tech/product/porsche-911-991-gt2-rs-carbon-front-hood/) · [718 GT4 RS carbon hood](https://us.sforza.tech/product/porsche-911-991-gt2-rs-carbon-front-hood/) · [Porsche 911 GT3 nostrils](https://www.autoevolution.com/news/hot-diggity-dog-i-m-obsessed-with-the-porsche-911-gt3-s-nostrils-156265.html) — `real_porsche_*` | real | Full hood: two large carbon-framed, deep recessed oval/trapezoid NACA ducts at rear/outer of hood, black inside with central splitter vane; in GT3 RSR livery cars, the two dark nostrils stay readable through white/blue/red livery. | Style 2 / 5 reference: **two dark recesses** spaced ~0.55–0.65 hood width apart, flush with skin, dark rim + inner vane. Works even on curved frunk. |
| 23 | [SpeedForm Camaro carbon hood vent trim](https://www.americanmuscle.com/speedform-camaro-hood-vent-trim-carbon-fiber-cc20833.html) · [EOS Camaro SS vent](https://www.phastekperformance.com/eos-hood-vent-carbon-fiber-2019-2024-camaro-ss/) — `real_camaro_*.png` | real | Blue Camaro: two slim, parallel, slightly swept black vents mid-hood, spaced ~1/3 hood width apart, each ~20–25% hood length, dark mesh fill, low-profile rim; EOS close-up shows splitter D-vane inside opening. | Style 2 reference: long narrow slots, not cubes; 2 slots with center vanes; low relief keeps it clean on sports/sedans. |
| 24 | [Verus Focus RS/ST hood louver kit](https://www.verus-engineering.com/shop/hood-louver-kit-ford-mk3-focus-rs-st-340) — `real_focus_rs_verus_louvers_*.jpg` | real (on-car) | Red Focus RS: two black rectangular louver cassettes flat on hood (left/right of center crease), angled slightly, each ~1/4 hood width × 1/4 hood length; black slats + thin rim; top view shows symmetric layout following hood crease. | Alternative Style 4 layout (2 cassettes) vs single 3-slot chevron; strong dark-on-red contrast. |
| 25 | [Race Louvers Focus center hood louver](https://racelouvers.com/ford-focus-12-18-center-hood-louver-rs-street-trim/) — `real_focus_racelouvers_vent.png` | real | Blue Focus ST with single wide center cassette of 6–8 longitudinal black slats, low black frame; spans ~40% hood width, ~25% hood length, sits mid-hood. | Louver array = bezel + repeated slats + black void; ideal for Style 4 when rendered as 3–4 chunky voxel slats. |
| 26 | [Rave Offroad Tacoma TRD Pro scoop kit](https://raveoffroad.com/products/2024-tacoma-trd-pro-hood-scoop-swap-kit) · [ExtremeTerrain Tacoma TRD Sport scoop](https://www.extremeterrain.com/tacoma-hoods.html) — `real_tacoma_*` | real (on-car + product) | White Tacoma close-up: satin black rectangular bezel with 6 horizontal slats near cowl, raised ~1–2 cm, ~45% hood width × ~25% hood length; blue Tacoma TRD Sport: body-colour raised center scoop with dark mouth. | Truck cues: squared plan, satin black frame, wide horizontal louver stack near cowl; dark bezel on light truck reads strongly. |
| 27 | [Spoon FL5 Civic Type R hood vent](https://aj-racing.com/products/spoon-carbon-hood-vent-honda-civic-type-r-fl5-coming-soon) · [Seibon FL5 vent](https://www.evasivemotorsports.com/store/product/seibon-carbon-fiber-hood-vent-honda-civic-type-r-fl5-2023/) — `real_civic_*` | real | Close-up: black mesh/slatted insert framed by carbon bezel set into hood crease; wide trapezoid 40–50% hood width, low 1-voxel lip; EOS product shows twinned opening shapes. | Vent insert must have dark inner mesh block + frame; sits in a recess (flush), not on top. Good light-car/bright-colour reference. |
| 28 | [PIRAS GR Yaris Rally1-style hood vents](https://www.pirasmotorsport.com/products/toyota-gr-yaris-rally-1-wrc-style-hood-vents-kit) · [C7 Corvette louvers](https://extremeonlinestore.com/products/corvette-c7-z06-carbon-fiber-hood-vent) · [Vorsteiner E46 V20 hood](https://vorsteiner.com/products/2000-2006-bmw-e46-m3-v20-carbon-fiber-vented-hood-1x1-glossy) | real (on-car) | GR Yaris rally livery: wide black louver panel offset to one side of hood inside black graphic area; C7: twin carbon louver insert close-up; E46: exposed carbon full hood. | Motorsport colour blocking: vents live inside the black/carbon graphic zone so livery lines don't fight the vents; copy with a carbon/black surround band. |

Other inspected real refs in the corpus: Hellcat carbon scoop (`real_hellcat_carbon_hood_vent.jpg`), GT500 vent kit (`real_gt500_vent_kit_pbdyno.png`), R35 GT-R Scopione pair (`real_gtr_r35_scopione_vents.jpg`), Porsche TechArt NACA detail (`real_porsche_techart_naca_duct.png`), Tacoma Tufskinz insert accent (`real_tacoma_tufskinz_scoop_accent.png`), WRX 3D overlay (`real_wrx_3d_carbon_scoop_overlay.jpg`), WRX factory-style vent (`real_wrx_factory_style_scoop_vent.png`), WRX Seibon OEM hood (`real_wrx_seibon_oem_carbon_hood.png`), C7 wind-tunnel louver car (`real_corvette_c7_racelouvers_windtunnel.jpg`), Camaro EOS vent (`real_camaro_ss_eos_carbon_vent.png`), BMW E46 vented hood (`real_bmw_e46_vorsteiner_v20_hood.png`).

---

## 3. Corpus summary

- **84 valid, distinct images** in `research/cosmetics-v2/images/hood-game/` (PIL-validated, min long side 440 px, no HTML/placeholders, distinct SHA-256):
  - **real-world: 32** (OEM, aftermarket, motorsport; on-car close-ups + product shots; WRX/STI, Mustang GT500, Camaro SS, Challenger, Raptor/F-150, Tacoma, Focus RS, Civic Type R FL5, GT-R, Corvette C7, Porsche 991 GT3 RS/718 GT4 RS/RSR, GR Yaris WRC, E46 M3).
  - **game: 41** (NFSU2 12 regular + 5 split, NFS MW 8, MC3 8, plus 8 UI/context: GT7 shop, CarX, NFSU2 Reddit build, Carbon Redux UI, MW Reddit, Forza FH6, MW screenshots, GTA Benny's).
  - **3D asset: 11** (ArtStation wireframe/low-poly, modular racing wireframe, Blender wireframe, Roblox mesh, Sketchfab models, Unity/Superhive/Renderhub procedural low-poly packs).
  - **paper/other: 0.**
- All sources + fields (`filename, title, subject, kind, query, image_url/original_image_url/source_url, source_page_url/page_url/source_page, width, height, bytes, sha256, access_date`) are in `images/hood-game/manifest.json`.
- **Contact sheets (all viewed with `read`):**
  - `contact_01.jpg` — game UI (CarX, FH6, GT7, GTA) + MC3 hood 1–8.
  - `contact_02.jpg` — NFS MW 2005 hoods, Carbon Redux UI, NFSU2 Beast.
  - `contact_03.jpg` — NFSU2 regular hoods (Colix→Speedline), split hoods, NFSU2 Reddit build.
  - `contact_04.jpg` — split hoods finish, NFSU2 Tri-Slot/Tsunami, 7 of 11 3D assets.
  - `contact_05.jpg` — remaining 3D assets + real E46, Camaro ×2, Challenger, Civic ×2, Corvette ×2.
  - `contact_06.jpg` — Focus ×3, GR Yaris, GT500 ×3, GT-R, Hellcat, Porsche ×3.
  - `contact_07.jpg` — Porsche TechArt, Raptor ×3, Tacoma ×3, WRX ×4.
- **Limitations (honest):**
  - Fandom hood-gallery images are low-res whole-car thumbnails (NFSU2 440×210, MW 640×360, split 510×298); MC3 images are 1734×974 but the wiki names them only “Hood 1–8” with no descriptive labels or prices. They prove style/shape conventions, not millimetre dimensions.
  - NFSU2/MW/Carbon replace the entire hood mesh; our generator is an overlay/add-on on untouched body mesh. So we emulate them with conforming overlay panels + recessed dark pockets rather than actual panel replacement.
  - Most real photos are product/installation close-ups from North-American shops/forums; no CAD drawings, no measured depth. Ratios are visual estimates cross-checked against the voxel data.
  - 3D asset references are marketing renders/wireframes of **whole cars**, not hood parts; licences of ArtStation/Sketchfab/Renderhub assets are not verified and none of their meshes were reused.
  - GT7 screenshot is a generic GT Auto parts grid (not a hood menu); Forza FH6 image is a livery/customization teaser, so Forza hood claims rely on secondary pages/text, not one definitive UI screenshot.
  - All images are kept only in the research corpus for attribution; copyright remains with sources.

---

## 4. What real and game hoods actually look like

### 4.1 Shape families (what survives at distance)

1. **Whole-skin graphic cutouts (game language).** NFSU2, MW, Carbon and MC3 mostly replace the entire hood; the option is identified by the **dark cutout pattern** plus optional **center relief**. Across MW/NFSU2 the same handful of motifs repeat: one center slot, two parallel slots, V/chevron, 3–4 slots, single center scoop, wide mouth. Carbon Fibre is a **material toggle** on the same shape, not a separate geometric style (MW page: “All hood styles can also be selected in a carbon-fiber trim”; NFSU2: CF versions of regular and split hoods).
2. **Sport/rally scoop (WRX, Tacoma, GR Yaris).** Trapezoid plan, wide front mouth, narrows and blends to hood at rear; body-colour or carbon shell; dark recessed intake. Width ≈ 28–42% hood width; length ≈ 22–34% hood length; height ≈ 1–2 cm lip / ~4–7 cm peak in our voxel scale (roughly 2–7 voxels, 5–6 typical). It must be open at the front, not a closed wedge.
3. **Twin NACA / extractor pair (Porsche GT3 RS/RSR, Camaro SpeedForm, C7, E46).** Two dark recesses or mesh-filled slots, each 4–8 voxels wide × 10–16 long, spaced 35–60% of hood width apart, nearly flush (rim 0–1 voxel proud, cavity 2–3 voxels deep). In plan they are often tapered/skewed 8–18°; inside they have 1 central vane or 2–3 louver blades.
4. **Louver cassette / gill array (Focus RS Verus/RaceLouvers, Raptor Ford trim, Tacoma TRD Pro, GT500, NFSU2 Tri-Slot/Speedline, MW Fusion).** One rectangular/trapezoid bezel (36–62% hood width, 18–28% hood length) holding 3–7 dark slats/slots. One raised frame (+1–2 voxels), dark recessed floor (−2/−3), repeated black slats/blocks (≥4 voxels wide each). Reads as texture/pattern from above; very legible in 3/4.
5. **Carbon center / full vented hood (Seibon WRX, GT500, Vorsteiner E46, Raptor carbon trim).** Dark carbon skin covers a large fraction of the hood (full hood or central 55–75%); black vents sit inside the carbon band. At 33 px the car reads as **light body + dark hood stripe/mass**; vents are secondary dark accents inside it. Glossy carbon has a bright 1-voxel rim highlight at its edges from lighting—flat-shaded facets with two carbon tones can imitate this.
6. **Shaker / power dome (Challenger Cervinis Shaker, NFSU2 Beast/Double-V, MW Double-V).** A body-colour raised center form (rounded rectangular dome or V-shaped ridge) 3–6 voxels above the hood, peaking mid/rear, with a dark forward-facing mouth or two dark nostrils. Strong side/3-4 silhouette; unique "muscle/truck" character.

### 4.2 Section profile (in our voxel language)

- **Base skin**: never a flat plate. Every vertex sits at `z_s(x, y) + relief`, where `z_s` is sampled from the hood top surface. Adjacent perimeter vertices are 1 voxel below `z_s` (sunk skirt) so no light gap appears.
- **Raised shells (scoop, dome, louver bezel)**: 1–2 voxel vertical side skirt, 1-voxel chamfer/bevel around top edges (45° flat facet — skip 1 top row vertex), flat or 2-step crown. Typical profile across a 12-voxel-wide scoop: `[base, +2, +5, +6, +6, +6, +6, +5, +2, base]`.
- **Recessed pockets (vents, NACA, nostrils)**: 1-voxel outer lip at `z_s + 1` (body or carbon), vertical wall 2 voxels down, dark floor at `z_s - 1` or `z_s - 2` (i.e. 2-voxel cavity below local skin). Back wall can slope 1 voxel (NACA ramp) and internal slats sit 1 voxel below lip so they shade differently.
- **Louver slats**: each slat 1 voxel thick (2 voxels for large trucks) and 2 voxels tall, leaning 15–25° (stair-step 1 voxel over 2–3 voxels length); gaps of 2–3 voxels dark void between slats.
- **Carbon panel**: 1-voxel-thick conforming shell (`z_s + 1`) with a 1-voxel dark perimeter gap (`z_s`) separating it from body paint. No 3–6 voxel-thick slab needed. Render top surface as 3 longitudinal lanes: left/right lanes carbon dark `0x24262c`, center lane slightly lighter `0x30333c`, edges dark seam `0x0f1014`. This gives a flat-shaded carbon-panel read without textures.
- **No overhangs beyond hood**: keep every part inside hood fender seams (y bounds with 2–4 voxel margin) and between cowl and nose shut lines.

### 4.3 Mount points, gaps and proportions (observed)

- **Cowl/windshield margin**: real hoods leave a wiper/cowl band; NFSU2/MW cutout patterns stop clearly short of the glass. Use ≥ 5–8% of hood length (2–5 voxels minimum) from `x_cowl`; never let geometry cross the windshield base or cover wipers.
- **Nose shut line**: modern hoods roll down at the front; stop 4–6% of hood length (2–4 voxels) before the bumper/nose drop. Do not run a flat panel to `x1` (code currently ends at `x1 - 0.04 len` but at constant `hz`).
- **Fender seams**: hood shoulders are 8–12% of half-width from the outer body; parts should span 25–68% of actual hood width depending on style, leaving ≥ 2–3 voxels to the seam. Current `Hw*.55` never reaches shoulder width anyway.
- **Mounting relief vs hood**: vents/louvers 0–2 voxels proud; scoops/domes 3–6 voxels proud; carbon panels 0–1 voxel proud plus seam. Real aftermarket hoods are nearly flush at panel edges—bulk only appears in the scoop/bezel.
- **Colour blocking pattern**: 2–3 materials per style: body paint (shell/lip), near-black void (recess/mesh), carbon (accent/slats/whole panel). Existing kit colours: Body `-1`, Carbon `0x262830`, White `0xecedf0`, Red `0xd62a2a`; current `Dark` `0x1c1d22`. Recommend adding/using `Void 0x101116`, `Carbon 0x262830`, `CarbonLight 0x343741`, `CarbonSeam 0x0f1014`. On dark body colours, carbon alone disappears → keep a lighter edge highlight (`CarbonLight`), or make White/Red kit colour apply as 1-voxel accent rim/stripe.
- **Body-type adaptation observed**:
  - *Sedan/hatch/coupe*: compact medium vents/scoops (30–45% hood width); clean twin slits or single scoop; hood 25–35% L.
  - *Muscle*: long flat wide hoods (median 0.34 L, 59–68 voxels long, many 170–192 voxels overall); twin wide slots, 3-slot chevron, or bold power dome/shaker; feel free to go 40–62% hood width.
  - *Exotic*: wedge/frunk hoods can be short and steep (`fit.json` yields 0.18–0.36 L); avoid tall boxes; twin flush NACA nostrils + carbon panel dominate; lower relief (2–4 voxels) and narrow footprint.
  - *Truck/pickup/SUV*: long wide flat hoods, high stance; larger dark bezel/scoop (40–55% hood width), taller relief (5–7 voxels), chunkier slats (2-voxel).
  - *Van/micro/short-nose*: min hoods (some 2–6 voxels half-width in freak cases); only low-profile slots/panels clamped to actual boundary, or fallback to minimal dark insert.

### 4.4 Cheap / ricey / ugly mistakes to avoid (seen in current sheet and overdone car mods)

- Six identical floating cubes (current style 2) or stacked rectangular boxes (“LEGO vents”).
- Body-coloured slab labelled carbon (current style 3); carbon paint-only toggle with no seam/relief.
- Vents that are just dark paint with no recess, or body-coloured cavities with no dark floor.
- Scoop that is a closed wedge with no mouth, or a tower taller than the fender line.
- Oversized square plate spanning the entire hood, touching fenders or cowl, or ignoring hood front taper.
- Symmetric-yet-misaligned patterns, vents laid over livery stripes with no frame, or sticker-like graphics.
- Chrome/white vents on a white/light car with no contrast, or carbon on black with no rim highlight.
- wiper/cowl/windscreen overlap on wedge cars; parts on rear-engine/van hood corners with wrong anchors.
- Micro details below 2–3 voxels (bolts, mesh weave, thin slots <4 voxels) that vanish at 33 px.

---

## 5. Awesome lists + GitHub repos traversed (concrete reusable ideas)

All checked via `gh api` README/source on 2026-12-19. Licences are from GitHub metadata / README; “none” means no licence file detected (do not copy code).

| Source | URL / licence | What was read | Concrete idea for hood generator |
|---|---|---|---|
| **awesome-automotive** | https://github.com/Marcin214/awesome-automotive · CC0-1.0 | 49 KB README; sections on diagnostics, AUTOSAR/ASPICE, vehicle security, autonomous vehicles, tools | Not a 3D/styling list; contains no hood/mesh assets. Useful only as a warning that automotive lists are engineering/diagnostics-heavy; nothing reusable for geometry here. |
| **awesome-blender** | https://github.com/agmmnn/awesome-blender · CC0-1.0 | README sections Modeling, Generator/Builder, Geometry Nodes, Addons | Tools/patterns worth borrowing: **LoopTools** (bridge/loft/relax), **BY-GEN** non-destructive generative modifier stacks, **Rigacar** (standard car rig), **Mesh Maze** (walks any mesh surface, bevels edges, extrudes walls — conceptually a face-walk/bevel for hood cutouts), **BagaPie** modifier stacks, **Sprytile** low-poly tile building. |
| **awesome-3D-generation** | https://github.com/justimyhxu/awesome-3D-generation · no licence file | Sections Mesh (SDM-Net, PolyGen, TM-NET, Multi-Chart GAN), Neural Field (DualSDF, etc.) | Confirms section/structured generative representations beat raw triangle ML for regular parts; heavy ML pipelines are not runtime-suitable for 1,249 cars. Use deterministic structured sections (our 9×5 profile grid). |
| **awesome-procedural-generation** | https://github.com/manycog/awesome-procedural-generation · MIT | Full README (1.6 KB; papers, thesis, videos) | Thin list; only graph-grammar/procedural modeling videos + terrain/indoor generation papers. Takeaway: decompose each part as a rule stack (base conforming patch → recess/rim → slat array → mirror) rather than monolithic meshes. |
| **mediageni/LowPolyCarGenerator** | https://github.com/mediageni/LowPolyCarGenerator · MIT | README, `shared/releases/1.7.0/adapters/car/{params.js, bodyProfile.js, styles.js, carBuilder.js}` excerpts | **Best direct pattern:** pure `stationProfile(p,t)` returns per-station `{halfW, yb, yt, top chamfer, bottom chamfer}`; both body mesh and accessories evaluate the same function so lights/parts sit on the real surface. Archetype ranges (sedan/coupe/hatch/pickup/van/sports/muscle/truck) for length, cabinStart/End, noseDrop, noseTaper, chamferTop. Copy: one profile sampler for body and hood parts; chamfered octagon cross-sections; archetype-driven parameter ranges. |
| **ArnayG/redline** | https://github.com/ArnayG/redline · **no licence file** (read-only reference) | README, `docs/LOWPOLY-SPEC.md`, `js/shapes/README.md` | Low-poly car = 8–16 body stations, same point count, 7–12 points per half-ring; quad strips get a material id each; detail pieces (`poly`, `box`, `prism`) sit `offset: 0.004 m` proud of the sampled skin; LOD keeps the 6–10 stations that matter most. Copy: compact station counts, per-strip materials, small skin offset for overlays, separate glass shell. |
| **sameerabit/godot-vehicle-models** | https://github.com/sameerabit/godot-vehicle-models · MIT | README + `addons/vehicle_models/car_model.gd` | `VehicleKit.loft` consumes sections `[z, halfW bottom, top, bottom, top, squareness]`; car example 4.40 × 1.695 × 1.46 m; `rounded_box`, `arc`; all geometry generated in code (no files). Copy: 6-float section descriptor with squareness; flat colour/materials per quad band. |
| **sqrew/carp-mesh** | https://github.com/sqrew/carp-mesh · MIT | README + `mesh.carp` function index | Pure-CPU primitives: `lathe` around `(r,z)` profile (scoop/bezel/louver rings), `prism`, `extrude-blade` with bevel, `mirror-x/y/z`, `unweld-flat`, `recompute-bounds`, `set-tint` per vertex. Copy: build scoop/vent profile by revolving/extruding a beveled section, mirror across centreline, unweld for flat shading. |
| **kayquer/rally-cars-low-poly-3d-models** | https://github.com/kayquer/rally-cars-low-poly-3d-models · CC0-1.0 | README tables | 89 glTF cars, **2,844–4,506 triangles/car**, separate `Hood`/`Tailgate` objects with hinge pivot, 9 body types (hatch 31, sedan 7, wagon 8, coupe 10, convertible 6, SUV 7, pickup 8, minivan 7, van 5), 7 classes; meters/Y-up conventions. Copy: body-type taxonomy + keep hood as its own logical part; ~3–4k tri budget supports 100–350 tris per hood overlay. |
| **kayquer/car-parts-low-poly-3d-models** | https://github.com/kayquer/car-parts-low-poly-3d-models · CC0-1.0 | README + catalog description | 190 parts, 31 types × levels (stock, street n1, sport n2, competition n3, rally n4, full n5, special); **24–1,480 tris/part (avg 414)**; vertex colours + small grayscale nearest-filter textures; material classes matte/gloss/carbon/rubber/light. Copy: per-style triangle budget ≤ ~400–600 tris, carbon/matte palette classes, consistent framing across levels so styles swap in place. |
| **curtisjamesholt/BY-GEN-public** (from awesome-blender) | https://github.com/curtisjamesholt/BY-GEN-public · NOASSERTION | README | Generative non-destructive modifier toolkit for Blender; idea of stacking deformers/modifiers (bevel + array + mirror) to derive variants from one base. |
| **digicreatures/rigacar** (from awesome-blender) | https://github.com/digicreatures/rigacar · GPL-3.0 | README | Standard car rig generator; geometry lesson is only naming/structure: wheels/car body conventions, not directly reusable for static hoods. |
| **elfnor/mesh_maze** (from awesome-blender) | https://github.com/elfnor/mesh_maze · GPL-3.0 | README | Generates patterns on arbitrary mesh surfaces by walking vertex/edge connectivity, then bevel + extrude. Conceptual model for walking our hood top grid to place recessed pockets/louvers inside valid boundaries. |
| **andrewsink/3d-low-poly-generator** (from Firecrawl developer search) | https://github.com/andrewsink/3d-low-poly-generator · not checked | README via Firecrawl developer search | STL decimation/export tool; not used — decimation is unnecessary because our parts are already low-poly. |

Developer search also surfaced `seonzxc/3d-vehicle-asset-library`, `sameerabit/godot-vehicle-models`, `kayquer/*`, `ArnayG/redline`, `mediageni/LowPolyCarGenerator`, `sqrew/carp-mesh`; the six inspected above cover generation, data layout, parts budget and primitives. Search tools exercised: Firecrawl web/images/developer, Keenable search+fetch, TinyFish search, built-in web search/webfetch, GitHub API (`gh api`).

---

## 6. Five concrete aftermarket hood styles for 2-5 Racer

**Shared coordinate system for generation** (use actual measured profile, not Hw*.55):
- `L = x1 - x0 + 1`; `W = 2·Hw`; `H = h`; `r` wheel radius (median 11.2 voxels, 0.075 L); `WB = wf - wr` (median 0.578 L); front overhang `OF = x1 - wf` (median 0.202 L).
- `x_cowl` = hood rear edge at windshield base (existing `hx`, repaired); `x_nose` = usable front edge = last column before nose roll-off (typically `x1 - max(3, 0.04L)`); hood length `ℓ_h = x_nose - x_cowl` (median 0.31 L, p10–p90 0.25–0.36 L; 45–58 voxels). Hood z surface `z_s(x, y)` from profile grid; lateral hood half-width `w_h(u)` at station u (median ~0.94 Hw ≈ 0.47 W ≈ 31–33 voxels).
- Normalised hood coordinates: `u ∈ [0,1]` from cowl to usable nose; `v ∈ [-1,1]` with actual lateral position `y = yc + v · w_h(u)`. All footprints below are in terms of `u, v` and real voxel minimums; clamp `relief ≤ 0.14·H` and `≤ 0.55·r` unless stated.
- Palette tokens: `Body` = current paint (`-1`), `Void = 0x101116`, `Dark = 0x1c1d22`, `Carbon = 0x262830`, `CarbonLight = 0x343741`, `Seam = 0x0f1014`, kit colours White `0xecedf0`, Red `0xd62a2a`. No textures; use flat material per face/quad band.
- Minimum feature: any dark recess **≥ 4 voxels wide, ≥ 9 long, ≥ 2 deep**; raised shells **≥ 2 high**; bevelled top edge 1 voxel; margins: ≥ 4 voxels ahead of cowl (`u ≥ 0.06`), ≥ 3 voxels behind usable nose (`u ≤ 0.94`), ≥ 2 voxels from hood side boundary (`|v| ≤ 0.96`), never above glass.
- Shadow-cell rule: only register solid material cells, not AABB floor..hi over the whole footprint; a conforming 1-voxel overlay should not cast a 6-voxel-deep shadow prism.

### Style summary

| # | UI name (proposed) | Plan signature (top view) | Max relief above skin | Dominant colour block | Primary refs |
|---|---|---|---|---|---|
| 1 | **Rally Scoop** | One center trapezoid scoop, 0.30–0.40 hood width, 0.28–0.36 hood length | +5…+7 at front mouth | Body shell + Void mouth | WRX/Tacoma/GR Yaris; NFSU2 Beast/G-Force; MW Eraser |
| 2 | **Twin NACA** | Two long slim slots, symmetric, 50–60% of hood width apart | +1 rim, −2 cavity | Body + Void slits (Carbon rim option) | Camaro SpeedForm, Porsche NACA, C7; MW Colix/Overdrive |
| 3 | **Carbon GT** | Central carbon shell 0.60–0.70 hood width × 0.66–0.76 length, tapered + seam + 2 vents | +1 panel, −2 vents | Carbon 2-tone + Seam + Void | Seibon WRX, GT500, Vorsteiner E46, Raptor carbon, MW CF |
| 4 | **Shark Gill Louvers** | 3–4 staggered slots/chevron across 0.50–0.64 hood width | +1 lip, −2/−3 slots | Body + Void slots + Carbon slats | NFSU2 Tri-Slot/Speedline, MW Fusion/Tri-Slot, Focus RS, Raptor vent, GT500 |
| 5 | **Power Dome** | Raised body-color center dome 0.36–0.46 hood width × 0.48–0.56 length with 2 nostrils / 1 mouth | +3…+6 | Body dome + Void/Carbon nostrils | Challenger Shaker, NFSU2 Double-V, MW Double-V/Trident, GT3 nostrils, Raptor scoop |

Pairwise distinctness is guaranteed in different channels: 1 vs 5 = single mouth vs twin nostrils/shape height; 2 vs 4 = 2 slits vs 3–4 gill array; 3 = carbon colour-block; 2/4 = flush dark cutouts. Style 3 must never rely on body colour; styles 1/5 must change silhouette.

---

### Style 1 — **Rally Scoop** (aftermarket style 1)

- **Exemplars:** WRX scoop (Etsy overlay, Noble RD painted scoop, Seibon CW carbon hood), Tacoma TRD Sport, GR Yaris WRC vents; NFS MW Eraser/Double-V; NFSU2 Beast/G-Force.
- **Footprint:** centered at `v=0`; `u = 0.28…0.66` (length `0.28–0.36 ℓ_h` = **13–20 voxels**, `0.08–0.11 L`); full width `0.32–0.40 w_h` at front mouth, tapering to `0.20–0.26 w_h` at rear (`0.18–0.23 W` ≈ **11–16 voxels** front, 7–10 rear). Front edge stays `≥ max(6, 0.15ℓ_h)` voxels behind usable nose, rear edge `≥ 5` voxels ahead of cowl. It sits around/over the front-axle zone (u of front axle ≈ 0.3–0.45 on typical car; hood extends over front overhang `OF≈0.20L`).
- **Construction:** sample `z_s` at each plan vertex. Build a closed conforming shell whose **base is `z_s(x,y)`** (skirt 1 voxel below at perimeter); top rail rises from `+2` voxels at rear (`u≈0.30`) to `+5…+6` at front mouth (`u≈0.58–0.62`), staying near `+4…+5` over a 3–4-voxel plateau, capped `min(6, 0.14H, 0.55r)` (trucks can reach 7 by relaxing to 0.16H / 0.65r). **Hollow mouth**: front face is recessed 2 voxels behind a 1-voxel-thick shell lip, opening width `0.68–0.75` of scoop width, height `55–65%` of front height; interior faces `Void`. Add 1-voxel 45° chamfer along top/side edges (drop top edge vertices by 1 inward). No bottom plate needed except 1-voxel internal floor at `z_s+1` inside mouth if needed to avoid seeing body through.
- **Palette:** outer shell `Body`; mouth/interior `Void`; optional `Carbon` shell when kit colour is Carbon, mouth stays `Void`; if kit colour White/Red, use it as a 1-voxel strip across the top lip or side cheeks (not whole shell) to preserve style identity. Avoid single-colour body blob.
- **Body-type variants:**
  - *Sedan/hatch/coupe:* standard footprint; length 0.30–0.34 ℓ_h, front width 0.34–0.38 w_h, peak +5.
  - *Muscle:* extend length to 0.34–0.38 ℓ_h, rear width 0.24–0.28 w_h, peak +6; move `u` 0.26–0.68.
  - *Exotic:* shrink to `u = 0.34…0.64`, width 0.26–0.32 w_h, peak +3…+4 (cap 0.11H); if hood slope > 0.5 voxel/col, lower peak to +3 and rotate plan alignment with slope; keep clear of cowl vents.
  - *Pickup/SUV/truck:* `u=0.30…0.68`, front width 0.38–0.44 w_h, peak +6…+7 (≤0.16H), squared rear corners.
  - *Van/box/short hood:* if `ℓ_h < 26 voxels` or `w_h < 16 voxels`, drop scoop height to +2…+3 and length 0.24 ℓ_h; if `w_h < 10`, fall back to a 4×9-voxel dark vent pod at center.
- **Attach / clearance:** base vertices follow `z_s` individually; mouth floor `z_s+1`; no vertex above `z_s+6`; front edge must not exceed `x_nose`; side walls stay inside `0.46 w_h`; no glass/wheel arrays.

### Style 2 — **Twin NACA** (aftermarket style 2)

- **Exemplars:** Camaro SpeedForm twin slits, EOS Camaro vent, Porsche 991 GT3 RS / 718 GT4 RS NACA ducts, C7 vent; NFS MW Colix/Overdrive; MC3 low twin vents.
- **Footprint:** two mirrored slots centered at `v = ±(0.24…0.30)` (center-to-center separation `0.48–0.60 w_h` = **14–19 voxels**, i.e. 25–32% of hood width apart); outer envelope `±(0.34…0.40) w_h` → **50–64% of hood width**. Each slot: `u = 0.34…0.62` (length `0.22–0.26 ℓ_h` = **10–15 voxels**, `0.06–0.08 L`), width `0.14–0.20 w_h` = **4–6 voxels** (must be ≥4); plan skew **8–16°** so inner edges sweep outward toward the nose (or follow the hood crease; never cross centreline). Min clearance to cowl 8% ℓ_h and to nose 6% ℓ_h.
- **Construction:** instead of raising boxes, carve into the sampled hood skin. For each slot: top rim ring is 1 voxel proud at `z_s+1` (`Body` or `Carbon`); cavity walls drop vertical to `z_s-1`/`z_s-2` with floor `Void` (2-voxel depth below skin, minimum 2); add a 1-voxel-thick central splitter vane running along the slot (Carbon/Dark) or 2 cross-bars at 35%/65% length; forward inner lip may ramp down 1 voxel (NACA look). Do not make a box around the slot. Optional slight overlap of body mesh is fine visually as skin is opaque; the cavity is built as a closed dark pocket under the rim.
- **Palette:** `Body` rim (main), `Void` floor/walls, `Carbon` vane/bars; if kit Carbon selected, rim becomes `Carbon`, floor `Void`, bars `CarbonLight`; if body is very dark (luma < 0.12) use `CarbonLight` 1-voxel rim or kit accent to keep slots visible.
- **Body-type variants:**
  - *Sedan/hatch/coupe:* 2 slots, 4–5 voxels wide, 11–13 long, skew 8–12°, centers `v=±0.26`.
  - *Muscle:* wider/longer slots (6–7 wide × 15–17 long), centers `v=±0.30`, skew 6–10°, depth 3 voxels; optionally taper outer ends.
  - *Exotic:* true NACA: 3–5 wide × 9–12 long, centers `v=±0.27`, peak rim only +0/+1, floor −2; if `w_h < 20`, shrink to 3–4 wide × 8–10 but keep ≥4 wide if possible; angle follows slope so slots look flush on wedge.
  - *Pickup/SUV/truck:* 5–6 wide × 13–17 long, centers `v=±0.30`, skew 4–8°, floor −2, rim +1; long dark slits visible from high chase camera.
  - *Van/short hood:* 3–4 wide × 8–10 long at `u=0.45…0.65`; if impossible (micro hood), draw a 2×4 dark flush inset (fallback) and mark fallback in fit.
- **Attach / clearance:** channels never touch; center gap between slots `≥ 6 voxels`; outer edge `≤ 0.42 w_h`; all cavities follow `z_s` at each end so a sloped hood doesn't expose gaps; no protrusion >1 voxel above skin.

### Style 3 — **Carbon GT** (aftermarket style 3)

- **Exemplars:** Seibon CW/OEM WRX carbon hood, GT500 carbon hood/vent, Vorsteiner E46 V20, Raptor carbon trim, NFS MW/NFSU2 carbon-fibre hood variants.
- **Footprint:** conforming central overlay from `u = 0.06…0.80` (length `0.68–0.76 ℓ_h` = **32–42 voxels**, `0.21–0.27 L`); half-width `v ≤ 0.62–0.68` (`0.60–0.68` of hood width; **37–44 voxels total** on median hood), tapering in plan at the nose to `84–88%` of its mid width (follows hood taper). Leave the outer body-colour shoulders visible (`v 0.68–1.0`), which is what makes it read as a carbon panel rather than a new body. Add 1-voxel dark perimeter seam (`z_s` exposed or `Seam` band) all around. Inside the panel rear half (`u=0.58…0.76`, `v=±0.24…0.34`) carve two extractor slots (4–5 wide × 8–10 long × 2 deep, `Void`) with `CarbonLight` rim; or on trucks/muscle use 3 slots (centers `v=0, ±0.34`). Optional central raised spine +1 voxel over `u=0.16…0.56`, width 0.16 w_h.
- **Construction:** sample `z_s` on a 9×5 lateral grid; top surface = `z_s + 1` (2 voxels at spine), side edge walls 1 voxel down to `z_s`, seam cells `z_s` (no gap geometry required—darker material face). Assign facet materials by lateral lane: outer lanes `Carbon` (`0x262830`), center lane `CarbonLight` (`0x343741`), perimeter ring `Seam` (`0x0f1014`); make front edge a 1-voxel bevel down. This is not a slab: no floor at `hz-6`, no rectangular AABB shadow; place an opaque dark bottom skin only if needed at `z_s` along perimeter.
- **Palette:** Carbon/CarbonLight lanes + Seam + Void vents; kit colour (White/Red) if selected = 1-voxel pinstripe along the seam or vane edges only; **never** body colour for the main panel. On black body cars, CarbonLight lanes + Seam keep contrast; if body luma is already ~Carbon, shift panel lanes to `0x343741/0x444854` or use kit accent outline.
- **Body-type variants:**
  - *Sedan/hatch/coupe:* `u 0.06–0.80`, half-width 0.62–0.66, 2 vents; taper 86%.
  - *Muscle:* wider/longer `u 0.05–0.84`, half-width 0.68–0.74, taper 92–95% (near rectangular), 3 vents near cowl (row of `Tri-Slot` inside carbon), 1-voxel body-colour border remains visible on fenders.
  - *Exotic:* narrower `u 0.08–0.78`, half-width 0.54–0.60, strong taper 80–84% toward nose, 2 large flush NACA nostrils (5–6 wide × 10–12) instead of slots; keep spine off; lower 1-voxel thickness.
  - *Pickup/SUV/truck:* `u 0.06–0.82`, half-width 0.64–0.70, 2 wide vents or 3-slot row near rear third; square corners, 1-voxel body-color margin 3–4 voxels from hood edge.
  - *Van/box:* `u 0.08–0.72`, half-width 0.54–0.60; if hood < 24 voxels long or < 24 voxels wide, reduce to a narrow center carbon stripe (half-width 0.42) with 2 small vents; if narrower than 12, skip overlay and use dark 1-voxel inset tile.
- **Attach / clearance:** stay between real hood seams (`|y| ≤ yHood(u) - 3`); stop before cowl (≥4 voxels), before nose lip (≥3); panel contours exactly on `z_s`; vents inside panel (not on its edge); no shadows beyond 1 voxel under panel.

### Style 4 — **Shark Gill Louvers** (aftermarket style 4)

- **Exemplars:** NFSU2 Tri-Slot / Formula-Style / Speedline, MW Fusion / Tri-Slot, Focus RS Verus + RaceLouvers, Raptor Ford trim, GT500 vents, GTA Triple Vented.
- **Footprint:** 3 slots (default) or 4 (trucks/exotics) in a shallow chevron; centers `u = 0.56, 0.52, 0.56` for 3 slots (outer slots swept back by 0.03–0.04 ℓ_h = ~2 voxels) and lateral centers `v = 0, ±(0.36…0.42)`; or 4 slots at `v = ±0.24, ±0.52`. Envelope **0.78–0.92 w_h = 48–58% of hood width** (3-slot) / up to 62% for 4-slot; each slot length `0.20–0.26 ℓ_h` = **10–14 voxels** (`0.06–0.08 L`), width `0.16–0.22 w_h` = **5–7 voxels**, skew ±8–14° (outer slots follow hood plan). Add `u` margins 6% cowl, 6% nose minimum.
- **Construction:** each slot = recessed pocket carved on the `z_s` grid: 1-voxel rim ring at `z_s+1` (`Body` or `Carbon`), cavity floor `z_s-2` (`Void`), 2 internal slats per slot (1-voxel-thick, 1-voxel below rim, running along the slot at 1/3 and 2/3 length) colored `Carbon`/`CarbonLight`; for truck size use 2-voxel thick slats and floor `z_s-3`. Alternative truck variant: single trapezoid bezel (`0.36–0.44 w_h` wide × `0.24–0.28 ℓ_h` long, rim +1/2 voxels, 5–6 slats) placed `u = 0.52…0.78` (Raptor/Tacoma look). All rims stay 1-voxel proud; no blocks taller than 2 voxels.
- **Palette:** body-colour rim, `Void` slot floors, `Carbon` slats, `CarbonLight` top edge of slats; if kit colour Carbon, rim becomes Carbon and slats CarbonLight; if kit Red/White, use that on rim or center slot outline for a 1-voxel accent (helps on black bodies).
- **Body-type variants:**
  - *Sedan/hatch/coupe:* 3 slots, 5×11 voxels, centers `v=0, ±0.38`, chevron sweep 2 voxels.
  - *Muscle:* 3 broad slots 7×14 or 4 slots 5×12, centers `v=0, ±0.42` (or ±0.24/±0.52), skew 6–10°; stronger relief (+1 rim, −2 floor; 2-voxel slats).
  - *Exotic:* 4 slim slots 4–5 wide × 9–10 long, centers `v=±0.22, ±0.48`, chevron 1–2 voxels, depth 2, rim +1; keep within 0.54 w_h if hood narrow.
  - *Pickup/SUV/truck:* 4 slots 6–7 wide × 14–16 long or Raptor-style single bezel with 5 slats (36–44% w_h × 24–28% ℓ_h) at `u 0.52–0.80`, floor −2/−3, rim +1/+2; bold black-on-body block.
  - *Van/box/short hood:* 3 slots 3–4 wide × 8 long at `u 0.46…0.62`; if `w_h < 18`, drop outer slots and keep single center slot 5×10.
- **Attach / clearance:** chevron slots never touch each other (gap ≥ 2 voxels) or hood edge (margin ≥ 3); slots follow local slope along their length (project each corner to `z_s`); keep clear of existing cowl/windshield trim.

### Style 5 — **Power Dome** (aftermarket style 5)

- **Exemplars:** Challenger Shaker, GT500 vented hood, Raptor R carbon scoop, NFSU2 Double-V / G-Force, MW Double-V / Trident, Porsche GT3/RSR nostrils (+ Raptor Ford multi-strake trim).
- **Footprint:** centered body-coloured dome, `u = 0.22…0.76` (length `0.48–0.56 ℓ_h` = **22–30 voxels**, `0.14–0.19 L`), max half-width `v = ±(0.36–0.44)` (dome width **36–44% of hood width**, 22–28 voxels total), tapering to `v=±0.20` at rear and front blend. Two nostrils inside dome at `u = 0.50…0.68`, centers `v = ±(0.20–0.26)` (spacing 0.40–0.52 w_h = **12–17 voxels**), each width 4–5 voxels (0.12–0.16 w_h), length `0.20–0.24 ℓ_h` = **10–13 voxels**, `Void` floor 2 voxels below dome top; or truck/muscle variant: one wide mouth (`0.40–0.48` of dome width, i.e. 10–14 voxels wide × 10–12 tall) in the front face at `u = 0.62…0.74`, recessed 3–4 voxels, `Void` with Carbon lip.
- **Construction:** for each `(x,y)` inside dome footprint compute longitudinal weight `g(u)` and lateral weight `h(v)`: `g = smoothstep(0.22→0.42)` rising, `1` until `0.62`, falls to 0 by `0.76`; `h = 1 - |v/0.42|^1.6` clamped; lift `Δz = A · g · h`, quantised to voxels, where `A = 3` (sedan/coupe), `4` (exotic), `5–6` (muscle/truck, capped at `0.14H`). Top surface = `z_s + Δz`; rim vertices sit `z_s + 0` with 1-voxel skirt; bevel top outer ring by 1 voxel. This produces a smooth 3–4-step dome (no box). Then carve/place nostrils: local dome top minus 2 voxels floor, 1-voxel `Body` or `Carbon` lip, `Void` interior with optional central 1-voxel vane; for wide-mouth variant build a 2-voxel-thick dark recessed front face behind a body-colour brow. Also add a subtle V-crease: lower center lanes by 1 voxel? Keep simple: flat-crowned arch (center +A, mid +0.7A, edge 0).
- **Palette:** `Body` dome + lip; `Void` nostrils/mouth; `Carbon` inner nostril vane or 1-voxel carbon ring; kit colour White/Red may be used for a 1-voxel center ridge stripe or mouth brow accent. If kit Carbon selected, dome outer shell becomes `Carbon`, but keep a 1-voxel `Body`-colour base band and `CarbonLight` crown facet to avoid a black blob; nostrils remain `Void`.
- **Body-type variants:**
  - *Sedan/hatch/coupe:* A=3, half-width 0.38, length 0.50 ℓ_h, nostrils 4×10 at `v=±0.22`.
  - *Muscle:* A=5 (≤0.14H), half-width 0.42–0.46, length 0.46–0.54 ℓ_h, move `u 0.26–0.76`; either twin wide nostrils 6×12 (V8 look) or single wide forward mouth on front slope (Shaker-like), `Void` 3 deep.
  - *Exotic:* A=2 (≤0.09H), half-width 0.34–0.38, `u 0.24–0.72`, twin flush nostrils 5×11 spaced `v=±0.26`, Carbon rims, V-shaped plan (pull outer edges back 2 voxels) to echo 991/718 NACA hood; lower than fenders.
  - *Pickup/SUV/truck:* A=5–6 (≤0.15H / 0.62r), half-width 0.42–0.48, `u 0.26–0.76`, single wide mouth 10–14 voxels wide × 10–12 high, 3–4 deep, Carbon brow/lip 2 voxels thick; optionally 3 vertical strakes inside Raptor-style (2–3 voxels thick) to prevent blank dark hole.
  - *Van/box:* A=2, half-width 0.34, length 0.42 ℓ_h; if `ℓ_h < 28` or `w_h < 18`, fall back to Style 2 Twin NACA geometry (still visually distinct enough if must) or a 1-voxel raised body-colour panel with 2 tiny dark insets.
- **Attach / clearance:** dome base vertices exact on `z_s`; all dome vertices inside actual hood boundary (`|y| ≤ yHood(u) - 3`); front of dome/mouth ≤ `x_nose - 4`; rear ≤ `x_cowl + 4`; max z ≤ `z_s + 6` (and below roof/glass line by ≥ 3 voxels); no wheel-arch interactions (hood x range is ahead of wheel zone).

### Style colour & shadow rules (applies to all 5)

- Per-vertex `Rgb` is not enough for multi-material styles: either add an optional face/material index or emit separate vertex ranges per palette region (Builder can set `Rgb` before each sub-primitive). Avoid hardcoding `Dark` globally; each style declares its palette relative to kit `color`.
- Shadow cell boxes: register only closed volume cells for solid shells (scoop/dome/panel skin + pockets). Do not register AABB `floor..hi` for an entire ramp/panel footprint; that is why current boxes cast rectangular blobs. A conforming 1-voxel overlay should add only 1–2 voxel shadow depth at most.
- At kit colour `Carbon`, style identity must remain via geometry/rim contrast (`CarbonLight`/body base); at Body colour, styles 1/5 remain readable via silhouette + `Void` mouth/nostrils, style 2/4 via `Void` recesses, style 3 via forced Carbon palette + seam.

---

## 7. Fitting algorithm requirements (`fit.json` / C#) and validation (all 1,249 non-bikes)

### 7.1 Extra per-car data needed

Current `fit.json` has only scalars: `x0,x1,yc,hw,h,hx,hz,dx,dz,sz,sw,sx0,sx1,nz,nw,tz,tw,slots,r,wr,wf,wheels` (≈287 bytes/car, 359 KB total, cap 2 MB). For hoods, add a compact **hood surface block** (target +120–180 bytes/car → total fit.json ~0.55–0.80 MB):

```json
"hd": {
  "xc": 112,            // cowl-side hood start x (can keep hx as alias)
  "xn": 152,            // usable front edge before nose roll-off (x1 - max(3, .04L))
  "ys": [..],           // optional hood left/right seam y or half-width w_h per station (9 ints, e.g. 24..34)
  "z":  "base85-or-int-array",  // 9 stations (u=0.06..0.94) x 5 lateral bins v=0,±.35,±.75..? heights relative to hz, int8 clipped
  "zmax": 39,           // max top z on hood for bounds/clearance
  "st": 0,              // body/hood style enum: 0 sedan,1 hatch,2 coupe,3 muscle,4 exotic(frunk),5 pickup/suv,6 van/other
  "fl": 0               // flags bitfield: 1 shortHood, 2 steepHood, 4 narrowHood, 8 frunk, 16 fallback
}
```

- Sampling: 9 stations from `u=0.06` to `u=0.94` along `[xc,xn]` (or every 4th voxel if preferred) × 5 lateral lanes `v = 0, ±0.45, ±0.85` of `w_h(u)` (center, mid, shoulder). Store `z` as signed offsets from `hz` (int8 range −32..31; actual offsets ~ +14 at cowl to −15 at nose), or uint8 absolute z. A 9×5 grid of ints is ~45 tokens; if JSON size becomes a concern, pack each value as a 2-char base64/hex byte in a compact string (45 bytes → 60 base64 chars). Keep `hz` as coarse fallback only.
- Centerline/lateral values must be clamped: `0 ≤ z ≤ H`, `zmax ≤ H`; `xn > xc + 8`; `w_h ≥ 1`.
- `st` can be inferred from geometry + name heuristics during `car_fit.py` (pickup bed present: top drops sharply behind cabin in rear third; hatch: roof extends to rear; muscle: L ≥ 165, hood fraction ≥ 0.33, roof low; exotic: hood fraction < .25 or steep nose, low H; truck/SUV: H > 1.15×median or pickup bed; van: boxy roof). Keep enum in fit for style branching/validation; never hand-author per car.
- Add `bodyStyle` distribution guards for generator variants (see §6). For any car with `w_h < 10` or `ℓ_h < 18`, set `fl |= 4|1` and let each style use its degenerate fallback (still return geometry inside hood bounds; do not disable slot—all 1,249 non-bikes must show 5 styles).

### 7.2 Corrected hood detection in `car_fit.py`

Current loop (`car_fit.py:96-102`) starts from nose `ref` and walks back until `top[i] > ref + 0.16*height`, which falsely treats rising wedge hoods as windshield. Replace with a slope/curvature break:
1. Smooth the centerline top profile `T[x] = max z within |y-yc| ≤ max(2, 0.25·hw)` over `[x0,x1]`.
2. Compute per-column slope `d[x] = T[x] - T[x-1]` (x toward nose, so hood falls: negative values). Typical hood slope magnitude 0.23–0.44 voxels/col; windshield rise is a sustained positive slope.
3. Find `xc` (cowl) by scanning **from mid-car toward the nose** (e.g. start at index `0.55L`): the first sustained run (≥3 columns) where `T[x] > T[x-1]` with average rise ≥ 1.2–1.5 voxels/col (or `T[x]` exceeds the extrapolated hood line by ≥ 2 voxels). Do not anchor on a reference within 12% of the nose, which is affected by hood slope and bumper roll-off.
4. If no clear glass rise exists (van/boxy/cab-forward), fall back to previous method but clamp to the plausible range from body style; flag `fl |= 1/2`.
5. Determine `xn` = first column from nose backward where local drop `T[x] - T[x+1]` ≤ 1.5 voxels or before final roll-off; default `x1 - max(3, round(0.04L))`.
6. Validate `ℓ_h/L = (xn-xc)/L` against expected 0.20–0.40 (p10–p90 0.25–0.36); flag outliers; compare with current values: 57 cars ≤ 0.22 (Diablo/Gallardo/Zonda 0.17–0.18 are suspicious) and 116 cars clamped at 0.62L floor — these are repair candidates, not ground truth.
7. Compute `w_h(u)` per station: at x station, scan `y` outward from centreline; include top cells with `z ≥ T[x] - 3` until either z drops > 2 in one column (fender valley/seam) or `|y-yc|` reaches `hw`; take median over stations; hood zone upper half-width measured median 0.94 hw (IQR 0.91–0.97).
8. Fix wheel radius outliers while there: `r` p10/p90 10.8/12.4, median 11.2, but max 53.6 and 9 cars `wheels=False`. `problems()` should warn if `r > 0.11 L` or `r < 0.055 L`; use `r = clamp(radius, 0.065L, 0.085L)` for relief caps.

### 7.3 Validation rules (must pass for all 1,249 cars)

1. **Schema/quality:** `hd.xc < hd.xn ≤ x1`; `T[hd.xc] - T[hd.xn] > 0`; all 45 profile z finite in `[0,H]`; `zmax = max(z)`; `w_h` each in `[1, hw]`; `st` in 0..6.
2. **No float / no bury:** for each generated style, sample vertices along perimeter/base and assert `|z(base) - z_s(x,y)| ≤ 1 voxel` for attach vertices; no underside gap > 1 voxel along footprint boundary; no vertex >1 voxel below `z_s - 2` except deliberate pocket floor (`≥ z_s - 3`).
3. **Bounds/clearance:** all vertices `xc+4 ≤ x ≤ xn-3` (except optional carbon nose ends at `xn-2`), `|y-yc| ≤ w_h(u) - 2`; top `≤ zmax + 6` and `≤ H` (or roof line if lower); no vertex inside windshield/glass zone (x ≤ xc region), no wheel-zone overlap; no overhang beyond hood seam.
4. **Minimum feature:** each `Void` recess width ≥4 voxels (or ≥3 only flagged micro-hood fallback), length ≥9; depth ≥2; relief shells ≥2 voxels; style 3 panel area ≥ 20% hood area and not body-coloured; style 2 & 4 must each have ≥2 dark pockets with area ≥ 4×9.
5. **Distinctness:** for each car, the 5 style meshes must differ pairwise by ≥ 15% in plan-view occupied-cell mask OR ≥ 20% in palette-pixel histogram (render top-down 2D grid and compare). Specifically require: style 1 and 5 have positive height z > z_s + 2 over ≥ 10% of hood footprint; style 2 has 2 non-touching pockets; style 4 has ≥3 pockets/blades; style 3 carbon pixel share ≥ 30% of hood top area.
6. **Shadow cells:** every generated solid/box cell lies in `[Pad, 255-Pad]` after x/y offset; shadow-cell addition for hood overlay ≤ 1.5× visible top area (kills current AABB bloat); `Cells` array byte coordinates within [0,255] (existing `Compose` requirement, `CarKit.cs:94`).
7. **Renderer budget:** each style ≤ ~600 triangles / ≤ ~1,200 shadow cells (kayquer avg part 414 tris); total composite within current draw budget; `Keep=4` cache unaffected.
8. **Build/resolve safety:** `CarKit.Build` succeeds for `styles=[s,s,s,s,s]` for s=1..5 on every car (generate all 5 plus stock in test/contact sheet); at least one style (ideally all) touches `z > hz` and none exceeds model bounds.
9. **Detection flags sanity:** warn if `ℓ_h/L` outside [0.20,0.40] or if `hd.fl & 4` (narrow) count > 2% of cars; most cars should get normal geometry, with flags only for genuine micro-cars.
10. **Bug guards:** assert `slots` includes `hood` for every non-bike (1,249 cars), bikes none (13); `fit.json` size < 2 MB; profile `z` grid is identical when re-run (deterministic).

---

## 8. Prioritized top 10 fixes for the parent (plus do-not-do list)

| Priority | Fix | Why / concrete change |
|---|---|---|
| P1 | **Add real hood surface + boundary profiles to `fit.json`** (`hd`: xc/xn, y_half per station, 9×5 z grid, style enum, flags) and sample all style vertices from `z_s(x,y)` | Eliminates float/bury (cowl +5, nose −9.5 voxels); single scalar `hz` cannot anchor anything. |
| P2 | **Replace all three `Hood()` cases with the five styles in §6** (`Rally Scoop`, `Twin NACA`, `Carbon GT`, `Shark Gill Louvers`, `Power Dome`) and update `Parts.StyleNames[3]` / `StyleTier` (add 6th tier, e.g. 3.8; suggested names: `Stock, Rally scoop, Twin NACA, Carbon GT, Shark gill, Power dome`) | Current 3 styles are box/ramp primitives; new styles give 5 distinct geometries + 1 stock. |
| P3 | **Use actual hood width `w_h(u)` instead of `Hw*.55`**, center/scale footprints per §6, clamp to `w_h - 2` and margins from `xc/xn` | Current style-3 panel covers ~half hood width; style-2 vents cluster inside ~37%. |
| P4 | **Carve recessed dark pockets (≥4×9×2 voxels) with 1-voxel rims and bevels**; no solid blocks for vents; openings face forward/up; louvers 1–2 voxel slats | Games/real parts read by their dark cavities + rim; matches NFSU2/MW/Camaro/Porsche/Raptor references. |
| P5 | **Per-style palette / separate material regions**: Body shell, `Void 0x101116`, `Carbon 0x262830`, `CarbonLight 0x343741`, `Seam 0x0f1014`; Carbon GT always carbon, never body colour; remove global Dark-only vent hack | Makes "Carbon GT" actually carbon; makes styles distinct on all body colours and stripes. |
| P6 | **Delete over-deep floors / AABB shadow fill for hood parts**; use `z_s-2…z_s+6` conforming solids and register only real cells in `Boxes`/shadow | Stops blocks buried 3–6 voxels under `hz` and giant shadow prisms; reduces intersection risk. |
| P7 | **Fix hood detection** (`car_fit.py:96-102` slope/curvature method, `xn` roll-off, flags) and validate all 1,249 | 57 cars get ≤0.22 hood fraction, 116 hit .62L floor; wedge supercars currently broken. |
| P8 | **Body-type/style adaptation branches + degenerate fallbacks** per §6 (`st` enum; exotic low/shallow, truck wide/tall, van short, micro-hood fallback) | One fixed size cannot fit both 135-voxel hatch and 208-voxel F-150; all 1,249 must render. |
| P9 | **Automated fit + generation validation (rules in §7.3)** over all 1,249 cars + top/front/3-4 contact sheets of 5 styles × representative body types | Catches bury/float, bounds, feature minimums, pairwise distinctness, shadow-cell bloat, and degenerate cars before merge. |
| P10 | **Distance-scale check:** render composites at garage scale and at ~33 px world scale (0.208 px/voxel); enforce ≥4-voxel dark blocks / silhouette relief; cap relief ≤0.14H and ≤0.55r | Ensures the 5 styles actually read in the race view, not only in the garage. |

**Do not do:**
- Do not bolt axis-aligned boxes/ramps onto `hz` or use `Hw*.55` as hood width.
- Do not paint style 3 body-colour and call it carbon; do not leave style 2 hardcoded to `Dark` while ignoring kit colour.
- Do not use 3 identical pairs of cubes, closed-wedge scoops, flat 2-step planks, or >6-voxel-tall slabs.
- Do not extend floors 3–6 voxels into the hood or fill AABB shadow prisms for conforming parts.
- Do not cut across or cover livery stripes with body-coloured blobs; use dark/carbon contrast + seam.
- Do not let hood features cross the cowl/windshield, nose shut-line, fender seams, or wheel zones.
- Do not trust `hx` / `hoodLen` blindly on wedge exotics; repair detection first.
- Do not add per-part textures/normal maps/decals, and do not rely on watertight Boolean CSG on the multi-shell vanilla mesh; clamp/project vertices to the measured profile instead.
- Do not disable the Hood slot for “hard” non-bike cars; use the flagged fallbacks so all 1,249 non-bikes support all five styles.

---

## 9. Sources, search access, and unverified items

**Access date:** 2026-12-19. All URLs recorded in `images/hood-game/manifest.json` at download time; page text quotes checked via Keenable/Firecrawl/web fetch the same day.

**Search capabilities used (all at least once):**
- Firecrawl: `firecrawl_search` web (NFS/Forza/GT/GTA/Midnight Club queries, Carbon bundle, Fandom pages), images (all real/game/3D queries), categories `developer` (low-poly/procedural car repos); `firecrawl_scrape` on Fandom pages (NFSU2, MW 2005, Split Hoods, Midnight Club 3, NFS Carbon, Unbound, Gran Turismo manual).
- Keenable: `search_web_pages` (NFSU2 hood lists, Forza hood options, Carbon customization, GT Auto, GTA Benny's lists) + `fetch_page_content` (Fandom hood pages).
- TinyFish: `search` (NFSU2 hood styles, Midnight Club 3 hood options).
- Built-in `websearch`/`webfetch` (NFS Carbon, CarX, Fandom NFSU2/MW hood pages).
- GitHub: `gh api` repository search, READMEs, repo trees, raw files, licences.

**Key web sources:**
- NFSU2 Hoods: https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Body_Shop/Hoods
- NFSU2 Split Hoods: https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Car_Specialties_Shop/Split_Hoods
- NFS Most Wanted (2005) Hoods: https://nfs.fandom.com/wiki/Need_for_Speed:_Most_Wanted_(2005)/Hoods
- Midnight Club 3 DUB Tuner body upgrades: https://midnightclub.fandom.com/wiki/Midnight_Club_3:_DUB_Edition/Body_Upgrades/Tuner
- NFS Carbon in-game content (hood bundle): https://news.xbox.com/en-us/2006/12/07/need-for-speed-carbon-various-in-game-content
- NFS Carbon car customization forum refs (AutoSculpt/Hoods): https://forums.supercheats.com/video-games/need-for-speed-carbon/39082/NFSC-Car-Customization.htm
- GTA Itali GTB Custom hood list: https://gtaboss.gg/gta-5-online/vehicles/progen-itali-gtb-custom ; Benny's customization page https://gta.fandom.com/wiki/Benny%27s_Original_Motor_Works/Customization
- Forza engine cover vent: https://codexery.com/forza/e/powers/engine-cover-vent ; Reddit FH5 customization wishlist/hood discussion: https://www.reddit.com/r/ForzaHorizon/comments/1fojke0/customization_in_forza_horizon_5 ; https://www.reddit.com/r/ForzaHorizon/comments/rb0jti/first_time_fh_player_disappointed_in_parts_tuning
- GT Auto / GT7 parts context: https://gran-turismo.fandom.com/wiki/GT_Auto ; https://www.gran-turismo.com/us/gt7/manual/liveryeditor/04 ; https://arstechnica.com/gaming/2022/02/everything-we-do-and-dont-know-about-gran-turismo-7/
- CarX Drift Racing Online: https://store.steampowered.com/app/635260/CarX_Drift_Racing_Online/
- Real-world product/install pages: listed per row in §2 and fully in `images/hood-game/manifest.json` (source_page_url / image_url).
- GitHub repos: listed in §5 with URLs and licences.

**Honest unverified / uncertain items:**
- Exact hood option counts: NFSU2 page table lists 22 regular names + 4 split styles; MW page lists 17 standard (+ CF trim); Midnight Club 3 page has 9 hoods with 8 preview images; counts are from wiki snapshots, not game files.
- NFS Carbon AutoSculpt hood details rely on forum posts/search snippets; no clean Carbon hood gallery with images was retrieved (only Redux UI screenshot).
- GTA hood lists vary by vehicle; the Itali GTB Custom list and generic Benny's examples are representative, not universal.
- GT7 does not offer universal hood styles (GT Auto offers aero parts/hood pins/grilles/liveries); our comparison treats it as colour/livery + micro-detail evidence only.
- All real-world ratios are visual estimates from photos (no dimensioned drawings); voxel measurements come from the repo's own compressed CAR3 cells and may include body/fender cells in the “hood-zone” width metric.
- 3D asset licences: ArtStation/Sketchfab/Renderhub/Unity/Superhive assets are marketing references only; only kayquer packs (CC0) and code licences listed in §5 were verified.
- No game mesh/code was downloaded or reused; no 3D hood-only wireframes were found (whole-car wireframes substituted, noted in §2/§3).
- `fit.json` has 1,262 entries vs catalog 1,262 cars incl. 13 bikes; all 1,249 non-bikes have hood slot; stats above computed on current repo snapshot 2026-12-19 (uncommitted state not modified).
