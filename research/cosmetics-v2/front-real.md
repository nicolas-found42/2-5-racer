# Front bumper cosmetics — real-world research (cosmetics v2)

Author: research agent `front-real` · Date: 2026-12-19 · Category: **Front bumper** (front lip/splitter, canards/dive planes, bull bar/grille guard, vent/duct inserts, widebody corner, GT3/GT4/Time-Attack aero, OEM performance packages)

Scope: shapes that **attach to an existing bumper surface** (no full bumper replacement), with emphasis on close-up mounts, contours, ratios and body-type variants. Everything below is sized for our voxel car (36 voxels/m → **1 voxel = 27.8 mm**).

---

## 1. Scout diagnosis of the current generator

Read: [`CarKit.cs`](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.cs), [`Parts.cs`](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Parts.cs), [`car_fit.py`](/Users/nicolas/Documents/github/2-5-racer/tools/car_fit.py), scout sheets `scout/scout-slot0.png` and `scout/scout-kits.png`.

Current `Front` (CarKit.cs:167–179) builds styles 1–3 from only `Yc, X1, NoseZ, NoseHalf, Hw, H`:

- Style 1 and the base of every style: `b.Ramp(x1-3, x1+5, c-w, c+w, zb, zb+4, zb+1.5)` with `w = min(NoseHalf+1, Hw)`.
- Style 2 adds two `Box(x1-6, x1+3, y0, y1, zb+1.5, zb+h*.2+3)` at `w*.78 … w*.78+1.8`.
- Style 3 adds `Box(x1-1, x1+4, c-w, c+w, bar, bar+4)` plus two `Box(x1-3, x1+4, …, zb, bar+4)` legs at `w*.62 … w*.62+3`.
- Style 4+ is not implemented: the switch falls through after the base ramp, so every style ≥ 4 is identical to style 1. `Parts.StyleNames[0]` (Parts.cs:52) only lists `Stock, Lip splitter, Canard splitter, Bull bar`, and `Parts.StyleTier` (Parts.cs:61) has only 5 entries for 4 styles — both must grow to 6 (Stock + 5).

Specific visual defects visible in `scout-slot0.png` and `scout-kits.png` (rows: green pickup, red stripes coupe/muscle, green truck, tan coupe, red classic muscle, blue sedan, blue hatch, grey sedan; kits sheet rows include more exotics/trucks):

1. **Straight shelf instead of a wrapped contour.** Every style is a constant-width prism from `x1-3` to `x1+5`. Real noses taper strongly in plan view: measured from the voxel cells, nose-tip half-width is 0.29–0.36 `hw` at the tip, 0.40–0.64 `hw` two columns back, and only reaches 0.70–0.86 `hw` 10 columns back (Audi R8: 0.29→0.64→0.70; Honda NSX: 0.36→0.70→0.85; Saleen: 0.35→0.41→0.86 at 10). A slab built at `NoseHalf+1 ≈ 0.60 hw` sticks out like a diving board with air gaps at the corners, and its square front corners miss the whole point of a lip (which follows the bumper arc and kicks up at the arch).
2. **Wrong vertical anchor and floating/ground-scraping.** `CarFit.NoseZ` is the lowest cell anywhere in the last 4 columns (`car_fit.py:138–146`). On high-nose vehicles (`nz` median 11, max 23 for trucks; 37 cars have `nz ≥ 15`, max 28 for the Daimler Motor Carriage) the ramp starts at bumper-bottom height and never ties down to the body. On 117 cars with `nz ≤ 3` the ramp floor sits on the ground (z 0–1), which will z-fight with the shadow cells; on cars where one low corner/chin defines `nz`, the rest of the width floats.
3. **Canards are vertical ears, not fins.** Style 2's two blocks are 3.6-wide, ~10–14-tall vertical slabs at ±0.78 `w`, painted body colour. In reality a canard is a thin (1.5 mm → 1 voxel) swept triangular blade that projects outward ~7–9 voxels and rises only 2–3 voxels along its chord, with an upturned outer flick (see GT3 RS / Verus references). Scout rows 3, 5, 7 show the "ears" reading as mud flaps or bolt-on brackets.
4. **Bull bar is a solid rectangular gate.** Style 3 builds a 4-voxel-thick full-width bar plus two 3-voxel-wide legs, all in body paint, spanning the full nose width and blocking the headlights/grille plane. Real bull bars are **open tubular hoops** (2–3″ tube) centred on the lower grille (centre ~0.55–0.7 of nose width, not full width), with 2 uprights rising to grille/headlight-bottom height, 1–2 cross tubes and a slatted/skid lower section; full-width brush guards are a distinct truck product with 3–5 horizontal bars and outer uprights.
5. **Monochrome body paint with no material zoning.** `Front` never calls `b.Dark(...)` and never changes `Rgb`; default colour is the body paint. Real front add-ons are almost always **black/dark trim or carbon** (lips, splitters, canards, ducts, rods) or **bare steel/chrome/black powdercoat** (bull bars), contrasting against the painted bumper. In the scout sheet each part reads as a second, blockier bumper glued onto the nose.
6. **Builder capability too narrow.** `Builder.Ramp` (CarKit.cs:126–155) only makes axis-aligned boxes with a top slope along x; there is no swept/tapered plan shape, no y-varying profile, no wedge fin, no tube, no recessed inset, no chamfer. Flat-shaded triangles are fine; the geometry vocabulary is what's missing.

---

## 2. Evidence table (28 key references)

All files live in [`research/cosmetics-v2/images/front-real/`](/Users/nicolas/Documents/github/2-5-racer/research/cosmetics-v2/images/front-real) with source URLs in `manifest.json`. Rows marked ★ are the strongest single exemplar for a style.

| # | Ref (file / source) | Type | What it shows | Geometry lesson |
|---|---|---|---|---|
| 1 | ★ `real_htautos_wrx_lip.jpg` — fastwrx.com (HT Autos V3 WRX/STI lip) | real, installed product | Black ABS lip wrapping the entire lower bumper of a white hatch/sedan, only ~2–3 voxels proud, corners sweep back | Lip = **surface-offset strip** following bumper plan arc; low protrusion; dark trim vs body paint |
| 2 | ★ `real_dbj_981_gt4_splitter.jpg` — designsbyjacob.com | real, close-up | Mint 981 GT4 splitter: thin dark blade hugging lower bumper, visible fasteners under lip, smooth wrap | Splitter follows plan contour with a uniform ~1-voxel reveal; mount line hidden under bumper edge |
| 3 | ★ `real_ford_gt500_carbon_splitter.jpg` — LMR / Ford Performance | real, inst. | Orange GT500 carbon splitter with twin vertical support rods at centre third and corner winglets | Flat rigid plane + **two rods at ±0.15–0.2 half-width from centre**, corner uprights |
| 4 | `real_gt500_splitter_lva.jpg` — liquivinyl.com | real, inst. | Grey GT500 splitter w/ rods, wide flat blade, slight wrapping at corners | Blade spans ~full bumper base width, not beyond tyres; dark carbon against paint |
| 5 | `real_pa_splitter_rods_civic.jpg` — professionalawesome.com | real, on-car close-up | Civic EK with splitter rods from bumper face down to splitter edge, quick-release pins | Rods near-vertical, anchored to bumper beam/face, not floating; 1-voxel rod line |
| 6 | `real_pa_splitter_rods_diagram.jpg` — same | real, diagram | Labelled support rod: compression fitting, clevis pin, hitch clip | Build rod as 2–3 part line with clevis collar (visual interest at 1–2 voxels) |
| 7 | `real_par_rods.jpg` — rogueengineering.com | real, close-up | Yellow bumper, rod attached to splitter lip via silver fitting | Rod top ends at bumper face mid-height, bottom at splitter front edge ~2–3 voxels back from leading edge |
| 8 | `real_c8z06_lip_canards.jpg` — extremeonlinestore.com | real, product/inst. | C8 Z06/Z07 extended dry-carbon lip + canards on yellow nose; upturned end flick and side fin | Splitter leading edge protrudes ~4–6 voxels, outer flick rises 1–2 voxels; canard sits above blade with gap |
| 9 | ★ `real_verus_diveplanes.jpg` — verus-engineering.com | real, close-up | Red 991.2 GT3/GT3 RS bumper corner with dual-element dive planes (upper + lower) mounted ahead of wheel, small outer endplate | Two-tier flat carbon fins, 1.5 mm thick; lower blade does the work; outer flick/endplate ~1 voxel tall |
| 10 | ★ `real_gw9_gt3rs_canards.jpg` — gw9design.com | real, close-up | Orange 991 GT3 RS with dark canard outline on bumper corner; swept triangular blade angling up to rear | Chord ~7–9 voxels, rise 2–3 voxels (~18°), trailing edge ends at wheel-arch opening top |
| 11 | `real_bayoptiks_canards.jpg` — bayoptiks.com | real, close-up | Large two-blade GT3 RS canard with vertical endplate on black bumper | Canard mounts on bumper shoulder (0.75–0.95 `hw`), lower edge above bumper bottom by ≥ 4 voxels |
| 12 | `real_rm_m2_gt4_canard.jpg` — ridgelinemotorsport.com | real, close-up | Yellow G87 M2: GT4+ canard + splitter detail, fin bolted on bumper side above lip | Canard is a parallelogram wedge fused to the curved bumper corner, not a box |
| 13 | `real_rm_m2_gt4_lip.jpg`, `real_rm_e46_gt4_lip.jpg` — ridgelinemotorsport.com | real, close-up | Bumper-mounted GT4 lips on purple M2 and dark-green E46: thin dark blade, subtle centre drop, upswept ends | 1-voxel-thick blade with 2–3 voxel vertical face; follows bumper bottom contour including centre dip |
| 14 | `real_maxton_718_gt4rs_splitter.jpg`, `real_rm_…` | real, inst. | Blue 718 GT4 RS Maxton splitter: layered dark lip with centre logo plate | Two-layer lip: darker main blade + lighter/body-colour or carbon accent insert |
| 15 | ★ `real_driftline_wrx_lip.jpg` + `_closeup.jpg` | real, installed + close-up | Blue WRX VA with grey/carbon-look wrap lip; close-up shows vertical corner fin joining lip to bumper | Corner end fin/winglet 3–5 voxels tall hides the join; lip wraps around the arch corner |
| 16 | `real_drake_mustang_chin.jpg` / `_chin2.jpg` | real, installed | Blue and red S550 Mustangs with low black chin spoiler protruding forward, full width, corners extend | Muscle chin spoiler: shallow 2-voxel vertical skirt, 3–5 voxel forward blade, flat centre |
| 17 | `real_sayber_s650_lip.jpg` — sayberdesign.com | real, close-up | S650 Mustang carbon lip with angled side bracket/blade near wheel | Single-piece lip with integrated side winglet; sharp planar facets suit flat shading |
| 18 | `real_hemmings_chin.jpg` — hemmings.com | real (article) | Classic Mustang front; illustrates historical chrome bumper + valance context (no modern chin part clearly readable) | *Weak visual evidence; use only for "classic chrome bumper ≠ aero lip" warning* |
| 19 | `real_tesla_modely_abs_lip.png` — tesstudio.com | real, product diagram | One-piece ABS lip outline for Model Y: full-width curved strip, raised ends, mounting tab outline | OEM-style ABS lip is a **single U-shaped strip** with tapered ends, not a rectangle |
| 20 | `real_evbase_modely_lip.png` — evbase.com | real, product | Matte dark lip wrapping lower bumper of dark SUV/crossover | Crossover/truck lip sits shallow, ends just before wheel arch |
| 21 | `real_e36_airducts.jpg` + `real_e36_fog_duct.jpg` — etsy / rdtnshop | real, close-up | E36 M bumper rectangular fog openings; one has a black round brake-cooling duct cup fitted into fog pocket | Duct insert = 1-voxel surface flange + recessed dark cup/ring in existing opening |
| 22 | ★ `real_997_smile_vent.jpg`, `real_997_smile_grille_scopione.jpg` — rsic6 / scopione | real, close-up/product | Porsche 997 GT3 "smile" curved mesh vent in bumper shoulder and carbon replacement grille strip | Curved mesh slot: 1-voxel dark frame, recessed dark lattice, follows bumper shoulder arc |
| 23 | `real_lw_frs_front.jpg`, `real_lw_400z_front.jpg`, `real_lw_bmw4_front.jpg` — libertywalk.shop | real, installed | Widebody FR-S/86, 400Z, BMW 4: deep front fascia with large centre intercooler opening, side vents, black lower splitter/fangs; bolt-on flares | Widebody front = **outward corner extension + deep lower lip + big dark openings**; keep body colour on surround, dark on splitter/vent interiors |
| 24 | ★ `real_arb_deluxe_bumper.jpg` — arbusa.com | real, product | Black winch bumper: centre hoop with 3 horizontal bars, fog cutouts, D-ring tabs, winch fairlead, slatted skid plate | Modular bull bar vocabulary: tube hoop + cross bars + lower plate with 3–5 slots |
| 25 | ★ `real_ranchhand_bullbar.jpg` — ranchhand.com | real, installed | Black Ram: full-width steel guard with raised centre hoop, 3 cross bars, louvered lower skid, lights visible behind bars | Open gaps reveal grille/headlights; full width only for trucks; bars have 1–2 voxel thickness, not walls |
| 26 | ★ `real_tac_4runner_bullbar.jpg` — tacautoparts.com | real, installed | Silver Tacoma with 3″ stainless hoop bull bar: rounded U hoop over lower grille + 4 lower vertical slats/skid, fog lights clear | A-frame hoop centred on lower grille, width ~0.55–0.65 `hw`×2, top below headlights |
| 27 | `real_trailfx_sierra_guard.jpg`, `real_americantrucks_f150_guard.jpg`, `real_westin_hdx_guard.png` | real, installed | TrailFX/ AmericanTrucks/ Westin HDX full grille guards: tall outer uprights at grille edges, 2–3 horizontal bars, mesh panel (Westin), chrome or black | Brush guard variant: outer uprights at ±0.72–0.80 `hw`, horizontal bars across grille, headlight loops optional |
| 28 | `real_hooke_ram_bumper.jpg`, `real_rago_4runner_skid.jpg` | real, product/close-up | Pre-runner steel bumper: angular hoop w/ LED bar, fog pods, louvered skid plate; Rago low-angle install shows plate under nose | Skid plate is angled 35–45° under nose, 5–8 voxels deep, with 3–4 dark slots |
| G1 | ★ `game_skfb_frontlip02.jpg`, `game_skfb_frontlip03.jpg` — Sketchfab ViperJr3D | game/3D asset | Standalone front bumper lip strips: curved "banana" plan arc, tapered/upswept ends, 2 variants | Confirms the canonical game-asset lip shape: **arc strip in plan, 1–2 voxel section, no slab** |
| G2 | `game_cgtrader_bumper.webp` / `_bumper03.webp` — CGTrader low-poly | game/3D asset | Two low-poly bumper covers: smooth curved surface with big trapezoid centre intake, side vents, fog pockets | Openings are what make a bumper read; inserts should occupy those opening zones, not protrude |
| G3 | `game_cgtrader_chaser.jpg` — CGTrader TRD bumper | game/3D asset | Low-poly JZX100 TRD bumper: boxy chin with wide central mouth and corner ducts | Low-poly bumper = 6–10 large planar facets; lips/canards should share that facet scale |
| G4 | `game_gt7_gamerant.jpg`, `game_gt7_gamepur.jpg`, `game_gt7_nsx.jpg` — GT7 screenshots | game | GT7 customization screens showing side/front aero/widebody menus on 3/4 car view | Games sell front aero via contrast dark parts + silhouette change at corners, seen from high 3/4 |
| G5 | `game_nfs_worst_kits1/2.jpg` — r/needforspeed | game | NFS body-kit shop screenshots of universally disliked wide kits | Avoid oversized, boxy, mismatched full-width slabs; they read as "worst kits" |
| G6 | `game_lowpoly_bumpers_blender.jpg`, `game_superhive_proceduralcars.png`, `game_skfb_lowpoly.jpg`, `game_skfb_bodykit.jpg`, `game_skfb_spoiler_tag.jpg`, `game_nfs_992gt3rs.webp`, `game_nfs_lancer.webp` | game/3D | Low-poly car assembly, procedural low-poly car generator, low-poly car models, NFS mod thumbnails | Flat-shaded low-poly accepts strong silhouette wedges (canards, winglets) far better than small bevel detail |

---

## 3. Corpus summary

- Folder: [`research/cosmetics-v2/images/front-real/`](/Users/nicolas/Documents/github/2-5-racer/research/cosmetics-v2/images/front-real) — **58 images** + `manifest.json` + 6 contact sheets (65 files).
  - **Real-world: 40** (OEM/aftermarket product & install photos, close-ups, 4 truck guards/bumpers, widebody, vents/ducts, lips/splitters/canards/rods).
  - **Game/3D: 18** (Sketchfab product strips & low-poly cars, CGTrader low-poly bumpers, Superhive procedural cars, NFS mods/screens, GT7 screens, Blender low-poly tutorial thumb).
  - **Other (papers/diagrams): 0** counted separately; `real_pa_splitter_rods_diagram.jpg` is a real product diagram.
- Contact sheets (all viewed with the read tool before writing visual claims): `sheet-real-1.png` … `sheet-real-4.png`, `sheet-game-1.png`, `sheet-game-2.png`.
- Manifest validation: 58 entries, unique filenames, long side 405–5497 px, every file decoded with PIL ≥ 400 px.
- Queries used (Firecrawl image search): front splitter support rods; GT4 splitter close-up; GT3 RS canards; ABS hatchback lip; truck bull bar/brush guard; ARB bull bar; fog-light duct; Liberty Walk widebody front; NFS/GT7 game references; Sketchfab/CGTrader 3D models; chin spoiler; GT3 RS vents; WRX lip; GT500 splitter; grille guard; winch/skid plate.
- Limitations: most real photos are 3/4 front product shots, not orthographic side/plan views, so exact plan arcs are inferred and cross-checked against measured car cells and published dimension guidance (HPA/Xem Studio/DesignsByJacob/Verus). Several vendor images are product renders or marketing outlines (e.g., Tesla diagram), not on-car installs. Contact-sheet tiles are 320×240, so micro-hardware (bolt counts, slot shapes) is not claimed. `real_hemmings_chin.jpg` is a weak/mislabeled example (classic Mustang without a clear modern chin part) and is excluded from evidence claims. Images are copyrighted research references only; do not ship.

---

## 4. What real/game front-bumper parts actually look like

### 4.1 Unit conversion & measured car proportions

36 voxels/m → **1 voxel = 27.8 mm**; 1 inch = 0.915 voxel; 1 cm = 0.36 voxel.

Measured from `fit.json` (front-slot cars only; catalog classes: tuner 491, exotic 411, sport 221, muscle 91, truck 35 = 1,249):

| Class | median L | median hw | W/L | H/L | r/L | noseZ/H | noseW/hw (last 4 cols) | front overhang `x1-wf` |
|---|---|---|---|---|---|---|---|---|
| tuner (491) | 158 | 33.5 | 0.43 | 0.30 | 0.072 | 0.15 | 0.60 | median 32 (range overall 8–60) |
| exotic (411) | 161 | 34.0 | 0.42 | 0.28 | 0.072 | 0.11 | 0.61 | as above |
| sport (221) | 158 | 34.0 | 0.43 | 0.31 | 0.074 | 0.14 | 0.62 | |
| muscle (91) | 174 | 34.5 | 0.40 | 0.28 | 0.068 | 0.21 | 0.66 | |
| truck (35) | 178 | 38.5 | 0.44 | 0.35 | 0.071 | 0.18 | 0.62 | |

Typical car: L≈158, W≈67, H≈47, r≈11.2, wheelbase≈95, hood height `hz`≈30 (0.64 H), bumper band between `nz`≈6–7 and ~`nz+0.45*(hz-nz)`≈16–17. Extremes to respect: Duc Smart `'05` (L=74, hw=13.5, nw=2.5), Mercedes Daimler Motor Carriage `'86` (L=90, h=62, nz=28 — no real bumper), Ford F-350 (L=231, hw=45.5), Nissan Cube classified `truck` in catalog (body class must be computed from shape, not category).

Plan-view nose shape (last columns, half-width / hw): tip 0.29–0.36 → 2 back 0.40–0.64 → 4 back 0.51–0.76 → 10 back 0.70–0.86; top of nose rises from z≈16–24 at tip to hood z≈25–33. Real-world aero numbers converted to voxels:

| Real spec | mm | Voxels |
|---|---|---|
| Splitter overhang, street/200–300 hp | up to 100 | ≤ 3.6 |
| Splitter overhang, 500–600 hp track | 150–200 | 5.4–7.2 |
| Splitter overhang, 1000+ hp | 200–300 | 7.2–10.8 (clamp to pad 8) |
| Aftermarket lip vertical drop / splitter height loss | 38–76 | 1.4–2.7 |
| Splitter static ground clearance | 60–70 | 2.2–2.5 |
| Leading edge radius | ≥ 10 (40 preferred) | 0.4–1.5 (use 1-vx chamfer) |
| Splitter plate thickness | 2–6 | 1 voxel |
| Endplate height | 100–150 | 3.6–5.4 |
| Support rods from centreline | 130–180 | 4.7–6.5 (y = ±0.14–0.19 hw) |
| Canard rise per chord (leading→trailing) | 100 / 300 (~18.4°) | 2.5 per 7.5 |
| Canard chord (typical) | 150–250 | 5.4–9 |
| Canard sheet thickness | 1.5 | 1 voxel |
| Canard outer flick / endplate | 20 | 1 voxel |
| Canard lowest point above splitter | ≥ 200–250 (min 75–100) | 7–9 (min 3–4) |
| Bull bar tube diameter | 50–75 (2–3″) | 1.8–2.7 (use 2-vx) |
| Bull bar forward protrusion | ~75–120 | 3–5 |

### 4.2 Shapes and section profiles

- **Front lip (ABS/PU)**: one continuous U-shaped strip. In plan it is the bumper contour offset outward by 0.5–2 voxels; in cross-section an inverted-L (vertical skirt 2–3 voxels + bottom foot 1–2 voxels) or shallow C-clamp over the bumper's lower edge; ends sweep back with the bumper corner and rise 1–2 voxels ("upturn") just before the wheel arch. Top edge disappears under/against the painted bumper (no visible gap); fixings are hidden underneath.
- **Splitter (carbon/aluminum/ABS)**: rigid flat plate at or 1 voxel below bumper bottom, protruding 3–8 voxels forward with a **rounded front edge in plan** (corners swept back, not square), thickness 1 voxel with a 1-voxel chamfer on the leading underside. Track versions add: vertical air dam between bumper and plate (1 voxel thick, 2–4 tall), two outer endplates (2–4 voxels tall, 2–4 long) and two support rods.
- **Canards / dive planes**: 1-voxel-thick swept triangular/parallelogram wedge bonded flat to the bumper corner. Leading edge starts near-horizontal, top surface rises toward the trailing edge (rise ~2–3 voxels over 7–9 voxels), trailing edge vertical or slightly raked, outer tip gets a 1-voxel upturned flick or 1×2-voxel endplate above the blade. Two tiers spaced 3–4 voxels vertically, lower tier larger; trailing edge ends at the wheel-arch opening's forward upper quadrant. A small 1-voxel root flange reinforces the mount line.
- **Vent / duct / grille inserts**: flush or recessed. A 1-voxel raised frame (dark trim) around a 1-voxel recessed dark mesh lattice (alternating voxels or 2–3 straight bars); "smile" vent follows the bumper's shoulder arc; round/oval fog ducts are a dark ring flange 1 voxel proud with a deep dark centre; lower centre grille insert is a trapezoid dark panel with 2–4 horizontal slats or vertical strakes.
- **Bull bar / grille guard**: open tubular assembly. Hoop = two uprights curving into a top cross tube, leaning back 10–20° with the bumper face; 1–2 mid cross bars; lower legs/slats drop to bumper bottom and join a 1-voxel angled skid plate with 3–4 slot cutouts; optional 2 fog-light pods (dark blocks with light-coloured face) and a 1–2 voxel accent recovery hook. Full-width brush-guard variant adds outer uprights near grille edges, 2–3 full-width horizontal bars and optional 1-voxel lattice panel, leaving the grille/headlight faces visible between bars.
- **Widebody front corners (attachment variant)**: bolt-on flare/extension that thickens the bumper corner outward 2–3 voxels at wheel-arch height and tapers to zero at bumper top and toward nose centre, painted body colour with a 1-voxel dark inner lip; paired with a deeper dark lower splitter and enlarged dark intake/vent zones. Do not replace the bumper.

### 4.3 Mount points and gaps

- Lip/splitter: mounts along the bumper's **lower edge/underside** across the full plan arc; rods land on the bumper face or crash bar behind the bumper skin (never the unsupported plastic alone, per GRAMS/JSI), at ±5–7 voxels from centreline, near-vertical (≤ 15° lean), top at bumper mid-height, bottom 2–3 voxels behind the blade's leading edge.
- Canards: base sits on the bumper corner flank where the surface normal points 30–60° outward; lower tier ≥ 4 voxels above bumper bottom if no splitter, ≥ 7 above splitter surface if fitted; 2-tier spacing 3–4 voxels; trailing edge at arch lip boundary.
- Inserts: lie inside/over existing openings in the bumper face (z ≈ `nz+1` to `nz + 0.55*(hz-nz)`), never into the bonnet cut line (x ≤ `hx`) or glass.
- Bull bar: top hoop at 0.55–0.72 of `nz→hz` (below headlight tops, never above hood line minus 1), uprights centred at ±0.30–0.36 hw full hoop; outer uprights 0.72–0.80 hw for full guards; mounting legs anchor at bumper face/under-bumper at `z ≈ nz` and protrude 3–5 voxels forward.

### 4.4 Materials, finishes, colour blocking

- **Default dark trim/carbon**: matte/satin charcoal `0x262830` (carbon look) with deeper shadow `0x1c1d22` for air dams, rods, recesses, mesh and rubber. This single change kills the "second painted bumper" read.
- **Body paint**: only on OEM-style lips/widebody flares when user selects Body colour; even then keep a dark 1-voxel underside/lip edge.
- **Steel**: black powdercoat `0x1c1d22` (dominant for modern off-road), or stainless/chrome `0xb8bdc4` (TAC/Westin/TrailFX), or textured grey powdercoat `0x3a3d42` (ARB/Ranch Hand products read dark grey/black). Accent red `0xd62a2a` only for recovery hooks/tow straps or a 1-voxel pinstripe.
- **Light faces**: fog/light pods should use a light grey/white face block (`0xecedf0`) inside a dark housing; lenses are not textures.
- **Colour blocking at world scale (~33 px car)**: dark lower band (lip/splitter/vent interior) + body-colour bumper + one bright accent at most. The silhouette change should come from the wheel-arch corner endplates/canard tips/winglets, not a full-width plank.

### 4.5 Body-type adaptation

- **Hatchback/sedan (tuner, sport)**: shortest overhang (~2.5–4 voxels lip, 4–6 splitter), bold wrap at corners, round fog ducts, mesh smile vents; corners end 8–12 voxels ahead of front arch.
- **Coupe/muscle**: longer, flatter nose → wider chin blade (5–6 voxels), single large canard per side acceptable, wide rectangular lower grille insert; avoid tall vents (hood sits lower relative to bumper on muscle cars, `nz/H` 0.21 vs 0.11 exotic).
- **Exotic**: low nose (`nz` 1–5, H/L 0.28) → splitter close to ground (clamp z≥2), twin rods, two-tier canards with endplate, large centre intake + smile vents; lip modest (2 voxels) since body is already low.
- **Truck/pickup/SUV (35 catalog cars, includes Cube-like boxy vehicles)**: high bumper (`nz` 10–23) → lip becomes a 3-voxel-tall valance hugging the high bumper bottom (never dangling to ground); splitter becomes a 2-voxel-thick high-clearance blade with short 4–6 voxel slanted skid face and two stout rods; canards replaced by 1 short corner deflector or omitted; vent insert = wide horizontal slat grille bar + tow-hook surrounds; bull bar is the hero style: 2-voxel tube hoop + 3–4 slats + skid plate, or full-width brush guard.
- **Outliers**: very short/narrow (L<90 or hw<18: Duc Smart) — scale all parts by L but enforce 1-voxel minimum; skip side wraps beyond 0.8 hw; skip bull bar hoop (fallback to low nudge bar). Very high/open noses (Daimler carriage, nz=28) — attach only lip strip to visible bumper bottom if `hz-nz<8` or nose band is open; otherwise short valance.

### 4.6 Cheap / ricey / ugly mistakes to avoid (also seen in `game_nfs_worst_kits*`)

- Full-width constant-width slab splitter sitting 20–30 mm proud of a tapered nose (air gaps, "shelf").
- Body-coloured canards/rods (read as ears or tethers); chrome everywhere; bright red splitter on non-race cars.
- Canards set as vertical flaps, pointing straight out sideways, or floating away from the bumper surface; upper canard larger than lower.
- Square splitter corners without endplates; rods angled 45° sideways; more than 2 rods.
- Bull bar as a solid rectangular gate spanning the whole nose and covering headlights; hoop rising above the bonnet line like a roll bar.
- Splitter below 2 voxels off the ground on a street car, or dangling below a lifted truck's bumper.
- Oversized vents/ducts painted body colour; ducts with no dark recess; fake round fog lights that cover the bumper corner.
- Widebody extensions that start abruptly with a vertical step; they must taper into the body at both ends.

---

## 5. Awesome lists, web capabilities and GitHub repositories

### 5.1 Search capabilities used (2026-12-19)

- **Firecrawl** `firecrawl_search`: web (splitter/canards/bull bar), `sources:["images"]` (18 queries used for corpus), `categories:["developer"]` (procedural car mesh + CrashCar repos).
- **Keenable** `search_web_pages` (splitter design/mounting) + `fetch_page_content` (JSI Racing splitter guide, AmericanTrucks brush-guard guide, session `ks_aBryzbMKmsvD44m0bN5qko`).
- **TinyFish** `search` (truck bull bar/grille guard mounting, returned ARB/Ranch Hand/Leonard pages) + `fetch_content` (Verus dual-element dive plane product page, GT3/GT4 fitment details).
- **Built-in** `websearch` (splitter/canard dimensional rules → HPA/Xem Studio summary, Grassroots forum canard angle rules, DesignsByJacob GT4 splitter dev blog, Occam's Racer Veloster N, GRAMS, RNG-T, TheAutoAtlas, kleinnconrad CAD docs) + `webfetch` (JSI Racing guide full page).
- **GitHub REST via `gh api`**: awesome-list READMEs, repo trees, source files and licences.

### 5.2 Awesome lists traversed

| List URL | Licence / stars | What I read | Relevance and extracted ideas |
|---|---|---|---|
| https://github.com/Marcin214/awesome-automotive | CC0-1.0, ★1167 | 438-line README, grepped 3D/Blender/mesh/design | Mostly ECU/AUTOSAR/safety/autonomous-vehicle engineering; **no body-aero geometry**. Lesson: engineering taxonomies here won't give shape recipes; useful only as a caution not to conflate vehicle engineering with cosmetic geometry. |
| https://github.com/agmmnn/awesome-blender | CC0-1.0, ★8080 | 1,160-line README sections Hard Surface, Geometry Nodes, Pipeline/Export, Assets | Linked repos read below: `digicreatures/rigacar`, `williamchange/b3dsdf`, `DB3D/Lodify`; also KIT OPS/HardOps kitbash-insert workflow and Kenney/Poly Pizza CC0 low-poly assets. Reusable ideas: **insert-on-surface kitbash** mental model for add-on parts; SDF primitives for rounded leading edges/fillets; LOD/proxy pipeline for a 33-px world car. |
| https://github.com/justimyhxu/awesome-3D-generation | no licence file, ★1197 | 298-line README, section "3D Shape Generation" by representation (mesh/point/voxel/implicit) | Part-aware generative works cited there: **SAGNet** (structure-aware, parts + relations), **PQ-NET** (part sequence), **SDM-Net** (structured deformable parts). Lesson: decompose a car into named parts with attachment relations (bumper → lip → canard), generate each part in the car's local frame; matches our slot architecture. |
| https://github.com/luisdnsantos/awesome-computer-graphics | CC0-1.0, ★1056 | 114-line README | General CG math/fundamentals; no vehicle assets. Minor: procedural shader/generation tutorials. |

(Also queried GitHub search for `awesome-racing-games`, `awesome-vehicle`, `awesome-low-poly`, `awesome-procedural-generation`: results were unrelated/security/dataset lists or empty, so they were not counted as traversed lists.)

### 5.3 GitHub repositories inspected

| Repo | Licence | Files read | Concrete reusable idea |
|---|---|---|---|
| https://github.com/unitycoder/com.unitycoder.carstudio | NOASSERTION (custom `LICENSE.md`) | README, `Runtime/Builders/CarBodyBuilder.cs`, `VehicleDefinition.cs`, `Geometry/Profile.cs`, `Geometry/MeshBuilder.cs` | **Best match.** Procedural vehicle generator with sedan/hatch/coupe/sports/SUV/pickup bodies and extras incl. **bull bar, side skirts, hood scoop, spoiler, black bumpers, fender flares, light bar**. `Profile.cs`: 1D key profile with smoothstep interpolation (no overshoot, flat at keys) for top/bottom body curves — ideal for our bumper top/bottom profile sampling. Bull bar (`CarBodyBuilder.cs:362–374`): two upright tubes at `x = ±min(hf*0.55, 0.45)`, bottom at `bumpY - 0.3*bumpH`, top at `max(hlY+0.1, bumpY+0.3)`, leaning inward to `0.6*x` at top, tube radius 0.032, one top cross tube, one mid cross tube at 45% height, plus two mount cylinders back to bumper face. `MeshBuilder.Tube` = polyline tube with 8 sides; `Block` bevel 0.05; separate `MatSlot.Trim` vs `MatSlot.Paint`. Directly reusable: hoop as polyline tubes, trim slot, bow-in at top, cross-bar heights. |
| https://github.com/Sectah/3D-Procedural-Car-Mesh-Generation | no licence file | README, tree, `Classic/Classic1FrontBumper.cs`, `Basic/CarGenerator0Grill.cs` | Car is assembled as sequential named panels (grill → grill-to-bonnet → bonnet → windscreen → roof → side panels …), each mesh randomized within width/height/depth ranges stored in `RandomControl` (`classicModel.FrontBumper.Height.x..y`). Three bumper archetypes exist as separate scripts: `Classic1FrontBumper`, `Classic2InwardFrontBumper`, `Classic3UpwardFrontBumper`. Reusable: model bumper attachments as 3 section archetypes (flat / inward-tucked / upward kick) with parametric width & height ranges per body type. |
| https://github.com/JensPars/CrashCar_procedural_generation | MIT | README, `blender_functions.py` (grep), `config.json` | Defines semantic part keys including `front_bumper`, `back_bumper`, `hood`, `front_license_plate`; randomizes damage placement over a selected part and places camera on the damage midpoint. Reusable: fixed part-landmark naming and **QA camera auto-framing on the part's bounding box** for contact sheets/garage previews. |
| https://github.com/digicreatures/rigacar | GPL-3.0 | README, `car_rig.py` (grep) | `WheelBoundingBox` / `WheelsDimension` classes derive wheel centres, track and wheelbase from wheel bounding boxes and drive constraints. Reusable: treat wheel volumes as bounding boxes and validate steering sweep clearance before allowing any front part outboard of the body. |
| https://github.com/williamchange/b3dsdf | GPL-3.0 (add-on; asset licence separate) | README, tree | 170+ SDF/vector utility node groups. Reusable concept: rounded box / sweep / fillet thinking for splitter leading edge and endplate corners; approximating 10–40 mm radius with a 1-voxel 45° chamfer in our flat-shaded mesh. |
| https://github.com/DB3D/Lodify | none stated | README, tree | LOD/proxy hot-swap system (legacy). Reusable: define garage (≤2–3 vx features) and world (~33 px car) budgets; world proxy can drop rods, mesh lattices, fasteners and keep only dark blade + canard silhouette. |
| https://github.com/Phoenix0415/ev-anatomy | no licence file | README, `src/parts.js` (grep) | Parts as separate Three.js groups with explicit metric `BoxGeometry` sizes and `toFront`/`toRear` curves; showroom explode/x-ray toggles. Reusable: parts as independent named sub-meshes with explicit local dimensions (not merged into body) for inspection/teardown views. |
| https://github.com/kleinnconrad/prototyping.rc.speedrun (found via built-in websearch, not an awesome list) | not checked | `cad/docs/front_splitter.md` (search excerpt) | RC-car splitter CAD doc: outer edge = body offset outward **10 mm at front, blending to 4 mm at sides**, plate closed under body (no gap), rear notch around chassis, and an automated clearance check to the steered front tyres at **±45° steering with 4–12 mm droop**. Directly reusable: offset-falloff law (more protrusion at centre, tuck at sides) and steering-sweep validation. |

---

## 6. Five concrete style recipes for 2-5 Racer

All geometry is built from per-car profiles (see §7). Notation: vx = voxels; `L = x1-x0+1`, `hw`, `H`, `r` (front wheel radius), `nz`, `hz`, `x1`, `hwf=yc±...`. Everything fits inside `Pad=10` (max forward protrusion 8 vx, max lateral growth 8 vx, z ≤ 251). Palette names map to existing `Parts.Colors`: Body `-1`, Carbon `0x262830`, White `0xecedf0`, Red `0xd62a2a`, plus fixed Dark `0x1c1d22` and Steel `0xb8bdc4` as part-local materials. Style 0 stays untouched stock. Suggested `Parts.StyleNames[0] = ["Stock","Contour lip","GT splitter","Dive planes","Vented fascia","Bull bar"]` (extend `StyleTier` to 6 entries).

### Style 1 — **Contour Lip** (OEM-style ABS/PU wrap lip)
- Exemplars: HT Autos WRX lip, DesignsByJacob 981 GT4 lip, Tesla Model Y ABS diagram, Driftline WRX lip, E46/M2 GT4 lip (evidence #1,2,13,15,19,20).
- Construction: for columns `d = 0 … D_wrap` back from nose (`D_wrap ≈ min(18, 0.12L)`; ~12–18 vx), take plan half-width `Y(d)` at bumper band height and place outer skin at `Y(d)+0.5 vx` (clamped ≥ 8 vx wide at nose tip so the Smart still gets a usable strip). Vertical skirt: 2 vx for cars, 3 vx for truck (`nz ≥ 10`), top edge tucked 0.5 vx into the bumper surface and bottom edge dropping `drop = min(3, max(2, nz-1))` below `nz`. Add a 1-vx horizontal bottom return foot forward at `z = nz - drop` and a 1-vx top bevel. Ends sweep back along the bumper corner to `Y(d_end) ≥ 0.86 hw` or `x = wf + 1.15r + 1` (whichever is forward) and rise 1 vx (upturn). Optional 3–4 tiny 1-vx mounting tabs on top edge (hidden). Optional 1-vx body-colour/paint accent line along the skirt mid-height for OEM+ look.
- Proportions: forward protrusion 1–2 vx (0.006–0.013 L); thickness 1 vx; drop 2 vx (0.04 H) cars, 3 vx trucks; `D_wrap` 10–18 vx; covers ±0.86–0.96 hw. Minimums: 1 vx visible reveal from every angle (at 33 px world car, 1 vx ≈ 0.2 px is invisible → rely on 2-vx vertical drop + dark colour, not protrusion).
- Palette: default Carbon `0x262830` with Dark `0x1c1d22` underside/foot; if user picks Body, skirt is body paint with Dark underside (classic chin spoiler); White/Red only on accent line.
- Variants: sedan/hatch → symmetric wrap with slight centre dip; coupe/exotic → 2-vx drop, longer corner sweep, thinner reveal; muscle → flat wide centre blade 3–4 vx forward under chin, minimal upturn; truck → 3-vx-tall straight valance along high bumper bottom with two 2×2 vx dark notches under fog lamps, no dip, no ground-seeking drop.
- Attachment: offset from measured bumper band contour, top tucked into body by 0.5 vx → zero gap; ends stay ahead of wheel arch (`x ≥ wf + 1.1r + 2`); bottom never below `max(2, nz-3)`.

### Style 2 — **GT Splitter** (bumper-mounted rigid blade, carbon/black, rods + air dam)
- Exemplars: Ford GT500 carbon splitter (twin rods + corner winglets), LVA GT500, DesignsByJacob 981/718 GT4 splitter (4″ extension, chassis brackets, slotted mounts), Professional Awesome/PAR rods, Occam's Racer Veloster N mini-splitter (2″ lip, tapered sides, speed clips), HPA/Xem rules (evidence #2–7,9,14,22,24,26).
- Construction:
  1. **Blade**: loft an arc-shaped plate at `z0 = max(2, nz-1)` (floor 2 vx), thickness 1 vx (2 vx if truck). Front edge: centre protrusion `P` vx forward of `x1` with a rounded plan arc falling off to `P_side ≈ 0.35–0.45 P` at the bumper's widest base point `y = ±0.90 hw` (offset law ~10 mm front → 4 mm sides); corners swept back to `x ≈ x1 - 2` at `±0.95 hw` (never beyond tyres/wheel sweep). Leading edge gets a 1-vx chamfer on the lower front lip (approximate 10–40 mm radius). `P = clamp(0.035L, 4, 6)` vx for street/GT4, optional 7–8 vx for Time Attack variant (`r/L`, `L` typical 158 → 5–6 vx; HPA 100–200 mm = 3.6–7.2 vx). For trucks, `P = 4–5 vx` and add a 4–5-vx-tall angled skid face under the blade.
  2. **Air dam**: 1-vx-thick vertical fence between bumper bottom and blade across the central 60% of width (`|y-yc| ≤ 0.30 hw`), height `1–2 vx` (closes the gap, JSI/FSPE detail).
  3. **Endplates**: 2 per side at `±0.90 hw` along x from `x1-2` to `x1+P_side+1`: vertical fence 2 vx tall (3–4 track), 1 vx thick, chamfered top front corner; part Carbon, inner face Dark. Corner winglet/turning vane optional 1-vx fin rising 2 vx at the outer corner (Sayber/GT500 cues).
  4. **Rods**: 2 total, at `y = yc ± clamp(0.16 hw, 4.5, 7)` vx from centreline (≈ 13–18 cm real), running from blade top at `(x1 + 0.55P, z0+1)` up-and-back to bumper face at `z ≈ nz + 0.30*(hz-nz)` (clamped ≤ hz-3), near-vertical (lean ≤ 1–2 vx over its height, ≤ 15°). Build as 1-vx square tube (2 segments with a 1-vx collar/clevis block near bottom); Steel `0xb8bdc4` or Dark. Optional 3–4 support-rod triangle gussets in Dark.
  5. Optional 2 underside ramp/tunnel wedges near outer thirds (3 vx long, 2 vx wide, 1–2 vx tall) in Dark; unseen except low garage angles.
- Proportions: forward protrusion `P` 4–6 vx (0.025–0.04 L; 5–8 max within Pad); thickness 1 vx; endplates 2–4 vx tall; rods 4–7 vx off centre; plate width ±0.90–0.95 hw. Minimums: 1-vx plate, 2-vx rod separation contrast; skip rods if `P < 3`.
- Palette: blade Carbon `0x262830`, air dam/underside Dark `0x1c1d22`, rods Steel or Dark, endplate edge optional 1-vx White/Red accent; never body paint on the blade unless user explicitly chooses Body (then keep Dark endplates/air dam).
- Variants: exotic → thin 1-vx blade, `z0=2`, 2-tier endplates; muscle → `P` up to 6, wide flat blade, no cheeks; hatch/sedan → `P=4–5`, compact endplates; truck → `z0=nz-1`, blade thickness 2, forward 4–5 plus sloped 4-vx skid face with 3 dark slots, stubbier rods; short outlier (L<90) → `P=3`, no endplates if `hw<18`.
- Attachment: top surface touches `nz-1` under bumper (1 vx embedded); air dam closes bumper-to-blade gap; rods end on bumper face; no part enters front wheel sweep box.

### Style 3 — **Dive Planes** (bolt-on canard kit, 2-tier)
- Exemplars: Verus dual-element 991.2 GT3/GT3 RS kit (1.5 mm carbon, 4 blades, VHB/bolt-on templates, lower blade does the work), GW9 GT3 RS canards, Bayoptiks GT3 RS, RM Engineering G87 M2 GT4+ canards, Hero HPA rules (rise 100 mm / 300 mm ≈ 18°, leading edge ~5° down, min 3–4″ above splitter, end flick 20 mm), Grassroots rule (trailing edge at wheel opening TDC→hub height, total AoA ≤ 35°) (evidence #9–12).
- Construction (per side, mirrored):
  - Locate bumper corner flank: columns where plan half-width `Y` between `0.74–0.96 hw`, ahead of arch (`x ≥ wf + 1.15r + 1`). Let `x_root` be where `Y ≈ 0.80 hw`.
  - **Lower canard**: planar swept fin of 1-vx thickness. Root chord `c1 = clamp(0.050L, 6, 9)` vx along the bumper corner (from `x_root+2` sweeping back/outward to arch edge), outward reach `o1 = 2–3 vx` beyond local bumper skin (do not exceed `hw` behind the corner if wheels there). Top surface rises toward trailing edge by `rise = round(0.30 * c1)` vx (2–3 vx), leading edge tilted ~5° down (1-vx drop at tip). Trailing edge height `z_trail1`; leading edge height at `z_low = max(nz+3, 8–10 vx)` (≥ 7 vx above splitter plane if present, ≥ 4 vx above bumper bottom if no splitter).
  - **Upper canard**: same family, `c2 = 0.75–0.85 c1`, reach `o2 = 0.7 o1`, offset outward 0–1 vx and up `3–4 vx`, shifted back 2–3 vx so trailing edges align near wheel-arch opening. Upper is never larger than lower.
  - **Outer flick/endplate**: 1-voxel upright at the outer trailing tip, 1–2 vx tall, 2 vx long, rising above top surface (Carbon edge or accent).
  - **Root flange**: 1-vx-wide strip along the mount line embedded 0.5 vx into bumper skin; 2 small 1-vx bolt bosses optional. Blade emerges continuously from bumper surface — no gap.
- Proportions: chord 6–9 vx (0.04–0.06 L; 0.55–0.8 r); outward reach 2–3 vx; rise 2–3 vx (~18°); tier spacing 3–4 vx; thickness 1 vx; total extension ≤ 30% of hw. Minimums: thickness 1 vx, rise ≥ 2 vx or it reads as a flat sticker, chord ≥ 5 vx.
- Palette: Carbon `0x262830` with Dark `0x1c1d22` root flange/underside; flick optional Red/White accent; body-paint variant allowed only as OEM+ package (keeps dark flick).
- Variants: exotic/coupe → 2-tier + endplate flick, longer chord (8–9); hatch/sedan → 2-tier, chord 6–7, reach 2; muscle → 1 large blade per side (chord 9, rise 3, reach 3) + small flick (matches wide flat flanks); truck → replace with single short 5-vx corner deflector at bumper corner (rise 1) or omit upper tier; high open nose (carriage) → skip canards if no continuous flank ≥ 5 vx.
- Attachment: sits on measured corner surface following its normal; trailing edge stops at `x_arch_front - 1`; lowest point ≥ 7 vx above z=2; never enters wheel steering sweep.

### Style 4 — **Vented Fascia** (GT3 RS / OEM-performance grille, vent & duct inserts + optional widebody corner flare)
- Exemplars: 997 GT3 "smile" vent + Scopione carbon grille strip, E36 M3 fog-light brake ducts, 718 GT4 RS/GT3 RS bumper vents, Liberty Walk / Rocket Bunny widebody front corners (FR-S, 400Z, BMW 4), GT7/NFS shop close-ups (evidence #21–23, G2–G4).
- Construction (pick 3–4 insert features that fit the car's nose band; all recessed/flush, protrusion ≤ 1 vx):
  1. **Lower centre intake insert**: trapezoid dark panel centred on `yc`, width `0.34–0.46 hw` (half-width), height 3–5 vx, sitting at `z = nz+1 … nz+2+height` on the plan arc (conform to `Y` at each column by stepping 1 vx). 1-vx Dark frame around perimeter, interior Carbon/Dark with 2–3 horizontal 1-vx slats (trucks/muscle) or 3–4 vertical 1-vx strakes (tuner/exotic) or alternating-voxel mesh (exotic).
  2. **Smile shoulder vents** (2, symmetric): curved 1-vx-thick dark slot strip of length 6–10 vx, height 2 vx, following the bumper shoulder where `Y ∈ 0.45–0.78 hw`, at `z ≈ nz + 0.48*(hz-nz)`; 1-vx Dark frame + recessed 1-vx Carbon/Dark interior; optional 1-vx body-colour upper eyelid.
  3. **Fog/brake ducts**: at `y = yc ± 0.60–0.72 hw`, `z = nz+2 … nz+5`: Dark 1-vx protruding ring (round/octagon approximated by 2×2 or 3×3 block with cut corners) around a 1-vx recessed near-black centre; optional body-colour collar or accent ring (Red/White) on track variant. Replaces/adds over existing fog pocket.
  4. **Widebody corner flare** (optional when Body colour selected, and for exotic/coupe/muscle): outboard bumper-corner thickening from `Y` to `Y + δ`, `δ = clamp(0.08 hw, 2, 3)` vx at arch height, tapering linearly to 0 over 8–10 vx toward nose centre and over the top 40% of bumper height; painted body colour with Dark 1-vx inner wheel-well edge; ellipse wheel-arch opening cut into the flare (arch radius `r+2`, center `wf`, opening only for `x ≥ wf - 1.05r` so it wraps the front half of the arch). Front arch flare must clear steering sweep (`1.15r` box) by ≥ 1 vx.
- Proportions: inserts sit inside z band `nz+1 … nz+0.60(hz-nz)`; centre intake half-width 0.34–0.46 hw; smile vent 6–10 vx long × 2 vx tall; ducts 3–4 vx; flare δ 2–3 vx over front half of arch, depth 10–14 vx. Minimums: 2-vx-tall frame/recess so it survives at 0.2 px/vx; 1-vx dark reveal.
- Palette: Dark `0x1c1d22` recess/frames, Carbon `0x262830` mesh/slats or steel `0xb8bdc4` grille bars on trucks; body paint on flare/eyelid; White/Red accent only on 1-vx ring/tow-hook block.
- Variants: hatch/sedan → smile vents + round fog ducts + centre mesh; coupe/muscle → wide rectangular lower intake with 3 horizontal bars + round ducts + optional corner flare; exotic → large centre opening + twin shoulder smile vents + corner brake ducts + flare; truck → 2–3-vx horizontal chrome/black grille bar across centre + rectangular tow-hook pockets (Red 1-vx hook) + squared fog pods + 3-vx flare only if body colour; short outlier → centre intake only.
- Attachment: insert panels replace nothing on the mesh; they sit in front of the bumper face as a 1-vx frame with 1-vx recessed interior (shadow cell adds depth); conform each column to `Y(d)`; flare skin sits 2–3 vx outboard of stock column and tapers into body; never overlap glass/bonnet cut (`x > hx` required) or headlight blocks.

### Style 5 — **Bull Bar** (tubular A-frame hoop/nudge bar; truck brush-guard variant)
- Exemplars: ARB Deluxe winch bumper, Ranch Hand bull bar/grille guard, TAC 3″ stainless Tacoma bull bar, TrailFX/AmericanTrucks/Westin HDX grille guards, Hooke Road/Rago pre-runner skid plate, carstudio procedural bull bar (evidence #24–28, repo §5.3).
- Construction (trucks/pickup/SUV/off-road primary):
  - **A-frame hoop**: 2 uprights at `y = yc ± clamp(0.32 hw, 6, 10)` vx (centre ~0.64 `hw` span, over lower grille), bottom at bumper bottom `z_bot = nz` (front face plane `x ≈ x1+1`), top at `z_top = nz + 0.55*(hz - nz)` (clamped ≤ `hz - 2`, below headlight top), leaning back at top by 2–3 vx to follow bumper rake and bowing inward to 0.82–0.88 of base width (carstudio uses 0.6–0.9×). Tubes are 2-vx square-bevel (or 6–8-sided extruded polygon) Carbon→actually Dark `0x1c1d22`, Steel `0xb8bdc4`, or Grey `0x3a3d42`.
  - **Cross tubes**: top cross tube joining upright tops (1–2 vx radius), mid cross tube at 0.40–0.48 of hoop height; optional third at 0.70. Gaps between bars 3–4 vx so grille stays visible.
  - **Lower legs + skid plate**: uprights continue/legs at ±0.30 hw down to bumper bottom; 3–5 vertical 1-vx slats spanning the lower hoop width (TAC/ARB look); skid plate 1-vx thick, 4–6 vx wide/6–8 vx deep, angled 35–45° downward from bumper bottom `nz` to `nz-3` (clamped z ≥ 2) with 3–4 dark slot gaps. Two mount blocks (1–2 vx) join hoop to bumper face at `z ≈ nz+0.15*(hz-nz)`.
  - **Pods/accents**: optional 2 fog/light pods 3×2×2 vx at ±0.42 hw on mid bar (Dark housing + White `0xecedf0` lens face); recovery hooks 1×2 Red `0xd62a2a` at lower corners.
- **Full-width brush guard variant** (truck/SUV Body=Steel or Dark): outer uprights at ±0.72–0.80 `hw` rising to 0.65–0.75 of `hz-nz`, 2–3 full-width horizontal bars (1-vx) spanning between outer uprights at 0.30/0.45/0.60 height, optional 1-vx lattice mesh panel (every other voxel) inside centre grille window; wrap-around headlight loops optional. Open bars, never a solid wall.
- **Non-truck variant** (sedan/hatch/coupe/exotic/muscle): low **nudge bar / rally tarmac bar**: single 2-vx tube cross bar at `z = nz+2 … nz+4`, width `±0.28 hw`, 2 uprights leaning back from bumper bottom to bar, 3-vx forward protrusion max, optional two round lamp pods above bar; no tall hoop (would block grille/hood on low cars), skip entirely for exotics with `nz ≤ 3` and `H/L ≤ 0.10`? (use low bar 1–2 vx tall instead or fallback lip). For SUV/Cube-type boxy "trucks" use compact hoop scaled to nose height.
- Proportions: hoop width 0.55–0.68 `hw` span, top at 0.55–0.72 of bumper-to-hood height, protrusion 3–5 vx, tube 2 vx, slats 1 vx wide with 2-vx gaps, skid depth 5–7 vx. Minimums: tube 1 vx (2 preferred for trucks), bar gap ≥ 2 vx, hoop ≥ 4 vx tall or it reads as a stripe.
- Palette: Dark `0x1c1d22` black powdercoat (default/modern), Steel `0xb8bdc4` (stainless/chrome), Grey `0x3a3d42` (textured), lens White, hook Red; never body paint except optional 1-vx accent strip.
- Variants: pickup/off-road → full hoop + slats + skid + pods; SUV/van/boxy → compact hoop without full-width wings; truck with `nz-3 < 2` clamp skid; street car → low nudge bar; short/narrow car → skip hoop, fall back to 1-vx bumper bar (single cross tube on two 1-vx feet).

---

## 7. Fitting algorithm requirements

### 7.1 Extra per-car data (extend `tools/car_fit.py` → `fit.json`, C# `CarFit`)

Current fit (`car_fit.py:63–155`) gives only global `nz/nw` over the last 4 columns, `hw`, `h`, `hz`, `hx`, `dx`, `dz`, `wf/wr/r`, `sz/sw/sx0/sx1`. Add compact, quantized arrays (fits budget: `fit.json` is 359 KB now, hard limit 2 MB — 1,249 × ~4 arrays × 20 values × 1 byte ≈ 100 KB):

1. **Nose plan profile** `np[K]` (uint8, K = min(20, x1-x0)): half-width `Y` (in 0.5-vx units or `round(halfwidth*2)` clamped 255) at the bumper band mid-height for each column `x1-d`. Gives plan arc for lip, splitter, canards, widebody flare.
2. **Nose section profile** `nt[K]`, `nb[K]` (uint8): top z and bottom z of solid body in each of those columns at the outer band (`|y-yc| ≥ 0.5*hw`) and centre band (`|y-yc| ≤ 0.22*hw`) → 4 short arrays (or 2 arrays with packed nibble). Needed for bumper face rake (rod tops, hoop lean), tuck line for lip top edge, avoiding bonnet/glass.
3. **Side profile per column near nose** `ns[K]`: y half-width at bumper-bottom height and at arch height so widebody flares and endplates know the local skin.
4. **Opening mask / grille box**: detect columns in the nose band where solid cells are absent between `nz` and `nz+0.5(hz-nz)` (planar holes) → store centre opening extents `gx0,gx1,gy0,gy1,gz0,gz1` and optional fog-pocket centres (`fy`, `fz`, `fr` per side) if voids found; if none detected, derive grille zone procedurally (`yc ± 0.30 hw`, `z nz+1 … nz+0.35(hz-nz)`). Inserts attach inside/near these.
5. **Front wheel-arch & steering sweep**: existing `wf`, `r`; add `w_outer` (outermost tyre half-width at `wf`), `arch_front_x` (first column where outer band drops to sill), `arch_top_z`; sweep box `x ∈ [wf - 1.05r - 1, wf + 1.15r + 2]`, `z ≤ 1.55r` (or radius `1.15r` around `wf`), `|y-yc| ≥ w_outer - 1`.
6. **Body style class** `body` (one of `hatch,sedan,coupe,muscle,exotic,truck,box,other`) + confidence, computed from shape not catalog category: pickup test (rear deck low + flat bed + cab step: `tail top z` low vs `hz` and long low rear section), box/van (roof long, rear tall & vertical), hatch (roof extends to tail, short deck), sedan (deck length ≥ 0.12 L at mid height), coupe (roof/glass length ≤ 0.30 L, 2-door-ish), exotic (H/L ≤ 0.27 and long rear deck/engine cover), muscle (hood length ≥ 0.33 L, H/L ≤ 0.33, wide). Store enum byte. (Nissan Cube in `truck` class proves catalog class is unsuitable.)
7. **Derived clearances**: `bumper_bot_z(y)` sampled at 5 lateral stations (centre, ±0.35hw, ±0.7hw); `nose_top_z`; `ground_clear = nz`; `max_protrusion` = min(8, Pad-2). C# can compute lightweight samples from arrays.

### 7.2 C# builder requirements

- Add a **`Loft`/`Section` builder** to `CarKit.Builder` (next to `Ramp`): takes a list of cross-sections (each a small polygon in y/z local frame at station x or along an arc) and emits flat-shaded quads/tris with per-section colour and computed normals; plus `Tube(points, radiusSides, rgb)`, `Wedge(...)`, `InsetPanel(...)` helpers. Triangles are fine; keep outward normals consistent with `Ramp`'s facing logic. Only add shadow cells for protrusions as today (Compose loop CarKit.cs:85–97), keeping cells within padded bounds.
- Support **material zones inside one part** (base Rgb + Dark + fixed Steel/light accents) while still honouring the user's colour choice for the Body/paint option. `Dark()` exists; add a `With(int rgb, Action)` helper.
- Cache/perf: each style ≤ ~350 triangles (garage) and a world-LOD path (canard/splitter silhouette only) — procedural generation must stay fast for 1,249 cars in garage browsing; no shadow-cell blowups (boxes list per style ≤ ~40).

### 7.3 Validation rules for all 1,249 cars

Run in `car_fit.py --check` (geometry preconditions) and in C# tests (`CarKit.Build` for every car × 5 styles):

1. **Existence/completeness**: all 1,249 non-bike cars have `front` plus new profile arrays; each of styles 1–5 yields ≥ 1 non-degenerate triangle and ≤ 350 triangles; `Parts.StyleNames[0].Length == 6` and `StyleTier.Length == 6`; no style falls through to another (compare vertex signatures).
2. **Bounds**: every vertex `x ∈ [x0-8, x1+8]` (strictly `< x1+Pad`), `y ∈ [yc-hw-8, yc+hw+8]`, `z ∈ [1.5, 250]`; forward protrusion ≤ 8; total width extension ≤ 8 per side; no NaN.
3. **Ground / bumper anchor**: min z of any front part ≥ 2 (never 0/1); lip/splitter top edge within 1 vx of a measured body column at that (x,y) (no air gap > 1 vx); every style has ≥ 60% of its cells within 1.5 vx of the stock car's cells or shadow columns (attached, not floating). For high-nose cars (`nz ≥ 15`), parts must remain tied to cells (no vertex > 2 vx below a column with no body at that x/y).
4. **Wheel clearance**: no part vertex inside the front-tyre sweep volume (ellipsoid/cylinder around `wf`, radius `1.15r`, outer face `w_outer`) unless it is an outboard flare with `|y-yc| ≥ w_outer + 1` over the arch zone; canard/splitter/endplate rear-most x ≥ `wf + 1.15r + 1` for outboard y beyond `0.7 hw`. Check left/right symmetry exact.
5. **Glass / bonnet / light safety**: no part vertex with `x ≤ hx` (cowl) except outboard corner flares confined to `|y-yc| ≥ 0.72 hw` and `z ≤ 0.60 hz`; no bull-bar tube above `hz - 1` at centre (`|y-yc| ≤ 0.5 hw`); no style adds cells above `hz` anywhere except canard flicks? (flicks should stay below `hz - 1`).
6. **Proportion clamps**: derived values `P`, `δ`, chords, drops clamped to integer voxel minimums for outliers (Duc Smart L=74/hw=13.5; Daimler nz=28; F-350 L=231, hw=45.5); assert resulting lengths/drops ≥1 vx and ≤20% of L / 15% of H; style-specific minimum visible silhouette change: bounding box differs from stock in ≥ 2 vx in at least x or z (world-scale visibility), or dark material cells ≥ 40% of part cells.
7. **Colour legality**: Body option on lip/flare keeps ≥ 1 dark voxel row; Carbon/Dark/Steel within palette; every part uses ≥ 2 distinct RGBs except bull bar in single finish (allowed).
8. **Visual QA**: render contact sheets (one row per body style × 5 styles, 3/4 front close-up set camera on front-quarter bounding box) plus close-up crop of mounts; assert no red/error pixels; compare against scout check-list (no straight slab, no ears, no gate).

---

## 8. Prioritized top 10 fixes and do-not list

### Top 10 fixes (priority order)
1. **Add nose plan/section profiles + body-style class to `car_fit.py` / `fit.json` / `CarFit`** (arrays `np, nt, nb`, openings, arch_front, body enum; keep under 2 MB). Everything else depends on it.
2. **Make front geometry contour-driven and replace the constant-width slab/box builder** with a small loft/section/wedge/tube toolkit (`CarKit.Builder`) — plan-view arc, y-varying profiles, tapered fins, tubular hoops, chamfers.
3. **Material zoning & default dark trim**: lip/splitter/canards/inserts default Carbon + Dark, rods Steel/Dark, bull bars Dark/Steel/Grey; Body is an opt-in paint, never the default block colour. Add fixed local RGBs and per-subpart colouring.
4. **Implement five real styles** — Contour Lip, GT Splitter, Dive Planes, Vented Fascia, Bull Bar — update `Parts.StyleNames[0]` and `StyleTier` (fix the style 4 fallthrough bug).
5. **Fix vertical anchoring**: anchor to sampled bumper-bottom/top z at each lateral station; clamp z ≥ 2; lift-aware truck variants (no ground-seeking ramp); special-case high/open noses.
6. **Wheel-arch and steering-sweep clearance** in both fitting and validation: wrap ends ahead of arch, endplates/canards stop at arch boundary, flares clear 1.15r sweep, left/right mirrored exactly.
7. **Build splitter as a real splitter**: rounded/swept plan front edge, 1-vx blade with chamfer, air dam, 2 outer endplates/winglets, 2 near-vertical rods at ±0.16 hw, protrusion 4–6 vx (≤ 8).
8. **Build canards as swept 2-tier fins** on the bumper corner arc: 6–9 vx chord, 2–3 vx rise, 1-vx thick, 3–4 vx tier gap, 1-vx outer flick; lower tier larger; single-blade variant for muscle.
9. **Build bull bar as an open tubular hoop/A-frame** (2 uprights bowed in at top below headlights, top + mid cross tubes, 3–5 lower slats + angled skid with slots, fog pods/hook accents) with full-width brush-guard variant only for trucks and a low nudge/rally bar for cars.
10. **Vent/duct insert kit as recessed flush geometry** (centre intake frame + slats/mesh, curved shoulder smile vents, fog/brake duct rings, optional tapered widebody corner flare in body paint) — plus automated validation + contact-sheet QA across all 1,249 cars.

### Do not
- Do not hand-author per-car parts or use catalog category as body style (Cube is `truck`).
- Do not keep the `Ramp` slab, side "ear" boxes, or rectangular bull-bar gate in any new style.
- Do not rely on booleans/cut-outs on the non-manifold vanilla soup; build parts as separate overlays (frames/recesses in front of the face, flares outside the skin) and validate attachment by proximity.
- Do not protrude beyond `Pad=10` (≤ 8 vx) or widen beyond tyres/wheel-arch; do not let any part touch z 0/1 or go below the splitter floor clamp.
- Do not put splitter/canards on the bumper with no visible connection (tape-only look): always overlap the skin by 0.5–1 vx or add tabs/rods/air-dam.
- Do not make everything chrome/red/body-coloured; avoid decals, logos, fake carbon textures, or texture/normal-map dependencies.
- Do not put bull-bar hoops above the bonnet line or across headlights; do not use full-width guards on low sports cars.
- Do not extend canards past `hw` into the wheel sweep or place upper tier above/larger than lower tier.
- Do not ship the vendor/game reference images in tracked game assets (licensing).

---

## 9. Sources and access date (2026-12-19)

**Primary web sources read:**
- JSI Racing, "Front Splitter Guide: How Functional Aero Adds Real Downforce" (2026-11-09) — https://jsi-racing.com/blogs/news/front-splitter-guide-how-functional-aero-adds-real-downforce (bumper vs chassis mount, lip vs splitter vs air dam, materials).
- Xem Studio, "Front splitter" reference notes (summarising HPA / Cranfield SAE 2018-01-0725) — https://xemstudio.com/objects/front-splitter (overhang tiers, 70 mm static height, ≥10 mm leading radius, 100–150 mm endplates).
- TheAutoAtlas, "Front Splitter: What It Is, How It Works and When It Helps" — https://theautoatlas.com/en/car-accessories/exterior/front-splitter (lip drop 1.5–3 in, gurney/upkick 20–30 mm, materials).
- GRAMS Styling, "Front Splitter Guide" — https://gramsstyling.com/blog/front-splitter-guide (rod placement 13–18 cm either side, fix to metal not plastic, approach angle).
- RNG-T, "Front Splitter: What It Is, What It Does, How It Fits" — https://rng-t.com/news/the-role-of-an-automotive-splitter-in-the-construction-of-a-vehicle (ABS/PU/carbon, mounting methods, 3–8 cm lower front).
- Hero HPA / Forum summary "Canards — Location, design, angle, and size" (Grassroots Motorsports thread + HPA module notes surfaced by built-in websearch) — https://grassrootsmotorsports.com/forum/aerodynamics-presented-nine-lives-racing/canards-location-design-angle-and-size/233541/page1 and https://www.hpacademy.com/courses/aerodynamics-fundamentals/aerodynamic-performance-devices-for-club-level-cars-front-canards (rise 100 mm / 300 mm, ~5° leading edge, ≥250 mm above splitter, 20 mm flick, tip vortex, upper vs lower tier).
- DesignsByJacob, "GT4 Front Splitter Development" (2020-03-16) — https://www.designsbyjacob.com/blogs/news/gt4-front-splitter-development (~4″ extension, 3D-scan mounts with slotted tolerance, underside diffuser scoops).
- Occam's Racer, "Veloster N Mini Splitter and Canards" (2025-07-05) — https://occamsracers.com/2025/07/05/veloster-n-mini-splitter-and-verus-canards (36″×2″ splitter, side taper, lower canard does the work, speed clips/rods to bumper beam).
- Verus Engineering product page, "Dual-Element Dive Plane (Canard) Kit – Porsche 991.2 GT3/GT3 RS" (via TinyFish fetch_content) — https://www.verus-engineering.com/shop/dual-element-dive-plane-canard-kit-porsche-991-2-gt3-gt3-rs-1187 (1.5 mm pre-preg carbon, 4 pieces, VHB/bolt-on, CFD/CAD from scan data).
- AmericanTrucks, "Truck Brush Guards & Bull Bars: Complete Buyer's Guide" (Keenable fetch) — https://www.americantrucks.com/how-to-install-a-brush-guard-a-guide-to-truck-grille-brush-guards-at-tech-guides.html; plus ARB USA product pages (Deluxe 3414090, Summit MKII Tacoma 3423220B) — https://store.arbusa.com/deluxe-bumper-3414090/ , https://store.arbusa.com/summit-mkii-winch-bumper-for-toyota-tacoma-2024/ ; Ranch Hand "Bumper vs Bull Bar vs Grille Guard" — https://www.ranchhand.com/advice/bumper-vs-bull-bar-vs-grille-guard ; TAC 3″ Tacoma bull bar; TrailFX, Westin HDX, Hooke Road, Rago Fabrication product pages (all URLs in `manifest.json`).
- Product pages for lips/splitters/canards/vents/widebody (all URLs in `manifest.json`): fastwrx.com (HT Autos), driftlineparts.com, designsbyjacob.com, maxtondesignusa.net, ridgelinemotorsport.com, adro.com, extremeonlinestore.com, gw9design.com, bayoptiks.com, liquivinyl.com, lmr.com, americanmuscle.com, sayberdesign.com, tesstudio.com, evbase.com, rsic6.com, scopione.com, libertywalk.shop, etsy/rdtnshop (E36 ducts).
- GitHub repos and awesome lists listed with URLs in §5; the RC CAD doc https://github.com/kleinnconrad/prototyping.rc.speedrun/blob/main/cad/docs/front_splitter.md from built-in websearch.

**Honest unverified items:**
- Millimetre-to-voxel ratios assume uniform 36 vx/m and are rounded to integer voxels; real per-model part dimensions vary by platform and were not measured.
- Plan-view nose widths/top heights were sampled from voxel cells for 5 representative cars (NSX, R8, Le Mans Quattro, Saleen, Pajero Evo) plus distribution over `fit.json`; other cars' exact contours still need the proposed `fit.py` arrays.
- Canard/canard-tier angles and rod placement are based on published generic guidance plus photos, not wind-tunnel data for our shapes; visual tuning on rendered contact sheets is expected.
- Licence for `unitycoder/com.unitycoder.carstudio` is a custom `LICENSE.md` (`NOASSERTION`) and for `Sectah/3D-Procedural-Car-Mesh-Generation`, `DB3D/Lodify`, `Phoenix0415/ev-anatomy` no licence file was found; only concepts/ratios were reused, no code copied. `b3dsdf` and `rigacar` are GPL-3.0 (no code copied).
- Voxel triangle/tri budgets (≤350 tris/style) and 2 MB fit.json estimates are proposals, not yet tested in the C# build.
- Image licence status was not cleared for redistribution beyond this private research folder.
