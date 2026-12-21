# Midnight Club: Los Angeles (Complete Edition, Xbox 360) — disc scout: part geometry, fit and materials

Research sub-agent report, 2026-12-20. Read-only scouting of a disc image I own, used as design reference for an
**original** racing game's car-customization audit. No game asset is copied into the repo; no ISO byte was written.
Everything below except the 2-5 Racer source references is from the disc. Claims marked **(inferred)** are readings
from geometry/data, not a decoded runtime formula.

- Disc: `Midnight Club - Los Angeles - Complete Edition (USA, Europe).iso` (7,838,695,424 B), archive
  `xarchive_cache.rpf` at ISO offset `1788608512` (`0x6A9C0000`).
- Method: reused the committed RPF inventory (`carmodels/games/midnight-club-los-angeles/cars/provenance/xarchive_cache.rpf.inventory.json`)
  for paths/offsets/sizes; decoded decompressed resources with `carmodels/tools/{mcla_model,mcla_texture,mcla_resource,mcla_lzx}.py`.
  Extracted copies under `/private/tmp/iso-scout/mcla-data/` (prior scout scratch, read-only here) were used where present;
  8 extra vehicle packages were read from the ISO by `os.pread` + LZX into memory only. Scratch scripts + JSON metrics:
  `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-mcla-geometry/` (1.3 MB, no binary extracts).
- Sample decoded: **10 complete vehicle packages** (`vp_aud_rs4_07`, `vp_chv_camaro_06`, `vp_chv_camaro_06_dub`,
  `vp_chv_corvettez06_07`, `vp_duc_999r_06`, `vp_lam_murcielago_06`, `vp_nsn_gtr_08`, `vp_vw_golf_83`, `vpd_aud_s5_08`,
  `vpd_cad_xlrv_08`: every `*_lod_0.xrsc` + `.xtp`), **8 partial packages** (`vp_mzd_rx7_95`, `vp_frd_focus_04`,
  `vp_pon_solstice_06`, `vp_cry_300c_06`, `vp_vw_scirocco_88`, `vpd_chv_chevelle_70`, `vpd_buk_riviera_63`,
  `vpd_lr_hse_08`: body, shells, bumpers, skirts, hood, spoiler, lights), all **176 rim models**, **17 brake packages**,
  **2 tyre models**, and the `.xtp` shader packs of the 10 full cars, 3 rims, `tir_car`, and `brk_car_brembo_drilled`.
  The other 55 player packages exist only as `.xspm` in prior scratch and were not decoded.

## 1. How parts attach (bones and authored frames)

1. **Two-layer contract confirmed on 18 cars: a per-car body rig defines slot anchors, and every part resource is one
   (or a few) rigid meshes bound to a part-specific root bone.** Decoded `resources/vehicle/<car>/body_lod_0.xrsc` rigs
   have 55–81 bones. Example GTR (`vp_nsn_gtr_08`, 76 bones): `hd@(0,0.953,-0.811)`, `hdwide00@(0,0.980,-1.044)`,
   `bumf@(0,0.437,-1.991)`, `bumr@(0,0.587,1.976)`, `splr@(0,1.057,1.569)`, `steer@(-0.392,0.855,-0.302)`,
   `tach_upgrade@(-0.618,0.972,-0.549)`, and `ss/hl/tl/exstPipes/intercoolers/blowers/fenders/widebody/seats@origin`,
   wheels `wheels→axl_0..3→whl_0..3` (front x ±0.796, y 0.369, z -1.435; rear ±0.800, y 0.369, z +1.349).
   *(Evidence: `bodies.json`, `parts.json`; archive paths `resources/vehicle/vp_nsn_gtr_08/{body,bumper_f4,hood3,...}_lod_0.xrsc`.)*
2. **Anchor names are not uniform across cars.** Most rigs use `bumf/bumr/hd/splr/ss/hl/tl/steer/seats/tach_upgrade`,
   but `vp_pon_solstice_06` has **no** `bumf/hd/ss/splr/hl/tl/steer` bones: it uses plural/renamed bones
   (`f_bumpers`, `r_bumpers`, `hoods`, `ss_bone`, `spoilers`, `headlights`, `taillights`, `steerbone`, `seats`), and
   `vpd_buk_riviera_63` has `splr01/splrDelete/splr05` + `spoiler_anim` and no plain `splr`. A procedural system should
   therefore *normalise one slot-anchor schema per car* instead of hard-coding one rig's names.
   *(Evidence: `bodies.json`, `extra_cars.json`; `resources/vehicle/vp_pon_solstice_06/body_lod_0.xrsc`.)*
3. **Two coordinate conventions coexist in the same game** *(observed)*: some parts are authored **local to the slot
   anchor** (front/rear bumper meshes local to `bumf`/`bumr`: GTR `bumper_f4` z ±0.336, `bumper_r4` z -0.350..+0.384;
   hood local to `hd`: GTR `hood0..4` x ±0.762, z -1.351..0, y -0.263..+0.027..+0.075; skirts local to `ss` at origin;
   spoilers local to `splr`: z 0.22..0.73; steering wheel local to `steer`), while **lights, interior, fenders/widebody
   shells and several seats are authored in vehicle space** with `hl/tl/fenders/widebody/seats@origin` (GTR `headlight0..4`
   x ±0.836, y 0.603–0.838, z -2.139..-1.51; `taillight0..4` x ±0.781, y 0.769–0.959, z 1.99–2.20; `interior0`
   x ±0.909, y 0.248–1.298, z -0.912..1.643). Root bones can also carry a translation (`seats_f2/3/4/5` root at
   (-0.392, 0.282, 0.030–0.061); `door_l0` root (-0.035,-0.041,-0.003)); **always compose bone pose × mesh bounds**.
   *(Evidence: `parts.json`; `resources/vehicle/vp_nsn_gtr_08/{headlight0,taillight0,seats_f2,seats_f5,interior0}_lod_0.xrsc`.)*
4. **A kit part can carry the attachment sockets for other parts (and rotated sockets).** Rear-bumper resources ship
   extra skeleton bones `exst*` (exhaust tip sockets, 1 or 2: GTR `bumper_r0` `exstPrimary0/exstSecondary0` at local
   x ±0.635, y -0.256, z +0.256; `bumper_r1` `exst2/exst3` at x -0.191/+0.191, y -0.210, z +0.360; `bumper_r4`
   `exst4/exst5` at x ±0.154, z +0.366). The `exst2` bone is **rotated** (`euler (π,0,π)`, cached matrix flips local z)
   so the single pipe resource `exh_pipe1_lod_0.xrsc` (root `exstPipe01`, z 0..0.403) joins into the bumper cut-out:
   the game streams a `(bone, model)` pair (`exstPipe04 → exh_pipe4_lod_0`, etc. in `vp_nsn_gtr_08.xspm`). Across the
   16 cars with a `bumper_r0` checked, it has 2 exhaust sockets on 11 cars and 1 on 5 (single/offset layouts: Focus,
   RX7, Golf 83, Scirocco, Solstice); the DUB Camaro has no regular bumper family. Rear bumpers also embed reverse/third-brake/licence-plate geometry: GTR `bumper_r0/r1/r4`
   have a second 2-triangle model with shader 36 (`LicensePlate`); front bumpers carry `fog_*`, `amber_*`,
   `frontsignal_*` sub-bones (Focus, 300C, LR HSE, Solstice, Chevelle, RX7, Riviera). *(Evidence: `res.py` decode of
   `resources/vehicle/vp_nsn_gtr_08/{bumper_r0,bumper_r1,bumper_r4,exh_pipe1}_lod_0.xrsc`; `combined_rows.json` `exst`.)*
5. **The widebody shell re-anchors lights/exhaust.** `widebody0_lod_0.xrsc` is a full painted shell with its own
   child bones: RX7 `hl_hi_0_wide/hl_hi_1_wide/hl_low_0_wide`, Focus `hl_low_10/11`, LR HSE `exst_wide1/2`,
   `rev_2`, Chevelle `brake0`, Riviera `exst10/11`, GTR `nitro0/1` + 10 light/brake bones. After a widebody is fitted
   the light variants are the `_ex` files (`headlight*_lod_0` still fills the old envelope; the shell supplies new light
   positions). *(Evidence: `extra_cars.json`, `parts.json` roots; `resources/vehicle/vp_mzd_rx7_95/widebody0_lod_0.xrsc`.)*
6. **Animation bones live inside the part** where needed: RX7 `headlight0` carries `headlight_rotator@(0,0.650,-1.574)`
   (pop-up lights); GTR `post_gauge1` root `tach_upgrade01` + `needle_rotator`; steering wheels are singletons under
   `steer`; doors use chain bones (`door_l→door_l_regular_anim→door_l_scissor_anim`). *(Evidence: `extra_cars.json`
   `headlight0.sk`; `parts.json` `post_gauge1.sk`; `bodies.json` bone parent chains.)*

## 2. Part geometry and fit measurements (18 cars)

7. **The painted outer shell is `fenders0_lod_0.xrsc`, not `body_lod_0.xrsc`.** `body_lod_0` is a core/interior/glass
   mesh: GTR 1,144 tri (bounds x ±0.579, y -0.185..0.410, z -1.008..1.445), Riviera only 360 tri (tiny sub-part),
   average 2–6k tri; `fenders0` is the full side/roof shell: 2,296 tri (Solstice) to 15,666 tri (Riviera), x ±0.776..1.095,
   z spanning the whole body. `widebody0` replaces it: 11,939–23,656 tri, half-width delta **+0.050..+0.128 m** per side
   (median ≈ +0.085; Riviera -0.004 is the outlier because its widebody differs only in z/trim), bottom lowered
   **-0.019..-0.102 m**, front extended -0.06..-0.40 m and rear +0.05..+0.33 m. *(Evidence: `parts.json`/`extra_cars.json`
   `body`, `fenders0`, `widebody0`; `combined_rows.json` `widebody`.)*
8. **Slot envelope invariance (the main anti-gap rule in MCLA data):**
   - **Hoods:** every variant of a car has *identical* world bbox (hw spread 0.000 m, z0/z1 spread 0.000 m on all 9
     cars checked); variants change surface shape/height only (GTR `hood3` y max +0.075 vs +0.027 for others = +4.8 cm
     scoop). Hood width = **0.79–0.87 × shell half-width** (GTR 0.81, RS4 0.79, Camaro 0.82, S5 0.87; outliers
     Chevelle 0.73, Riviera 0.69, Murciélago 0.53 cab-forward, LR HSE/Solstice 0.96–0.99); hood front edge sits
     **0.00–0.05 m ahead of the shell front** (RS4 -0.25, Focus -0.15, XLrv -0.12 because bumper/hood overhang the
     fender shell). *(Evidence: `fit_metrics.json` `hood_variants`; `combined_rows.json` `hood`.)*
   - **Bumpers:** half-width spread **0.000–0.020 m** across all variants and one z-face is fixed exactly (GTR
     `bumper_f*` z1 = -1.655 for all 5; `bumper_r*` z0 = +1.626 for all 5; variants extend the outer lip by 2–8 cm or
     pull it back 1–3 cm). Bumper half-width / shell half-width = **0.90–1.03** (median ≈ 0.978: a deliberate 2–3 %
     inset; Murciélago 0.90, Golf 83 0.90, Scirocco 1.03 wraps the shell). Bumpers protrude **0.08–0.34 m** ahead of
     the fender shell's z extent (GTR -0.166, RS4 -0.337, Camaro -0.174, Scirocco -0.17) — treat the bumper as the
     nose/tail cap, not a flush strip. *(Evidence: `fit_metrics.json`, `combined_rows.json` `bumper_f`.)*
   - **Side skirts:** length = **0.71–0.74 × wheelbase** on 7 normal cars (RS4 0.72, Camaro 0.72, 300C 0.71, Focus 0.73,
     Murciélago 0.74, GTR 0.73, S5 0.71), shorter where vents/body breaks interrupt the sill (Corvette 1.44 m/0.54,
     XLrv 0.53, Chevelle 0.59, Riviera 0.60, Scirocco 0.62, Golf 83 0.64, Solstice 0.66).
     Ends sit **+0.024..+0.088 m clear of the front arch** and **+0.001..+0.073 m clear of the rear arch** (GTR +0.024/+0.001).
     Width = **0.88–0.995 × shell half-width** (RX7 1.045 is a flare), bottom y equals the shell sill within 0.00–0.03 m
     (Golf 83 3 cm above). *(Evidence: `combined_rows.json` `skirt`, list in scratch analysis.)*
   - **Lights:** variant outer bounds share the same socket envelope along x (spread 0.000–0.009 m) and y (≤0.017 m);
     only the longitudinal z depth varies by 0.01–0.12 m (GTR headlights z -2.139..-1.51 for all 5; taillights
     x ±0.781 all 5). So option swaps stay inside one authored socket. *(Evidence: `fit_metrics.json` `*_variants`.)*
   - **Spoilers are the free-shape slot:** x half-width spread 0.035–0.133 m, z range varies 0.1–1.1 m. Two archetypes:
     deck/tail spoilers with trailing edge flush or near the tail (GTR 0.00 m past shell end, Camaro +0.01, Chevelle
     -0.02, RX7 +0.18, 300C +0.12), and roof spoilers ending 0.25–0.41 m ahead of the tail (Focus, LR HSE); Corvette
     variant reaches z 3.087 vs shell 1.971 (a 1.1 m drag wing). *(Evidence: `combined_rows.json` `spoiler`.)*
9. **Symmetry holds to the millimetre for most families, with authored exceptions.** Every bumper/skirt/hood/lamp
   family on the 8 full cars has bbox symmetry `|xmin + xmax| < 0.001 m`; exceptions found: Corvette spoiler variant
   (asymmetric x 0.90/-0.86 — likely single-sided part), Chevelle stock `spoiler0` is a 6-triangle speck at x 0.355..0.558
   (probably placeholder/optional small lip), RX7/Solstice have no skirts. Sub-bones are mirrored (`exst2/3`, `fog_0/1`,
   `hl_low_0/1`, `brake_0/1` all ±x within 2 mm). *(Evidence: `parts.json`, `extra_cars.json`, symmetry scan.)*
10. **Scale ranges for car-specific sanity checks (from 16 cars with shells):** wheel radius `axle_y` 0.303–0.419 m,
    half-track 0.664–0.931 m, wheelbase 2.402–3.049 m, shell half-width 0.776–1.095 m, shell sill height 0.107–0.368 m,
    wheel-axle height minus sill `axle_y - sill` 0.049–0.225 m (lowest: Golf 83 0.049, LR HSE 0.051, Scirocco 0.060;
    highest: GTR 0.225, 300C 0.213, XLrv 0.207). Wheel centres are left/right symmetric and z-symmetric (±wb/2) on 16 cars except GTR
    (front -1.4348, rear +1.3493, i.e. asymmetric wheelbase) and Camaro/Corvette front vs rear radius differ
    (Camaro R 0.334/0.357, Corvette 0.323/0.342 — bigger rear tyre is authored in the axle heights). *(Evidence:
    `combined_rows.json`; `bodies.json`.)*
11. **Ground clearance interacts with ride height/stance.** The sill sits at 0.107–0.218 m on cars/trucks (LR HSE 0.368,
    Golf 83 0.307), so a 2-5 Racer drop of up to 5 voxels/14 cm (see `Stance.For` in
    `csharp/src/Racer.Game/Render/CarKit.Wheels.cs:17-20`) can put a 0.11 m-sill car at/under ground. MCLA exposes
    15 ride-height steps (`rh+600..rh-500`, prior report) and hydraulics patterns rather than a physics drop, so the
    audit should test the slammed extreme on the lowest-sill cars (Murciélago 0.107, RX7 0.122, Focus 0.142, GTR 0.144).
12. **Wheel-arch check needs a 3-D cylinder test, not a side-view 2-D minimum.** The `fenders0` mesh includes the inner
    wheel houses, so its nearest side-band vertex to the wheel centre is 0.90–0.99 R on GTR/Golf 83 (inside the tyre
    radius) yet that is hidden inner geometry; outer-arch lip filtering to |x| > 0.86·half-width is needed to grade a
    visible gap. My raw nearest/lip ratios (0.90–1.16 R across 10 cars) are **not** a validated arch-gap number and are
    recorded only to warn against measuring the visible gap from all shell vertices. *(Evidence: `fit_metrics.json`
    `arches`; scripts `fit_metrics.py`.)*
13. **Two-wheel-per-axle rules from bone data:** all four wheel bones exist (`whl_0..3`) even for cars with no skirts or
    spoiler; a missing part family means no resource files (e.g. RX7/Solstice no `skirts*`, Focus/Riviera no `spoiler*`,
    bike only `bike_*` parts) — menus hide the category rather than showing an empty slot (`tune/garage` layouts,
    prior report). A generator audit should treat "slot absent for this car" as valid and flag only a slot that is
    offered but has no geometry or no anchor. *(Evidence: `parts.json` file lists; `bodies.json` bones.)*

## 3. Wheels, rims, tyres, brakes (176 rims, 17 brake dirs, 2 tyres)

14. **Unit wheel space confirmed for all shared wheel assets:** rim (and tyre) meshes live inside a unit sphere
    radius 0.5 (y/z ±0.5), width 0.5 along X (x ±0.25), **show face toward -X** (rim xmin extends to -0.311 while xmax
    ≈ +0.25; brake rotor at x -0.187..+0.002, caliper x -0.19..+0.13). All 176 rim bounds fit y/z within ±0.518.
    Rims have 1–4 models and 1–5 geometries, 1,886–8,642 triangles (median 6,381; aftermarket median 6,374, stock
    5,872). *(Evidence: `rims.json`; `resources/rims/*/body_lod_0.xrsc`.)*
15. **Rim width and dish vary per style and affect fitment/protrusion.** X-extent: median 0.503 unit, 54 distinct
    widths — 55 normal rims span 0.4995–0.5654, plus one extreme narrow/offset rim `whld_stk_chv_impala_64`
    (x -0.302..-0.182, only 0.120 unit wide, sitting outboard toward -X); 58 rims are asymmetric in x (face protrudes
    toward -X beyond -0.25: min -0.311, e.g. `whl_am_amer_razor` -0.293, `whl_am_tis_tis12` -0.280, `whl_stk_dge_challenger_06`
    -0.280), i.e. deep-dish/lip styles stick out up to **0.06 unit** (≈3 cm at a 20" wheel scale). A +size or
    offset/poke audit must use the actual rim mesh xmin, not just ±0.25. *(Evidence: `rims.json`.)*
16. **Rim materials are simple shared shader pairs; geometry carries vertex-baked shading in `colour0`, not masks.**
    150/176 rims use 2 shaders, 23 use 1, 3 use 3 (hashed `0xab0115fa`, `whld_am_tis_tis13`, `whld_am_tis_tis14`).
    Sample rim `.xtp`s: `whl_am_tis_m303` = `RimMain → T:/mc4/art/veh/materials/default_mtl/rim_spokeB.mtlgeo` +
    `RimBadge → rim_shinytrim.mtlgeo`, one 256×256 DXT5 atlas `whl_am_tis_m303.dds`; `whl_am_volk_gtc` =
    `RimMain → rim_lugs.mtlgeo`, `RimBadge → rim_spokeBtrim.mtlgeo` (256×256 DXT5); `whl_stk_nsn_skyline_99` =
    128×128 DXT1 + same shader pair. Shader constants include 4.5, 0.05–0.07, 0.625, 3.0 (rim gloss/specular; exact
    semantic not in data). Geometry channels are `position/normal/colour0/texcoord0/texcoord1` (+tangent on 4);
    `colour0` R is a continuous 0–236 baked-shading gradient (some rims all 255) uncorrelated with radius or part, so
    it is **not** a per-channel (Spoke A/B/Lip) mask — those 3 channels are runtime material/color choices (30 menus
    per prior UI report). Typical second model (82 tri ring at radius 0.457, x -0.17..-0.15) is the lip/badge insert.
    **(inferred on channel mapping; shader names/files are decoded.)** *(Evidence: `res.py` xtp decodes; `rims.json`.)*
17. **Tyre model fixes the maximum rim radius ratio.** `tir_car/body_lod_0.xrsc` (646 v, 800 tri) and `tir_bike` (891 v,
    1,280 tri) are unit radius 0.500, width 0.500 (bike ±0.2534), radial span **0.4057–0.5001** → bead ratio
    `r_min/r_outer = 0.8114`. So the tyre mesh stops at 81 % of the outer radius; a rim/brake larger than ~0.81 R
    can only work if the game scales or hides the tyre bead. Tyre model `.xtp` has a single shader `WheelRubber →
    rim_tiretread.mtlgeo` with no diffuse in the model pack; the 16 tyre looks are separate `.xwt` texture packages
    (12 car: `tir_car_bfg_kdw_blk`, 7 BFG RTA colours incl. white/white-outline/red-outline/yellow/outline, 4 Pirelli
    PZero blk/corsa/nero/rosso; 3 bike; 1 dummy; the 15 real sets are 786,432 B expanded each, the dummy 8,192 B).
    *(Evidence: `tires.json`,
    `resources/tires/models/tir_car/{body_lod_0.xrsc,tir_car.xtp}`; inventory records `resources/tires/textures/*.xwt`.)*
18. **Brakes are unit-space too and extend 18 % beyond the rotor radius.** Generic `brk_car_brembo_*` / `brk_car_projmu_*`:
    rotor model 2 = disc radius 0.500 (x -0.1875..+0.0015); caliper model 1 radius **0.558–0.589** (larger
    `*_lrg_*`/projmu variant 0.597, x to -0.33); `brk_car_base` caliper 0.558. Bike calipers only 0.35–0.39. Bones
    `root` + `rotor_jnt`. Textures: 256×64 caliper-logo DXT5, 256×256 drilled/slotted rotor DXT1, 256×256 rotor
    spec DXT5; shaders `BumpSpecAlpha → brk_caliperlogo.mtlgeo`, `WheelBrakeRotor → brk_rotor.mtlgeo`.
    **(inferred)** if brakes scale with rim radius `r_rim`, caliper radius = 0.589–0.597 `r_rim`; requiring the caliper
    to stay inside the tyre (`≤ R`) gives `r_rim/R ≤ 1/0.597 = 0.81–0.85`, matching the tyre bead ratio. Existing
    2-5 Racer caliper code uses `Sector(r*0.5, r*0.84, …)` inside a rim of radius `r` (`CarKit.Wheels.cs:248`) — both
    MCLA data and 2-5 Racer agree the caliper must be checked against rim/tyre radius. *(Evidence: `brakes.json`,
    `brk_car_brembo_drilled.xtp` shader decode.)*
19. **Wheel-choice catalog vs physical radius (fit rule).** MCLA catalog options (prior data report §3.2, from
    `tune/garage` files): rim sizes 15–22", tyre profiles 55–75 step 5, widths 225–285 step 10 mm. Using the
    conventional fit equation `R_tyre = rim_inch·12.7 + width_mm·profile/100` and comparing with the car's
    `axle_y` (0.303–0.419 m): only **0–20 of the 280 combinations** land within ±1.5 % of the car's wheel radius
    (GTR 20, Camaro rear 19, XLrv 18, Golf 83 14, Corvette rear 11, Camaro front 8, Corvette front 4, S5 4, RS4 2,
    Murciélago **0** because the smallest 15"/225/55 combo is 314.2 mm > its 308.7 mm radius). Most catalog
    combinations would be 3–35 % oversize if applied with fixed axle height. Therefore MCLA likely keeps outer radius
    or clamps/hides (runtime formula not decoded — **open**); for 2-5 Racer the auditable rule is: accept a
    (rim, profile, width) triple only if `0.95 R ≤ rim_inch·12.7 + width_mm·profile/100 ≤ 1.03 R` and
    `rim_radius ≤ 0.81 R` (tyre-bead/caliper limit; 22" needs R ≥ 345 mm, so it is feasible on GTR 369, Golf 83 356,
    300C 361, XLrv 352, LR HSE 419, but not on Murciélago 309, Focus 303, RX7 314, RS4 318, S5 323).
20. **Wheel width vs fender flushness (derived, geometry-verified).** With the shared tyre width 0.5 unit scaled to the
    chosen width, outer tyre face = `track_half + width/2`. Flush width `= 2(shell_half_width - track_half)`: GTR
    283 mm (285 option flush to the millimetre), Camaro 327 (285 → 2.1 cm inside), Golf 83 312 (285 → 1.4 cm inside),
    S5 344, Murciélago front 436 / rear 356, XLrv 316, Focus 274, RX7 290, Chevelle 408, LR HSE 328. So on most MCLA
    cars the widest 285 mm option is flush or slightly tucked, and **no option pokes beyond the fender** except on
    Focus (285 would exceed 274 by 1 cm) if width maps in mm — consistent with "offset" not existing in MCLA (it offers
    width, not offset; prior data report). For 2-5 Racer, which has both width and offset (+ up to 3 voxels push,
    `CarKit.Wheels.cs:21-23`), test: `track_half + tyre_width/2 + offset ≤ shell_half_width + 0.01 m` for a "flush"
    grade, and reject `poke` unless the user chose an offset style; camber tilts the top inward by
    `sin(camber)·R` (0.06–0.26 rad in `Stance.CamberAngle`) — must stay inside the arch/liner and the rim face must
    not cross the fender.

## 4. Materials, paint, vinyl, lights and tint

21. **MCLA uses a fixed shared material vocabulary, not per-part textures.** GTR vehicle pack
    `resources/vehicle/vp_nsn_gtr_08/vp_nsn_gtr_08.xtp` (type 83, 55 shaders, 40 textures) maps shader indices used by
    model files to `.mtlgeo` material definitions. Key entries:
    - `CarPaintCustomizable → default_mtl/ext_carpaint.mtlgeo` (bucket 0, **zero texture params**; constants 4.0,
      `[0.5,1.0,0.5,1.0]`, `[4.5, 0.013, 0.625]`, `[0.23, 0.26, 0.28]`) — paint colour/finish is a runtime uniform, no
      car livery texture. Interior variant `int_carpaint`.
    - `CarbonFiber → ext_carbonfiber.mtlgeo` (constants 0.03, `[0.0775,0.7925,0,0]`; UV weave `tmp_carbon_fiber.dds`);
      `Chrome/ext_chrome`, `BrushedMetal/susp_brushedmetal`, `BumpSpec/ext_mattetrim`, `blackmatte/int_matteblack`,
      `Grill/ext_shinygrill`, `GrillOpaque/ext_shinygrillopaque`, `BumpedAlphaChrome/ext_chromebadge`,
      `BumperSubframe/ext_substructure`, `Underbody/ext_underbody`, `EngineBay/ext_enginebay`.
    - Glass: `CarGlass → ext_glasshl_r.mtlgeo` (bucket 2, no textures), `BlackOpaqueGlass → ext_glassopaque.mtlgeo`
      (constants 5.0, 0.25, 1.0), `bumpedglass → ext_glasshlbump_r.mtlgeo` (bucket 3, texture 512×512).
    - Lights: `CarLight → light_reflector_y.mtlgeo / light_thirdbrake.mtlgeo` (bucket 0; texture 0x8ac11cb0 +
      0xe4ec3780; constant 0.025), `LicensePlate → ext_shinyplate.mtlgeo` (constants 0.125, 8.0, 1.0).
    - Interiors: `InteriorTrim` (`int_leatherA/B/C`, suede, cloth, carpet, plasticsmooth, plasticbump, speakergrill),
      `InteriorTexturedEmissive` (`int_glowtrim`, `shr_tach_glowtrim`), `InteriorTrimAlpha` (logo leather), `Chrome`
      (`int_chrome`), `BrushedMetal` (`int_brushedmetalA`).
    *(Evidence: xtp decode printed by `scripts` in scratch; `materials.json`.)*
22. **Area-weighted material mix shows what "looks bolted-on" is not: even MCLA's painted parts are 30–50 % non-paint,
    and those non-paint faces are what makes kits read as bumpers/kits instead of painted boxes.** GTR exact shares
    (triangle-area %, `materials.json`):
    - `bumper_f0..4`: CarPaint 30.9–39.3 %, Underbody 23.6–27.5 % (hidden/back faces), blackmatte 14.8–30.4 %,
      CarbonFiber 0–7.5 %, Grill/GrillOpaque 0–9.4 %, BumpSpec (rubber/plastic) 0.4–7.8 %, CarLight 0.4–0.6 %.
    - `bumper_r0..4`: CarPaint 29.7–49.2 %, Underbody 18.4–25.7 %, blackmatte 13.1–16.7 %, BumpSpec 0–22.3 %,
      CarbonFiber 0–15.5 %, LicensePlate 1.2–1.4 %, CarLight 0.3–0.6 %.
    - `skirts0` (stock): Underbody 70.4 % + BlackOpaqueGlass 25.4 % (black plastic trim, **no paint**); `skirts1..4`:
      CarPaint 27.7–31.4 %, Underbody 64.3–67.8 %, blackmatte 4.3 % (painted overlay on sill).
    - `hood0..4`: CarPaint 85.8–99.2 % (hood3 has CarbonFiber 13.0 %, hood4 Grill 12.1 %, hood2 Grill 3.5 %).
    - `spoiler0..4`: CarPaint 96.6/98.5/100 % or CarbonFiber 89–93.9 %; `spoiler_wide0` 70.4 % paint + 29.6 % carbon.
    - `exh_pipe0..5`: Chrome 46.2–96.1 %, BumpSpec 0–49.1 %, BrushedMetal 0–96.6 % (pipe0 brushed, pipe1/4 chrome,
      pipe2/5 chrome+black tip, pipe3 mix).
    - `headlight0..4`: Chrome 0.6–34.6 %, CarGlass 18.7–33.8 %, BrushedMetal 12.3–27.4 %, BumpSpec 0.6–28.8 %,
      CarLight 4.5–18.0 %, CarbonFiber 0–19.9 %, bumpedglass 2.3–9.2 %. `taillight0..4`: CarLight 27.5–52.0 %,
      BrushedMetal 41.2–63.1 %, bumpedglass 30.6–36.3 %.
    - `widebody0`: CarPaint 30.3 %, blackmatte 21.4 %, Underbody 20.6 %, CarbonFiber 16.9 %, CarGlass 5.3 %,
      lights/grille/trim remainder (includes all lights/windows in the shell). `door_*` 93.8–94.1 % paint.
    Across the 10 decoded vehicle packs: the top material of all 33 hood files is CarPaintCustomizable and all 9
    widebody files are paint; skirts are top-classified Underbody on 23 files vs paint on 8; headlight top materials
    are BumpSpec/Chrome/CarGlass/CarbonFiber/brushed (no single recipe). *(Evidence: `materials.json`; all 10 `<car>.xtp`.)*
23. **Paint-shop coverage is per panel group, not per mesh.** MCLA's paint areas are body/doors/hood/front bumper/rear
    bumper/skirts (`paint.sc.xml`, prior report), and geometry confirms each panel is a separate mesh with a
    `CarPaintCustomizable` shader region that can be recoloured independently while trim/glass/lights keep their own
    shaders. In 2-5 Racer the analogous contract is `Builder.Flags = 128` ("paintable, factory colour") in
    `csharp/src/Racer.Game/Render/CarKit.cs:83-88` + `CarProjector` — audit that (a) every body-coloured surface of
    each aftermarket kit (bumpers 28–60 %, skirts 28–100 %, hoods 86–100 %, widebody 25–44 %, spoilers 0–100 %)
    follows the current paint colour **and finish**, and (b) trim faces (grille, splitter, diffuser, carbon, black
    plastic) are deliberately non-paint and keep contrast under all finishes.
24. **Vinyls are 2D layers projected onto five body-view canvases with per-car normalized transforms.** The disc has
    890 vector shapes in 23 categories and 64-layer presets (prior data report §3.3); the geometry side that matters
    for fitting is in `tune/garage` camera files: **152 files** carry `Top/Left/Right/Front/Rear VinylDefaultPos` +
    `VinylDefaultScale`. Scales are normalized UV units: Top scale 0.05–0.102 (12 distinct), Left/Right 0.066–0.107
    (7 distinct), Front 0.04–0.12 (46 distinct), Rear 0.04–0.12 (44 distinct); positions shift per body view
    (Left y -0.0455..0, Right x -0.03..0.14, Top x -0.36..0.17, sample `tune/garage/0xbf38576e`:
    `TopVinylDefaultPos 0.034423828 0`, `TopVinylDefaultScale 0.079956055 0.079956055`,
    `LeftVinylDefaultPos 0.00099658966 -0.03137207`, `FrontVinylDefaultScale 0.064880371 0.070800781`,
    `RearVinylDefaultScale 0.071411133 0.081481934`). Per-shape aspect/mirror flags live in
    `tune/vehicle/vinyl_aspect_ratios.list` (785 flags parsed: 566 `1`, 219 `0`). So: **one livery/preset must be
    authored in normalized view space and re-fitted to each car's silhouette** (the per-car defaults show MCLA
    tunes the canvas per car); an audit should test vinyls on extreme aspect ratios (kei vs SUV vs supercar) for
    wrap/seam continuity on left/right/top/front/rear and for staying inside the body mask. *(Evidence: `tune/garage/*`
    parse; `tune/vehicle/vinyl_aspect_ratios.list`; prior `iso-mcla-data.md` §3.3.)*
25. **Window tint and lights are material-level, not geometry.** No tint or lens meshes exist (prior data report);
    `colors.sc.xml` drives window tint levels 1–10 (`Tint_1..Tint_10`: STOCK, LEVEL 1–8, FULL) plus 40 tint colours.
    Geometry separates `CarGlass` (windows, bucket 2), `BlackOpaqueGlass` (opaque black glass/grille inserts,
    bucket 0), `bumpedglass` (lens outer glass, bucket 3) and `CarLight` (emissive reflector, bucket 0). Headlight and
    taillight *styles* are mesh swaps (`headlight0..4`, `taillight0..4`) inside a fixed socket envelope (claim 8),
    each mixing reflector/emitter/glass/chrome/trim. So tint changes must target only window-glass faces, never
    `CarLight`/`bumpedglass` lens faces, and headlamp/taillamp tint (if implemented) should be separate from window
    tint; a smoke test should verify lamp glow survives tint level 10. *(Evidence: GTR shader/bounds decode; prior
    `iso-mcla-ui.md` §4.7.)*

## 5. Limits and open items

- Only 10/65 player packages were fully decoded; 8 more had shell + main parts. Results for other body types
  (pickup/van/bike other than Ducati 999R) are extrapolated from the 18-car spread; the SUV (`vpd_cad_xlrv_08`,
  `vpd_lr_hse_08`), hatch (`vp_vw_golf_83`, `vp_vw_scirocco_88`), compact (`vp_frd_focus_04`), roadster
  (`vp_pon_solstice_06`), classic muscle (`vpd_chv_chevelle_70`, `vpd_buk_riviera_63`), modern muscle
  (`vp_chv_camaro_06`, `vp_dge_challenger_06` not decoded), supercar (`vp_lam_murcielago_06`) and bike
  (`vp_duc_999r_06`) are represented.
- Runtime attachment/scale formulas (which bone each slot looks up, rim/tyre scale vs. chosen dimensions, caliper
  scaling, rim material channel mapping, `colour0` meaning) are **not** in the disc data read here; all such items
  are marked inferred. `tune/garage` hash-to-car mapping and `.xcc` layout remain open from prior reports.
- I did not decode audio/music archives, PS3 build, or textures' pixels (only texture dictionary metadata:
  format/size/hash/name). No render or z-fighting test was run against the game engine.

## Actionable for 2-5 Racer audit

**Geometry/fit checks to add to the audit harness** (compute from `CarKit` composite vertices + `fit.json`/`fit` data;
thresholds are from the MCLA measurements above):

1. **Slot-envelope checks (catches gaps/floating/vanishing):** per car and per slot family, compute world bbox of
   every option. Require:
   - hoods: identical footprint across styles (width = 0.78–0.88 × body half-width; front edge within -0.25..+0.03 m of
     shell front; top delta ≥ 0),
   - bumpers: half-width ≤ 1.0 × shell half-width (aim 0.97–0.99, allow 1.03 for wraparound), ≥ 0.06 m overhang beyond
     fender shell front/rear, one face fixed across styles (variants vary depth/height only),
   - skirts: length 0.60–0.75 × wheelbase (or arch-to-arch minus 0.02–0.08 m), width 0.95–0.99 × shell half-width,
     bottom within ±0.03 m of sill, ends clear of tyre circles by 0.02–0.08 m,
   - lights: outer socket envelope constant across styles (spread < 0.01 m laterally, < 0.02 m vertically),
   - spoilers: deck-type trailing edge within ±0.05 m of tail, roof-type explicitly labelled; free shape otherwise,
   - symmetry: `|xmin + xmax| ≤ 0.005 m` for all default kit parts unless an authored single-sided part is expected.
2. **Wheel/stance fit validator** (upgrade `Stance`/`BuildWheels` audit):
   - rim/tyre: `R = axle height` (or `fit.Wheel.R`); accept a rim style/size only if `rim_radius ≤ 0.81 R`
     (tyre bead/caliper limit; also `caliper_outer ≤ R - 0.03 m`), and if modelling plus-size, require
     `rim_inch·12.7 + width_mm·profile/100 ∈ [0.95R, 1.03R]` (currently 2-5 Racer rim size is a 0–4 style index on a
     clamped range `CarKit.Wheels.cs:111-122` — add the same guard for `Build` sheet diameters/widths, which can be
     arbitrary mm);
   - width/offset: `flush = 2(shell_hw - track_half)`; flag as poke if `tyre_outer > shell_hw + 0.01 m`, as buried if
     `< shell_hw - 0.05 m`; check `AxleOffset` (`CarKit.Wheels.cs:69-76`) never pushes a wheel beyond fender +0.01 m
     with max offset + width (3 voxels push + 1.9 voxels extra width is ~5 voxels = 14 cm — likely pokes on narrow cars);
   - camber: top-of-tyre inward shift `sin(camber)·R`, require top remains inside the arch opening and the wheel does
     not intersect inner liner/suspension; test max camber style 4 (0.26 rad) on the lowest-clearance cars;
   - ride height: assert minimum sill/part z after `Drop` ≥ small positive ground clearance (MCLA sills go down to
     0.107 m; 2-5 Racer's 5-voxel/14 cm drop on a low-sill car must be clamped per car); wheels must still touch y=0.
3. **Material/paint coverage checks:** for each generated part style compute area fraction by material class and
   compare with the MCLA mix: bumpers/skirts need 25–60 % body-paint (or 0 % for a deliberate black-plastic stock
   look) plus ≥ 15 % trim/grille/carbon/underbody variation; hoods ≥ 85 % paint (or a clearly carbon style); widebody
   ≥ 30 % paint; exhausts ≥ 90 % chrome/brushed. Confirm painted faces follow all body-paint finishes/fades and that
   non-paint trim stays contrasting (no "whole part one colour" bolted-on look). Flag any part with 0 % paint that is
   not an explicit carbon/plastic style, and any paint that does not track a colour change.
4. **Attachment-socket checks (exhaust/lights/widebody):** in 2-5 Racer exhaust tips are placed from fit coords; add
   the MCLA pattern — have each rear bumper style expose 1–2 exhaust socket anchors (left/right x, y, z + rotation)
   derived from its cut-out geometry, attach tips there, and verify tip origin is inside the cut-out with no gap
   > 2 cm and no penetration > 2 cm; same for fog/amber/turns (front bumper) and reverse/third-brake (rear bumper).
   When widebody is applied, re-derive light and exhaust anchors from the inflated shell (MCLA widebody shells carry
   moved `hl_*_wide` / `exst_wide*` bones) and verify the old anchors are not reused.
5. **Random sampling + Jev rubric:** sample cars stratified by body archetype (use `fit` metrics: wheel radius, shell
   half-width, sill clearance, hood/shell ratio, wheelbase; include the extremes — lowest sill, largest wheels, cab-
   forward small hood, widebody DUB shells). For each sampled car render the turntable contact sheet (`--parts` /
   `PartsSheet`) in front-3/4, side, rear-3/4 and wheel close-up (MCLA part-focused cameras: `Frontbumper`,
   `RearBumper`, `SideSkirt`, `Hood`, `Spoiler`, `Wheels` height 0.45/dist 2.95/FOV 64°, from prior UI report §5.1).
   Grade with binary questions: (a) part touches/overlaps body silhouette in depth (no visible gap), (b) no
   penetration/z-fighting into shell, (c) sits flush/symmetric across the centreline, (d) paint matches body
   colour/finish at the seam with non-paint trim visible, (e) wheel sits inside arch with believable sidewall/rim/
   brake proportion, (f) exhaust/lights aligned to cut-outs, (g) no part disappears into the body from the intended
   view. Log failures with the taxonomy: surface gap, floating, penetration/z-fight, vanishing/occluded, poke/
   bury, wrong proportion, colour/material seam mismatch, asym, wheel clipping, socket misalignment.
6. **Micro-fixes suggested by the data (optional polish):** give 2 of 5 hood styles a carbon/vent insert (hood3
   carbon 13 %, hood4 grille 12 %); make 2–3 of 5 spoiler styles carbon fibre (MCLA spoiler1/2 89–94 % carbon) and
   keep the rest body paint; stock skirts black plastic / aftermarket skirts body-paint overlay (2-5 Racer has kit
   colour; add a "stock plastic" swatch); rim styles with a deliberate lip dish (x-face protrusion up to 0.06 unit)
   and channel material finish; exhaust finishes brushed → chrome → chrome+black tip across styles; add per-part
   camera presets and a tint test that only affects window glass faces, not lamp lenses.
