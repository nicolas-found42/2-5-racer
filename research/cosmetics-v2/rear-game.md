# Rear bumper — video-game + 3D-asset angle (cosmetics v2 research)

Agent: `rear-game` · Date: 2026-12-19 · Scope: rear bumper / valance / diffuser / fins / plate cut-outs / pickup & off-road rear bars.
Corpus: `research/cosmetics-v2/images/rear-game/` (75 validated images + `manifest.json` + 7 contact sheets, all viewed).
Note: `tools/car_fit.py` and `fit.json` were being updated by the parent while this research ran (mtime 04:38–04:39). Stats below are from the new fit (with `rg`, `tg`, `body`, `roof`) unless marked legacy.

---

## 1. Scout diagnosis — what is wrong with the current rear generator

Current code: `csharp/src/Racer.Game/Render/CarKit.cs` lines 204–220 (`Rear`), slot names in `csharp/src/Racer.Core/Parts.cs:54` (`Stock`, `Valance`, `Diffuser`, `Bar bumper`), fit inputs `tz`/`tw` from `tools/car_fit.py`.

Observed on `research/cosmetics-v2/scout/scout-slot2.png` (and 2× zoomed crops of rows 3–4, 6–7) plus code reading:

1. **One full-width slab, proud of the tail (style 1 & 2).** `b.Ramp(x0 - 5, x0 + 3, c - w, c + w, zb, zb + 1.5, zb + 5.5)` is a single box hanging 5 voxels (≈14 cm) straight back off the tail, spanning the full `tw + 1` width. On rounded tails (49 coupe, GT40, grey sedan) the corners float in space; on flat tails it is a plank glued to the tail. Median rear overhang is only ~33 voxels (2.84 r), so a 5-voxel slab is 15% of the overhang.
2. **No lateral wrap and square corners.** Real/game rear bumpers and diffusers follow the tail's plan contour: `rg` shows the outer station (0.84 hw) already sits **~6 voxels forward** of the centre (0.18 hw median; p10–p90 0.06–0.32 hw) at `tz + 15`, and ~7 voxels at `tz`. The current box ignores `rg` entirely, so its ends either stick out past the quarter panel or bury into it.
3. **Style 2 "Diffuser" is two/four dark vertical boxes, not a diffuser.** Lines 214–219 draw dark boxes `x0 - 6 .. x0 + 3`, `zb + 1 .. zb + 0.2h + 2` at ±0.28 w and ±0.62 w. They protrude 1 voxel *further* than the valance above them, hang like tabs, have no under-tray/ramp, no vertical strakes under a rising floor, and don't clear the ground (bottom is `zb + 1`, the valance floor is `zb`). In the scout sheet they read as two little dark blocks at the tail edge.
4. **Style 3 "Bar bumper" is a park bench.** Lines 207–212: a full-width bar `x0 - 4 .. x0 + 2`, `zb + 3 .. zb + 8` plus two end posts `zb .. zb + 10`. It reads as a rebar frame hovering across the tail-light/plate band, covers the tailgate on pickups, and is wrong for every body type (no brackets, no rubber strip, no step, no overriders; the end posts stick 4 voxels back at the corners where the body has already wrapped forward).
5. **Only two scalars drive it (`tz`, `tw`) and one colour.** No top/bottom contour, no plate recess, no exhaust cut-outs, no body-style branch (trunk vs hatch vs pickup are all identical), only `Dark = 0x1c1d22` as a second tone. Carbon in the palette (`0x262830`) is nearly the same value as `Dark` (Δ≈10/255), so "carbon" would not read at world scale anyway.
6. **Wrong scale of colour blocking for the world view.** At 0.208 px/voxel a 158-voxel car is 33 px long; the visible rear face is only ~6 px tall. The current 5-voxel ramp is ~1 px of shape and the single-colour slab gives no horizontal banding; in-game identity has to come from a ≥5-voxel two-tone band (body-colour upper / dark lower) and chunky cut-outs, not 1-voxel detail.

**What games actually do (viewed corpus):** NFSU2/NFSU1/MC3 rear bumpers are *flush replacement covers with the stock silhouette*; differentiation is almost entirely in the **lower 25–45% band**: black mesh cut-outs, vertical fin grilles, slots, and exhaust cut-outs, with the plate staying at a fixed, car-defined height (bumper on NFSU2, trunk lid on MC3). None of them bolt a wider/taller box across the tail.

---

## 2. Evidence table (best references from the viewed corpus)

| # | Ref (file in `images/rear-game/`) | Kind | What it shows (viewed) | Geometry lesson for us |
|---|---|---|---|---|
| 1 | `game_nfsu2_rb_ace.png` — [NFSU2 Rear Bumpers wiki](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Body_Shop/Rear_Bumpers) | game | Yellow Skyline rear, body-colour smooth cover, one horizontal crease, small black lower-left slot, plate recessed centre | Flush cover; single dark slot = enough for base style; plate is part of the cover |
| 2 | `game_nfsu2_rb_blast.png` | game | Body-colour cover with a dark lower band cut into three mesh openings + left exhaust cut-out | Lower band = 25–30% of face height, dark, with ≥3 openings |
| 3 | `game_nfsu2_rb_orion.png` | game | Black **vertical-fin** grille (6 bars) in the lower centre, mesh corner inserts, left exhaust cut-out | Fin grille reads instantly at low res; dark insert inside body-colour surround |
| 4 | `game_nfsu2_rb_sweeper.png` | game | Widest honeycomb mouth in the centre + two small corner ducts, left exhaust | Big centred opening = most aggressive NA-tuner look |
| 5 | `game_nfsu2_rb_vortex.png` | game | Full-width lower honeycomb centre + mesh corner vents | Mesh + corner vents as a two-level pattern |
| 6 | `game_nfsu2_rb_veribrace.png` | game | Centre-exit exhaust with **two body-colour vertical strakes** flanking the centre notch | Strakes can be paint-coloured; centre exit splits the fins |
| 7 | `game_nfsu2_rb_renegade.png` | game | Full-width lower slot + vertical corner slots | "Valance with slot" minimal OEM+ |
| 8 | `game_nfsu2_rb_valhalla.png` | game | Silver Skyline, twin corner exhaust cut-outs + corner vents, small left slot | Twin corner cut-outs at ±0.6–0.7 w |
| 9 | `game_nfsu2_rb_raptor.png` | game | Hexagonal black centre + two black side rectangles | Geometric (hex) mask shape, not round |
| 10 | `game_nfsu2_badkits.jpg` — [r/needforspeed](https://www.reddit.com/r/needforspeed/comments/1szt1yp/what_are_the_worst_body_kits_in_the_need_for/) | game | NFSU2 Body Shop «Wide Body Kits / Apocalypse» menu, car on a garage turntable | Staging: name + turntable + price; kits read as whole bumpers |
| 11 | `game_nfsu1_rb_flash.png` — [NFSU1 Rear Bumper wiki](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground/Customisation/Visual/Body/Rear_Bumper) | game | Silver Skyline rear 3/4: large centre-lower trapezoid mesh + single exhaust cut-out | 3/4 rear view is the garage-camera reference; mesh insert flush |
| 12 | `game_nfsu1_rb_typev.png` / `game_nfsu1_rb_blast.png` | game | Twin corner exhaust cut-outs, black lower strip, body-colour above | Exhaust cut-outs read as two dark notches at the bottom corners |
| 13 | `game_mc3_rearbumper_02.png` — [Midnight Club 3 Body Upgrades wiki](https://midnightclub.fandom.com/wiki/Body_Shop/Body_Upgrades_(Tuners)) | game | Blue Skyline rear straight-on: big black centre mesh + **quad** exhaust tips | Quad tips grouped in two pairs under the mesh |
| 14 | `game_mc3_rearbumper_05.png` | game | Wide black lower mesh with plate in centre, twin exhausts, thin lower lip | Plate sits *inside* the dark mesh band |
| 15 | `game_mc3_rearbumper_07.png` | game | Flared lower corners, black diffuser area with fins, wing above | Deep lower valance + corner spats |
| 16 | `game_mc3_rearbumper_10.png` | game | Black centre insert + twin exhaust cut-outs; plate on **trunk lid** | Plate height is a per-car constant, not per-style |
| 17 | `game_mc3_rearbumper_09.png` | game | Ultra-clean smooth body-colour cover, single exhaust cut-out | Baseline flush silhouette; no proud bar |
| 18 | `game_forza_steam.png` / `game_forza_maxton.jpg` — [Steam news](https://store.steampowered.com/news/app/1551360/view/4282447070494414543) | game | Forza Horizon 5 white GR86 rear 3/4 in workshop: ducktail + black twin-exhaust diffuser with subtle vertical strakes | Modern OEM+ look: body-colour upper, satin-black lower, 2 small strakes per side |
| 19 | `game_carx_update.jpg` — [YouTube](https://www.youtube.com/watch?v=YwTNKqjfeP8) | game | CarX Drift Racing: two cars rear/3/4 in city, black lower bumpers with cut-outs, bright body colours | Bright paint + black lower band = high thumbnail contrast |
| 20 | `real_c8z06_diffuser.jpg` / `real_c8_bayoptiks_diffuser.jpg` — [Extreme Online](https://extremeonlinestore.com/products/23-up-corvette-c8-z06-rear-bumper-finned-diffuser-1) | real | Yellow C8 Z06: carbon diffuser with 4 vertical strakes flanking quad centre exhausts; close-up shows strakes as deep blades under the bumper edge | Carbon tray + 4 strakes + centre quad; fins never protrude past bumper face |
| 21 | `real_camry_trd_diffuser.jpg` — [eBay](https://www.ebay.com/itm/375284346694) | real | Product shot: black tray with **6 short vertical fins** on a low lip | Fins are short (≈⅓ of tray depth), evenly spaced |
| 22 | `real_supra_ag_diffuser.jpg` — [eBay](https://www.ebay.com/itm/225703206573) | real | Gloss-black finned diffuser (4 fins) with separate side spats + on-car photo | 4 fins + 2 corner spats = classic tuner kit |
| 23 | `real_e90_diffuser.jpg` — [Amazon](https://www.amazon.com/MCARCAR-KIT-Diffuser-2009-2012-Factory/dp/B091Y5R7WQ) | real | Matte-black diffuser with 4 fins and a **single-side** twin exhaust notch | Asymmetric cut-out when exhaust is one-sided |
| 24 | `real_gr_corolla_fin.jpg` — [IND](https://ind-distribution.com/products/adro-toyota-gr-corolla-carbon-rear-diffuser) | real | Close-up: tall curved carbon **side fin** under a body-colour bumper corner | Corner fin / spat gives the "track" identity |
| 25 | `real_tiguan_diffuser.jpg` — [Amazon](https://www.amazon.com/VW-Tiguan-MK3-Rline-2024-2025/dp/B0G5QNS2CQ) | real | Olive SUV: gloss-black lower insert with 4 fins + chrome strip above | SUV variant = taller black lower band, chrome accent line |
| 26 | `real_larte_bmw_x6_diffuser.png` — [LARTE](https://larte-design.com/tuning-kits/bmw/x6/larte-performance-x6/rear-bumper-diffuser-bmw-x6-g06/) | real | SUV studio render: body-colour upper, gloss-black lower, twin strakes, quad exhaust bezels | Two-tone banding works for SUV/exotic |
| 27 | `real_miata_nd_diffuser.jpg` / `real_universal_4fin.jpg` / `real_universal_shark_diffuser.jpg` | real | Product shots: 4-fin lip with brackets; 4 stick-on angled fins; carbon-look shark-fin lip | Fins are separate blades (thickness ≈ 3–5 mm real, so 1 voxel min in game) |
| 28 | `real_hooke_chevy_steel_bumper.jpg` — [Hooke Road](https://www.hookeroad.com/products/heavy-duty-steel-rear-bumper-for-chevy-c-k-1500-2500-fleetside-1988-1998-hooke-road-b9084) | real | Black steel step bumper: diamond-plate step pads, hitch receiver, plate mount; "built-in side steps for quick bed access" | Pickup variant: flat-topped steel bar, step pads on top corners, hitch box in centre |
| 29 | `real_turn_jeep_jk_bumper.jpg` / `real_hooke_jeep_jk_bumper.jpg` / `real_ebay_jeep_jl_bumper.jpg` — [Turn Offroad](https://turnoffroad.com/products/jeep-jk-rear-bumper-with-led-pod-lights-hitch-receiver-2007-2018-1) | real | Compact angular steel bars: LED pod holes, D-ring shackle tabs, hitch receiver, **ends before the tyres**, spare-wheel clearance notch on JK | Off-road bar = compact, chunky (≈2–3 voxels tall section), ends at body width, never wraps past the arches |
| 30 | `real_nilight_hitch_step.jpg` / `real_hitch_step.jpg` / `real_garvee_step_bumper.jpg` | real | Tubular/plate hitch steps plugging into a 2" receiver; black powder coat | Pickup add-on: 2–3 voxel-wide step bar sticking out from the centre of the bar |

Additional corpus items not individually tabled: 12 more NFSU2 covers, 10 more NFSU1 covers, 14 more MC3 covers, NFSMW M3 GTR real recreation, Rocket League screenshots, 2 more Jeep bumpers, Yofer Camry diffuser with red reflector, DMC Maserati, LB Maserati, universal 4-fin.

---

## 3. Corpus summary

- **75 valid distinct images** in `research/cosmetics-v2/images/rear-game/` (all ≥400 px long side, validated with PIL, distinct SHA-1, recorded in `manifest.json` with filename, original URL, source page, title, kind, query, width, height, format, bytes, sha1).
  - **52 game/3D references** (NFSU 1: 12 rear-bumper covers; NFSU 2: 17 rear-bumper covers + Body Shop menu; Midnight Club 3: 15 tuner rear-bumper covers; Forza Horizon 5: 2; CarX: 1; NFSMW M3 GTR real recreation + NFSMods thumbnail; Rocket League: 2).
  - **23 real-world** (diffusers/fins: 15; pickup/off-road steel bumpers, steps: 8).
- Contact sheets (all viewed with the `read` tool):
  - `contact-game-1.png` … `contact-game-5.png` (4×3 tiles, 340 px, label + kind + dimensions)
  - `contact-real-1.png`, `contact-real-2.png`
- Limitations:
  - Fandom images are 720×375 (NFSU2, slight JPEG/WEBP softness) or 1920×1080 (NFSU1) and 1734×974 (MC3); they are straight rear or rear-3/4 only.
  - No GT7 / GTA / Unity / Unreal Asset Store images landed in the corpus; TinyFish found Sketchfab rear-section scans and Cults3D 3D-print diffuser kits (read via TinyFish fetch), and Firecrawl developer search found Unity/three.js parametric generators (Section 5) — these are cited as sources, not as downloaded pictures.
  - TCRF's NFSMW RX-8 image returned 403 and was dropped. The "Forza Maxton" image also exists as `real_maxton_forza_kit.jpg` candidate (duplicate, deduped to `game_forza_maxton.jpg`).
  - Product shots (eBay/Amazon) are advertising composites, not installed on cars, so proportions are qualitative (fin counts, two-tone banding) — I did not measure exact fin heights from these photos. All ratio numbers in Section 6 come from fit statistics or repo source code, not from eyeballing ads.

---

## 4. What rear parts actually look like (video-game + 3D-asset findings)

### 4.1 Shape and staging rules seen across games
- **Silhouette stays flush.** NFSU1/NFSU2/MC3 rear bumpers keep the stock plan silhouette and vertical height; they change the **lower face**: a black mesh/grille cut-out, vertical fin grille, slots, and exhaust cut-outs. The outer shell stays body-colour. In Forza/CarX shots, aftermarket rear ends are likewise body-colour upper + satin-black lower diffuser.
- **Lower dark band is the main graphic.** In NFSU2 covers the dark insert occupies roughly the lower 25–40% of the visible rear face and 40–85% of the width (centred, or 3 openings, or corner vents). A vertical-fin grille (Orion) or honeycomb mouth (Sweeper/Vortex) is what changes the character; body-colour + black is the default palette, carbon/gloss black is the "race" upgrade.
- **Exhaust cut-outs define the bottom rhythm.** Single left cut-out (base tunes), twin corner cut-outs at ±0.55–0.7 w, quad grouped pairs (MC3 02, C8 Z06), or centre exit flanked by two strakes (NFSU2 Veribrace). Cut-outs are dark recesses, not chrome tubes (tips are a separate/exhaust slot).
- **Fins are strakes under a tray, not tabs above it.** Real diffusers (C8, Supra, Camry TRD, E90, Tiguan, GR Corolla) have 4–7 short vertical blades hanging **below** the bumper's lower edge on a shallow tray, 30–60 mm tall real-world, tucked inside the bumper's width and never forward of the bumper face. Game covers simplify them to 4–6 bars in a dark inset (NFSU2 Orion; MC3 07; Forza GR86 shows 2–3 per side).
- **Plate position is per car, not per kit.** NFSU2 keeps the plate on the bumper centre (often inside a body-colour recess); MC3 keeps it on the boot lid. Our generator can keep a shallow dark plate recess (0.52×0.11 m = 18×4 voxels real, so ≈0.55 tw wide × 2–3 voxels tall) centred in the upper cover, but it must not be the only feature of a style (only ~4×1 px at world scale).
- **Body-type differences are obvious in the corpus**: pickups (Hooke Chevy / Jeep, plus BadChopShop's procedural box-truck code) use chunky black steel bars with flat top steps, hitch receiver, D-ring tabs, LED pods and high clearance, ending before the rear tyres; cars use flush composite covers; SUVs (Tiguan, X6) use a taller black lower insert with chrome/body accent.
- **Colour blocking**: body paint upper 60–75% of the cover, near-black lower 25–40%, with carbon/gloss separating from rubber-dark only when there is a value gap. Bright saturated paint + black lower band is the thumbnail formula (CarX).

### 4.2 Cheap / ricey mistakes to avoid (from corpus + current generator)
- Full-width slabs proud of the body (current CarKit) instead of inserts recessed into/flush with the tail.
- Fins that stick out further than the valance, hang detached, or are only 2–4 big blocks (current style 2); real/game fins are numerous (4–7), short and sit in a dark tray.
- Vertical end-posts / park-bench bars across the tail-light band (current style 3); real bars either sit low (steel step bumper, underrun bar) or are a single chrome blade with overriders on classics only.
- Square ends on a rounded tail; ignoring `rg` makes corners float.
- Chrome/huge wings and body-colour fins with no contrast (unreadable at 33 px).
- >§6-voxel protrusions: median rear overhang is ~33 voxels; at 12–14% overhang a bumper starts to look like a trailer.

---

## 5. Awesome lists + GitHub repositories traversed (checked facts only)

GitHub API rate-limited repository *search* after 10 queries; repo metadata/trees were fetched via `api.github.com/repos/...` and raw README/source via `raw.githubusercontent.com`. Licences below are as reported by GitHub API on 2026-12-19 ("none declared" = no licence file detected; do not copy code from those without checking).

### Awesome lists traversed (3+; read READMEs via raw.githubusercontent)
| List | URL | What I read | Relevant entries / lesson |
|---|---|---|---|
| awesome-automotive | https://github.com/Marcin214/awesome-automotive | README (438 lines, 252 links)); grep for models/CFD/mesh | Mostly vehicle dynamics/engineering tools; led to `vevalabs/openx-assets` via search results. Not a styling source. |
| awesome-blender | https://github.com/agmmnn/awesome-blender | README (129 KB); grep car/procedural/geometry nodes | Lists `Rigacar` (vehicle rig), procedural add-ons (Sverchok, Geometry Nodes packs, KIT OPS kitbashing, Tissue) — supports building parts as procedural meshes/kitbash rather than hand models. |
| awesome-3D-generation | https://github.com/justimyhxu/awesome-3D-generation | README; grep car/procedural/mesh | General text/image-to-3D paper list (DreamFusion/Magic3D etc.); nothing specific to bumpers — confirms a gap; procedural parametric generation (Car-Gen) is the better fit for flat-shaded voxel cars. |
| awesome-procedural-generation | https://github.com/ishaan95/awesome-procedural-generation | README | Curated tutorials on procedural mesh generation/curves — background only. |
| awesome-CARLA | https://github.com/Amin-Tgz/awesome-CARLA | README; grep vehicles/assets | CARLA open digital assets (urban layouts, vehicles); 0.10.0 notes "remodeled Town10 + 13 vehicles" — not bumper-specific. |

(Also hit: `jaredthecoder/awesome-vehicle-security`, `knwng/awesome-vehicle-re-identification` — unrelated to cosmetics; `ankijin/awesome_racing_games` is empty/0 stars.)

### Repositories inspected (code/README read, not just linked)
| Repo | URL | Licence (API) | What I read | Concrete reusable idea |
|---|---|---|---|---|
| **YigitSalihEmecen/Car-Gen** | https://github.com/YigitSalihEmecen/Car-Gen | none declared | README, `src/kit.js` (470 lines), `src/params.js` | **Best find.** Asset-free parametric car generator for three.js with `kitF/kitS/kitR` body kits: 6 types `['None','Street','Track','Rugged','Rocket','Chrome']`. Rear part = a closed filleted 2D section `[o (outward), y, r]` swept along the body's plan outline at attach height (rays at `Kr=48` angles + Catmull-Rom spline), mirrored; section's back runs inside the body by ~15 mm "so the part sits in the body with no gap"; ends get rounded caps via a quarter-circle shrink over `ROLL=0.006 m`; a paint "blend" strip rises from the part's top edge over the skin. Dimensions are fractions of kit height `c.H` and outward scale `c.k`: Street rear `0.012k` out at mid, bottom `c.yu+0.022` with black lip `0.012k`; Track rear carbon plate out `0.022k`, 4 carbon fins at lateral `0.0,0.22,0.44,0.64` with section `[-0.16, yu+0.008] → [0.02k, yu+0.048] → [0.02k, yu-0.002] → [-0.16, yu+0.002]` (fins hang ~5% of H below tray); Rugged `0.048k` thick plastic + skid plate `0.036k` + accent tow hooks; Rocket `RK = min(2.1k, 2.4)` oversized with 5 fins at `s=0,0.18,0.36,0.54,0.72`; Chrome `BLADE` section `o=0.032k`, half-height 0.036 m, chamfered, on brackets with chrome overriders (0.062 m × 0.115 m) + rubber face. `exhaust` tips and plates are separate ray-posed parts. Kit bottom is one global ground line `yKit = floorMin − kitDrop`; bumpers shorten near wheel arches (`cxF/cxR` clamp to arch ± 0.04–0.15 m). Parameters: `kitH 0.05–0.25 m`, `kitDrop 0–0.08 m`, `kitOut 0.5–2.0`, `kitBlend 0.01–0.1 m`; tail profile controls `tailR/tailRake/tailCrease/tailTuck/planR/tailBow/tailBox`. |
| **badsadcode/BadChopShop** | https://github.com/badsadcode/BadChopShop | none declared | README, `src/parts/exterior.ts` (491 lines), `src/parts/truck.ts`, `src/body/spec.ts`, `src/styles/index.ts` | Procedural low-poly vehicles (hatchback/sedan/estate/van/truck; three style eras with colour palettes). `buildBumper`: raycasts body along arcs around the nose/tail, wraps **0.2** of half-length around the corner (chrome **0.14**), stops before wheels — "wrap just round the corners and stop: no fins sticking out ahead of the wheels". Bumper depths `BUMPER_DEPTH = { chrome: 0.06, plastic: 0.05, body: 0 }` m; profile reaches 0.04 m into the body; plastic profile `[-0.04,-0.11]..[depth+0.02,-0.11]..[depth,-0.085]..[depth,0.06]..[depth-0.025,0.09]..[-0.04,0.09]` (tall chamfered block, 0.20 m tall); chrome profile 0.11 m tall with rubber strip. Plate = `roundedRect(0.5, 0.11, 0.01)` m, frame 0.03 m larger. Box-truck `truck.ts`: rear underrun bar full width minus 0.2 m, section 0.10 m tall × 0.08 m deep with 0.01 bevel, at `barY = R + 0.08`; two vertical supports at ±0.42 bw; plate 0.52×0.11 m with 0.55×0.14 frame; lamps grouped at tail corners; mudguards over twin tyres. Great real-metre anchors to convert to voxels (×36). |
| **vevalabs/openx-assets** | https://github.com/vevalabs/openx-assets | none in API; README states MPL-2.0, assets partly CC-BY-4.0 | README (fetched via search), via awesome-automotive/search | 24–37 real-world vehicle GLB assets with bounding-box + mass metadata (Audi Q7, Dacia Duster, Mercedes G-Class, GMC Hummer, pickups/box trucks). Useful as optional silhouette validation set; not needed at runtime. |
| **AndyGura/tailslab** | https://github.com/AndyGura/tailslab | Apache-2.0 | README + file tree (1265 files, format skills for NFS 1–9) | NFS resource converter/editor with byte-level format specs. Confirms NFS cars store body kits as replacement stock-geometry variants (whole car meshes + texture/vinyl layers), i.e. the games' "flush cover" look is because bumpers are remeshed variants of the same shell — our procedural cover approach mirrors this. |
| **designusa/widebody-kit-configurator** | https://github.com/designusa/widebody-kit-configurator | NOASSERTION (no standard licence) | README + file tree | three.js studio configurator for widebody kits (garage HDR environment, GLB car + kit); UX reference: studio lighting + turntable for previewing kits, single GLB kit overlaid on car. |
| **antinucleus/nfsu2-tools** | https://github.com/antinucleus/nfsu2-tools | none declared | README, tree (Rust, tracks/menu modules) | NFSU2 track/menu tools; no body-kit geometry, only confirms game structure. Low value. |
| **pedrosoandre/carros** | https://github.com/pedrosoandre/carros | NOASSERTION (README: code MIT, models CC-BY) | README | 530 Sketchfab-sourced .glb cars across categories hatchback/sedan/suv/pickup/wagon/van/coupe/sports/utility with per-model **paint material target** metadata and decimation stats (median −71% bytes after weld→simplify→prune→meshopt) — supports our body-class taxonomy and "one paint target" rule. |
| **Sectah/3D-Procedural-Car-Mesh-Generation** | https://github.com/Sectah/3D-Procedural-Car-Mesh-Generation | none declared | README + tree | Unity procedural car mesh from 3 box base models + extruded profiles; older (2017) but shows same "profiles/extrusions + wheel cut-outs" construction. |
| **MirageYM/3DModels** / **badsadcode/BadChopShop devlog** | https://github.com/MirageYM/3DModels | NOASSERTION | metadata only | Low relevance; skipped deeper read. |

Other developer-search findings (not downloaded/inspected beyond snippets): `holdmysocks/sixng` issue #57 (mod parts mounting data in a FiveM-like vehicle pack — parts keyed by name and mount metadata), `andycana/ai-car-tuning-presets` (prompt taxonomy: widebody fenders, front splitters, rear diffusers, side skirts, wings), `jnibarger01/3D-car-viewer` / `designusa/car-paint-viewer` (showroom staging), Sketchfab "Toyota Yaris (1999–2005) – Rear Section" scan (fetched via TinyFish: a rear-section scan marketed for "custom spoiler or diffuser design"), Cults3D "Tamiya TT-01 rear bumper/diffusor + exhaust set" (3D-print RC part, 68 mm class).

---

## 6. Five concrete style recipes for our game (replace stock-untouched styles 1..5)

### 6.0 Shared construction model (all five styles)

**Coordinate frame.** `x` rear = `x0`; `+y` = lateral from `yc`; `z` up from ground. One voxel = 1/36 m = 27.8 mm. Fit stats for 1,249 non-bike cars (new fit): median L 158, H 47–50, hw 34, wheel r 12, rear overhang 33.5 voxels (2.84 r), `tz` 10, `dz` 38 (`dz − tz` ≈ 28); body classes: **trunk 738, hatch 434, pickup 77**. Trucks: L 178, H 64, hw 38, r 13.3, `tz` 14, `dz` 48, `tw/hw` 0.79.

**Tail surface function** (from new `rg[5 heights × 5 laterals]`, heights `tz + {0, 4, 9, 15, 22}`, lateral fractions `{0, .22, .44, .66, .84}·hw`, value = forward offset from `x0`, centre ≈ 1.0, outer ≈ 8.0 at `tz+15`; outer−centre median 6 voxels = 0.18 hw):
```
tailX(y, z) = x0 + bilinear(rg, z, |y|)      // clamp z to tz..tz+22, |y| to 0..0.84*hw
```
Use `tailX` for **every** vertex's x except end caps, and subtract the penetration (`0.8–1.0` voxel) for attachment. At `|y| > 0.84 hw` extrapolate flat from `tailX(0.84hw, z)`; the bumper's outer edge should be `min(0.84 hw + 0.5, hw + 0.5)` half-width, never `tw + 2` as a box.

**Vertical band anchors** (derived from fit, verified against median stats):
- `zB` (bumper bottom) = `tz`. Fins may drop to `zFin = max(3.0, tz − 2.5)`; valance trays never below `max(2.5, tz − 1.5)`.
- `zT` (top of cover) = `tz + clamp(0.42 * (dz − tz), 5, 12)`. For median car: 10 + 11.8 → **22** (≈ 0.61 m, right at tail-light lower edge; leaves trunk/boot lid above). For pickups: 14 + 12 = 26, just under the bed floor/tailgate bottom. Never exceed `dz − 3`.
- `zI` (top of lower insert/valance band) = `tz + 0.45 * (zT − tz)` to `tz + 0.60 * (zT − tz)` (2.5–6 voxels above `tz`; dark band 30–45% of cover height).
- Minimum style-bearing band height: **≥5 voxels** (1.05 px at world scale) and lateral extent ≥ **0.5 × 2·tw**; colour changes happen on voxel-aligned blocks, not 0.5-voxel strips.
- Wrap limit forward: `xWrapMax = min(x0 + 10, wr − 0.95 r − 1)`; bumper stations with `|y| ≥ 0.66 hw` must lie in `[x0, xWrapMax]`.

**How to build it with flat-shaded triangles in `Builder` (reuse `Pad=10`; max protrusion 4–5 voxels fits).** Add three primitives to `CarKit.Builder`:
1. `Loft(rings: (y, o, z)[][], rgb, closeStart, closeEnd)` — a strip of quads between adjacent lateral stations, each station a closed 2D section `(outward o along −x from tailX(y,z), z)`. Flat-shade each quad with its own normal (same as `Ramp`). Mirrored through `yc` (left half built, then `Pair`-style mirror or build stations −0.84..+0.84 directly).
2. `SweepInsert(style mask)` — an inset/outset band: same loft over lateral sub-range `[s0, s1]` and z-range `[z0, z1]` pushed `o = +0.4..0.8` voxel outward (or `−0.5` voxel for a recessed mesh cavity), coloured dark; 1.5-voxel-thick lips around it optional.
3. `Fin(y, zTop, zBot, len, thick, rgb)` — vertical thin box/ramp: thickness 1 voxel (0.75–1.0 when two fins are close), length `len` along x from body/tray, bottom `zBot`, top blended into the tray (`Ramp` with rising floor handles the diffuser's 12–20° upsweep). Space fins by `0.12–0.16 × insert width`, symmetric about centre unless centre exhaust; never fewer than 4 in a diffuser style.

**Palette tokens** (`Parts.cs Colors` indices available: Body = paint, Carbon `0x262830`, White `0xecedf0`, Red `0xd62a2a`; plus `CarKit.Dark 0x1c1d22`):
- Paint = body colour (upper cover, or whole classic blade surround).
- RubberDark `0x1c1d22` = mesh cavities, cut-out interiors, fin backs.
- Carbon `0x262830` = diffuser trays/fins/spats (only 10/255 lighter than RubberDark: give carbon trays a **+0x0c** lift when reading as carbon, e.g. `0x32343c`, or alternate carbon/rubber facets so fins separate from the mesh cavity behind them).
- Accent = loadout colour if non-Body (strip/strake tips), else skip.
- Chrome (classic) = reuse light neutral `0xc9ced6` (not currently in palette; either add a local constant or use White for the blade with Dark rubber strip).

Style recipes below give: anchor references → section/loft + inserts → fins/exhaust/plate → palette → body-type variants → attach rules. "Voxel min" columns assume the median car (L158, H47, hw34, r12, tz10, dz38).

---

### Style 1 — **Street Valance** (OEM+ replacement cover; replaces old "Valance")
*Exemplars:* NFSU2 Ace/Snyper/Stag/Renegade, MC3 01/03/09, Forza GR86 (subtle), real Tiguan diffuser lower band.
- **Form:** a flush body-colour cover skinned over the tail from `zB = tz` to `zT = tz + clamp(0.42(dz−tz), 5, 12)`, following `tailX(y,z)` for `|y − yc| ≤ 0.84 hw`. Protrusion `o = 0.8` voxel at mid-height, tapering to `o = 0.2` at top and bottom so it reads as a rolled edge, never a box. Outer stations roll in: at 0.66 hw `o ×0.7`, at 0.84 hw `o ×0.15` (rounded cap over last 1–2 voxels of width).
- **Dark lower band:** a recessed dark strip `z = tz .. tz + 0.30·hB` (≈3 voxels tall, or 4–5 if H>50) across lateral `±0.62 w` (w = visible half-width `tw+0.5`), inset `o = −0.4` voxel; plus **one** slim exhaust cut-out notch at `±0.58 w..±0.72 w`, `z = tz+0.5 .. tz+0.5+2.5` (2 voxels wide × 2 tall, dark interior, optional Carbon lip). If style/loadout colour ≠ Body, colour the 1-voxel top border of the dark band with the accent; otherwise leave body-colour.
- **Plate recess:** dark `0.55 tw` wide × `2.5` tall × `0.5`-voxel-deep rectangle centred at `z = tz + 0.62 hB` (≈ 19 × 2.5 voxels on median car) — in garage it shows plate; in world it merges into the dark band. Optional 1-voxel body-colour surround around it.
- **Numbers:** cover height `hB` 7–14 (median 12) vox; protrusion 0.8 vox (clamp ≤1.2); dark band height ≥3 vox; exhaust notch 2×2.5; plate 19×2.5; total added boxes/lofts ≈ 40–80 quads.
- **Palette:** body 70%, dark 30%, no carbon.
- **Body variants:**
  - *Trunk (sedan/coupe/muscle):* as above, plate recess centred on bumper; if `tz − zB` low, band shrinks to 2 vox.
  - *Hatch:* extend cover top to `dz − 4` (hatch tailgate sits lower) and keep dark band at bottom 30%; roll top edge deeper (`o=0`) so it meets tailgate skin.
  - *Pickup:* cover top capped at `tz + 0.42(dz − tz)` but **split** into two corner pods + centre plate panel leaving a 1-voxel dark gap under the tailgate, and raise `zT` by +1 only if bed-floor clearance (from `tg` col 0 near tail) allows; add two 1-voxel dark step notches at `±0.68 w`.
- **Attach:** every ring vertex at the top/bottom edge sits `0.8` voxel inside `tailX`; columns run from 0 → 0.84 hw each side; wrap forward ≤ `rg` at that station.

### Style 2 — **Finned Diffuser** (gloss-black/carbon insert with 4–5 strakes; replaces old "Diffuser")
*Exemplars:* NFSU2 Orion/Vortex/Sweeper/Raptor, MC3 02/05/07, real C8 Z06, Supra AG, Camry TRD, E90, Tiguan, X6.
- **Form:** keep the Style-1 body-colour cover (same silhouette, `o = 0.8` vox) but from `zI = tz + 0.42 hB` downward replace the face with a **canted carbon/paint diffuser tray**: outer face slopes inward at the bottom: section points `(o, z)` = `(0.8, zI) → (1.6, tz + 1.2) → (1.6, tz + 0.3) → (−1.5, tz + 1.6) [under-tray rising 12–18° forward] → (−1.5, zI)`. So the tray is at most 1.6 voxels proud (vs old 5) and visibly wraps under the car.
- **Strakes/fins:** 4 fins (5 for `w ≥ 36`) at lateral fractions `{−0.42, −0.14, +0.14, +0.42} × w` (centre pair split for exhaust) — thickness 1 voxel, depth along x from `tailX(y,tz+1.6) + 1` to `tailX + 9` bounded by `zWrapMax`, bottom `zFin = max(3.0, tz − 2.5)`, top merged into tray at `tz + 1.6..2.2` (so fins hang 2.5–4.5 voxels below the tray, never further back than the tray's own face). Fin colour Carbon; tray Carbon; gaps show RubberDark cavity box behind (`o = −0.5`) so fins read as separate blades.
- **Exhaust cut-outs:** two trapezoid/hex notches `2.5 w × 2.5` high at `±0.58 w` (`z = tz + 1.5 .. tz + 4`), RubberDark interior; OR centre-exit variant when `h ≥ 48` or muscle class: single notch `0.20 tw` wide flanked by two 1.5-voxel carbon strakes (NFSU2 Veribrace).
- **Plate:** same recess as Style 1 but moved up to top 25% of cover (or omitted when body=hatch and `dz − zT < 5`).
- **Numbers:** cover `hB` 7–14 vox; tray proud ≤1.6 vox; tray height (zI − tz) 4–6 vox; 4–5 fins × 1 vox thick × 2.5–4.5 vox drop × 4–7 vox length; exhaust notches 2.5×2.5 vox at ±0.58 w; spacing between fins 0.24–0.28 w.
- **Palette:** body 55% (upper cover), Carbon 25% (tray+fins), RubberDark 15% (cavities/notches), accent 5% optional pinstripe along tray top if loadout colour ≠ Body.
- **Body variants:**
  - *Trunk/coupe/muscle:* twin corner notches or centre exit as above; muscle gets wider fins (1.5 vox) and body-colour tray option (Veribrace-style).
  - *Hatch:* fins start at `zFin +1` (less drop) because hatch `tz` is lower; tray narrower `±0.55 w`; corner spats not used.
  - *Pickup:* tray only under the centre 60% between the rear tyres, raised bottom `zFin = max(tz − 1, 4)`, fins 4 × drop 2 vox, corners get dark mud-flap blocks 2×4 vox hanging from `tz`.
- **Attach:** tray back edge is pushed 1.0 voxel into `tailX` (under-tray forward edge lies at `tailX + 4..7`, inside the body shadow so no gap); fins whose stations exceed `|y| > 0.5 hw` use `tailX(y, z)` start x, not a fixed x.

### Style 3 — **Track Diffuser** (aggressive carbon aero: deep straked tray + corner spats; new, split from old style 2)
*Exemplars:* NFSU2 Outlaw/Sweeper, NFSU1 Blast/Vortex, MC3 07, Car-Gen "Track" rear design, real GR Corolla Adro side fin, Supra AG spats, C8 Z06.
- **Form:** body-colour upper cover only down to `zI = tz + 0.55 hB` (cover top `zT` unchanged). Below it a **carbon diffuser assembly**: flat tray lip at `tz + 0.5` extending 2.2 voxels outward and 6–9 voxels forward/under, rising 15–20° toward the rear axle (under-tray section: `(2.2, tz+1.4) → (2.2, tz+0.4) → (−2.5, tz+3.0)`), plus two **corner spats**: 2-voxel-thick carbon end plates at `±(0.80..0.88) w`, height `tz−0.5 .. tz+0.58 hB`, tapered to 1 voxel at the top (like Car-Gen's Track `fin` at lateral 0.985 × half-length and Adro's side fin), and a 1-voxel carbon upper lip line across `zI`.
- **Fins:** 5 carbon strakes at `{−0.48, −0.24, 0, 0.24, 0.48} × w` *unless* centre exhaust is chosen (then 4 at `{−0.42, −0.17, 0.17, 0.42} w`); thickness 1 voxel (use 1.5 for H>55); bottom `zFin = max(3.0, tz − 3.0)`; length 7–10 vox clamped to `xWrapMax`; outer fins follow `tailX` at their y station.
- **Exhaust cut-outs:** quad grouped pairs at `±0.56 w` and `±0.68 w` (two 2-voxel notches per side, 2 vox high, RubberDark), OR single centre-exit 4-vox wide notch between the fins. Pick centre-exit for exotic/tuner with `h ≥ 46`, quad for muscle/sport.
- **Plate:** raised to `z = tz + 0.70 hB`, smaller (`0.5 tw` × 2 vox tall) in a dark slot so the carbon assembly owns the lower face.
- **Numbers:** cover upper `hB` 7–14; tray proud 2.2 vox; 5 fins × 1 vox × 2.5–5 vox drop × 7–10 vox length; spats 2 vox thick × 4–7 tall × 4–6 long; lower dark+carbon band ≥ 45% of cover height and ≥ 0.7 of width.
- **Palette:** body 45–50%, Carbon 30–35%, RubberDark 15%, accent 5% (fin tip/edge stripe if coloured loadout).
- **Body variants:**
  - *Trunk:* full kit (forklift-look at world scale = dark band + two dark spat corners).
  - *Hatch:* shrink spats (1.5 vox), clamp tray to `zI..tz+0.3`, fins 4.
  - *Pickup:* no under-tray past `x0+6`, fins 4 short (2 vox drop), add two dark tow-hook blocks at `±0.45 w`; spats become 2-voxel corner closures.
  - *Exotic/low `tz ≤ 7`:* raise `zFin` to `max(3.0, tz−2.0)` and skip corner spats if `xWrapMax < x0+6`.
- **Attach:** upper cover as Style 1; carbon tray's rear lower edge sits at `tailX(y,tz+1.4)+1.0` (inside skin), spats root 1.5 voxels into the quarter panel using `tailX(0.84hw, z)`; no vertex forward of `xWrapMax` or below `z=2.5`.

### Style 4 — **Classic Chrome Blade** (retro chrome bar + overriders for muscle/classic coupes; replaces old "Bar bumper" concept without the crate)
*Exemplars:* Car-Gen "Chrome" kit (`BLADE` section + overriders), 49 coupe/classic muscle silhouettes in the catalog; BadChopShop chrome bumper profile; classic OEM blades (real-world knowledge, not in corpus).
- **Form:** a slim horizontal **chrome blade** standing off the tail on two short brackets: section (in y-z plane, along the swept path) `(o, z)` = `(0.5, zc−1.8) → (2.0, zc−1.8) → (3.0, zc−1.0) → (3.0, zc+1.0) → (2.0, zc+1.8) → (0.5, zc+1.8)` (≈1.9 vox thick × 3.6 vox tall, centered `zc = tz + 0.45 hB`, proud 3.0 vox max at centre; `o` tapers to 1.2 at 0.84 hw and the ends fold back to the body with 1-voxel end caps so it wraps the `rg` contour). Below it a body-colour **valance skirt** from `tz` to `zc − 1.8` only between `±0.62 w` (recessed, `o=0.5`), leaving a 1-voxel shadow gap between valance and blade so the blade floats on:
- **Brackets & overriders:** two brackets (1.5 vox thick, 4 vox long) at `±0.42 w` from body face (`o = −0.5`) to the blade back (`o = 2.0`); two **overriders** (bumper guards) at `±0.42 w`: 2 vox wide × 5–6 vox tall × 2.5 vox deep chrome blocks straddling the blade with a 1-voxel RubberDark rubber face strip on the leading edge.
- **Optional black strip:** a 1-voxel RubberDark insert along the blade centre line (BadChopShop style) for 60s/70s cars; skip for 50s/49 coupe.
- **Numbers:** blade z-thickness 3.6 vox, proud ≤3.0 vox, spans ±0.84 hw (≈ 29 vox/side half-width on median car = 58 wide); overriders 2×5×2.5 vox each at ±0.42 w; brackets 2; valance `hB` 5–8 vox below blade only; min 3 vox visible gap between blade top and `zT`? No — blade overlaps tail face between `zc−1.8..zc+1.8` with light gap above/below.
- **Palette:** Chrome/light neutral ≈ 45% (blade + overriders), body colour 35% (valance/upper cover strip up to `zT`), RubberDark 15% (rubber strips, gaps), accent 5% (optional thin body/loadout-colour pinstripe on blade, not on chrome face).
- **Body variants:**
  - *Muscle / classic trunk (primary):* full spec; blade centre at `zc = tz + 0.45 hB`, body-colour upper cover strip 3 voxels tall above the blade to meet trunk edge.
  - *Trunk modern:* reduce to slim blade (2.4 vox tall, proud 2.0) with no overriders and body-colour valance — "OEM chrome package".
  - *Hatch:* blade only across `±0.7 w` ending flush at corners; no valance skirt (hatch bumper already black lower).
  - *Pickup:* replace blade with Style 5 steel step bar; if this style must still render on a pickup, output the slim chrome blade (no overriders) at `zc = tz + 0.35 hB` + two dark step pads on top at ±0.6 w.
- **Attach:** brackets root 0.8 vox into `tailX(y,zc)`; blade ring stations computed from `tailX(y,zc)` so plan curvature is mirrored; never use a straight bar across the full width.

### Style 5 — **All-Terrain Guard** (off-road/rally steel or composite rear guard; pickup/4x4 native, rally variant for cars)
*Exemplars:* real Hooke Chevy steel step bumper, Turn Offroad JK, Hooke JL, Nilight hitch step; Car-Gen "Rugged" rear (plastic 0.048k thick + metal skid 0.036k + accent tow hooks + bolts); BadChopShop truck underrun bar (0.10 m × 0.08 m, bevel 0.01, supports at ±0.42 bw, plate 0.52×0.11 m).
- **Form (pickup/4x4/truck primary):** a **high-clearance black steel bar** replacing the lower tail face: full-width flat-topped bar spanning `±(0.88 w + 0.5)` (slightly proud of bumper plane, max proud 3.5 vox), section `(o, z)` = `(0.0, zS-3.0) → (3.0, zS-3.0) → (3.5, zS-2.2) → (3.5, zS+1.6) → (2.8, zS+2.4) → (0.0, zS+2.4)` with `zS = tz + 2.0` (bar occupies `tz−1 .. tz+4.4`, i.e. 5.4 voxels tall × 3.5 proud, chamfered top/bottom like a steel plate bumper). Ends angle forward following `tailX` and stop at `±0.88 w` with 1-voxel end caps (not past wheels).
- **Step pads:** two rubberised dark step pads on the bar's flat top at `±(0.48..0.78) w`, 1 voxel tall × 3 vox long, colour RubberDark with a 0.5-vox diamond cadence (alternate 1-vox light/dark ticks or just a lighter Carbon top strip) — Hooke's diamond-plate step.
- **Hitch receiver + plate:** a 4×4-voxel dark steel block centred at `tz + 1.0` protruding `o = 4.0` (max) with a 2×2 RubberDark square opening and optional 1-voxel hitch step tongue 6 voxels wide × 2 tall × 3 long below `tz` (clamped ≥ 3 vox above ground); plate panel `0.52×0.11 m` = 19×4 vox on the bar face above the hitch, body/Dark frame.
- **Recovery details:** two **tow-hook / D-ring tabs**: accent-coloured (Red or loadout colour) 1.5-vox thick plates at `±0.35 w` protruding 1.5 vox from the bar top with a 1-vox hole illusion (dark notch); two LED pod squares (1.5×1.5 vox, RubberDark bezel, light-grey centre) inset near `±0.72 w` on the top face (JK/JL look).
- **Upper band:** a short matte-dark plastic **guard strip** from `zS+2.4` up to `zT` (`tz + 0.42(dz−tz)` clamp 5..10) only between `±0.50 w`, so the bar reads as mounted under the tailgate; on trucks with an open bed the strip doubles as the tailgate-protection top.
- **Numbers:** steel bar 3.5 proud × 5.4 tall × full `±0.88 w`; step pads 3×1 vox on each side; hitch 4×4×4 vox; plate 19×4; tow tabs 1.5 vox thick; LED pods 1.5 vox; fins none (replace with 3 under-bar skid ribs 1 vox thick × 2 vox drop at `{−0.3, 0, +0.3} w` for rally cars).
- **Palette:** RubberDark/steel dark 55% (bar body = Carbon `0x262830` or a matte steel `0x2a2c31`), body paint 20% (upper strip if painted or accent-coloured strip), RubberDark 15%, accent 10% (tow tabs/hooks, hitch pin, optional accent stripe on bar top).
- **Body variants:**
  - *Pickup/4x4 (primary, 77 `pickup` bodies + truck category):* full spec above; bar top `zS+2.4` sits below bed-floor/tailgate line (`tz + 0.42(dz−tz)` median 26 vs bar top ≈ 20–21 → 5-voxel tailgate clearance).
  - *Hatch (rally/crossover variant, 434 bodies):* slimmer composite guard: RubberDark/steel lower bar 2.8 vox tall × proud 2.2 vox across `±0.8 w` at `tz .. tz+3.5`, 3 short carbon skid ribs (1 vox thick, 2 vox drop) at `{−0.3, 0, +0.3} w`, two small accent tow hooks at ±0.3 w, body-colour upper cover above (Style 1); no hitch, no LED pods.
  - *Trunk/coupe/exotic/sport (tarmac rally variant):* same slim composite guard as hatch but bar height 2.2 vox, proud 1.8 vox, ribs 4 at `{−0.36, −0.12, 0.12, 0.36} w`, accent tow hook only on one side (visible asymmetry like real rally cars), upper cover body colour with a small dark mesh notch (1.5 w × 2 vox) centre.
  - *Muscle:* composite guard with 3 thick ribs (1.5 vox) and a body-colour strip; no steel/LED.
- **Attach:** bar's back edge sits 0.8 vox inside `tailX(y, zS)`; ends stop at `0.88 w` and wrap forward at most `rg`-driven 3 voxels; brackets/supports 1.5-vox boxes from `tailX` to the bar at `±0.42 w`; nothing below `z = 3.0` or forward of `xWrapMax`.

### Quick comparison of the five styles
| Style | Proud (vox) | Band height (vox) | Signature | Palette split | Native body types |
|---|---|---|---|---|---|
| 1 Street Valance | 0.8–1.2 | 7–14 cover, 3–5 dark band | body-colour flush cover + slim dark slot + plate recess | body 70 / dark 30 | trunk, hatch, pickup |
| 2 Finned Diffuser | ≤1.6 (tray) | 4–6 tray + 4–5 fins | 4–5 strakes under a canted carbon tray, twin/centre exhaust notch | body 55 / carbon 25 / dark 15 | trunk, hatch, pickup (short) |
| 3 Track Diffuser | ≤2.2 | 45% of cover + 5 fins | carbon tray + corner spats + 5 strakes + lip | body 45 / carbon 35 / dark 15 | trunk, exotic, hatch |
| 4 Classic Chrome Blade | ≤3.0 | 3.6 blade + 5–8 valance | chrome bar on brackets + 2 overriders + gap | chrome 45 / body 35 / dark 15 | muscle, classic trunk |
| 5 All-Terrain Guard | ≤3.5 | 5.4 steel bar | flat-top steel bar, step pads, hitch, D-rings/LEDs | dark-steel 55 / body 20 / accent 10 | pickup/4x4, hatch, rally cars |

**Voxel minimums that must hold in all five:** any single style-bearing feature ≥1 voxel thick (≥1.5 for drop shadows), dark inserts ≥2 voxels tall, colour band ≥5 voxels tall (world readability), fins ≥4 in diffuser styles, plate ≥19×2.5 vox (garage only), total protrusion ≤3.5 vox (≤4 for hitch block), bottom ≥ max(2.5, 3.0) vox above ground, all parts within `Pad=10`.

---

## 7. Fitting algorithm requirements (what `fit.json` / C# still needs for the rear)

**Already in the new `fit.json` (parent WIP, verified 04:39):** `rg[NZ=5 × NY=5]` tail contour (x offset forward from `x0` at `tz + {0,4,9,15,22}`, lateral `{0,.22,.44,.66,.84}·hw`), `tg[17×5]`, `body ∈ {trunk, hatch, pickup, bike}`, `roof`, `sgw/sgz[9]`, plus legacy `x0/x1/yc/hw/h/z/dz/tz/tw/wr/wf/r/sz/sw/sx0/sx1`. These are sufficient to build all five styles.

**Recommended additions (cheap, derived from cells at fit time):**
1. **`tail_full` / wider `rg` stations:** `rg` lateral stops at `0.84 hw`; add a 6th lateral station at `1.0 hw` (or return `tw` alongside) so the corner roll-off at `0.84–1.0 hw` uses measured values instead of extrapolation. Also ensure `rg` has a row at `zT = tz + clamp(0.42(dz−tz),5,12)` — the current fixed heights (0,4,9,15,22) bracket it, interpolation is fine.
2. **`plate` or `tail_band` scalar:** `hB = clamp(0.42*(dz−tz), 5, 12)` can be computed in C# from existing `tz/dz`, no new field needed. If the parent wants per-car accuracy for pickups, add `bed_z` = median of `tg` columns 0–4 near the tail (first 20% of length) so the tailgate lower edge is known (median `tg` col0 over first 3 stations was ~16–20 for pickups vs `tz` 14).
3. **`x_arch_r` = `wr − 0.95 r`** (rear edge of rear wheel opening) to clamp wrap forward; computable from existing fields.
4. **Exhaust/plate positions (optional):** not measurable reliably from CAR3 cells; skip. Treat exhaust cut-outs as dark recesses (no need to align with vanilla tips; the cover conceptually replaces the lower bumper).
5. **Body-style nuance:** current `pickup` is detected by the open-bed heuristic (77 cars, including 26 tuner-classified and 22 sport-classified pickups/utes). Style recipes branch on `body` only, so category does not matter. Add `'hatch'` vs `'trunk'` already there; bikes have no slots.

**Validation rules to add for all 1,249 non-bike cars (suggested `fit.json --check` / C# test):**
- Vertex bounds: `x ∈ [x0 − 4, x1]`, `|y − yc| ≤ hw + 1.0` (none of the five styles should exceed `hw + 1`), `z ∈ [2.5, dz + 2]`.
- `x ≥ x0` for all vertices with `|y − yc| ≥ 0.66 hw` and `x ≤ xWrapMax = min(x0 + 10, wr − 0.95 r − 1)` for stations `|y| ≥ 0.66 hw` (no wrap into rear arch).
- Cover top `zT ≤ dz − 3` and `zT > tz + 3` (every car has a bumper band; guard degenerate `dz − tz ≤ 8`, e.g. if `dz <= tz + 6`, fall back to `hB = 5` and `zT = min(dz−1, tz+5)`).
- Protrusion per style ≤ declared max (1.2 / 1.6 / 2.2 / 3.0 / 4.0 incl. hitch); assert `min(x of any rear part) ≥ x0 − 4`.
- No rear-part shadow cells outside `[0+Pad, sx+Pad) × [0, 255]` coordinates; `Pad=10` unchanged.
- Minimum feature sizes: count generated boxes/quads per style on a sample and assert dark-band height ≥2 vox, fins count = 4 or 5 on cars with `w ≥ 26` (all 1,249 have `tw ≥ ~20`), fin thickness ≥1, plate width ≥0.45·tw.
- Body-class sanity: `body == 'pickup'` ⇒ Style 5 uses steel bar and top ≤ bed_z (if `bed_z` available); Style 1/2/3 on pickups keep fins/trays inside `±0.65 w`.
- Contact-sheet regression: render all 5 styles from a **rear** camera (not the current front-3/4 scout view) for one car per body class (trunk/hatch/pickup × tuner/exotic/sport/muscle/truck), plus 3 short-overhang (`rearOvh < 2.5 r`) and 3 low-`tz` (`tz ≤ 6`) cars.

---

## 8. Prioritized top fixes + do-not list

**Top 10 fixes (ordered):**
1. **Delete the full-width slabs** in `Rear()` (`CarKit.cs:204–220`): no box may span `c ± (tw+1)` and protrude 4–6 voxels. Replace with a `tailX(y,z)`-driven loft from `rg`; protrusion ≤0.8–3.5 voxels depending on style.
2. **Implement `tailX(y, z)` interpolation over `rg`** and build the cover as a mirrored loft over `|y| ≤ 0.84 hw` so corners wrap forward by the measured 0–8 voxels; round the last station inward instead of square corners.
3. **Re-anchor the vertical band from `tz`/`dz`:** cover `zB = tz`, `zT = tz + clamp(0.42(dz − tz), 5, 12)`, lower insert top `tz + 0.42–0.60·hB`. Never extend the cover above `dz − 3` (stops covering tail-lights/tailgate).
4. **Replace Style 2's dark boxes with the Finned Diffuser recipe:** canted carbon tray (≤1.6 proud) + 4–5 one-voxel strakes (`zFin = max(3, tz − 2.5)`), fins never longer/protruding beyond the tray, RubberDark cavity behind so blades read.
5. **Replace Style 3's bar+posts with the Track Diffuser recipe** (carbon tray + corner spats + 5 strakes + quad/centre cut-outs), and add **Classic Chrome Blade** and **All-Terrain Guard** as styles 4 and 5 so each slot has five real options (`Parts.cs` StyleNames / `Styles(2)` = 6).
6. **Colour blocking:** per style use the palette split from Section 6; lift Carbon to ≈`0x32343c` (or add a facet highlight) so carbon trays/fins separate from `Dark 0x1c1d22` cavities; make the lower dark band ≥30% of cover height when an accent/carbon insert is used.
7. **Add `Builder.Loft(rings)` + thin `Fin` helper** with per-quad flat normals (same winding logic as `Ramp`), and register each generated box in `Boxes` so shadow cells are filled; keep everything in `[x0−4, x0+10]` so `Pad=10` still holds.
8. **Exhausts and plate as recesses:** dark 2×2.5-vox exhaust notch(es) at ±0.58 w (twin), quad pairs or centre exit per style; plate recess 0.55 tw × 2.5 vox on the cover. Do not draw chrome tips (exhaust is its own slot).
9. **Body-class branches inside the same 5 styles:** pickup → Style 5 native (steel bar, step pads, hitch, D-rings, LED pods; `zS = tz + 2`), Style 2/3 shrink to centre tray and short fins; hatch → clamp tray, smaller spats, top to `dz − 4`; muscle/classic → Style 4 blade + overriders; exotic/low `tz` → raise fin bottoms.
10. **Add rear-camera validation** (packed contact-sheet test) over all 1,249 non-bike cars with the rules in Section 7, and visually inspect one per body class + worst-case short-overhang/low-tz cars.

**Do not:**
- Do not bolt anything full-width more than 3.5 voxels proud of `tailX` (hitch block only, max 4).
- Do not use `tw + 1/2` as a rectangular half-width; use `0.84 hw` contour + 0.5 voxel max.
- Do not draw fins as 2 big vertical boxes at fixed ±w fractions or let fins extend beyond the valance/tray face (old style 2).
- Do not draw end posts, tall bars, or anything spanning the tail-light band (old style 3); chrome blade only on Style 4 with brackets and roll-off ends.
- Do not make `plate` or 1-voxel stripes carry a style's identity (invisible at 0.208 px/voxel); rely on ≥5-voxel two-tone band + ≥2-voxel dark cut-outs.
- Do not use Carbon and Dark adjacent without a value lift; no textures/normal maps; flat facets only.
- Do not wrap parts into the rear wheel zone (`x > wr − 0.95 r − 1` beyond 0.66 hw) or below `z = 2.5`; do not touch `Pad` / byte shadow cell limit.
- Do not change stock (style 0) or bikes (no slots).

---

## 9. Sources, access date, and unverified items

**Access date: 2026-12-19.** Primary sources:
- NFS wiki: [NFSU2 Rear Bumpers](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground_2/Body_Shop/Rear_Bumpers) (28 styles, prices/rep; opened via Firecrawl scrape & Keenable fetch — page text says "All Rear Bumpers can be converted to Carbon Fiber"), [NFSU1 Rear Bumper](https://nfs.fandom.com/wiki/Need_for_Speed:_Underground/Customisation/Visual/Body/Rear_Bumper) (15 styles with cost/rep).
- Midnight Club wiki: [Body Shop/Body Upgrades (Tuners)](https://midnightclub.fandom.com/wiki/Body_Shop/Body_Upgrades_(Tuners)) (18 tuner rear bumpers with manufacturer names: Wings West 1–6, Bomex 7–14, Razzi 15–17, Kaminari 18 — licences are Fandom CC-BY-SA unless noted).
- Forza Horizon 5 Steam news images, Maxton Design blog, CarX YouTube thumbnails, NFSMods, Reddit threads, eBay/Amazon/Lowes/Walmart/Hooke Road/Turn Offroad/LARTE/Liberty Walk/DMC/IND/Extreme Online/Bayoptiks/AUXITO product pages: URLs in `manifest.json` (75 records).
- TinyFish Search + Fetch: Sketchfab "Toyota Yaris (1999–2005) – Rear Section" scan (free download, author SYBA garage; fetched page text describes tailgate/bumper/taillight outlines for reverse engineering/diffuser design), Cults3D Tamiya TT-01 rear bumper/diffusor kit snippet. Tool set validated via initialization search + fetch.
- Keenable: search_web_pages + fetch_page_content (NFSU2 Rear Bumpers page).
- Firecrawl: web/image search (`sources:["images"]`), developer-category search (`categories:["developer"]`), and `firecrawl_scrape` on Fandom pages.
- Built-in websearch + webfetch (GitHub Car-Gen README, awesome lists, repo metadata).
- GitHub `gh search repos` / `api.github.com` / raw.githubusercontent: repos in Section 5. Licences as reported by GitHub API; no code copied.

**Unverified / caveats:**
- Exact fin heights/widths from product photos were not measured; voxel recipes derive fin counts/splits from Car-Gen's `kit.js` sections and real-metre anchors from BadChopShop's `exterior.ts`/`truck.ts`, scaled to our fit medians.
- GT7, GTA V, Rocket League (beyond 2 menu screenshots), Unity Asset Store and Unreal/Fab packs were not represented as downloaded images in my corpus; claims about those games are not made. Rocket League screenshots in corpus are menu screenshots, not rear-bumper close-ups (not used for visual claims).
- `rg` accuracy beyond 0.84 hw and the `body` heuristic for hatch vs trunk are unverified beyond the parent's own `--check` tests; `bed_z` is a suggested new field, not present yet.
- Fit.json fields changed during this session (04:39); stats in this report were recomputed from the live file at 04:45. If the parent changes `ZO`/`YF` grid definitions, `tailX` indexing (`k*NY + j`, k = height index 0..4, j = lateral index 0..4) must be updated accordingly.
