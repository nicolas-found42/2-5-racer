# Front bumper — research report (video-game + 3D-asset angle)

Agent: `front-game` · Date: 2026-12-19 · Category: **Front bumper** (`front` slot)
Corpus: `research/cosmetics-v2/images/front-game/` (81 images + `manifest.json` + 10 contact sheets)

---

## 1. Scout diagnosis of the current generator

Read: `csharp/src/Racer.Game/Render/CarKit.cs` (273 lines), `csharp/src/Racer.Core/Parts.cs`,
`tools/car_fit.py` (212 lines), `research/cosmetics-v2/scout/scout-slot0.png` and `scout-kits.png`
(zoomed nose crops in scratch, viewed at 4×).

Current code (`CarKit.cs:167-179`):

```csharp
private static void Front(Builder b, CarFit f, int style, int color)
{
    double c = f.Yc, x1 = f.X1, zb = Math.Max(0, f.NoseZ), w = Math.Min(f.NoseHalf + 1, f.Hw), h = f.H;
    b.Ramp(x1 - 3, x1 + 5, c - w, c + w, zb, zb + 4, zb + 1.5);           // line 170 — ALL 3 styles
    if (style == 2)
        b.Pair(c, w * .78, w * .78 + 1.8, (y0, y1) => b.Box(x1 - 6, x1 + 3, y0, y1, zb + 1.5, zb + h * .2 + 3));
    if (style == 3) { ... bar + two vertical boxes ... }
}
```

### Specific visual defects (named against scout rows, top to bottom in `scout-slot0.png`)

1. **One flat body-colour tongue for all three styles.** `CarKit.cs:170` builds a single 8-voxel-deep,
   4-voxel-tall ramp from `x1-3` to `x1+5` that protrudes **5 voxels straight ahead of the foremost cell** and is
   only 4 voxels tall at the back. In `scout-slot0.png` this is the pale shelf under the green sedan's chrome
   bumper (row 1), the red slab covering the grille of the red stripe GT (row 2), the plank under the green pickup
   bumper (row 3), the red double plank on the '49 coupe (row 5), and the square-ended blue slab on both blue
   sedans (rows 6-7). It reads as a diving board bolted to the nose, not a lip.
2. **Lip width stops mid-fascia and never wraps corners.** `w = Math.Min(NoseHalf + 1, Hw)` uses `nose_half`,
   which in `fit.json` has median **0.61 × hw** across all 1,249 non-bike cars (540 cars are below 0.6 hw).
   The slab is a constant-width rectangle in plan view, while the real bumper curves rearward toward the wheel
   arches. Result: square-cut slab ends floating beside the rounded corners (row 4 tan sports car, row 7 blue
   sedan, row 8 grey sedan). Nothing follows the plan-view arc.
3. **"Canard splitter" is two vertical body-colour boxes, not dive planes.** `CarKit.cs:171-172` adds a
   1.8-wide × 9-deep × up-to-10-tall vertical block per side, in body paint. In row 4 col 3 and row 8 col 3 it
   reads as two side pods or bumper stilts; real canards are thin horizontal blades pitched up 15-20°, stacked
   in pairs on the bumper corner (see `real_canards_occams.png`, `game_artstation_nfsu2_civic.jpg`).
4. **"Bull bar" is a body-coloured double-decker plank — and is applied identically to trucks and exotics.**
   `CarKit.cs:173-178` draws a full-width bar at `zb + h*.14` plus two 3-wide vertical blocks to `bar+4`, all in
   body paint. On the '49 coupe (row 5 col 4) it is a red snowplough; on the pickup (row 3 col 4) it is a second
   lip under a chrome bumper — no hoop, no skid plate, no lamps, no winch, no black steel. Real off-road
   front ends (`real_ram_hooke_winch_bumper.jpg`, `real_tundra_ironman_triple_hoop.webp`, `asset_free3d_bullbar_pushbumper_2.jpg`)
   are matte-black/dark, with an upright centre hoop, chamfered wrap-around wings, skid plate and round lamps.
5. **Zero colour blocking.** `Builder.Dark()` (`CarKit.cs:164`) exists and is used by skirts, rear, hood and
   spoiler, but **`Front()` never calls it**: every front part is painted body colour. Real lips/splitters are
   almost universally gloss black, carbon or matte black plastic even on light cars
   (`real_tesla_modely_4pcs_lip.jpg`, `real_prius_black_lip.jpg`, `real_370z_stillen_splitter.jpg`,
   `real_bmw_g60_vten_closeup.jpg`), with at most a 1-voxel accent pinstripe
   (`real_wrx_carbon_red_trim.jpg`, `real_veloster_splitter.webp`). At ~33 px world length a dark lower band is
   the only thing that reads; a same-colour slab dissolves into the body blob.
6. **Shadow cells fill the whole wedge AABB.** `Builder.Ramp` registers `Boxes.Add((x0,x1,y0,y1,floor,hi))`
   (`CarKit.cs:152`), so the 4-tall-at-back / 1.5-tall-at-front wedge stamps a full 8×2w×4 shadow cell box into
   `mesh.Cells` (`CarKit.cs:86-97`). The collision/shadow footprint is a block bigger than the visible part and
   starts 3 voxels inside the nose.
7. **Anchoring is to the single foremost voxel, not the bumper face.** `x1` is the extreme x of the body mesh
   and `zb = NoseZ` is the *lowest* cell in the last 4 columns (`car_fit.py:138-146`). On a rounded nose the
   corners of the slab hang in air in front of the receding body (row 4, row 8) and on low noses (`nz < 5` for
   208 of 1,249 cars, `nz < 3` for 40) the 4-tall wedge covers the lower grille lamps (rows 2, 6, 7).
8. **No wheel-arch or tyre clearance logic.** `fit.json` already stores `wf` and `r` (`car_fit.py:115-124`), but
   `Front()` never reads them. Front overhang `ov = x1 - wf` has median **2.77 r** (p10 2.16, min 0.19);
   100 cars have `ov < 2r` and 47 have `ov < 1.5r`, so any 3-4 voxel corner wrap can run into the front tyre
   unless clamped to the wheel-arch edge.
9. **Only 3 aftermarket front styles exist, and the 4th slot index would crash pricing.** `Parts.cs:52` lists
   `["Stock","Lip splitter","Canard splitter","Bull bar"]` (rules need 5 aftermarket styles), and
   `Parts.cs:61` `StyleTier = [0, 1, 1.5, 2.2, 3]` has only indices 0-4; `Price()` (`Parts.cs:68`) indexes
   `StyleTier[style]`, so a 5th aftermarket style (index 5) throws `IndexOutOfRangeException`. **The parent
   must extend `StyleTier` to 6 entries** when adding styles.

Data facts used throughout (computed from `fit.json` × `catalog.json`, 1,249 non-bike cars: 491 tuner,
411 exotic, 221 sport, 91 muscle, 35 truck):

| Metric | p10 | median | p90 | min / max |
|---|---|---|---|---|
| Front overhang / wheel radius `ov/r` | 2.16 | **2.77** | 3.12 | 0.19 / 4.25 |
| Front overhang / length `ov/L` | 0.17 | **0.20** | 0.22 | 0.05 / 0.36 |
| Nose bottom `nz / H` | 0.08 | **0.14** | 0.22 | 0.01 / 0.45 |
| Nose half-width / body half-width `nw/hw` | 0.50 | **0.61** | 0.80 | 0.04 / 1.00 |
| Length L (voxels) | — | 157 (cars) / 177 (trucks) | — | 74 / 231 |
| Height H (voxels) | — | 47-50 (cars) / 64 (trucks) | — | 39 / 80 |
| Wheel radius r | — | 11.2-12.0 | — | 7+ (fallback) |

---

## 2. Evidence table (26 references; all viewed in the contact sheets)

Kind: **R** = real photo/product, **G** = video game, **A** = 3D asset / game-art render.
Files live in `research/cosmetics-v2/images/front-game/` (exact source URLs in `manifest.json`).

| # | File | Kind | What it shows | Geometry lesson for us |
|---|---|---|---|---|
| 1 | `real_lip_vs_splitter_autocustoms.png` | R | VW Golf front, split image: "Front Lip — Clean Street Style" vs "Splitter — Aggressive Track Style" | Lip = thin band hugging OE bumper outline; splitter = deeper blade protruding at corners + 2 support rods. This is the cleanest style 1 vs style 2 distinction. |
| 2 | `real_camaro_zl1_splitter.jpg` | R | Silver Camaro 3/4: black splitter wrapping the lower fascia | Blade follows the fascia's plan-view arc and wraps up around corners as winglets; painted fascia above stays visible. |
| 3 | `real_tesla_modely_4pcs_lip.jpg` | R | Grey Model Y: gloss-black 4-piece lip | Segmented lip (centre + 2 corners + ?): seams at corners, 1-2 voxel thickness, tucks into wheel-arch front. |
| 4 | `real_370z_stillen_splitter.jpg` | R | Red 370Z close-up: black lower blade | Very thin (1 voxel) blade tightly hugged to bumper bottom, corner sweeps up toward arch; high contrast of dark blade on body paint. |
| 5 | `real_prius_black_lip.jpg` | R | White Prius 3/4: black lip with corner "fangs" | Straight centre lip with thicker raised outer corner pieces (2 voxel-high winglets) — reads at distance. |
| 6 | `real_r8_carbon_lip_collage.jpg` | R | Audi R8 two-panel collage, "Precise OEM level fitment" | Carbon lip only 1-2 voxels proud of bumper, full-width wrap, follows bumper crease line. |
| 7 | `real_universal_lip_ikon.jpg` | R | White sedan with black universal lip | Straight bar lip with slight plan curve: the cheap "add-on" look — square ends, uniform section, no corner wrap. Avoid this as the only geometry. |
| 8 | `real_corvette_c8_corner_splitter.jpg` | R | Product shot of a detached 3-piece corner splitter | Centre tray + separate swept corner blades with upturned outer tips and mounting tabs; visible joint seams. |
| 9 | `real_wrx_carbon_red_trim.jpg` | R | Blue WRX with carbon lip + red pinstripe; product inset | Carbon weave + 1-voxel red accent line along leading edge; body colour remains above. |
| 10 | `real_bmw_g60_vten_closeup.jpg` | R | White BMW G60: gloss black splitter with twin vertical fins | Splitter has 2 vertical strakes/fins under the blade and wraps the corner; dark under white body reads strongly. |
| 11 | `real_mini_jcw_lip.jpg` | R | Grey MINI close-up: matte black corner lip + air-curtain fin | Corner lip is a vertical fence at the bumper corner, ~3 voxels tall; matte finish distinct from gloss paint. |
| 12 | `real_adro_supra_race_splitter.jpg` | R | Side profile, blue GR Supra with carbon race splitter | Splitter blade sits in side profile as a 2-3 voxel flat tongue at bumper bottom, flush with sill line, supported by rods; does not exceed nose by more than ~3-4 voxels at our scale. |
| 13 | `real_diy_splitter_grassroots.jpg` | R | Red track car, homemade splitter | Race splitter protrudes clearly from nose silhouette at gameplay distance; dark blade. |
| 14 | `real_canards_occams.png` / [occamsracers.com](https://occamsracers.com/2023/11/12/what-do-canards-do/) | R | Red bumper corner with 2 stacked canards | Two thin blades per corner, pitched upward outward, mounted beside fog lamp, clearly below headlight; not vertical blocks. |
| 15 | `real_veloster_splitter.webp` | R | Grey Veloster N: black splitter with red pinstripe | Compact car scale: blade protrudes ~2 voxels and wraps corners; red line identifies it. |
| 16 | `real_maxton_maserati_splitter.webp` | R | Detached splitter product: flat centre + swept-up winglet ends | End winglets rise ~3 voxels and sweep back; centre 1-voxel plate; glossy black. |
| 17 | `real_adro_g80_m3_bumper.jpg` / `real_adro_g87_m2_bumper.jpg` | R | Replacement bumper covers: big central intake + 2 side intakes, carbon inlays | "GT fascia" style 5 precedent: the bumper *face* is re-proportioned (dark cassette, ducts) rather than just a lip. |
| 18 | `real_porsche_991_valance.webp` | R | Red 911 straight-on: dark lower valance + lip line | Valance reads as a continuous dark horizontal band across the lower fascia with lamp strips; dark band = instant identity. |
| 19 | `real_s2000_cr_install.jpg`, `real_libertywalk_r35.jpg` | R | Installed splitter/canards on S2000; widebody R35 with canards | Canards mounted at bumper corners outboard of centre mouth, below headlights; stacked 2 per side. |
| 20 | `real_ram_hooke_winch_bumper.jpg`, `real_silverado_hooke_bumper.jpg` | R | Black/white full-size trucks: angular steel winch bumper, centre hoop, LED pods, chamfered wing ends; raw bumper product view | Truck bumper = full-width dark bar 4-6 voxels tall, chamfered wing ends wrapping to fender corners, upright centre hoop above grille centre, skid plate below, lamps integrated. |
| 21 | `real_arb_sierra_bumper.jpg`, `real_tundra_ironman_triple_hoop.webp` | R | ARB/triple-hoop bars: centre upright + side hoops, round driving lights, fog recesses | The "hoop" is a 1-2 voxel tube arch standing 6-10 voxels above the beam in the *centre* (in front of grille), never across headlights. |
| 22 | `real_f150_goliath_bullbar.jpg`, `real_f150_barricade_stubby.jpg`, `real_hilux_apex_winch_bumper.jpg`, `real_ram_hooke_winch_bumper.jpg` | R | Goliath low hoop, Barricade stubby (centre-only) bumper, Hilux triple hoop, detailed raw bumper product view | Two truck sub-variants: stubby centre winch bumper (leaves fender corners) and full-width wrap. Pickup identity = dark steel + hoop + skid plate. |
| 23 | `real_superduty_sb_valance.jpg` | R | Tan Super Duty straight-on: low-profile dark front valance strip | Truck "lip" analogue: dark straight band under bumper, 2-3 voxels tall, no protrusion, 0.85 W wide. Use for street-truck lip variant. |
| 24 | `game_nfsug1_frontbumper_ace_skyline.webp`, `game_nfsu2_fb_ace.webp`, `game_nfsu2_fb_sweeper.webp`, `game_nfsu2_fb_roadrunner.webp` | G | NFS Underground 1/2 front bumper kits: full-width lower mouths, 2-3 intakes, thin black splitter line under body-colour bumper | Original NFS kits read because the lower fascia becomes dark openings on body colour; best kits (Ace, Sweeper) keep body silhouette + wrap corners; worst (Roadrunner, Orion) bolt boxy grille slabs on. |
| 25 | `game_nfsu2_fb_orion.webp`, `game_nfsu2_fb_slingblade.webp`, `game_reddit_worst_nfs_kits_1.jpg`, `game_reddit_worst_nfs_kits_2.jpg`, `game_reddit_worst_nfs_kits_3.jpg`, `game_nfsu2_new_front_bumper_mobygames.jpg` | G | Infamous "ricey" kits (tall slot grille, giant mesh block); NFSU2 Body Shop UI (visual rating 0.12) | What to avoid: oversized single mesh mouth replacing the whole nose, vertical-bar grilles taller than the headlights, add-on slab that hides OEM bumper. |
| 26 | `game_forza_fh5_q60_widebody.jpg`, `game_forza_fh5_stagea_swap.webp`, `game_gt7_manual_gtauto.jpg`, `game_gt7_gt_auto_widebody_reddit.png`, `game_mc3_dub_300c_front.webp`, `game_gta_sultan_rs_customization.jpg` | G | Forza/GT7/MC3/GTA staging: whole-kit swaps tied to trim/widebody; dark lower mouth on white GR86; GTA Sultan RS with black splitter + canards | Games stage front parts as **either** subtle lip/splitter add-ons **or** whole-fascia kits; parts are dark on light bodies; at gameplay scale (MC3/GTA shots) the car reads by silhouette + wheel/colour, so a front part must alter the silhouette by ≥ 2 voxels or the colour block by a full band. |
| 27 | `game_carx_update212_a.jpg`, `game_carx_update212_b.jpg` | G | CarX Drift Racing on-track cars at gameplay distance | Low-poly racers at 10-30 px/car: body-colour blocks + dark glass + dark wheels; bumper detail invisible except nose silhouette (confirmed need for ≥ 2 voxel protrusions). |
| 28 | `asset_sketchfab_bumpers_9.jpg`, `asset_free3d_bullbar_pushbumper.jpg`, `asset_free3d_bullbar_pushbumper_2.jpg`, `asset_cgtrader_rc_winch_bumper.webp` | A | Standalone 3D bull-bar assets: centre hoop + side hoops + full wrap, 1-2 unit tube, round lamp mounts | Bull bar topology template for low-poly: 3 tube hoops (centre tall, 2 side lower), horizontal beam, 2-4 round lamp discs, skid plate. |
| 29 | `asset_sketchfab_bumpers_1.jpg`, `asset_sketchfab_bumper_2.jpg`, `asset_sketchfab_240sx_3.jpg`, `asset_sketchfab_m5f10_5.jpg` | A | Standalone bumper-cover meshes: single wide mouth, 3 mesh openings, side-vent slits, widebody M5 | Bumper covers are shallow shells only 3-6 voxels deep in plan; intakes are flat dark insets, not tunnels. |
| 30 | `asset_tripo_front_bumper.webp`, `asset_tripo_front_bumper_red.webp`, `asset_sketchfab_bumper_8.jpg` | A | AI/scan bumper assets show typical failure modes: fragmented detached shells, stack of floating pieces | Confirms our fitter must probe body mesh and embed 1-voxel mounting flange; never place free-floating shells. |

(Full list of all 81 corpus files with URLs/queries is in `images/front-game/manifest.json`.)

---

## 3. Corpus summary

- **Images:** 81 valid, distinct files (SHA-256 unique, all ≥ 400 px on long side; PIL-validated):
  - **real = 39** (24 lips/splitters/fascia + 15 trucks/off-road)
  - **game = 25** (NFSU1/2 screenshots & kit galleries, Reddit worst-kits, NFS mod/asset renders, Forza FH4/FH5,
    GT7, Midnight Club 3, GTA Online Sultan RS, CarX)
  - **asset = 17** (Sketchfab thumbnails ×9, Free3D bullbar ×2, CGTrader RC winch bumper, Tripo3D ×2,
    ArtStation NFSU2 Civic, NFSAddons S2000, NFSMods 300ZX)
- **Folder:** `research/cosmetics-v2/images/front-game/`
- **Manifest:** `research/cosmetics-v2/images/front-game/manifest.json` (filename, image_url, source_page, title,
  kind, query, width, height, bytes, sha256)
- **Contact sheets (all viewed with `read`):** 10 sheets, 12 tiles each, 4×3 grid, 320 px tiles with filename +
  kind + resolution labels (`make_sheets.py` groups by filename prefix, so the 3 `game_*`-prefixed asset renders
  appear on the game sheets):
  `sheet-lip-1.png`, `sheet-lip-2.png` (real lips/splitters: 17 files); `sheet-truck-1.png`, `sheet-truck-2.png`
  (real trucks/off-road: 15); `sheet-fascia-1.png` (real fascia replacements: 7); `sheet-game-1.png`,
  `sheet-game-2.png`, `sheet-game-3.png` (25 game + 3 asset renders: 28); `sheet-asset-1.png`,
  `sheet-asset-2.png` (3D assets: 14). Manually checked: every one of the 81 manifest entries appears on a
  sheet and every sheet was opened and inspected.
- **Limitations / honesty:**
  - No direct side-by-side in-game garage screenshot for *every* game: CarX images are on-track only (not the
    kit menu); `game_moddb_nfsu2_remix.jpg`, `game_nfsmods_300zx.png` and `game_mc3_gamespot_custom.webp` show
    rear/gameplay views rather than front kits; GT7 images show GT Auto with lip fitted rather than a full
    parts list. Forza staging details come from the GTPlanet aero-parts thread (fetched via Keenable) plus
    FH4/FH5 screenshots.
  - Game resolutions below 1000 px (NFSU2 wiki 600×313, MC3 1024×768) limit fine-detail reading; conclusions
    there rely on gross shape/colour blocking.
  - `real_libertywalk_r35.jpg`, `real_originlab_underpanel.webp` are whole-kit context rather than close-ups.
  - No pixel measurements were taken from photos; all proportions are engineering estimates cross-checked
    against our own voxel statistics (§1 table).

---

## 4. What real and game front parts actually look like

### 4.1 Shape families on the real aftermarket market

1. **Lip / air dam (Street Lip).** A thin band attached to the lower bumper edge, following the OE bumper
   outline in plan view. Section: vertical skirt 2-3 voxels tall hugging the fascia + a small horizontal foot
   protruding 1-2 voxels at the bottom (L-section). Centre may dip 1 voxel or carry a small step. Corners wrap
   rearward along the bumper arc, often thickening/rising 1-2 voxels into a corner "fang" (Prius) or fence
   (MINI JCW). Material: matte or gloss black ABS, gloss carbon. Overall width: 0.85-0.95 W. Never taller than
   ~0.08 H (≈ 3 voxels) so the painted fascia, grille and lamps remain dominant.
2. **Splitter (Track Splitter).** A flat blade (1 voxel plate in our grid; 2 voxels on heavy cars) that runs
   under the bumper and projects 2-4 voxels forward at the nose, tapering toward the corners where it turns
   into swept-back, raised winglets/end plates 2-4 voxels tall (C8 Corvette, Camaro ZL1, Supra race, Maserati
   Maxton). Two 1×1 rods (or two small brackets) tie the blade to the fascia at y ≈ ±0.35 W. Centre protrusion
   is ~0.02 L (3 voxels on median 157 L), consistent with real 60-100 mm splitter lips. Optional twin vertical
   fins under the blade (BMW G60). Finish: carbon/gloss black; 1-voxel accent pinstripe (red/white) on leading
   edge is a common sport-compact flavour (WRX, Veloster).
3. **Corner canards / dive planes.** 2 thin blades per corner (sometimes 1), mounted on the bumper corner face
   outboard of the main intake and below the headlight line, pitched upward ~15-20° outward, each ~3 voxels
   long, 1 voxel thick, widening to 2-3 voxels tall at the outer tip, stacked with a 2-voxel vertical gap
   (`real_canards_occams.png`, S2000 CR, Liberty Walk R35). They are horizontal fins — never vertical blocks.
   Usually paired with a splitter or lip.
4. **Bull bar / push bar / winch bumper (trucks & off-road).** Matte black powder-coated steel (or gunmetal),
   1-2 voxel tube or 3-5 voxel beam, spanning 0.85-0.96 W with chamfered wing ends that wrap the corners and
   rise toward the fender; centre upright hoop (2 posts + cross bar) standing 6-10 voxels above the beam
   directly in front of the grille centre (|y| ≤ 0.30 W) — headlights stay clear; optional side hoops (triple
   hoop) around the headlights; integrated round driving lamps (2 front-facing warm discs, 2×2 voxels scaled)
   or a slim LED bar; winch fairlead slot and 2 red recovery hooks; angled skid plate 2 voxels thick descending
   2-3 voxels under the centre (§ refs 20-22, Sketchfab/Free3D/CGTrader assets). Two sub-variants: **stubby**
   centre bumper vs **full-width wrap**.
5. **Fascia kit / vented mask (GT Fascia).** Instead of adding a blade, the lower fascia's *face* is
   re-proportioned: a large dark centre mouth (trapezoid, wider at bottom) plus two side brake ducts, framed in
   body colour or carbon, with a small chin lip below (ADRO G80/G87, Porsche valance, NFSU2 Ace/Sweeper, GTA
   "Custom Splitter & Intercooler / Vented GT Bumper"). In our engine this is best done as a 1-voxel-proud dark
   overlay mask with 2-3 horizontal slats/vertical dividers, not as a hole cut through the body.

### 4.2 Proportions, gaps, mounts (normalized to our voxels: 1 voxel = 2.78 cm)

| Feature | Real-world size | Voxels | Fraction of car dims |
|---|---|---|---|
| Lip thickness / height | 2-4 cm | 1-2 | 0.03-0.06 H |
| Lip protrusion | 3-6 cm | 1-2 | 0.008-0.014 L |
| Splitter plate thickness | 1.5-2.5 cm | 1 | — |
| Splitter centre protrusion | 6-12 cm | 2-4 | 0.019-0.026 L (median 3 = 0.019 L) |
| Splitter end winglet height | 8-12 cm | 3-4 | 0.07-0.09 H |
| Splitter/mask width | — | 0.90-0.95 W | corner wrap length 0.06-0.10 L |
| Canard blade | 25-35 cm long, 10-15 cm chord | 3-4 long, 2-3 tall | mounted at 0.70-0.96 hw, z 0.10-0.30 fascia |
| Bull-bar tube | 5-7.5 cm | 2 | hoop top ≤ hood front - 3 |
| Truck bumper beam | 15-25 cm tall | 4-6 | full width 0.90-0.96 W, depth 3-4 |
| Truck wing ends | — | 3-5 wide, 4-6 tall | wrap 0.06 L back, climb 2-3 voxels |
| Driving lamp (round) | 15-18 cm | 2×2 (trucks) / 1-2 (cars) | at y ±0.22 W, on hoop crossbar |

### 4.3 Materials, colour blocking, readability

- **Lips, splitters, canards, masks** are dark: matte black `0x1c1d22` (CarKit.Dark), gloss carbon
  `0x262830` (Parts.Colors Carbon). Never body colour except optional thin accent line. Trucks: matte black or
  gunmetal `0x3a3d44` steel; lamps warm white `0xf2e9c8`; tow hooks red `0xd62a2a`.
- **Two-tone structure**: painted body above / dark part below, with a crisp horizontal seam at `nz + 1..3`.
  This is exactly what makes `real_bmw_g60_vten_closeup.jpg` and `game_gt7_manual_gtauto.jpg` read.
- **World scale (~33 px per car, 1 px ≈ 4.8 voxels):** features under 2 voxels vanish. Keep: dark band ≥ 2
  voxels tall across ≥ 0.8 W; nose protrusion ≥ 2-3 voxels OR corner winglets/hoops ≥ 3 voxels tall; canards
  ≥ 3 voxels long × 2 tall and dark on body paint; bull-bar hoop 2×2 tube rising ≥ 6 voxels. In garage
  (0.208 px/voxel, 2-3 voxel features visible) the seams, rods, slats and pinstripes read.

### 4.4 Cheap / ricey / ugly mistakes to avoid (seen in corpus)

- Oversized single mesh mouth replacing the whole nose (NFSU2 Slingblade / Reddit worst kits) — avoid making
  the dark mask wider than 0.55 W or taller than 0.5 of fascia height.
- Tall vertical-bar grille slab taller than the headlights (NFSU2 Orion) — our bull-bar hoop must be in the
  centre only and below `hz - 3`.
- Square-ended universal lip bar that stops mid-fascia (Ikon universal lip; current generator) — always wrap
  to ≥ 0.9 hw or taper with the nose contour.
- Vertical body-colour blocks called canards (current generator) — canards are horizontal thin blades.
- Low splitter on a 4×4 truck / bull bar on an exotic (current generator applies all styles to all cars) —
  condition geometry on body class (`truck` vs car) and on `nz/H`, `H/L`.
- Floating/detached shells (Tripo/Sketchfab fragments) — always embed a 1-voxel mounting flange.
- Body-colour front add-ons (current generator) — loses silhouette and looks like a slab.

---

## 5. Awesome lists + GitHub repositories traversed

### 5.1 Awesome lists (fetched raw READMEs, grepped for car/vehicle/3D/mesh/racing entries)

| List | URL | What I read | Reusable idea extracted |
|---|---|---|---|
| awesome-automotive | https://github.com/Marcin214/awesome-automotive (raw `readme.md`) | Sections on vehicle software, standards, vehicle security/diagnostics lists (it is automotive-software/industry focused, not styling) | Mostly non-geometry; points to `awesome-automotive-cae`-type work. Use only as taxonomy reference (parts vs systems). |
| awesome-automotive-cae | https://github.com/shvyac/awesome-automotive-cae | CFD/aero, meshing, vehicle dynamics entries: OpenFOAM, DrivAerNet/DrivAerML (morphed car shapes, CC BY-NC 4.0), CarCrashNet (bumper-beam impacts), Project Chrono (BSD-3) | Confirms aero parts are studied as **morphs of the base body** (DrivAerNet morph parameters) — same idea as our per-car contour sampling; bumper beam is the canonical front-impact structure (keep parts shallow, ≤ 3-4 voxels proud). |
| awesome-blender | https://github.com/agmmnn/awesome-blender | Mesh tools, hard-surface section (HardOps/Boxcutter kitbash + booleans), Generator/Builder, Rigacar (GPL) | Kitbash pattern: base mesh + boolean/insert accessories; hard-surface bevels/creases. Validates our "generate parts as separate flat-shaded mesh appended to body" approach. |
| magictools | https://github.com/ellisonleao/magictools | 3D asset sources (Poly Pizza, Quaternius, Sketchfab, Grab3D), modeling tools | Low-poly CC0 packs are flat-shaded, ≤ a few hundred tris per car, colour-blocked — matches our voxel flat-shaded look. |
| awesome-open-source-games | https://github.com/michelpereira/awesome-open-source-games | Racing section: HexGL, Trigger Rally, Stunt Rally, SuperTuxKart, Rigs of Rods | Arcade racers all rely on silhouette/colour read; none use per-car modelled bumper meshes at small scale. |

### 5.2 GitHub repositories inspected (README + key source, licences checked where present)

| Repo | Link / licence | What I read | Concrete geometry / parameter detail |
|---|---|---|---|
| **fpagerie/cargen** | https://github.com/fpagerie/cargen · GPL-3.0 | `README.md`, `CarGen/cars_dimensions.py`, `CarGen/car_generation.py` (719 lines) | Parametric car mesh from ~16 parameters: `car_length, car_width, car_height, wheelbase, front_wheel, wheel_radius, wheel_width, wheels_enter_percent, grille_height, hood_angle, hood_length, windshield_angle, roof_length, roof_angle, rear_window_angle, rear_window_height, trunk_angle`. Each panel (`grille, hood, roof, trunk, rear, side, under`) gets a 1D curve formula normalized to [-1,1] applied on one axis, e.g. plan rounding `-0.008*(4.75*y)**2`, corner softening `-0.03*(1.15*y)**10`, bumper step `-(0.1 if z<-0.3 and z>-0.6 else 0.)`, waist crease `(0.05+0.2*z if 1.2*z+0.32*x-0.15>0 else ...)`. Presets: Corvette C6 (4.47×1.92×1.25, wheelbase 2.70, front overhang ≈ 0.77 m = 2.3 r), Mustang 1969, F430. **Lesson:** per-region 1D displacement curves + superellipse terms can describe nose plan contour and bumper tuck with only a few coefficients; `front_wheel` and `wheel_radius` drive arch placement. |
| **Salochi/oth-car-toolkit** | https://github.com/Salochi/oth-car-toolkit · MIT | `README.md`, `docs/pipeline.md`, `tools/colliders.py`, `tools/pipeline.py` (listed) | Paint/trim/dark “zones” maps recolor body vs black plastic; accessory anchors (`cosm_*`) are derived from a reference car: along-car distance scales between axle and bumper, across/up from body bounds, each slot keeps offset from body surface along its natural axis; collider sliced into convex chunks along car so belly clearance follows body. **Lesson:** anchor parts to axle-relative stations + surface offset (not extreme x); classify trim/dark zones. |
| **hackch/NFSU2-Savegame-Editor** | https://github.com/hackch/NFSU2-Savegame-Editor · MIT | `README.md`, `technical.md` (82 KB RE notes) | NFSU2 visual slot table: slot 1 = **Front bumper** (levels 1/2/3 map to aero IDs 56/57/58), slot 2 rear (62-64), slot 6 **widebody** (widebody hides ordinary bumpers and skirts — `FUN_0061BCD0`); 170 visual slots, 69 descriptor types; carbon parts separate. **Lesson:** bumper choice has exactly 3 levels in NFSU2 and is mutually exclusive with widebody — our 5 styles is already richer; keep style levels ordinal (paid tier) and independent of widebody-like stats. |
| **nlgxzef/NFSU2Unlimiter** | https://github.com/nlgxzef/NFSU2Unlimiter (no LICENSE file fetched) | `README.md`, `CarPartID.h` (103 lines), `CarSlotID.h` (263 lines) | `CARPARTID_FRONT_BUMPER` is part ID 2; slots include `FRONT_BUMPER`, `KIT_CARBON`, `WIDE_BODY`, `HOOD_CARBON`. Modding tutorial (nfsmodderscorner) shows part geometry is stored as named LODs (`_FRONT_BUMPER` with `_KIT00` concatenator, LOD A-E), parts sit at origin or on mountpoints, and `CARBONFIBRE` boolean attribute toggles finish; parts have SlotType overrides for hatchbacks. **Lesson:** separate geometry from materials via a simple finish flag; support per-body-style slot overrides (our body-style variants). |
| **3DRacers/3D-Models** | https://github.com/3DRacers/3D-Models · CC BY-SA 4.0 | `README.md`, folder listing (`minis/{Armageddon,Buggy,Corvette,Delorean,Muscle,Pickup,Tank}`, `customization/{holes and pins, examples}`) | Modular 3D-printed toy cars where bumpers/spoilers are separate **accessories mounted into holes and pins** on a shared parametric body (Pickup and Muscle are distinct bodies). **Lesson:** accessories designed against a small set of mounting sockets + body archetypes (pickup/muscle/buggy) — matches our per-body-class variants and surface probing. |

Also read: NFS Modder's Corner “How to make add-on parts for cars” (2025-07-21, webfetch) — `DBModelParts`,
`LodStruct` (LOD A-E), `CARBONFIBRE`, `RED/GREEN/BLUE`, `SlotOverrides`; GTPlanet “Base/Trim Vehicle Aero Parts in
Forza Horizon 5” (Keenable fetch) — Forza sources front bumpers from OEM trims, specialty shops (R31House),
and race cars (BTCC Volvo 850R, Lancer Evo VI Tommi Makinen, Grand Cherokee Trailhawk); confirms trim/body-class
variant idea; GTA V IGN customization guide (Keenable) — GTA lists named bumper options: Stock, Dechromed,
Exposed Intercooler, Custom Front Splitter, Chrome Bullbar, Carbon Splitter & Canards, Bullbar & Winch, Bullbar &
Lights; CarX updates add branded kits (StreetX, Pro Flow, Missile, R&T) per car. IGN custom car list; Rocket
League discussion (Keenable) — RL only sells bodies/decals/wheels, no bumpers: confirms silhouette+colour
blocking is what carries identity in small-scale games.

---

## 6. Five concrete style recipes for 2-5 Racer

Common conventions (all in voxels; `v` = voxel; `c = yc`, `hw`, `L = x1-x0`, `W = 2*hw`, `H = h`,
`r = wheel radius`, `ov = x1 - wf`, `nz`, `nw`, `hz`):

- **Per-car probe stations** (computed once, §7): `half(x)` = half-width of the body at bumper band
  `z ∈ [nz, nz+5]`; `bot(x)` = lowest body z near the nose; `lamp_top` = top z of outer-band cells
  (|y-c| ≥ 0.65 hw) in the last 6 columns; `fascia_h = hz - nz`; `wrap_limit = clamp(ov - r - 2, 0, 0.10 L)`.
- **Geometry primitive to add to `Builder`:** a lofted strip `Builder.Loft(stations, section)` where each
  station gives `(x, yIn, yOut, z0, z1)` and the section closes top/bottom/front/back — or equivalently a
  `Builder.Quad(...)` helper for slanted blades. Everything below is expressible as 4-10 stations × 4-sided
  cross-sections, flat-shaded, no textures. Shadow boxes must be added per station segment, not as one giant AABB.
- **Palette:** body = paint; `D` = `0x1c1d22` (matte dark); `C` = `0x262830` (carbon); `S` = `0x3a3d44`
  (gunmetal steel, add to `Parts.Colors` or use locally); accent = existing White `0xecedf0` / Red `0xd62a2a` /
  Warm lamp `0xf2e9c8` (local constant).
- **Universal anti-float / no-clip rule:** every part is placed as `x_outer(y,z) = probe_x(y,z) - 1 + protrude`
  (embed 1 voxel into the body shell flange) and every outer-band part stays at `z ≤ lamp_top - 1`; centre
  vertical elements (hoops, masks) stay `|y - c| ≤ 0.35 W` and `z ≤ hz - 3`. Corner wraps end at
  `x ≥ wf + r + 2` or stay inboard of `|y-c| ≤ sw - 0.5`.

### Style 1 — **Street Lip** ("OEM+ chin lip")

- **Exemplars:** `real_370z_stillen_splitter.jpg`, `real_tesla_modely_4pcs_lip.jpg`, `real_prius_black_lip.jpg`,
  `real_r8_carbon_lip_collage.jpg`, `real_mini_jcw_lip.jpg`, `game_gt7_manual_gtauto.jpg` (white GR86 lip).
- **Cross-section (centre):** L-profile: vertical flange `z = nz-1 .. nz+2` (3v tall, 1v thick, embedded 1v);
  horizontal foot protruding `d` forward at `z = nz-1 .. nz`. `d = 2` (1 when `ov < 2r` or `nz < 3`).
- **Plan contour:** 7-9 stations following `half(x)` from `y = c` out to `±0.90 hw` (corner station reached
  `wrap = min(12, round(0.08 L), wrap_limit)` voxels back from `x1`). At the corner the lip's top rises by 1v
  (corner fang) and its end is cut square at the arch line; the foot tapers to `d = 1` at the corners.
- **Minimums:** 2v tall × 2v deep × 0.80 W span; total ≈ 40-70 tris.
- **Palette:** all `D` or `C`; optional 1v accent line (White or Red) along the top edge for tuner/sport only.
- **Body-type variants:**
  - *sedan / hatch / coupe / tuner/sport:* 3-station centre + 2 corner fang stations, full wrap to 0.90 hw.
  - *muscle:* straighter run (follow plan contour with 5 stations), 3v tall, flat ends at 0.86 hw, matte `D`
    with optional body-colour centre stripe; no fang.
  - *exotic:* thinner (2v tall), foot `d = 2` only in centre 0.6 W, corners only a 1v-tall blade to 0.92 hw, `C`.
  - *truck / SUV (and any `H/L > 0.33` or `nz/H ≥ 0.20`):* **valance / air-dam** — straight 3-4v tall `D` band
    under bumper across 0.86 W, no forward foot, bottom kept `≥ max(2, nz-2)` above ground (ref
    `real_superduty_sb_valance.jpg`).
- **Attachment:** flange overlaps fascia bottom 3v along the whole arc; no part above `nz+3`.

### Style 2 — **GT Splitter** ("Track splitter")

- **Exemplars:** `real_lip_vs_splitter_autocustoms.png` (right half), `real_adro_supra_race_splitter.jpg`,
  `real_camaro_zl1_splitter.jpg`, `real_corvette_c8_corner_splitter.jpg`, `real_maxton_maserati_splitter.webp`,
  `real_bmw_g60_vten_closeup.jpg`, `real_wrx_carbon_red_trim.jpg`.
- **Construction:**
  1. **Blade:** 1v-thick plate at `z = max(0.5, nz-1)` (use `z = nz` and thickness 2 if `nz < 3`), 7 stations
     along the same plan arc; centre protrudes `p = clamp(round(0.02 L), 2, 4)` forward of `x1` (3v on median
     cars), tapering to 1v at `±0.62 hw`, then sweeping back along the sides.
  2. **Corner winglets:** at each corner from `0.64 hw` to `0.92 hw`, ramp the blade top from `z+1` to `z+3`
     (3-4v tall winglet, 1v thick), sweeping back `wrap = min(14, round(0.09 L), wrap_limit)`.
  3. **Support rods:** two 1×1 `D` columns at `y = c ± 0.35 W`, from blade top up to fascia face at
     `z = nz + round(0.22 fascia_h)`, placed at `x = x1 - 2..x1 - 1` (2v forward of body, 2v gap from blade top
     to fascia avoided by touching both) — omit on exotics with `H < 0.27 L` to keep nose clean, or shorten to 2v.
  4. **Optional twin fins:** two 1×2×2 `D` strakes under blade at `y = c ± 0.12 W` (BMW G60 flavour) — only when
     `p ≥ 3`.
- **Minimums:** blade ≥ 3v protrusion at centre, winglets ≥ 2v tall × 4v long; total ≈ 60-110 tris.
- **Palette:** blade `C` (or `D`), rods/fins/end-plates `D`, optional 1v leading-edge accent (Red/White).
- **Variants:**
  - *sedan / hatch / coupe / tuner / sport:* full recipe above.
  - *muscle:* `p = 3`, no winglets/rods; flat straight blade with 45° chamfered ends at 0.86 hw, matte `D`.
  - *exotic:* `p = 4`, thinner winglets 2v, no rods, splitter height flush with `nz-1`, carbon `C`.
  - *truck / SUV:* street-truck variant = straight 2v-protrusion `D` blade 0.80 W wide with small 2v corner
    upsweeps (no rods); if `nz/H ≥ 0.20` and `H/L > 0.33` (off-road 4×4s like H2, Hummer, gt4_niss0019), swap to
    **skid-plate trim**: angled `S` plate 2v thick under the centre ±0.35 W, running from `x1+2` back to
    `x1 - 6`, 2v lower at back, plus 2 red 1v tow hooks.
- **Attachment:** blade underside sits on/under `bot(x)`; rods and winglets embed 1v into fascia/corner.

### Style 3 — **Corner Canards** ("Dive planes")

- **Exemplars:** `real_canards_occams.png`, `real_s2000_cr_install.jpg`, `real_libertywalk_r35.jpg`,
  `game_gta_sultan_rs_customization.jpg`, `game_artstation_nfsu2_civic.jpg`.
- **Construction:**
  1. **Base lip:** Style 1 lip reduced (`D`, 2v tall, 1v foot).
  2. **Canard pair per side:** 2 blades, each 1v thick, 3-4v long horizontally (from `y = 0.70 hw` to
     `0.96 hw`), chord 2-3v, raked upward ~15-20° outward (outer tip 1-2v higher than inner root), outer tip
     capped with a 1v vertical end plate (total tip height 3v). Vertical positions:
     `z1 = nz + round(0.10 fascia_h)`, `z2 = z1 + 3` (2v clear gap). Cap `z2 + 3 ≤ lamp_top - 1`; if the lamp band
     is lower (low exotics), shift both down by the overflow or drop to 1 blade.
  3. **Attachment:** each blade's inboard root embeds 1v into the body at the corner probe `(x(y), y)` with
     `x` dragged back along the plan arc at 0.70-0.96 hw (so blades hug corners on rounded noses).
- **Minimums:** 2 blades/side, each 3v long × 2-3v tall at tip × 1v thick; total ≈ 70-120 tris.
- **Palette:** blades `C` or `D`; optional Red accent on outer end plates; base lip `D`.
- **Variants:**
  - *tuner / sport / coupe / exotic:* 2 blades/side as above (exotic: 3v long, thinner tip, carbon).
  - *sedan / hatch:* 2 blades/side but 3v long and shifted to 0.74-0.94 hw.
  - *muscle:* 1 blade/side, 4v long, matte `D`.
  - *truck / SUV:* **corner lamp pods** — 2 round driving lamps (2×2×2, warm `0xf2e9c8` face + `D` rim) on a
    1v `D` bracket at each corner (`y = ±0.76 hw`, `z = nz + 2..nz+4`, below `lamp_top - 1`), plus a 2×2×4 `D`
    corner guard wrapping the bumper corner; no fins.
- **Attachment:** roots embedded in fascia; nothing above `lamp_top - 1`.

### Style 4 — **Rally / Bull Bar** ("Guard + lamps")

- **Exemplars (truck):** `real_ram_hooke_winch_bumper.jpg`, `real_arb_sierra_bumper.jpg`,
  `real_tundra_ironman_triple_hoop.webp`, `real_f150_goliath_bullbar.jpg`, `asset_free3d_bullbar_pushbumper_2.jpg`,
  `asset_sketchfab_bumpers_9.jpg`.
  **Exemplars (car):** `real_ram_pushbar_barricade.jpg` (push-bar idea), `real_titan_4x4parts_bullbar.jpg`
  (low hoop + lamps), `game_nfsu2_new_front_bumper_mobygames.jpg` (H2 with round lamps).
- **Truck / SUV / off-roader (class `truck`, or `H/L > 0.33`):**
  1. **Beam:** `D`/`S` prism 5 stations along plan arc, 0.94 hw span, height 4v (`z = nz .. nz+4`), depth 3v
     (front face at `x1 + 2`), corners extend up 2v into chamfered wing ends that wrap back `wrap = min(12,
     round(0.08 L))` along the body corner and climb 2v toward fenders.
  2. **Centre hoop:** two 2×2 posts at `y = c ± 0.28 W` from beam top to `hoop_top = min(hz - 3, nz + 6 +
     round(0.35 fascia_h))`; cross bar 2v tall × 2v deep joining them at top (make it a 3-sided arch via 3
     boxes). Optional slim LED bar: 8×1×1 warm white strip centred on cross bar (only if `hoop_top - nz ≥ 10`).
  3. **Winch + hooks:** recessed dark slot 4×2×1 at beam centre top, 2 red 1×1×2 tow hooks below beam at
     `y = c ± 0.10 W`.
  4. **Skid plate:** `S`/`D` plate 2v thick under beam between `±0.38 W`, from `x = x1+2` back to
     `x = max(x1 - 10, wf + r + 1)`, sloping down 2v toward the rear.
  5. **Driving lamps:** two 2×2×2 cubes on the cross bar at `y = c ± 0.22 W`, warm white front face, `D` rim.
  6. **Minimums:** beam ≥ 4v tall spanning ≥ 0.88 W; hoop ≥ 6v above beam; ~120-200 tris.
  7. **Palette:** beam/wings `D` or `S`; lamps warm white; hooks Red; skid `S`.
- **Car variants (sedan / hatch / coupe / muscle / exotic):** **nudge bar + lamp pod**, never full-width:
  - Two 1×1 `D` uprights at `y = c ± 0.22 W` from `nz` to `nz + round(0.25 fascia_h)` (4-6v), joined by a
    1×1 top bar; central 1×1 cross tube 2v lower; two lamps 2×2×1 warm face at `y = c ± 0.12 W` (or 2 smaller
    1×1 lamps on low exotics).
  - Optional 2 bumper overriders: `D` 2×2×3 vertical pads at `y = c ± 0.40 W`, `z = nz .. nz+4`.
  - Muscle variant: chrome/silver accent `S` tubes with 2 round lamps (classic push-bar look).
  - Exotic: low single tube bar only (`y` span 0.40 W, 1v tube, 2v forward, no lamps) — "touring bar".
  - Minimums: tube 1×1, uprights ≥ 4v tall, total ≈ 40-80 tris; nothing above `lamp_top - 1`.
- **Attachment:** beam embeds 1v into bumper face along the arc; posts touch beam and cross bar; skid starts
  under beam; keep entire assembly ahead of `wf + r + 1`.

### Style 5 — **GT Fascia** ("Vented mask")

- **Exemplars:** `real_adro_g80_m3_bumper.jpg`, `real_adro_g87_m2_bumper.jpg`, `real_porsche_991_valance.webp`,
  `asset_sketchfab_bumpers_1.jpg`, `asset_sketchfab_240sx_3.jpg`, `game_nfsug1_frontbumper_ace_skyline.webp`,
  `game_nfsu2_fb_sweeper.webp` (good), contrasted with bad `game_nfsu2_fb_slingblade.webp`.
- **Construction (cars):**
  1. **Mask panel:** a 1v-proud `D` plate on the fascia face following the plan arc, trapezoid in front view:
     bottom edge width ±0.26 W at `z = nz+1`, top edge ±0.19 W at `z = nz + round(0.38 fascia_h)` capped at
     6v tall; protrudes 1v forward of probe `x` (2v if nose is blunt `nw/hw > 0.75`).
  2. **Slats:** 2 horizontal `D`-darker/body-free bars 1v tall left as gaps — i.e. build as 3 stacked openings
     (dark plates) separated by 1v body-colour/`S` bars, or simpler: mask plate + 2 raised 1v bars in `C`/body.
  3. **Brake ducts:** two 2×2 dark squares (2v proud, `D`) at `y = c ± 0.62 hw`, centre at
     `z = nz + round(0.18 fascia_h)`; optional 1v warm-white fog voxel inside lower outer corner.
  4. **Chin:** body-colour or `C` lip foot 2v deep along bottom edge (like Style 1) wrapping to 0.90 hw, plus
     2 corner vertical fins 1v thick × 2v wide × 3v tall at `y = ±0.88 hw`.
  5. **Accent:** 1v accent line (Red/White or Carbon) along mask top edge; optional.
- **Minimums:** mask ≥ 0.44 W wide × 3v tall, 1v proud, two slats/3 openings; ducts 2×2v; ≈ 70-120 tris.
- **Palette:** mask `D`, slats `C` or body, ducts `D`, chin `C`/body, accent optional.
- **Variants:**
  - *sedan / hatch / coupe / tuner / sport:* recipe above (mask 4-6v tall).
  - *muscle:* **twin-mouth mask**: two dark rectangles 3v wide × 3v tall separated by a 1v body/`S` centre bar,
    plus a slim body-colour chin (no fins).
  - *exotic:* **GT race nose**: centre `C` bridge 2v wide with two large side intakes 3v wide × 3v tall angled
    trapezoids, plus `C` chin foot 3v deep in centre; lowest prominence at corners.
  - *truck / SUV:* **street-truck grille band**: straight `D` band 4v tall × 0.56 W wide with 2 horizontal
    `S` bars across the grille zone (`z = nz + round(0.45 fascia_h)` to `+ 0.65 fascia_h`, below `hz - 3`) plus
    `D` lower valance 3v tall × 0.84 W (no deep ducts, no fins). If `nz/H ≥ 0.20` keep the band above the
    bumper top so it reads as a black grille insert, not a low mouth.
- **Attachment:** mask plate overlaps fascia by 1v everywhere along the arc; ducts embed 1v; chin overlaps
  bottom edge; all mask/duct z ≤ `lamp_top - 1` outside `|y-c| ≤ 0.35 W`.

### Style distinctness at a glance (guaranteed by geometry, not colour)

| # | Style | Silhouette change | Dominant colour block | Min tris |
|---|---|---|---|---|
| 1 | Street Lip | +1-2v forward at bottom, corner fangs +1v | dark band 2-3v tall × 0.9 W | 40 |
| 2 | GT Splitter | +2-4v forward blade, 3-4v corner winglets, 2 rods | flat dark plate under nose + vertical rods | 60 |
| 3 | Corner Canards | lateral blades 3-4v out at corners, tip 3v tall, stepped in z | 4 dark fins at corners + thin lip | 70 |
| 4 | Rally / Bull Bar | centre hoop +4-10v tall, truck beam 4v tall full-width, lamps | dark/gunmetal vertical hoop + warm lamps | 40 (car) / 120 (truck) |
| 5 | GT Fascia | face-only +1v, big trapezoid/twin mouth + ducts, corner fins | large dark mask (0.44-0.55 W × 0.38 fascia) | 70 |

---

## 7. Fitting algorithm requirements

### 7.1 Extra per-car measurements (extend `tools/car_fit.py` → `fit.json`, and `CarFit` in `Parts.cs`)

Current `fit.json`: 359 KB, 29 fields × 1,262 cars, budget 2 MB (`car_fit.py:23,187`). Proposed additions cost
~300 B/car (≈ +65 numbers) → ~740 KB total, still well under budget. Store compact rounded floats.

| Proposed field | Definition (from voxel cells) | Why / style use |
|---|---|---|
| `bx[0..7]`, `bw[0..7]`, `bl[0..7]` | 8 stations across the nose zone: `x = x1 - k*round(0.035 L)` for k=0..7; at each station `bw` = max half-width of cells in the bumper band `z ∈ [nz, nz+max(4,0.12H)]`; `bl` = lowest z in outer band (`|y-yc| ≥ 0.6 bw`); skip empty stations (repeat previous). | Plan-view contour for every loft station (replaces the slab); detects nose taper (wedge supercars) vs blunt truck noses. |
| `bz[0..3]` | 4 centreline-front columns: top z of the nose face at `x1 - k*round(0.02 L)` (k=0..3) in centre band `|y-c| ≤ 0.3 W`; plus `lamp_top` = max z of outer band `|y-c| ≥ 0.65 hw` within last `round(0.06 L)` columns. | Limits for mask height, canard mounting, keeping hoop below `hz-3`, never covering headlights (`z ≤ lamp_top - 1`). |
| `arch0`, `arch1` | Front wheel-arch opening x-range probed from cells: columns where outer band has cells below `r*0.9` or where width bulges; fallback `wf ± (r+2)`. | Corner wrap termination (`x ≥ arch1 - 1`), skid-plate length. |
| `track` | Outer y of front tyre band at `x=wf` (`max |y-yc|` for `z ∈ [1, 2r]`). | Winglet/bull-bar wrap target `min(0.94 hw, track*1.02)`. |
| `body` | Body-style class enum: `sedan`, `hatch`, `coupe`, `muscle`, `exotic`, `pickup`, `suv`, `van`, `roadster`. Derived in fitter from: roof end x vs tail (`dx`, `top[]`), deck height `dz` vs H, hood length `x1-hx`, `H/L`, open-top detection (centreline holes), catalog category as tiebreaker, `skirts`/bed detection (tail top low + cab step) for pickup. | Selects per-style body variant (valance vs lip, skid vs splitter, lamp pods vs canards, etc.). |
| `fl` | Fascia style hints: `grille_step` = x where centreline top rises > 4v above `hz` back from `x1` (windscreen/hood base); `nose_blunt` = `nw/hw` (already computable); `low_nose` = `nz < 3`. | Compact booleans/floats so C# needs no mesh access (it has only `fit.json`). |

C# `CarFit` additions: `double[] Bx, Bw, Bl, Bz; double LampTop, Arch0, Arch1, Track, Hw...; string Body;`
plus helpers `HalfAt(x)`, `BotAt(x)`, `WrapLimit` = `clamp(x1 - wf - r - 2, 0, 0.10 L)` (can live in C# from
existing fields), `LampLimit = LampTop - 1`.

### 7.2 Builder / geometry requirements in C#

- Add `Builder.Loft(stations, closeEnds)` (or `Prism` + `Wedge`) producing flat-shaded quads with correct
  outward normals and **per-segment shadow boxes** (fixes the giant AABB shadow bug in `Ramp` for front parts);
  reuse existing vertex layout (13 floats) so the projector/atlas stays untouched.
- Allow per-part colour override (`Builder.Rgb`) so `Front` can paint `Dark`/Carbon/steel/lamp colours without
  the old `color` parameter; keep `Loadout` colour for accents.
- Cache symmetry: generate one side with `Pair` using station tables mirrored about `yc` (exact mirror to 0.01v).
- Triangle/vertex budget: front part ≤ ~200 tris, ≤ ~2 KB vertices per composite; pad 10 is ample (max x
  protrusion 4v + 1 flange).

### 7.3 Validation rules for all 1,249 non-bike cars × 5 styles (add to `car_fit.py --check` + a C# test/CLI)

1. **Fit data sanity:** `bw[0] > 0`, `bw[k] ≥ 0.35 hw`, sum of positive jumps `< 0.45 hw`, `bl[k] ≥ 0`,
   `lamp_top ≥ nz`, `arch1 > arch0 ≥ wf - r`, body class in enum; `fit.json ≤ 2 MB`.
2. **Part bounds:** every vertex inside `x ∈ [x0-1, x1+4]`, `|y-yc| ≤ hw + 1`, `z ∈ [1, hz - 1]`; no cell
   below z=1; composite pad respected (`x1 + 4 + Pad < 255`, true for all since max x1=231? verify: x1 max 231,
   `231+4+10=245 < 255`).
3. **No floating:** for every part, ≥ 2 distinct stations or ≥ 30% of its plan length must be within 1.0v of a
   body voxel (probe against the voxel cell set, 26-neighbourhood); front face of lip/splitter/flange must
   overlap body shell by ≥ 1v embedding.
4. **No wheel/arch intersection:** for every part vertex at `|y-yc| > sw + 1` require `x ≥ wf + r + 2` OR
   `sqrt((x-wf)²+(z-r)²) ≥ r + 2`; outer winglets/wrap must end before `arch1 - 1`; skid plates must end at
   `x ≥ wf + r + 1`.
5. **Lamp/glass/grille protection:** no part vertex above `lamp_top - 1` at `|y-yc| ≥ 0.5 hw`; centre-only
   elements (bull-bar hoop, mask, ducts) limited to `|y-yc| ≤ 0.35 W` and `z ≤ hz - 3`; nothing above `hz`.
6. **Ground clearance:** every part's min z ≥ `max(1, nz - 2)` (no plough below bumper); world-scale wheels not
   hidden: splitter/blade min z ≥ 1v.
7. **Style distinctness:** for each car, pairwise symmetric-difference volume of the 5 front-part voxel sets ≥ 12
   cells each pair (or bounding-box differences ≥ 2v in ≥ 2 axes); all 5 styles have distinct dominant colour
   ratio (dark fraction ≥ 0.7) and distinct tri counts.
8. **Readability check (automatic):** each style alters the front silhouette by ≥ 2v in x or z or ≥ 3v lateral
   extent; dark-pixel fraction at the nose ≥ 0.35 for styles 1-5; triangle count 25-220.
9. **Geometry health:** no zero-area triangles, no NaN, consistent winding (normal·(face-centroid − part
   centroid) outward or explicit), deterministic output (same fit → same vertices), part vertices ≤ byte-cell
   coordinate range after Pad.
10. **Regression matrix:** build all 12,487 (1,249×5 + stock reference) composites; assert rules 1-9 and emit
    stratified contact sheets (category × body class × length decile, ~24 cars/sheet) for human review; pay
    special attention to the 100 cars with `ov < 2r`, 47 with `ov < 1.5r`, 208 with `nz < 5`, 35 trucks
    (including SUV-bodied pickups like Escalade/FX45/H2/Hummer where `nz` is 11-23 and `H` up to 80).

---

## 8. Prioritized fixes for the parent

### Top 10 (in implementation order)

1. **Extend `StyleTier` in `Parts.cs:61` to 6 entries** before adding 2 more front styles (style index 5 would
   otherwise crash `Price()`); update `StyleNames[0]` and `[1]` to the five names above.
2. **Replace the single `Ramp` in `CarKit.Front` with a plan-contour loft** driven by `bw/bl` stations (§7.1);
   this alone kills the square-ended body-colour tongue for every style.
3. **Make front parts dark by default** (Dark 0x1c1d22 / Carbon 0x262830, steel 0x3a3d44 for trucks; accents
   White/Red, warm lamps) — biggest readability win at 33 px world scale; never body paint except thin accents.
4. **Add per-segment shadow boxes** in `Builder.Ramp`/new `Loft` so shadow cells match the visible part
   (currently a full AABB block from `CarKit.cs:152`).
5. **Clamp every style below `lamp_top - 1` and above `max(1, nz-2)`**, and add wrap limits from `ov - r - 2` /
   `arch1` so corner pieces never touch tyres on the 100 short-overhang cars.
6. **Add body-class variants** (`body` field): trucks/SUVs get valance (Style 1), skid/street-truck blade
   (Style 2), corner lamp pods (Style 3), full black bull bar with hoop + skid + lamps + hooks (Style 4),
   street-truck grille band (Style 5); cars get car versions (nudge bar, not full bull bar). Keep the pickup
   identity in Style 4 so trucks are never forced into tuner lips.
7. **Implement Style 1 (Street Lip) + Style 2 (GT Splitter) first** with rods, corner winglets/fangs and
   contour following (two highest-value styles; exemplars #1, #2, #12, #17 above); verify visually on the 8
   scout cars before moving on.
8. **Implement Style 3 (Corner Canards as horizontal stacked blades)** and **Style 5 (GT Fascia mask)**;
   delete the vertical box canards and the body-colour double-decker plank.
9. **Implement Style 4 (Rally / Bull Bar)** with 2×2 tubes, centre hoop at `|y-c| ≤ 0.28 W`, crossbar, skid
   plate, 2 red hooks, 2 warm lamps; car variant = nudge bar + lamps.
10. **Extend `tools/car_fit.py` with contour/arch/body fields and the §7.3 validation suite**, run over all
    1,249 cars, then review the stratified contact sheets; fix outliers (wedge exotics `nw/hw < 0.5`, low noses
    `nz < 3`, very tall trucks `H > 70`).

### Do NOT do

- Do not cut holes in or boolean-subtract the body mesh (non-manifold triangle soup); overlay 1v-proud masks.
- Do not apply a new style to only some body classes: every non-bike car must expose all 5 styles.
- Do not use body paint for the whole front part (only ≤ 20% accent area).
- Do not extrude from `x1` uniformly across y, and do not anchor to `nose_half` alone (`nw` is 0.61 hw median).
- Do not let a front part rise above the outer headlight band or exceed `hz - 3` in the centre; never cover glass.
- Do not give low exotics a tall hoop or upright bull bar scaled for trucks; do not give 4×4 trucks a low tuner
  lip (use valance/skid/bull bar).
- Do not add front parts that protrude more than 4v beyond `x1` or hang below `nz - 2`.
- Do not author per-car bespoke parts or hard-code car IDs in `CarKit`; everything must come from `fit.json`.

---

## 9. Sources, access date, unverified items

- **Access date:** all web retrieval and image downloads performed **2026-12-19**.
- **Search capabilities used:** Firecrawl (`firecrawl_search` web, images, developer-style queries), Keenable
  (`search_web_pages`, `fetch_page_content`), TinyFish (`search`), built-in `websearch` (Midnight Club 3) and
  `webfetch` (NFS Modder's Corner tutorial), GitHub (`gh api` — rate-limited on this host — then raw
  `raw.githubusercontent.com` / `codeload`-independent fetches and GitHub HTML listings for repo trees).
- **Primary URLs used in evidence:** see evidence table §2 and manifest; key web pages:
  NFS wiki UG2 Front Bumpers https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Body_Shop/Front_Bumpers ;
  NFS wiki UG1 Front Bumper https://nfs.fandom.com/wiki/Need_for_Speed:_Underground/Customisation/Visual/Body/Front_Bumper ;
  NFS Modder's Corner https://nfsmodderscorner.blogspot.com/2025/07/how-to-make-add-on-parts-for-cars.html ;
  GTPlanet FH5 aero parts https://gtplanet.net/forum/threads/base-trim-vehicle-aero-parts-in-forza-horizon-5.404410 ;
  IGN GTA V customization https://ign.com/wikis/gta-5/Customizing_Your_Ride ;
  Midnight Club wiki https://midnightclub.fandom.com/wiki/Vehicle_Modification ;
  GTA Forums Sultan RS mod list https://gtaforums.com/topic/840201-absolutely-all-mods-info-for-sultan-rs-banshee-900r-breakdown ;
  CarX update https://racinggames.gg/article/carx-drift-racing-online-update-2-12-0-mondello-park-new-cars-more ;
  Modular Racing Cars pack https://ithappystudios.com/props/modular-racing-cars .
- **Unverified / estimates:** exact photo-derived millimetre dimensions (lip/splitter/hoop) are engineering
  estimates matched to our voxel scale and the fit.json distributions, not calipers from products; in-game
  menu screenshots for CarX (kit menu), Most Wanted and Rocket League were not obtained (only on-track CarX
  frames and secondary reporting); Forza trim-aero details come from the GTPlanet text thread, not all from
  images; `game_moddb_nfsu2_remix.jpg`, `game_nfsmods_300zx.png`, `game_mc3_gamespot_custom.webp` show rear or
  distant gameplay views; repo licences: cargen GPL-3.0, oth-car-toolkit MIT, NFSU2-Savegame-Editor MIT,
  3DRacers CC BY-SA 4.0, NFSU2Unlimiter licence not fetched/checked. No game code, tracked files, builds or
  tests were modified.
