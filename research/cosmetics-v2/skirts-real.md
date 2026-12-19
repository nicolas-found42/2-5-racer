# Side skirts — real-world research (cosmetics v2)

Agent: `skirts-real` · Access date: **2026-12-19** · Category: **Side skirts** (side sill extensions, side splitters, rocker panels, side steps / running boards / rock sliders)
Deliverables: this report, `research/cosmetics-v2/images/skirts-real/` (70 images + `manifest.json` + 6 contact sheets).

> Snapshot note: while this research ran, `tools/car_fit.py`, `fit.json` and `Parts.cs` were updated concurrently (04:40) with `body`, `roof`, `tg`, `ng`, `rg`, `sgw[9]`, `sgz[9]`. Section 7 and the recipes use those **current** fields. `CarKit.cs` still contains the old rectangular box skirts (lines 181–202), which is what Section 1 diagnoses.

---

## 1. Scout diagnosis of the current generator

Sources read: `csharp/src/Racer.Game/Render/CarKit.cs` (273 lines), `csharp/src/Racer.Core/Parts.cs`, `tools/car_fit.py`, `research/cosmetics-v2/scout/scout-slot1.png` (4 columns: stock, Flat sills, Stepped sills, Side scoops), `scout-kits.png`, and `fit.json`.

Scale facts: 36 voxels per metre → **1 voxel = 2.78 cm**. Median car L = 157–177 vox (4.4–4.9 m), W = 67–77 vox, H = 46–64 vox, wheel run radius R = 12–13 vox, fitted skirt span = 0.42–0.47 L, median sill z = 5–10 vox. In the world the car is ~33 px long (~0.21 px/voxel), so only colour blocking and 2–3 voxel silhouette changes survive; in the garage 1 voxel features are visible.

Concrete visual problems in `CarKit.Skirts` (`CarKit.cs:181-202`):

| # | Defect | Evidence (file/line + scout image) |
|---|---|---|
| 1 | **Oversized rectangular slab instead of a skirt.** `b.Box(x0, x1, s-2 .. s+4, zb .. zb+5)` = 5 vox (≈14 cm) tall and **4 vox (≈11 cm) protruding** past the sill half-width. Real extensions protrude 2–5 cm (0.7–1.8 vox) and drop 3–7 cm (1–2.5 vox); only full race boards reach 10–14 cm. | `CarKit.cs:186-188`; `scout-slot1.png` col 2 rows 1, 5, 6, 8: a straight plank bolted to the side, ends square-cut. |
| 2 | **No end shaping / no arch fit.** Span is one global rectangle from `sx0` to `sx1`; no taper, no angled tip, no upturned winglet, no following of the wheel-arch curve. `sx0 = wr + 0.95 r` overlaps the wheel radius by 0.6 vox in the new fit. | `CarKit.cs:183, 187`; `car_fit.py:279-280`; scout col 2 red hot-rod (row 2) and orange coupe (row 4): slab stops/hovers beside the wheel with a visible gap and blunt vertical cap. |
| 3 | **Wrong anchor: global median sill instead of the per-column rocker line.** Uses scalar `SillZ`, `SillHalf`; bottom is flat at `zb = max(.5, SillZ-2.5)`. Cars with rising sills, introduced side vents, flared arches or high ride height get a floating or buried box. Even with the new `sgw/sgz`, `sgz` ranges 1–24 vox and 64 cars have side-width spread >3 vox. | `CarKit.cs:183`; earlier fit outliers `sw/hw` down to 0.34 and `sz` up to 19.6 vox (0.35 H); scout col 2 rows 2, 4, 5, col 3 rows 2, 5: red/orange slabs look detached or pierce the body. |
| 4 | **Stepped sills are two stacked boxes, not a stepped profile.** Upper box `s-2..s+3` (z `zb+2.5..zb+6.5`) plus a lower box sticking out further (`s+2..s+5.5`, z `zb..zb+3`). It reads as two bricks or a split pipe; in the scout image the red roadster/coupe gets a double-decker red slab that hangs outside the bodywork. | `CarKit.cs:189-192`; scout col 3 rows 2, 4, 5. |
| 5 | **Side scoops are glued-on dark bricks.** Two 14-vox-long × 7-vox-tall × 5-vox-deep dark boxes (`x1-20..x1-6`, `x0+6..x0+20`, z `zb+4..zb+11`, y up to `s+6`) sit high on the side, collide with the door skin, wheels and arches, and read as black blocks stuck on, not a recessed scoop or fender exit. | `CarKit.cs:193-199`; scout col 4 rows 1, 2, 4, 8: black rectangles near one or both ends, sometimes half-buried so only one shows. |
| 6 | **No body-type awareness, no finish variety.** All 35 trucks (17 detected `pickup`, 16 hatch/SUV-ish, 2 trunk) receive the same low tuner slab – on `scout-slot1.png` row 3 (green pickup) it is a box under the cab, never a step. Everything is single-colour `Rgb = paint` except `Dark=0x1c1d22`, so carbon/gloss black/matte/painted/two-tone cannot be expressed, and no accent pinstripe exists. | `CarKit.cs:31, 185-200`; `Parts.cs` `Colors`; `fit.json` `body` counts. |

Three secondary defects: (a) boxes are filled as solid shadow boxes in `Compose` (`CarKit.cs:86-97`), so a 4-vox-out slab adds a thick wall of shadow cells on every car; (b) `yIn = s-2` assumes the body skin is 2 vox thick vertically, which leaves gaps once the side is sculpted (rocker tumblehome) or a fender flare protrudes; (c) `Dark()` is hard-coded to `0x1c1d22`, giving no separation between matte plastic, gloss black trim and carbon.

---

## 2. Evidence table (viewed on contact sheets)

All files are in `research/cosmetics-v2/images/skirts-real/`; every claim below comes from a sheet I actually viewed (contact sheets are thumbnails, so fine weave detail is not claimed). Full URLs are in `manifest.json`.

| # | File | Real/game/3D | What it shows | Geometry lesson |
|---|---|---|---|---|
| 1 | `r_gt3rs_992_dmc.jpg` | real (motorsport OEM+) | Red 992 GT3 RS, carbon lower skirts with tall vertical front flic behind the front wheel and blade wrapping toward rear arch | Skirts are part of the aero undercut; tallest element (flic) sits at the front arch exit, main blade stays low |
| 2 | `r_gt3rs_991_vorsteiner.jpg` | real | Close-up orange 991 GT3 RS rear arch: carbon extension flows into arch, upturned pointed tip following wheel curve | End kick + wrap over arch lip; thin shelf (≈2–3 cm) protruding at bottom, bevel on top edge |
| 3 | `r_gt3rs_991_1016.jpg` | real | Green 991 GT3 RS side view: glossy black flat blade, tiny rear winglet ahead of rear wheel | Blade runs almost wheel to wheel; ends angled, never square |
| 4 | `r_gt3rs_991_dmc.jpg` | real | Red 991 GT3 RS 3/4: dark skirt flush to body, tapers at both ends | Skirt must follow body contour, not stick out as a constant-thickness plank |
| 5 | `r_suncoast_gt3_skirt.jpg` | real OEM | Black 991 GT3: body-colour sculpted OEM sill with recessed character line | Full-replacement painted sill can be OEM+ and elegant; no dark add-on needed |
| 6 | `r_gt3rs_suncoast_flared.jpg` | real OEM | Green 991 GT3 RS side: black blade + wide fender flare; skirt terminates under door ahead of rear flare | Gap to arch flare; arch owns the last 10–15 cm, skirt stops short |
| 7 | `r_maxton_m2_g87.jpg` | real aftermarket | Black BMW M2 G87 with gloss black side skirt diffuser; flat shelf protrudes with visible underside | Straight blade, sharp outer edge, slight rear upturn; satin/gloss dark reads on dark paint |
| 8 | `r_maxton_rs3_v2.jpg` | real aftermarket | Red Audi RS3 sedan: thin dark carbon blade peeking under body-colour sill, angled up at rear | When body sill is deep, extension only shows 1–2 vox; dark underline is enough |
| 9 | `r_maxton_rs3_set.jpg` | real product | Product-only pair of flat black blades with tape dots | Product is 2 long thin panels, not a box; tape/bolts on back edge |
| 10 | `r_maxton_c63_w205.jpg` | real aftermarket | White C63 sedan: thin gloss-black extension, rear tip rises ahead of arch | Classic sedan look: very slim dark underline + small kick |
| 11 | `r_maxton_golf_tcr.jpg` | real aftermarket | Black Golf GTI TCR hatch: gloss black blade with distinct rear winglet | Hatch: shorter span, winglet more important because rear arch is close |
| 12 | `r_dmc_c63_w205.jpg` | real | White AMG C63 coupe: body-colour sculpted OEM sill, crease along door | Painted Aero-body style exemplar; not a black trim |
| 13 | `r_dmc_c63_flat.jpg` | real aftermarket | Close-up dark AMG C63: flat carbon blade under sill, thin with raised rear tip | Section is a thin L/shelf with back tucked into rocker; face is nearly vertical |
| 14 | `r_rw_c63_w204.jpg` | real aftermarket | White W204 C63 sedan: carbon extension with wide flat top shelf protruding | Shelf top is visible from 3/4 above — needs a clean horizontal top facet |
| 15 | `r_darwin_w204.jpg` | real aftermarket | Dark W204 C63 with VRS-style side skirts | Winglet/end shape visible in silhouette; body-colour dark tie-in |
| 16 | `r_sti_0207_cs.jpg` | real product + photo | CS-style matte black side skirt pair (02–07 WRX), with clips; inset photo showing sill span | Matte black PP, wedge-shaped end flare, mounting clips; ends taper up |
| 17 | `r_wrx_vrs_subimods.jpg` | real aftermarket | Blue widebody WRX: side skirt connects front and rear fender flares as thick body-colour sill with crease | Full-replacement aero sill merges into flares; character line gives facets |
| 18 | `r_wrx_cs_eos.jpg` | real aftermarket | Silver WRX: matte black flat extension under sill, small rear winglet | Gap to arch ≈2–3 cm; blade top stays below door line |
| 19 | `r_wrx_cs_xtreme.jpg` | real aftermarket | White WRX: dark CS blades, raised rear winglet | Rear winglet ≈2–3× blade height, sits just before arch |
| 20 | `r_roush_mustang_1014.jpg` | real OEM tuner | Red Mustang Roush: body-colour sculpted rocker panel with recessed vent indent | Muscle cue: thick painted panel + recessed slot, not a protruding scoop |
| 21 | `r_mustang_kewi_matte.jpg` | real aftermarket | Blue Mustang with matte black pointed rocker splitters; product inset showing two wedge blades | Pointed/angled tips, flat winglet planform; matte black contrasts with blue |
| 22 | `r_mustang_kewi_2.jpg` | real product | Product-only matte black blades with red 3M tape, screws | Wedge tip tapers over ~10–15 cm; flat top; thin |
| 23 | `r_roush_lmr_install.jpg` | real installed | White 13–14 Mustang: black rocker splitter visible with rear kick | Installed 3/4 view: reads as dark underline + step at rear |
| 24 | `r_gtr_nismo_oem.jpg` | real OEM | White R35 GT-R Nismo: black side skirt under door, flared rear tip marked by red arrow | Contrast dark on white; skirt pulls visual sill down but stays tight to body |
| 25 | `r_gtr_nismo_cf.jpg` | real aftermarket | White R35 GT-R rear: carbon skirt blade with red pinstripe along lower edge | Accent pinstripe gives a 1-vox-style colour break along a dark blade |
| 26 | `r_gtr_r33_nismo.jpg` | real OEM | Silver R33 GT-R: sculpted OEM Nismo side skirts, flared ends | OEM full-replacement style: subtle body-colour swelling at ends |
| 27 | `r_gtr_nismo_stmtuned.jpg` | real OEM | Rear 3/4 white R35 Nismo: carbon skirts protrude visibly at rear arch | Carbon side blades visible from rear; end kick wraps slightly around arch |
| 28 | `r_m5_f90_mperf.jpg` | real OEM | White M5 F90 M Performance carbon skirt with tri-colour decal and raised rear tip | Carbon weave + raised winglet + painted body above; decal adds contrast |
| 29 | `r_m5_f90_rw.jpg` | real aftermarket | Dark F90 M5: flat gloss carbon extension along lower sill | Understated OEM+ blade; minimal protrusion on long sedan |
| 30 | `r_civic_fl5_adro.jpg` | real aftermarket | Grey FL5 Civic Type R side: dark carbon skirt with small rear vertical fin | Sedan/hatch: short fin near rear arch, body-color door stays clean |
| 31 | `r_civic_fl5_cleib.jpg` | real aftermarket | Close-up blue FL5: body-colour FRP skirt sweeps up into rear arch | Painted full sill with arch kick; deepest at rear arch |
| 32 | `r_civic_fl5_afd.jpg` | real product + car | Grey FL5 + product pair: long dark skirts with raised tips and protective tape | Two-piece flat blades; front end small rise, rear tip larger |
| 33 | `r_charger_afd.jpg` | real aftermarket | Black Charger with gloss black V1 skirt + product inset of two pointed blades | Muscle sedan: flat pointed blade, no winglet; black-on-black needs sheen bevel |
| 34 | `r_charger_jd.jpg` | real installed | Red Charger Hellcat parked, dark side skirt under door | On bright paint only a thin dark band is needed |
| 35 | `r_720s_vorsteiner.jpg` | real aftermarket | Close-up silver McLaren 720S: carbon aerodynamic side blade swooping upward along door bottom | Exotic: curved, sculptural blade (tall at rear, tapering forward), not a straight sill |
| 36 | `r_720s_ryft.jpg` | real aftermarket | Purple 720S: carbon skirt with tall upturned fin ahead of rear wheel | Exotic side fin ~10 cm tall, wedge-shaped in plan |
| 37 | `r_huracan_sto.jpg` | real OEM | Blue/orange Huracan STO profile: large black lower aero + upright rear side fin | Motorsport exotic: skirt + tall side blade integrated into rear arch |
| 38 | `r_f150_dv8.jpg` | real truck | Silver F-150 Crew Cab with black OE Plus side steps installed | Flat board with angled tapered ends, sits 10–15 cm below rocker, spans cab doors only |
| 39 | `r_jeep_rse.jpg` | real truck | Grey Jeep Wrangler (doors off): Rock Slide step slider, boxy tread plate | Chassis-mounted rock slider: tight to rocker, wide flat top step, angular end caps |
| 40 | `r_jeep_turnoffroad.jpg` | real truck | White Jeep JL: frame-mounted rock slider step, angled ends, tread plates | Rectangular section, 45° end cuts, brackets tuck under body, sits at rocker height |
| 41 | `r_tacoma_predator.jpg` | real truck product | Blue Tacoma + product: tubular Predator tube steps (long tube, 2 oval step pads) | Tube nerf bar: circular section, step pads raised on top, brackets at 2–3 points |
| 42 | `r_f150_raptor_step_ebay.jpg` | real product | Black angular drop-step boards with perforated tread plates, installed inset | Wider boards with drop sections and perforated anti-slip surfaces |
| 43 | `r_jeep_hooke_amazon.jpg` | real product | Pair of black steel Wrangler side steps, hoop frame + perforated centre pad | Hoop/rail construction, step pad in centre, 2 brackets per side |
| 44 | `g_fh5_series4.jpg` | game (Forza Horizon 5) | Blue sports coupe side profile | At game distances the rocker reads only as a dark lower band/shadow |
| 45 | `g_gt7_supra_gt500.jpg` | game (GT7) | White/red Supra GT500: widebody with low black side skirt | Race cars: black skirt joins splitter and diffuser as one low dark ring |
| 46 | `g_gt7_gts_compare.jpg` | game (GT7 vs GTS) | Black GT race cars rear: dark diffuser/skirt mass | Colour blocking: one continuous dark lower band is enough |
| 47 | `g_gt7_wccf.jpg` | game (GT7) | Grey race car with flares + black side skirt | Flares and skirts share material; skirt sits in shadow |
| 48 | `g_carx_bodykit.jpg` | game (CarX Drift) | Yellow-green drift cars with body kits: skirts read as dark/colour lower lip | Stylised kits use darker lower lip; shapes are simple lofts, not bricks |
| 49 | `g_gta_feltzer.png` | game (GTA V) | Red Benefactor Feltzer 3/4: black lower skirt + side vent behind front wheel | Vent is a recessed dark inset on the body side, not a protruding box |
| 50 | `g_gta_krieger.png` | game (GTA) | White hypercar: sculpted black lower side skirt with fin | Exotic: dark undercut + fin carries silhouette |
| 51 | `g_nfs_unbound_custom.jpg` | game (NFS Unbound) | Widebody kit with riveted flares + thick side skirts | Widebody kits tie flares and skirts into one body-colour/contrast assembly |
| 52 | `d_sketchfab_sideskirts.jpg` | 3D | 3D printed-style side skirt pair with winglets/fins | Separate swept blade + vertical fin prisms is a valid low-poly build |
| 53 | `d_sketchfab_widebody.jpg` etc. | 3D | Widebody Challenger/Camaro/Senna/S14/350Z models | Game/3D widebodies rely on flare+skirt merge; skirts are smooth lofts |
| 54 | `d_cgtrader_skirt.webp` | 3D | Single sport side skirt model: long blade with upturned tip and step | Clean swept profile: bottom flat, top edge rises at one end, bevels 2–4 faces |
| 55 | `d_cults3d_skirt.jpg` | 3D print photo | White sedan with black universal skirts + black bumper lips installed | Universal skirt = dark band under doors protruding ~2 cm; reads cleanly |
| 56 | `d_cults3d_mx5.jpg` | 3D print | Grey NA Miata with pink slim side skirt lip | Very slim (~1 vox) blade hugging rocker between arches |

Corpus also includes GTA Schwartzer/Stirling, Rocket League Octane, CarX alt, GT7 4K, 8 further Sketchfab/CGTrader/RenderHub/3DLowpoly images (see manifest); not all are cited above.

---

## 3. Corpus summary

- **Location**: `research/cosmetics-v2/images/skirts-real/`
- **70 valid images** (all opened and verified with PIL; min side 400 px; no HTML/placeholders; deduplicated by SHA-1): **43 real** (OEM/motorsport/aftermarket/product/truck), **12 game**, **15 3D asset/print/render**.
- **Manifest**: `research/cosmetics-v2/images/skirts-real/manifest.json` — 70 entries with `filename, image_url, source_page, title, kind, query, width, height, format, sha1`.
- **Contact sheets** (all viewed with the `read` tool):
  - `contact-real-1.jpg` (GT3 RS/GT3, Maxton BMW/Audi/AMG/VW, DMC/W204 AMG)
  - `contact-real-2.jpg` (W204/WRX/STI Mustang/G37/R35/R33)
  - `contact-real-3.jpg` (R35, M5, Civic FL5, Charger, McLaren, Huracan)
  - `contact-real-4.jpg` (Huracan + 6 truck/SUV step images)
  - `contact-game-3d-1.jpg` (12 game + 3 Sketchfab thumbs)
  - `contact-3d-2.jpg` (8 Sketchfab widebody + CGTrader/Cults3D/RenderHub/asset pack)
- Queries: 26 distinct searches via Firecrawl image search, Keenable, TinyFish, built-in websearch, Wikimedia API (rate-limited), and product/install page fetches.
- **Limitations**: (1) No true underside install photo of an extension's bracket/tape was downloaded (folder `image_url` failures on Facebook/Amazon); mounting facts come from JC Autocarbon's install guide and URO Tuned PDF via Keenable, plus product photos. (2) Contact sheets are 340 px thumbnails; fine carbon twill/bolt patterns were not inspected at full resolution and are not asserted. (3) A few Firecrawl results failed (403/AVIF/timeouts: Ford step bars, CGTrader game-ready, 3DModels Tesla, BMW M3 GTR NFS); 70 valid images were kept. (4) No real aftermarket photos of AMG/M/STI/Roush *sport* sedans in side-profile motion; mostly static product/installed photography.

---

## 4. What real and game side skirts actually look like

### 4.1 Taxonomy of shapes
1. **Flat blade extension (body-clip)**: thin shelf bolted/clipped under the factory rocker, 0.6–1.8 vox thick, protruding 2–5 cm (0.7–1.8 vox), running arch to arch, ends cut at 30–45° or slightly angled (Maxton M2/RS3/C63, RW F90/W204, Aeroflow Charger, ADRO FL5, Unit17 G82 V2). *Most common aftermarket style.*
2. **Winglet / stepped blade**: flat blade plus an upturned triangular tip ahead of the rear wheel (sometimes a smaller front tip), 2–3× blade height, typically gloss black ABS or carbon (GT3 RS, CS-style WRX, Golf TCR, GT-R Nismo, M Performance F90, Mustang Roush-style splitters, KEWI).
3. **Full-replacement sculpted/aero sill**: replaces OEM rocker; painted body colour or carbon, thicker (3–4 vox / 8–11 cm), swelling into the arches or joining fender flares (WRX VRS widebody, CLEiB FL5, GT3 RS, DMC C63, Roush Mustang, Nismo R33).
4. **Motorsport blade + flics/side fins**: carbon blade with vertical dive planes/strakes at the front wheel arch exit and/or tall fin ahead of the rear arch (992 GT3 RS, Vorsteiner 991, Huracan STO, McLaren 720S side blade, 1016 GT3 RS).
5. **Matte black rugged cladding / rocker guard**: thick textured ABS/PP panel with flat top shelf, beveled outer face, exposed bolts and max clearance (Car-Gen "Rugged" design; matte CS/PP skirts; off-road slider cues).
6. **Truck/SUV steps** (must not be a tuner skirt):
   - **Flat running board**: 3.5–5 vox wide board, 4–6 vox drop below rocker, cab-length, tapered/angled ends, rubber/ribbed step pad, 2–3 brackets (F-150 OE Plus / Raptor-style).
   - **Nerf bar / tube step**: 2.5–3 vox diameter tube, 4.5–5.5 vox out, 6–8 vox drop, 2 oval step pads, 2–3 brackets; matte black or polished stainless (Tacoma Predator, Hooke Road hoops).
   - **OEM moulded step board / extruded aluminum board**: broad flat board with integrated end caps and full-length tread pad (F-150 OEM step bars).
   - **Chassis-mounted rock slider**: box-section 3.5–4.5 vox tall × 4–5 vox out, tight to rocker, 45° end cuts, flat tread plate on top, 3 outriggers to frame (Jeep RSE, Turn Offroad).
   - **Drop-step / perforated cast-aluminum board**: two-step angular board with perforated tread areas (F-150 Raptor style).
   - **Retractable power step**: hidden slim board (3–4 vox wide), tucked under rocker when retracted (source: RealTruck guide; not separately pictured).

### 4.2 Section profiles (what to model in voxels)
A real skirt is a closed, thin **shelf-with-back-spine**: back edge runs 0.5–1 vox *inside* the body skin (Car-Gen uses 15 mm = 0.54 vox) and follows the rocker recession; top emerges from the skin at the lower door edge; outer face drops nearly vertically with a 0.3–0.6 vox rounded/beveled top shoulder; bottom returns inward into the body. Typical add-on section in (outward `o`, upward `z`) relative to attach `(0, ya)`:
`(-0.8, ya+0.2) → (0.0, ya+0.2) → (D, ya-0.1) → (D, ya-H+0.3) → (D-0.4, ya-H) → (-0.6, ya-H)`.
`D = 1.0–2.5 vox`, `H = 1.2–2.6 vox`. Full-panel styles have a taller convex face (3–4 facets, character line) with widest point low, tucking in at top. Truck boards add a separate top pad (rubber/black) and visible brackets/motor box.

### 4.3 Mounting: body-clip vs chassis-mounted
- **Body-clip / factory points (cars, OEM+ boards)**: full replacement = OEM screws + plastic clips + VHB tape along top edge (e.g. BMW F92/F93 M8: 16 × M6×16 screws, clips, tape; G80 M3: screws + 18 plastic buckles; G90 M5: 24 screws + clips + multi-section). Add-on extension = OEM clips + screws + 3M tape along blade, no OEM removal (Mustang GT: 16 clips + tape; URO Supra 2-piece: 2 rivets joining front/rear pieces, tape along OEM rocker underside, 10 factory clips). **Implication:** top edge of add-on must tuck flush under the sill line; ends stop 2–4 cm short of arches. (JC Autocarbon install guide, 2026-09-09; URO Tuned PDF, fetched via Keenable.)
- **Chassis-mounted (trucks/Jeep/rock sliders)**: rigid brackets/outriggers from the board underside to the frame/underbody; board sits below rocker with visible air gap and can be longer/heavier; rock sliders sit nearly at rocker height and hug the body.

### 4.4 Proportions and gaps observed
- Span: starts ~2–4 cm (0.7–1.5 vox) from the wheel-arch lip and ends ~2–4 cm short of the opposite arch (except widebody/full-arch wraps). Charmingly, current fit has `sx0 = wr + 0.95 r`, i.e. **negative** 0.6 vox gap (overlaps wheel radius) — tighten to measured arch edges.
- Protrusion beyond rocker half-width: add-on blade 0.7–1.8 vox; winglet body 1.8–2.3 vox; sculpted aero sill 2.2–2.7 vox; exotic 2.2–2.8 vox; rock slider 4–5 vox; running board 3.5–5.5 vox.
- Vertical drop below sill: blade 1.2–2.2 vox; winglet 2.0–2.6 vox; aero sill 3.0–4.4 vox; truck board 4.5–7 vox below rocker (power step up to ~12 vox).
- Winglet: starts 0.05–0.07 L (8–11 vox) before the rear arch edge, rises to 3.0–4.5 vox above the attach line (8–12.5 cm), tapers in plan to a 2–3 vox tip.
- Flic/side fin: 4–7 vox long, 3.5–6 vox tall, ~1 vox thick; sits at the front-arch exit (largest) and optionally near rear arch.

### 4.5 Materials, finishes, colour blocking
- **Gloss black ABS** (`~#101116` with a lighter 0.4-vox bevel catching light): winglets, Maxton-style blades, OEM M Performance carbon look.
- **Matte textured black PP/ABS** (`~#1c1e22`, flat facets, low sheen): CS-style blades, rugged cladding, step boards, rock sliders.
- **Carbon fibre** (in game `0x262830`, lighter bevel `~#3a3f50` to fake twill sheen; the Parts colour already has Carbon `0x262830`): motorsport blades, M Performance, 720S.
- **Body-colour painted**: OEM+ aero sills, Roush/DMC/AMG, CLEiB, GT3 painted sills; optionally with **black lower lip** (two-tone).
- **Accents**: thin white/red pinstripe (Nismo, M tri-colour), rubber step pad `#131417`, aluminum tread plate `#8f949c`, chrome/stainless tube `#b9bdc4`.
- In-game colour blocking: on the 33 px world car the skirt's job is a **dark underline** (2–3 vox tall) that visually lowers the body and extends the shadow band between wheels. Body-colour skirts only add value in the garage and via silhouette kicks; dark styles give the strongest read on light cars, carbon/gloss styles need a lighter bevel facet on dark cars.

### 4.6 Body-type adaptation
- **Sedan / trunk**: longest straight span (0.42–0.47 L); thin clean blade + modest rear kick; doors provide a long flat rocker (F90, C63, W204, Charger, M2 coupe).
- **Hatchback** (257 cars): rear arch is closer and taller; shorten rear taper, make rear winglet slightly taller/shorter in length, keep under-door line flat (Golf TCR, FL5).
- **Coupe** (trunk 2-door): longer doors, no B-pillar break; sleeker lower winglet, more taper into rear arch (AMG coupe, GT3, 720S).
- **Muscle** (91, mostly trunk): squared-off character line, wide flat blade or body-colour sculpted panel with recessed vent; pointed winglets; avoid fussy fins (Roush, Charger, Mustang).
- **Exotic** (411, mostly trunk): low, wide, sculpted side blade that curves up into rear arch; big fin/winglet acceptable; keep ground clearance in mind (Huracan STO, 720S, GT3 RS).
- **Pickup / truck / SUV** (35 trucks; 17 `pickup`, 16 `hatch`, 2 `trunk` per current `body`): **never** a low 5-vox tuner plank; instead a step board/slider dropped 4–7 vox below rocker and 3.5–5.5 vox out, cab-length with brackets, tread pad and tapered/angled ends. `sgz` median 10 vox (H 50–80), so 2–3 vox of extra clearance exists.

### 4.7 Common cheap / ricey / ugly mistakes to avoid
- 10+ cm protruding slab with constant thickness and square ends (current generator).
- Glued-on rectangular boxes for "scoops" high on the door; a scoop must be a *recessed dark inset* or an arch-exit blade.
- Skirt taller than the rocker drop, covering door shut lines or exceeding wheel outer track.
- Black plastic on an otherwise pale car with no bevel/highlight → featureless black bar.
- One-piece box crossing the wheel arch or hovering with a visible air gap under the body.
- Tuner blades on pickups/SUVs (wrong riding height and wrong use case).
- Overdone contrast pinstripes / fake chrome on modern euro cars; keep accents to one 0.5–1 vox strip or omit.

---

## 5. Awesome lists and GitHub repos (all checked via `gh api`/raw, 2026-12-19)

### 5.1 Awesome lists traversed (3+)
| List | URL | Licence | What I read | Reusable ideas |
|---|---|---|---|---|
| `agmmnn/awesome-blender` | https://github.com/agmmnn/awesome-blender | CC0-1.0 | Full README grep for car/vehicle/3D models/Geometry Nodes | Asset pipeline categories (CC0 Kenney/Poly Pizza etc.); "rigacar" car rig; confirms Sketchfab/Blender interchange; no dedicated car-skirt tool, so procedural loft tools like Sverchok/Geometry Nodes are the pattern |
| `stevinz/awesome-game-engine-dev` | https://github.com/stevinz/awesome-game-engine-dev | CC0-1.0 | Geometry/Voxel sections + full grep | `voxelizer` (voxelization of triangle meshes), Quaternius/CC0 models, CSG & procedural palette references; supports measuring voxel grids directly from triangle soups |
| `justimyhxu/awesome-3D-generation` | https://github.com/justimyhxu/awesome-3D-generation | none listed | README grep (NeRF/SDF/mesh generation) | Confirms no turnkey "car skirt generator"; mesh/3D generation is mostly research — hand-built parametric loft is the right tool |
| `Marcin214/awesome-automotive` | https://github.com/Marcin214/awesome-automotive | CC0-1.0 | `readme.md` (master branch; 49 KB). Primarily automotive software/AUTOSAR/safety tools; little 3D body styling content | Navigated but low relevance to body geometry; listed for completeness |
| Additional GitHub developer search | `firecrawl_search categories:["developer"]` + GitHub repo search | — | Queried "procedural car generator", "racing game three.js", "low poly car" | Found `Car-Gen`, `LowPolyCarGenerator`, `BadChopShop`, `apex-gp` |

### 5.2 Repositories inspected (5+)
| Repo | URL | Licence (checked) | What I read | Concrete ideas extracted |
|---|---|---|---|---|
| **YigitSalihEmecen/Car-Gen** | https://github.com/YigitSalihEmecen/Car-Gen | None declared (no LICENSE in repo tree) | `README.md`, `src/kit.js`, `src/flares.js`, `src/params.js`, `src/acc.js` | **Best match.** `kit.js` builds skirts as closed filleted cross-sections (`roundPoly`) swept along the body's plan outline found by rays at attach height, with back edge running 15 mm inside skin (`back(y)` = skin recession −0.015) and rounded caps; sections per design: Street `[[.01k, ya-.45H,.06],[.026k, yu+.014,.01],[.024k,yu,.004], under]`; Track adds carbon plate `plate(c, B0+.02, .062k, yu+.003, yu+.012)`; Rugged `[[.03k, ya-.006,.008],[.036k, ya-.5H,.015],[.032k, yu+.01,.012],[.012k, yu,.004], under]` with bolts; Rocket scales `k` up to 2.1×; Chrome adds chrome rocker strip `[[-.006,y-.008],[.012k,y-.008,.003],[.015k,y,.004],...]`. Params: `kitH` height 0.05–0.25 m, `kitDrop` 0–0.08 m, `kitOut` 0.5–2.0, `kitBlend` 0.01–0.1 m; skirt span `xs0 = Ra + gap`, `xs1 = wb − Ra − gap` with `gap = 0.04 + fenderGap` m (1.4 vox); lowest kit line `yKit = floorMin − kitDrop`; clearance circle `rC = Ra + 0.02` near arches; end caps roll over `ROLL=6 mm`; `flares.js` has Pocket/Riveted/Box flare styles with `te, land, tier, rL, end, blend` params and bolts pitch 0.12/0.075 m. **Use directly as recipe basis.** |
| **mediageni/LowPolyCarGenerator** | https://github.com/mediageni/LowPolyCarGenerator | MIT (README + repo) | `shared/releases/1.7.0/adapters/car/bodyProfile.js`, `styles.js`, `details.js`, `params.js` | Wheel arch is a true circle: `_archRadius = wheelRadius * 1.1`, body floor per station lifted to `wheelRadius + sqrt(archRadius² − dx²)` near axles; ensures arch clearance by construction; low-poly palettes use near-black glass/trim (`#07090d`, tire `#0e1013`) and flat matte materials; archetypes include sports/muscle/truck/pickup/van and 14-segment arch tubes. Confirms arch circle + floor clamp approach and dark trim palette. |
| **andstor/voxelizer** | https://github.com/andstor/voxelizer | MIT | README (linked from awesome-game-engine-dev) | Voxelizing three.js meshes; supports the "probe the triangle soup, store cells" pipeline our `car_fit.py` already uses; no extra change needed. |
| **digicreatures/rigacar** | https://github.com/digicreatures/rigacar | GPL-3.0 | README (linked from awesome-blender) | Car rigging only, no body-part geometry; confirms standard car axis/landmark conventions; not reusable for skirts. |
| **jolbol1/apex-gp** | https://github.com/jolbol1/apex-gp | none listed | README (developer search) | 100% procedural three.js racing cars with no model files — validates runtime generation + critic-loop validation; no skirt taxonomy. |
| **badsadcode/BadChopShop** | https://github.com/badsadcode/BadChopShop | none listed | README (GitHub search) | Procedural low-poly hatchback/sedan/estate/van generator (6–9k tris, eras, palettes, hinged panels); supports body-style-conditioned proportions; README 404 on `main` raw path, so only README-level inspection. |
| **mrdoob/three.js** | https://github.com/mrdoob/three.js | MIT | Repo description (developer search) | Reference not used directly. |

Also read: Porsche Newsroom 992 GT3 RS press release (via built-in `webfetch`, 2022-08-17) — "Sideblades accurately direct air outwards… inlets behind the front wheels reduce dynamic pressure in the wheel arches… rear wheel arch also features an intake and a sideblade" (official design rationale for arch-exit blades/flics). RealTruck "Best Side Steps for Trucks" (via TinyFish `fetch_content`, updated 2026-11-03) — fixed vs retractable positioning, nerf bars vs running boards vs rock sliders, powered steps drop >1 foot. JC Autocarbon install guide (Keenable) — replacement vs add-on hardware counts. Unit17 G80/G82 V2 product page (Keenable) — "one slim, flat carbon blade under each factory sill. No winglet… flat right out to its angled tips… sticks out a little past the sill's lower edge like a shelf". Xotictech universal 2.2 m side skirt extension (Keenable) — universal blade may need trimming to length (86.5 in / 2.2 m, longer than most cars' 0.45 L ≈ 2.1 m).

---

## 6. Five concrete style recipes for the game

Conventions: x = along car (nose = `x1`, tail = `x0`), y = width around `yc`, z = up; **1 vox = 2.78 cm**. Use current `fit.json` fields: `sgw[9], sgz[9]` define the side line from `sx0` to `sx1`; `xS(i) = sx0 + (sx1−sx0)·i/8`; `ySide(x)` and `zLow(x)` are piecewise-linear interpolations of `sgw`/`sgz` (smoothed 3-point if step > 1 vox). `L=x1−x0`, `W=2·hw`, `H=h`. Let `R = r` (wheel run radius, 12–13 vox) and `archR = R + 1.5` (visual arch radius). Recommended span shrink: `x0s = sx0 + 0.5`, `x1s = sx1 − 0.5` (adds the ~1 vox gap current fit lacks). `ya(x) = zLow(x) + 0.4` (attach under sill lip). All sections are closed polygons in (outward `o`, height `z`), swept along x at stations; back edge at `o = −0.8` is inside the body; **never emit more than ~12 small shadow boxes per side** (one per 2–3 stations, not a filled wall).

Colour palette (flat-shaded, no textures):
- Paint = chosen body colour (Parts color 0 = body paint).
- Carbon = `0x262830` (Parts "Carbon"); carbon highlight bevel = `0x3a4052`; Carbon accent (when colour = Carbon, use this whole scheme).
- Gloss black = `0x111218`; gloss bevel = `0x3a3e4c`.
- Matte black = `0x1d1f23`; matte dark underside = `0x14151a`.
- Rubber/step pad = `0x121316`; Tread aluminum = `0x8f949c`; Steel/bolt = `0x3a3d45`; Chrome tube = `0xb9bdc4`; Accent = White `0xecedf0` or Red `0xd62a2a`.

Voxel minimums: **1 vox** part thickness; **2 vox** outer face height (so a dark underline survives world scale); **3 vox** board width; **4 vox** step drop; **1 vox** gap to arch edges (0 for wrap styles); caps always closed with 1 chamfer facet.

### Style 1 — "Slim Blade" (aftermarket glossy carbon / painted rocker extension)
- **Exemplars**: `r_maxton_m2_g87`, `r_maxton_rs3_v2`, `r_m5_f90_rw`, `r_rw_c63_w204`, `r_charger_afd`, `d_cgtrader_skirt.jpg`, Unit17 G80 V2.
- **Section** (6 points + bevels, attach `ya`): `(-0.8, ya+0.2) → (0.0, ya+0.2) → (D, ya−0.15) → (D, ya−H+0.35) → (D−0.35, ya−H) → (−0.6, ya−H)`. `D = clamp(0.018·W, 1.1, 1.7)` vox (≈1.2–1.6); `H = clamp(0.038·H, 1.5, 2.1)` vox (≈1.7–2.0). Top shelf is flat (visible from 3/4), outer face vertical, bottom bevel 0.35 vox.
- **Sweep**: 5–7 stations at x = `[x0s, x0s+3, mid−0.25Lspan, mid+0.25Lspan, x1s−3, x1s]`; follow `ySide(x)` and `zLow(x)`. End stations: top drops 0.4 vox and D shrinks to 0.6 with an angled cut over last 2.5–3.5 vox (taper in plan toward arch).
- **Palette**: default = Carbon face `0x262830`, bevel `0x3a4052`, underside `0x1c1d22`; if paint mode = body paint face with dark underside; optional 0.5-vox Accent pinstripe strip along bottom outer edge (only if colour=White/Red, or 1-vox height `0xd62a2a` accent on rear 60%).
- **Body variants**: trunk/sedan D=1.4, H=1.9; hatch shorten rear 2 vox and raise rear tip +0.5 vox; coupe D=1.45, longer taper 4 vox; muscle D=1.65, H=2.1, pointed tip; exotic D=1.5, H=1.8, bevel 0.5; SUV/hatch-truck: same blade but D=1.8, H=2.2, matte black.
- **Truck/pickup variant — Flat Cab-Length Running Board**: top at `zLow(x) − 4.5` vox, board width outward `o = 0.6 … 4.2` (3.6 vox), thickness 1.2 vox, span = door span clipped to `[x0s+2, x1s−2]` (use 0.80 of skirt span, centered slightly rearward for pickups: `[x0s+3, x1s−4]`). Angled tapered ends over last 2 vox. Two rubber step pads (1.6 × 4 vox, 0.35 vox proud) at 0.3 and 0.7 span. Two L-brackets (1.2 × 1.2 × 3.2 vox) from board underside at 0.2/0.8 span up into body underside (`o = −0.5`). Palette matte black `0x1d1f23` + pad `0x121316` + optional aluminum edge strip `0x8f949c`.
- **Attachment/clearance**: back 0.8 vox inside skin at every station; top edge flush 0.2 vox under sill line; end gap ≥ 0.8 vox to arch; no vertex within `archR+0.3` of wheel centre `(wr/f, R)`.

### Style 2 — "Winglet GT Blade" (gloss black stepped blade with rear winglet, optional pinstripe)
- **Exemplars**: `r_gt3rs_991_vorsteiner`, `r_gt3rs_991_1016`, `r_maxton_golf_tcr`, `r_wrx_cs_xtreme`, `r_wrx_cs_eos`, `r_gtr_nismo_cf`, `r_m5_f90_mperf`, `r_720s_ryft`, `r_civic_fl5_adro`, `r_mustang_kewi_matte`.
- **Section**: 7-point stepped profile: `(-0.8, ya+0.2) → (0.0, ya+0.2) → (D−0.45, ya−0.1) → (D−0.45, ya−H·0.55) → (D, ya−H·0.58) → (D, ya−H+0.3) → (D−0.4, ya−H) → (-0.6, ya−H)` — an upper vertical face with a 0.45-vox step-out lip along the lower half. `D = clamp(0.03·W, 1.8, 2.3)` vox (≈2.0–2.3); `H = clamp(0.048·H, 2.0, 2.6)` vox. (This replaces the current two-separate-boxes approach with one closed stepped section.)
- **Winglet**: rear 0.06 L (7–9 vox) of span: top edge ramps from `ya−0.1` at `xw = x1s − 8` to `ya + Wk` at `x1s`, where `Wk = clamp(0.085·H, 3.2, 4.4)` vox (≈8.9–12 cm), bottom stays at `ya−H+0.5`; protrusion tapers from D to 0.9 vox at tip with an angled back edge (triangular silhouette in side view). Front tip: last 2.5 vox rises +0.8–1.2 vox.
- **Palette**: Two-tone default when colour=Body: body-paint main face + gloss black `0x111218` winglet/step lip, bevel `0x3a3e4c`; when Carbon: carbon face + bevel + optional 0.6-vox Accent pinstripe (`0xecedf0`/`0xd62a2a`) on lower face.
- **Body variants**: trunk D=2.0, Wk=3.6; hatch Wk=4.2 & winglet shortened to 6 vox; coupe sleeker Wk=3.2; muscle D=2.25, Wk=3.8, square-cut step; exotic Wk=3.0, more taper; trucks below.
- **Truck/pickup variant — Oval Tube Nerf Bar**: 8-sided tube prism, diameter 2.8–3.2 vox, centred at `o = clamp(0.06·W, 4.0, 5.2)`, `z = zLow − 6.0` (range 5.5–7 vox below sill; never below 22% H ground clearance). Span = cab door span `[x0s+2, x1s−3]` for pickups, `[x0s+1, x1s−2]` for SUVs; ends cut 45° and capped. Two step pads (4 vox long × 2.2 vox wide, 0.5 vox proud, rubber `0x121316`) at 0.28 and 0.72 span. Three brackets (1.1×1.1×4.5 vox) from tube inner top to underbody at 0.18/0.5/0.82. Palette matte black tube `0x1d1f23` or chrome `0xb9bdc4`, rubber pads.
- **Attachment/clearance**: same spine/buried back as Style 1; winglet top must stay below beltline (`z < 0.32 H` above ground, and `ya + Wk ≤ 0.35 H`); clearance to arch ≥ 1 vox.

### Style 3 — "Aero Body Sill" (painted OEM+ full replacement, sculpted, arch-wrapping)
- **Exemplars**: `r_wrx_vrs_subimods`, `r_civic_fl5_cleib`, `r_dmc_c63_w205`, `r_suncoast_gt3_skirt`, `r_gtr_r33_nismo`, `r_roush_mustang_1014`, `r_gt3rs_suncoast_flared`.
- **Section** (7 points, convex face, 3 outer facets): `(-1.0, ya+1.4) → (0.15, ya+1.4) → (0.65, ya+0.4) → (D, ya−1.9) → (D−0.25, ya−3.2) → (D−0.8, ya−4.0) → (-0.8, ya−4.0)`. `D = clamp(0.036·W, 2.2, 2.8)` vox. Top lip rises `+1.4` vox over the skin with a 0.3-vox bevel step so it reads as an OEM panel. Facet break at `ya−1.9` creates a crisp character line highlight.
- **Sweep & arch wrap**: 8–10 stations. First and last 1.5 vox of span: D swells +0.6 vox and top/bottom follow an arc that hugs `archR + 0.4` around the nearest wheel centre, so ends flare into the arches (no gap for this style). Front 0.22–0.30 of span: optional recessed vent = dark `0x1c1d22` rectangle 1.2 vox tall × 5–6 vox long inset 0.4 vox into the outer face (built from 4 dark triangles, flush, slightly recessed) — cheaper and better than any box.
- **Palette**: body paint main; dark underside & vent `0x1c1d22`; optional carbon lower lip (bottom 1 vox turned `0x262830`) or gloss bevel strip.
- **Variants**: sedan/coupe D=2.4, full arch wrap both ends; hatch rear swell shorter (1 vox) and vent at 0.75 span (rear quarter); muscle squared character line (replace 3 facets by 2, vent at front 0.28); exotic top lip +1.0, D=2.7, winglet-like arch kick +2.0 vox at rear; trucks below.
- **Truck/pickup variant — Molded OEM Step Board**: broad board out `o = 0.8 … 4.6` (3.8 vox), top at `zLow − 4.0` × span `[x0s+2, x1s−3]` with integrated end caps tapered 3 vox; top surface full-length textured pad 2.4 vox wide × 0.5 vox proud in rubber `0x121316` with 1-vox alternating ribs (two-tone strip every 3 vox); two hidden brackets. Palette matte black `0x1d1f23` (or body-colour end caps if colour = Body).
- **Attachment**: back 1.0 vox inside body; top lip overlaps the body side by 1.2 vox horizontally so no gap; arch circle clearance keeps ends outside the tire; ensure top lip ≤ `zLow + 2.2` so it never crosses the door shut line (use `sgz` bound: clamp to `min(ya+1.4, zLow + 2.2)`).

### Style 4 — "Track Board with Flics" (motorsport carbon blade + vertical dive planes)
- **Exemplars**: `r_gt3rs_992_dmc`, `r_gt3rs_991_vorsteiner`, `r_huracan_sto`, `r_720s_vorsteiner`, `r_gt3rs_991_1016`, `d_sketchfab_sideskirts.jpg`, Porsche Newsroom sideblade rationale.
- **Section**: like Style 1 but slightly bolder: `D = clamp(0.03·W, 1.7, 2.2)` vox, `H = clamp(0.042·H, 1.8, 2.2)` vox, 8-point section with 0.35-vox chamfers top and bottom and a 0.5-vox outer-edge vertical lip at the very bottom (splitter lip detail). Full span `[x0s−0.5, x1s+0.5]` wrapping 0.6 vox into the arch silhouette if arch clearance allows (tucked just below arch lip, never inside wheel circle).
- **Flics / fins (separate closed prisms rooted into the blade and body)**:
  - Front flic (behind front wheel): at `x = x1s−1.5` to `x1s−7.0` (5.5 vox long), vertical plate 1.0 vox thick in x? No — thickness in **x** 1.0 vox, height from blade top `ya−0.3` up to `ya + Fh` at its front edge sloping down to `ya + 0.8` at rear edge, protruding outward from `o = 0.2` to `D + 1.0` (outer edge bevel 0.3). `Fh = clamp(0.10·H, 4.0, 5.8)` vox (≈11–16 cm).
  - Optional second front flic 1.5 vox behind, 0.7 scale; optional small rear strake at `x = x0s+1.0 … x0s+5.0`, height `0.5·Fh`, out to `D`.
  - Fins sit 0.2 vox from any door gap; thickness min 1 vox; roots overlap blade top by 0.6 vox (no floating).
- **Palette**: carbon `0x262830`, bevel `0x3a4052`, fin back/side dark `0x1c1d22`, optional 0.5-vox accent edge on flic leading edge (`0xd62a2a`/`0xecedf0`) and body-colour main face if colour=Body.
- **Variants**: sedan 1 front flic + rear strake; hatch 1 front flic (short 4.5 vox) + rear strake; coupe 1 front + 1 rear; muscle 1 wide rear strake only; exotic 2 front flics + tall rear fin (like STO/GT3 RS); trucks below.
- **Truck/pickup variant — Chassis-Mounted Rock Slider**: box section 3.8 vox tall × 4.2 vox wide (`o = 0.6 … 4.8`), top at `zLow − 1.0` (hugs rocker), span `[x0s+1, x1s−1]`, 45° chamfered ends 2.5 vox (hexagonal side profile). Three outrigger brackets (2.2×2.2 vox section) from inner face to `o = −1.5` at 0.15/0.5/0.85 span, intersecting underbody cells. Top tread plates: two pads 6 vox × 3.2 vox, 0.5 vox proud, alternating 1-vox aluminum `0x8f949c` / dark `0x1a1b20` checker strips to suggest perforated tread from 3 vox grid. Palette satin black `0x1d1f23`, plates `0x8f949c`, bolts `0x3a3d45` (0.8-vox studs at 4 corners).
- **Attachment/clearance**: fins cannot enter wheel zone: keep all fin x within `[archR+0.8]` inside the span. For pickups `zLow − 1.0` keeps 8–16 vox ground clearance.

### Style 5 — "Overland Rocker Cladding" (matte textured black ABS/PP, flat top shelf, bolts, rubber strip)
- **Exemplars**: Car-Gen "Rugged" side section (`kit.js` `RUGGED`, bolts pitch 0.42/0.16), `r_wrx_cs_eos`, `r_mustang_kewi_matte`, `r_sti_0207_cs`, rugged slider cues `r_jeep_turnoffroad`, `r_jeep_rse`; truck boards `r_f150_dv8`, `r_f150_raptor_step_ebay`, `r_tacoma_predator`.
- **Section** (7 points): `(-0.8, ya+0.3) → (0.0, ya+0.3) → (D, ya+0.1) → (D−0.15, ya−1.1) → (D−0.7, ya−2.3) → (D−1.3, ya−H) → (-0.7, ya−H)`. `D = clamp(0.038·W, 2.3, 2.9)` vox; `H = clamp(0.072·H, 2.8, 3.8)` vox. Flat top shelf ≈1.4 vox wide acts as a mini-step; outer face 2-facet chamfer.
- **Details**: 4–6 bolt studs (0.8×0.8×0.5 vox flat-shaded hex/box, steel `0x3a3d45`) along the top bevel at 0.12 span pitch; rubber grip strip 0.35 vox proud × 1.2 vox tall on the shelf, two segments 6 vox long around 0.3 and 0.7 span; underside matte dark `0x14151a`.
- **Palette**: matte black `0x1d1f23` body, `0x14151a` underside, `0x3a3d45` bolts, `0x121316` rubber. If colour = Body, shelf/upper face in body paint with black bolt strip (body-colour "adventure trim").
- **Variants**: sedan/hatch/coupe/muscle D=2.5, H=3.2; exotic D=2.3, H=2.5, no shelf (aero guard); SUV/hatch-truck D=2.9, H=3.8; pickups below.
- **Truck/pickup variant — Cast-Aluminum Drop Step Board**: board 1.6 vox thick × 4.0 vox wide (`o = 0.8…4.8`), top at `zLow − 4.8` vox (range 4–7), span `[x0s+2, x1s−2]`. Two drop sections (at 0.25–0.45 and 0.6–0.8 span) lower the top surface another 1.2 vox and carry 1-vox alternating rubber/dark perforation strips (checker every 2 vox) to emulate perforated tread; end caps rounded/chamfered 2 vox; 3 brackets to underbody. Palette matte black `0x1d1f23` + tread `0x8f949c`/`0x121316` + optional aluminum side strip.
- **Attachment**: shelf/back tucked 0.8 vox into side; bolts are surface studs on existing faces (no extra silhouette); clamp top so shelf ≤ `zLow + 0.5`.

### 6.1 Cross-style implementation notes
- **Build helper**: add a `Loft`/`Sweep` builder in `CarKit.Builder` (analogous to Car-Gen `pushTube` + `roundPoly`): `Sweep(double[] xs, Func<double,(double o,double z)[]> section, int rgb, bool capStart, bool capEnd)`; 6–8 points per ring, flat quads split into two triangles, per-face normal computed from cross product as `Ramp` already does (`CarKit.cs:137-149`). For two-tone details emit separate sweeps or inset quads. Shadow boxes: for each station pair push `Boxes.Add((x_a, x_b, yIn, yOut, zBot, zTop))` using actual section bounds — 3–5 boxes per side.
- **Surface sampling**: `SideAt(x)` (already added to `CarFit`) gives `(sgw, sgz)` interpolation; smooth `sgw` and `sgz` with a 3-point kernel at generation time or pre-smooth in `car_fit.py` (some cars show 1–2 vox steps, e.g. `focus_fr200` 33→30→30; 64 cars have `sgw` spread > 3 vox).
- **Arch clearance helper**: for all ring vertices with `x` within `archR` of `wr` or `wf`, require `z ≥ R + sqrt(max(0, (archR+0.3)² − (x − axleX)²))` or pull `x` outward; simpler: clamp span to `sx0+0.5, sx1−0.5` (fit already spans between 0.95 r points) and skip any station whose vertex fails. Validate with a unit test.
- **Truck gate**: `fit.IsPickup` (17 cars) **plus** truck category SUVs/hatches (remaining 18 of 35 trucks; `body` is `hatch`/`trunk` for Explorer, Escalade, H2, FX45, Yukon, Hummer, etc.). Body class in `fit.json` currently only `trunk/hatch/pickup/bike`; the category comes from `catalog.json`, but `fit.json` has no `category` field — either add `cat`/`isTruck` to fit or gate by `CarFit.IsPickup || (Body=="hatch" && H≥56 && L≥165)` (covers high-roof SUVs; verify against the 35 truck IDs — e.g. `explorer` H 67, `gt4_*` SUVs H 60–80 while car hatches max ~55). Cleanest: add `"body":"suv"` for truck non-pickups or a `"truck":true` flag in `car_fit.py`.

---

## 7. Fitting algorithm requirements

### 7.1 Data already added (current `car_fit.py` / `Parts.cs`, snapshot 04:40)
- `body` (`trunk` 975, `hatch` 257, `pickup` 17, `bike` 13), `roof`, `tg` 17×5 top grid, `ng`/`rg` 5×5 nose/tail contours, `sgw[9]`, `sgz[9]` side stations, `SideN=9` from `sx0` to `sx1`; `slots` now `front/skirts/rear/hood/spoiler` for all 1,249 non-bike cars (13 bikes have none).
- `CarFit.SideAt(x)` returns `(W,Z)` from `sgw/sgz`.

### 7.2 Still needed per car (recommended)
1. **True arch edges & radii**: `archF0/archF1/archR0/archR1` (x where body side is cut by wheel opening, at z = `2·R` height) and `archR` radius; current `sx0 = wr + 0.95 r`, `sx1 = wf − 0.95 r` overlaps the tire radius by ~0.6 vox and ignores tall/wide arch flares (`r` is 0.075·L clipped, not measured arch radius). Needed for proper end taper/wrap and no wheel clipping. If storage is tight: derive as `wr ± (r+1.5)` and `wf ± (r+1.5)` conservatively, plus clamp against cells.
2. **Truck/SUV class**: `suv` vs `pickup` vs car, and `cabSpan` (front/rear door span x) + `frameZ`/`underY` (underbody lower anchor) for brackets on trucks. Currently trucks other than 17 pickups are `hatch`/`trunk`, indistinguishable from hatchbacks/cars.
3. **Sub-class for cars** (sedan/coupe/muscle/exotic) for recipe variant selection: derive from `category` + `body` + `roof` position/door count; simplest is pass `category` from `catalog.json` at build time (`CarSpec.category` exists) — no fit.json change needed, but document mapping.
4. **Rocker profile resolution**: `sgw/sgz` have 9 stations over ~70 vox (≈8 vox spacing) — enough for skirts if interpolated smoothly; consider 13 stations in `SideGridW/Z` or flag >2-vox steps (`sgz` outliers: `ex` 13–18 vox in H 56, `gt4_benz0001` 20–24 in H 62, `mc3_vp_d*` etc.). Some `sgz` values reach 24 vox (0.3–0.4 H) — likely vans/buses/short cars (`H=30–36`). Clamp `ya ≤ 0.31 H` and `ya+1.4 ≤ 0.33 H`.
5. **Wheel outer face y** (`yWheel`) to cap outward protrusion: allow `o ≤ yWheel − 0.3` so skirts never poke outside the tire face in plan view.
6. **Bumpers' lower corner x/y** (`nxF`, `rxR`) if bumpers get wrapped ends, so skirts don't z-fight with bumper covers at `sx0/sx1`.

### 7.3 Budget
`fit.json` is already **1,369 KB** (limit `MAX_BYTES = 2 MB` in `car_fit.py`). Adding 4 arch floats + a truck flag (≈120 bytes/car ≈ 150 KB) is safe; avoid large per-column arrays. Prefer deriving arch edges in C# from `wr/wf/r` or adding compact rounded fields.

### 7.4 Validation rules for all 1,249 skirt-capable cars (put in `car_fit.py problems()` and/or `CarKit` tests)
1. **Span**: `x0s < x1s`; `x1s − x0s ≥ max(6, 0.12 L)` (outlier short cars: some L=30–102 have skirt span 0.26–0.37 L → reduce `D/H` proportionally or fall back to a 1-vox painted sill; do not hide slot because all 1,249 must support five categories). `x0s ≥ x0 + 0.10 L`, `x1s ≤ x1 − 0.10 L`.
2. **Arch clearance**: no skirt/fin vertex inside circle `center (wf or wr, R)`, radius `archR + 0.3`; no vertex with `|dx| < archR` and `z < R + sqrt(archR² − dx²)`; end gap ≥ 0.8 vox (or wrap for Style 3/4 within 0.4 vox). For truck boards: `zBot ≥ 2` vox and board doesn't overlap tire cylinder at `z = R` because it sits outboard `o ≥ 3`.
3. **Height**: `ya = zLow(x)+0.4 ≤ 0.31 H`; `zBot = ya − Hstyle ≥ max(1.0, 0.025 H)`; for blades `zBot ≥ 0.05 H`; for trucks step top `≤ zLow − 2` and `≥ max(2.0, 0.04 H)`; winglet top `≤ zLow + 0.30 H`; never cross `zLow + 2.4` (door skin/shut line) except Style 3 lip `≤ min(ya+1.4, zLow+2.4)`.
4. **Width/protrusion**: `oMax ≤ min(0.085 W (cars) / 0.14 W (trucks), yWheel − 0.3)`; `oMax − ySide(x) ∈ [1.0, 2.9]` vox styles 1–5, `[3.5, 5.5]` truck boards/sliders; check per-station `oMax > ySide(x)` so part is visible, and `ySide(x)` exists (if `sgw` fallback `hw*0.9`, use `Sw`).
5. **Attachment/no float**: at every station (at least 4 across span) back point `o = −0.8` must lie inside body: `z ∈ [zLow(x)+0.1, zLow(x)+2.0]` and probe outward skin (`SideAt(x)` measured width) between `o=−0.8` and `o=0.4`; top edge overlap horizontal ≥ 0.8 vox. Check in C# using `SideAt(x)`: `ySide(x) − 0.8 < W` and `ya − zLow < 2.5`. If gap > 0.5 vox, push top up to `zLow+0.8` and re-sweep.
6. **Surface conformance**: adjacent station `|ySide(xi+1)−ySide(xi)| ≤ 1.5` vox after smoothing (else clamp station delta); `zBot` never below `min(zLow)` over span minus max drop; no self-intersecting rings (`o` monotonic from back to front on outer face).
7. **Body-type gating**: bikes no skirts (13); all 1,249 non-bike cars must render styles 1–5 with zero exceptions; trucks (35) must use the truck variant for *every* style (assert top step z ≤ zLow−2 and board width ≥ 3 vox; assert no style returns a pure car blade on truck body).
8. **Left/right symmetry**: mirror around `yc`, verify vertex bounds `yc ± (hw + 6) ≤ 255` and `≥ 0` after Pad=10 (`max x1−x0` 231 + 20 = 251 < 255; `max hw` 48 + 6 + 10 = 64 < 128; safe).
9. **Visual gate**: contact sheets for 8 representative cars (old green sedan, red muscle, green pickup, orange coupe, red classic roadster, blue sedan, hatch, SUV) × 5 styles; reject if skirt black band < 2 vox tall on cars, if any float gap visible from side, or if truck style lacks step drop.

---

## 8. Prioritized top 10 fixes and "do not do" list

### Top 10 fixes (in implementation order)
1. **Replace the box with a swept section L/J-loft** in `CarKit.Skirts` (`CarKit.cs:181-202`): closed 6–8 point section following `sgw(x)/sgz(x)` (use `CarFit.SideAt`), back `0.8` vox inside the body. This alone removes the "bolted-on slab" look.
2. **Fix dimensions**: cars protrude `1.1–2.7` vox depending on style (not 4) and drop `1.6–4.4` vox below sill (not flat 5-vox box); trucks `3.5–5.5` out and `4–7` below sill.
3. **Taper both ends and shrink span** by 0.5–1 vox (`x0s=sx0+0.5`, `x1s=sx1−0.5`) plus 2.5–3.5 vox angled tips; make end gap ≥1 vox to arch; never let a ring enter the wheel circle.
4. **Implement Style 2 as one stepped section + winglet loft**, deleting the two disconnected boxes (lines 189–192); winglet rises 3.2–4.4 vox over last 7–9 vox.
5. **Replace dark side-scoop bricks with recessed insets** (flush dark quads, Style 3) or GT3-RS front flics (Style 4) — no boxes protruding `s+6` at `z+11`.
6. **Add truck/SUV gating and variants**: 17 `pickup` + 18 truck SUVs/others must use running board / nerf bar / moulded board / rock slider / drop-step, never a tuner skirt; add `IsTruck`/`suv` to fit.
7. **Material system**: allow per-style palettes (gloss black `0x111218` + bevel, matte `0x1d1f23`, carbon `0x262830` + bevel `0x3a4052`, body paint, rubber/steel/tread) instead of a single `Rgb` and `Dark=0x1c1d22`; add lighter 0.35–0.5-vox bevel facets so features read on dark cars.
8. **Shadow boxes from section bounds, 3–5 per side** (not full-height filled bounding boxes); keep coordinates within byte range.
9. **Expand `Parts.cs` skirt styles from 3 to 5** (`StyleNames[1] = ["Stock","Blade","Winglet","Aero sill","Track flics","Overland"]` or equivalent) and update prices (`StyleTier`) + tests that assume 3; keep IDs 1..5 with Stock=0.
10. **Harden fit outliers**: smooth `sgw/sgz`, clamp `ya ≤ 0.31H`, fallback to `sw/sz` when stations flat/invalid, flag the `sgz > 0.3H` and short-span cars; add validation rules 7.4 to `car_fit.py --check` / tests.

### Do NOT do
- Do not hide or drop the skirts slot for any of the 1,249 non-bike cars (even the 11 GT4/sport cars that previously lacked a span) — fit now guarantees `sx0 < sx1`; handle short spans with proportional scaling, not omission.
- Do not attach boxes at `y = s+6` (beyond the body) or place "scoops" as protruding blocks.
- Do not use the same geometry for trucks/SUVs; no 2-vox low blades or 14-cm wings on pickups/Jeeps.
- Do not recess or cover door panels above `zLow + 2.4` vox or cross wheel arches.
- Do not rely on textures/normal maps for carbon weave or perforations; use 0.35–0.5-vox bevel faces and two-tone strips.
- Do not fill large shadow-box volumes; use thin per-station boxes.
- Do not use body-colour-only for Style 1/2 on dark cars (invisible), and do not use bright/red pinstripes on every car.

---

## 9. Sources, access date, and unverified items

**Access date**: 2026-12-19 (all pages/images fetched this date).

**Search capabilities used**: Firecrawl search (web + `sources:["images"]` + `categories:["developer"]`, 26 image queries), Keenable `search_web_pages` + `fetch_page_content` (JC Autocarbon install guide, Unit17 G80 V2, Xotictech universal skirt, Porsche GT3 RS newsroom search), TinyFish `search` + `fetch_content` (truck side steps guide, RealTruck best side steps, Quadratec RSE), built-in `websearch` (Porsche GT3 RS side blade), built-in `webfetch` (Porsche Newsroom 2022-08-17 premiere), GitHub API/raw (`gh api` via curl): awesome lists (`agmmnn/awesome-blender`, `stevinz/awesome-game-engine-dev`, `justimyhxu/awesome-3D-generation`, `Marcin214/awesome-automotive`) and repos (`YigitSalihEmecen/Car-Gen`, `mediageni/LowPolyCarGenerator`, `andstor/voxelizer`, `digicreatures/rigacar`, `jolbol1/apex-gp`, `badsadcode/BadChopShop`, `mrdoob/three.js`).

**Key source URLs**:
- https://github.com/YigitSalihEmecen/Car-Gen (`src/kit.js`, `src/flares.js`, `src/params.js`, `src/acc.js`) — no licence file found.
- https://github.com/mediageni/LowPolyCarGenerator — MIT (`shared/releases/1.7.0/adapters/car/bodyProfile.js`, `details.js`, `styles.js`).
- https://github.com/agmmnn/awesome-blender (CC0-1.0), https://github.com/stevinz/awesome-game-engine-dev (CC0-1.0), https://github.com/Marcin214/awesome-automotive (CC0-1.0), https://github.com/justimyhxu/awesome-3D-generation.
- https://jcautocarbon.com/installation/53082 (mounting hardware, replacement vs add-on).
- https://unit17autostyling.com/product/bmw-g80-m3-g82-m4-side-skirt-extensions-v2-prepreg-carbon/ (flat blade geometry/no winglet).
- https://xotictech.com/products/86-5-inch-2-2m-car-lower-side-skirts-protect-rocker-panel-splitter-winglets-diffuser-bottom-line-extension-body-kit-universal-fit-most-vehicles-cabron-fiber-pattern-w-carbon-fiber-strip (universal length 2.2 m, trimming).
- https://newsroom.porsche.com/en/2022/products/porsche-911-gt3-rs-world-premiere-29177.html (sideblade/aero rationale).
- https://realtruck.com/blog/best-side-steps-for-trucks (fixed vs retractable, running boards/nerf bars/rock sliders, drop >1 ft).
- https://www.joytutus.com/blogs/guide/what-are-running-boards (running boards wide flat vs nerf bars tubular, via TinyFish).
- All 70 image source pages are recorded per item in `research/cosmetics-v2/images/skirts-real/manifest.json`.

**Unverified / honest caveats**:
- I did not open real underside installation photos at full resolution; hardware counts come from manufacturer text (JC Autocarbon, URO Tuned PDF snippet) and may vary by model.
- Contact sheets were viewed as 340 px thumbnails; claims about "thin ~2–3 cm" or "glossy carbon weave" are qualitative visual estimates from those thumbnails plus product descriptions, not measured.
- Exact colours (`#111218`, `#1d1f23`, etc.) are proposed game palette values, not sampled from photos; they are tuned to match Parts.cs existing Carbon `0x262830`/Dark `0x1c1d22` and flat-shaded rendering.
- Truck counts: current `fit.json` snapshot has 35 trucks = 17 `pickup`, 16 `hatch`, 2 `trunk`; exact SUV gating threshold (`H≥56 && L≥165`) is a suggestion and must be verified against the 35 truck IDs.
- `fit.json` / `car_fit.py` / `Parts.cs` were modified by the parent during this research (04:40 snapshot); line numbers for `CarKit.cs` refer to the unchanged version read at start.
- The M3 GTR NFS image (`g_nfs_m3gtr.jpg`), Ford step bar, CGTrader game-ready pack and 3DModels Tesla preview failed to download (timeout/403) and are excluded from the 70-image count.
