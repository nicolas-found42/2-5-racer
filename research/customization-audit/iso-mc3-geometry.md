# Midnight Club 3: DUB Edition Remix (PS2) — part geometry, wheels, materials and attachment (ISO scout)

Research sub-agent report, slug `iso-mc3-geometry`, 2026-12-20. Focus: how MC3's cosmetic parts are shaped, sized and
attached to each car, and what concrete measurements or audit checks can be extracted or imitated in 2-5 Racer's
procedural part system (`CarKit*.cs`, `CarFit`, `CarShade*`). Read-only scouting; no repo code was edited.

**Provenance and verification.** Disc: `/Users/nicolas/Documents/github/frankenrace/reference/mc3.iso`
(8,539,963,392 B, PAL `SLES_537.17`), opened read-only via `carmodels/tools/mc3_archive.py` (`CookedDisc` +
`DaveArchive`) and the existing `carmodels/games/midnight-club-3-remix/cars/` extraction (94 vehicle carriers,
shared vehicle resources) using `mc3_pck.py`, `mc3_materials.py`, `mc3_wheels.py`. Byte identity with the supplied ISO
was re-checked for the measurements below: `ASSETS.DAT` member `vp_350z_04.dat` (ordinal 18321, 1,843,200 B, SHA-256
`e4bb61d38affc565…`) equals the corpus carrier; shared `resources/vehicle/rim.ppf` (ordinal 6480, 11,528,192 B, SHA-256
`9b5b2f501696c2ca…`), `tire.ppf` (ordinal 6484, 3,076,096 B), `decal.pck` (ordinal 6471, 199,456 B) and `brake.ppf`
match the two/one corpus copies read. All geometry numbers below are decoded from these native PCK/PPF bytes; nothing
was rendered. Scratch scripts and raw JSON are in
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-mc3-geometry/` (`measure_parts.py`,
`parts_raw.json`, `rims_raw.json`, `tires_raw.json`, `brakes_raw.json`, `skeleton_summary.json`).

Notation: **car space** = metres, **−Z = nose, +Z = tail, +X = right, +Y = up** (measured: front-bumper vertices of 350Z
span z −2.14…−1.55 while rear-bumper vertices span z +1.56…+2.20; note this contradicts the "+Z = nose" guess in
[`iso-mc3-ui.md`](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/iso-mc3-ui.md), which inferred
the axis from garage cameras only). Wheel joints corroborate it (`whl_0/1` at z −1.315, `whl_2/3` at z +1.315 for 350Z).

---

## 1. How parts attach: per-car option bones + authored car-space meshes

1. **Every selectable body part is a separate car-space mesh bound to a bone under a slot-parent bone.** Parsing 21
   representative carriers (`vp_350z_04`, `vp_eclipse_04`, `vp_supra_98`, `vp_lancer_04`, `vp_srt4_04`, `vp_is300_04`,
   `vp_jetta_03`, `vp_golfr32_04`, `vp_d_sportconcept_05`, `vp_d_cobalt_05`, `vp_d_scion_tc_05`, `vp_skyline_02`,
   `vp_h2_03`, `vp_hummer_02`, `vp_ext_03`, `vp_charger_69`, `vp_belair_57`, `vp_gto_70`, `vp_corvette_68`,
   `vp_z28_81`, `vp_cl500_04`) gave 2,032 external `.mesh.pck` option meshes referenced by high-LOD parts. Each
   high-LOD part has name + bone index; its parent bone is the slot (`bmpf_bone`, `f_bumpers`, `bumf`, `f_bump`,
   `bmpf`, `f_bump` for front bumpers; 30+ slot-parent spellings appeared in the 21 cars, 6 for front bumpers
   alone), and option bones carry
   `local_position = (0,0,0)` (e.g. every 350Z `splr_bone` child, `charger_69` `f_bump` children). Geometry is
   therefore authored in vehicle space against that car's shell, not placed by transforms [DATA:
   `vp_<car>/manifest.json` members + main `<vp>.pck` skeleton/parts read with `mc3_pck.read_vehicle`].
2. **Options meet the body at a shared seam plane.** For 350Z: every one of 20 front-bumper options ends at
   z = −1.55, exactly the stock bumper's rear plane; all 11 front bumpers span y 0.12–0.65 (stock y 0.15–0.65). Across
   the 12 tuner cars, front-bumper options extend the **rear** face by 0.00 m (p50) and never more than 0.02 m, while
   the **nose** moves −0.182…+0.049 m relative to stock. Rear bumpers similarly keep the forward plane fixed and
   extend the tail by up to +0.114 m (Bel Air) / +0.086 m (Jetta) / +0.079 m (350Z). This is MC3's attachment rule:
   one fixed mating surface per slot, variation only on the outer skin.
3. **Most options are full replacements; a minority are partial bolt-on overlays.** Bounding-box overlap with the
   stock part: 313/321 front options (98%) cover ≥60% of stock longitudinal extent (median x/y/z coverage 1.00/1.00/1.00);
   302/315 rear options (96%) likewise (13 partials). Partial examples: `vp_charger_69` `f_bump` option
   `vroot_f_bump_mbumf8_…_geo.mesh.pck` spans only y 0.34–0.63, z −2.54…−2.32 (a grille/valance insert on the stock
   y 0.34–0.56, z −2.53…−2.32 plane); `vp_h2_03` `r_bumpers` stock `sbumr_stk_h2` is a 0.49×0.10×0.00 m strip at
   z 2.39 and options sit within +0.04 m of it. `vp_cl500_04` pairs each main bumper option with `_blackout_bumfN`
   (26–36 tris) and `_fogs_bumfN` (60 tris) sub-meshes (visible in `vp_350z_04`-style parents' children), and
   `vp_gto_70` / `vp_z28_81` pair `_nameplate` / `_grillbadge` quads (2–4 tris) with the bumper. Of all 4,135
   `.mesh.pck` members across 94 carriers, 3,038 are base `_geo` meshes; 91 `_lod_`, 28 `_plate`, 22 `_blackout_`,
   7 `_grillbadge`, 3 `_fogs_`, 3 `_nameplate`, 2 `_smoke_` variants.
4. **Parts carry their own attachment sockets as child bones.** Across all 94 carriers there are 3,989 sub-bones under
   option bones in 80 cars. Most frequent patterns (digits collapsed): `bumrN_extN` 394 (exhaust-tip sockets per rear
   bumper), `fog_N` 390, `brake_N` 384, `ext_N` 383 + `extN` 23 (rear/side exhaust), `rev_N` 304, `nitro_N` 231,
   `tail_N` 170, `amber_N` 100, `bumfN_fogN` 86, `exstN` 84. Examples: 350Z `bumr3_ext0/1`, `bumf4_fog_0/1`;
   `vp_belair_57` `f_bumpers/mbumf_stk_rkstrsd_bel57 → fog_0/1` at (±0.492, 0.530, −2.214), option
   `mbumf1_rkstrsd_bel57 → fog_2` at the same point; `vp_charger_69` `f_bump/mbumf4 → fog_1/2` at (∓0.142, 0.467,
   −2.567) and `mbumf8 → fog_3/4` at (∓0.31, 0.572, −2.565); `vp_h2_03` all `f_bumpers` children share fog sockets
   at (±0.623, 0.832, −2.376…−2.422) while its `r_bumpers` children share `ext_0/1` at (±0.478, 0.499, 2.364).
   Lesson: per-option **detail anchors** (tips, fogs, lamp sub-bones) move with the part, and identical coordinates
   are reused when the feature does not change.
5. **Symmetry is a hard authoring invariant.** For all 21 cars, non-add-on option meshes are mirror-symmetric about
   x = 0: |minX + maxX| ≤ 0.004 m (median 0.000 m); 350Z front options x ∈ [−0.91, 0.91] etc. Outliers are only
   single-side add-ons (nameplates, badges, single exhaust exits) and one 350Z option containing an asymmetric
   detail (`sym 0.644 m`).
6. **Ground clearance / envelope.** Lowest option geometry sits at y = 0.06 m (350Z `bumf6`, a deep lip) up to 0.15 m
   (stock bumper); side skirts bottom y = 0.13–0.19 m; wheels' joint height equals wheel radius (350Z joint y 0.324;
   default front tyre height 0.666 m → radius 0.333 m). No option drops below y = 0 on the sampled cars.

---

## 2. Body-kit mesh measurements (concrete targets and tolerance bands)

Measured from decoded option meshes (positions, strip topology, material IDs). "Stock" = the `_stk_` mesh under the
same slot-parent. Tri counts are flat-shaded VIF triangles (no bevels: faceting carries detail).

| Slot (21 cars) | Options w/ >10 tris | Tris median [p10–p90] | Stock-relative geometry change | Ground/material signature |
|---|---:|---|---|---|
| Front bumper | 321 | 516 [322–686] | Nose −0.182…+0.049 m vs stock (12 tuners; all 21 −0.33…+0.185 incl. add-ons), median ≈ −0.08; rear plane fixed (≤+0.02 m); width +0.00…+0.13 m; y top unchanged (0.55–0.82 by model) | `carpaint` 94%, `black_matte` 96%, `lit_textured` 85%, emissive headlight 28%, `chrome` 26% |
| Rear bumper | 315 | 494 [316–748] | Tail +0.030…+0.114 m (most cars); forward plane fixed; a few include diffuser/exhaust cutout extensions (Bel Air up to +0.556 m bounds from integrated piece) | `carpaint` 95%, `black_matte` 90%, `lit_textured` 78%, `licenseplate` 64%, reverse/brake emissive 25%/13% |
| Side skirts | 311 | 190 [72–252] | Outward width +0.007…+0.101 m per side; longitudinal span ≈ 0.70–0.73 × wheelbase for tuners (0.14–0.18 × for classics whose skirt is rear-quarter-only); y 0.13–0.38 | `carpaint` 96%, `black_matte` 42%, `aa_trim` 25%, `lit_textured` 13% |
| Hood | 192 | 172 [106–250] | Top rises +0.028…+0.200 m (Bel Air 0.200, Charger 0.162, Z28 0.203); plan footprint identical to stock; some include vents/scopes | `composite_material_wrapper` 97% (carpaint+carbon wrapper), `black_matte` 84%, `carbon_fiber` 8%, `chrome` 7% |
| Spoiler | 287 | 196 [88–248] | Top rises +0.095…+0.292 m (350Z +0.292, IS300 +0.286, Eclipse +0.270); y top approaches/exceeds body top (350Z 1.15 vs 1.31; Eclipse 1.22 vs 1.26; Lancer 1.31 vs 1.47) | `carpaint` 60%, `carbon_fiber` 49%, `aa_chrome` 26%, `black_matte` 15%, `chrome` 7% |

(Tri brackets are 10th–90th percentile of option meshes, not the absolute min/max; absolute ranges noted in §2 text.)

7. **Colour blocking is in the mesh, not per-part paint.** Front/rear bumpers are 90–96% body-painted but almost
   always carry a dark lower/grille material and a textured insert (85%/78% `lit_textured` for grille mesh, intakes,
   exhaust surrounds). Side skirts are usually body colour + dark sill/trim. Hoods are composite `carpaint`/carbon
   wrappers with separate dark vent material. Spoilers split roughly evenly between body-colour and carbon-fibre
   (49% carbon) with `aa_chrome` mounts/struts in 26%. [DATA: per-part draw material IDs joined to
   `read_material_table` shader categories; composite wrappers per `research/midnight-club-3-remix-textures.md`.]
8. **Vertex colours are neutral, not paint.** Across 350Z option draws, per-vertex RGB averages 0.50–0.52 with range
   0.39–0.60 regardless of material category (`carpaint`, `black_matte`, `lit_textured`, emissive), i.e. ~128/255
   PS2 neutral with small baked variation; all colour comes from shader/material/texture. Each vertex stores normal,
   UV (u,v in 1/4096 units) and flags; flat face normals are oriented per triangle.
9. **LOD discipline.** Rims (below) drop from ~842 high tris to ~200–390 middle and ~60–80 low while keeping identical
   bounds. Body option meshes are high-LOD only; 91 `_lod_` members exist across carriers. For 2-5 Racer's voxel
   mesh this argues for keeping the full-detail part at garage distances and relying on flat-shaded silhouette
   fidelity rather than extra hidden geometry.

---

## 3. Wheels, rims, tyres and brakes — extracted sizing rules

Decoded from shared PPFs via handle library `/resources/vehicle/decal.pck` (`ASSETS.DAT` ordinal 6471; collections at
+0x28 rims, +0x2c 8 tyre profiles, +0x34 brakes, +0x38 exhausts, +0x30 bike tyres), `rim.ppf` (6480), `tire.ppf` (6484),
`brake.ppf`.

10. **All 183 rims share one normalized envelope: diameter = 1.0 native unit (radius 0.500), y/z span 0.988–1.043.**
    Axle axis = X. Width across all 183: **0.500–0.674** native, median **0.505**; 93 rims are 0.500, 50 are 0.510,
    remaining 40 are 0.52–0.67 (deep-dish/wide-lip designs). Mesh centre offset in X ranges 0.000 to −0.064
    (concave/dish bias toward −X); y/z centre within 0.006 of 0. High-LOD triangles **383–1,584, median 842**.
    Materials: 141/183 combine `black_matte` + `default_shiny` + an unclassified page material (barrel/spokes),
    36 are single-material (`unmapped` in this reader), 6 `black_matte`+one. LOD example rim 0: 966 → 386 → 80 tris
    (high/mid/low) with identical bounds (low y/z 0.951 vs 1.000); rim 50: 1,270 → 314 → 78.
11. **All 88 tyre pages (8 profiles × 11 tyre models) are the same normalized shape: radius 0.500, width 0.500–0.514
    native, 178 tris.** Only geometry difference across profiles is up to 0.014 native width (0.514 for profile 0,
    0.509 p1, 0.507 p4, 0.512 p6, 0.510 p7, 0.500–0.501 others). The 11 models per profile differ only by tread
    sidewall texture/writing (names `whl_tir_bfghrch_blk`, `…_wo`, `_rl`, `_wl`, `_ww`, `_ws`, `falken`, `nitto`,
    `pirelli` in `customwheels.txt`, ordinal 15629/15628), not by silhouette.
12. **Brakes are normalized inside the rim.** 17/18 brake pages decode (18th `PF05 multi-level upload profile remains
    unresolved` in carmodels reader). The first 4 generic rotors are **radius 0.42 native = 84% of rim radius**
    (rotor Ø = 0.84 × rim nominal Ø → 8% radial clearance to rim barrel), 0.124 native thick, 81 tris; 11 pages are
    zero-width flat discs radius 0.42, 48 tris; pages 15/16 are 14/10-tri flat rings. Default state stores
    `m_brakeRotorSizes_0/1 10.000000` and `m_hasLeft/RightBrakeRotors_0/1 1`
    (`tune/vehicle/customdata/vp_eclipse_04/default.mccarcustom`).
13. **Scaling contract (units made explicit by mesh measurements).** Rim scale = [2·w, D_rim, D_rim] applied to a
    unit-diameter rim; tyre scale = [2·w, D_rim/profile, D_rim/profile] on a unit-diameter tyre, so tyre outer
    diameter = D_rim / profile and width = 0.50…0.514 × 2·w ≈ w (`mc3_wheels.read_wheel_sizing`; width table is
    9 metric widths 0.195–0.355 m, rim table 12–28 in = 0.305–0.711 m). **Consequence: only tyre outer diameter
    grows with profile; the rim keeps its own nominal diameter**, so a 20″ rim in a low profile leaves a thinner
    sidewall, and the wheel arch sees the same or larger outer diameter. Default `m_frontTireWidth` 0.195–0.326 m
    (median 0.228), `m_frontTireHeight` 0.581–0.924 m (median 0.666), `m_rearTireWidth` 0.195–0.399, `m_rearTireHeight`
    0.581–0.872 across 39 full `default.mccarcustom` records.
14. **Wheel/body fit ratios from skeleton joints + option bounds.** 350Z: wheel joints (±0.766, 0.324, −1.315) and
    (±0.766, 0.324, +1.315) → track 1.53 m, wheelbase 2.63 m, wheel radius 0.32 m; stock front bumper nose z −2.14
    → front overhang 0.82 m (0.31 × wb); side-skirt length 1.87 m = 0.71 × wb; skirt half-width 0.92 m = 1.20 ×
    track/2. Across tuners: wheelbase 2.53–2.80 m, track 1.40–1.53 m, wheel radius 0.27–0.35 m, front overhang
    0.73–1.00 m, skirt length/wheelbase 0.70–0.73, skirt half-width / (track/2) 1.15–1.27. H2: wb 3.23, track 1.77,
    radius 0.44, overhang 0.56, skirt 0.63×wb, skirt half-width 1.38×track/2. Hoods occupy the top centre band
    ±0.57–0.98 m lateral (≈ 45–55% of body half-width; e.g. 350Z ±0.71 of ±1.44) and length 1.1–1.8 m.
15. **Stance defaults are authored per car, not zero.** 39 full defaults: `m_frontCamber` −2.5° (35 of 39; range
    −2.6…0), `m_rearCamber` −1.0° (38 of 39); `m_frontTireOffset` 0.000 m in 25, −0.005…−0.047 m in the rest;
    `m_rearTireOffset` 0.000 in 30, −0.01…−0.042 in the rest; `m_rimSize` index 0–7 (mode 1). Negative offset
    values found are within 0.05 m (≈ 3 voxels at 2-5 Racer's 27.8 mm voxel) — stance changes in MC3 are subtle
    vs body kit changes of 5–18 cm.

---

## 4. Paint model, finishes and materials

16. **Paint is a shader description, not a texture.** Each full `default.mccarcustom` stores base colour
    `m_paintColor1`, finish `m_paintType` (observed 0–4; 6 finish classes exist: Gloss 16, Metallic 22, Color Shift 7,
    Pearlescent 7, Matte 12, Enamel 12 = 76 presets in `paintjoblist.txt`,
    `tune/vehicle/customdata/paintjobs/paintjoblist.txt`), a stop-list gradient: `m_numGradients` 2–8 (33 of 39 use 2),
    `m_startPos0..7` = 0, 38, 71, 105, 164, 255 for the 6-stop example (Eclipse), `m_color0..7` RGB; plus
    `m_metallicPaintHilightScale` 1.002–4.151 (median 1.25), `m_highlightSize` 0.5, `m_highlightAlpha` 1.0,
    `m_carpaintFresnelParams 0.8 0.275 0.725 1.0`, `m_additivePaint 1`, `m_additiveHilight 0`,
    `m_paintType`, `m_mShift`. The 15 paintjob shaders are `fx_metalPaint0..13` + `fx_metalPaintTestGrad`
    (per `iso-mc3-data.md` §2.2, `decaltextures.txt`). 2-5 Racer's paint finish/gloss + projector already maps onto
    this: finish = distribution over gradient stops + fresnel + metallic highlight scale, not merely a flat gloss.
17. **Material categories on cars/parts** (350Z 49 materials; across 21 cars and 2,032 option meshes): `carpaint`
    and `composite_material_wrapper` (sub-shaders `carpaint`+`carbon_fiber`, plus `carpaint_novinyl`+`carbon_fiber`
    +`chrome` in 3 corpus-wide variants — `research/midnight-club-3-remix-textures.md`) are the body paint carriers;
    `black_matte` is rubber/trim/underside; `lit_textured` are diffuse-textured grilles, mesh, vents, decals;
    `chrome`/`aa_chrome`/`masked_chrome` trim; `rubber` tyres/sills; emissive templates for head/tail/brake/reverse
    lamps; `colored_glass` stores a native RGBA vector at material +0x50 (used for tinted windows); `licenseplate`,
    `drop_shadow`, `car_window`, `default_shiny`, `material_wrapper`. Shared trim textures (29 names: `grill_00..05`,
    `exh_00..02`, `tl1elgte_01..10`, `fog_light_00/01`, `suspension_00`, …) bind to `lit_textured` parts.
18. **Vinyls/decals.** Shared atlases `decal.ppf` (164 MB) / `decal_g.ppf` (84 MB) + handle library `decal.pck`;
    2,569 names in `decaltextures.txt`, 1,475 generic + 1,094 car-specific (`_<car_code>` suffix for 65 cars);
    decal geometry is the car's `decals_h` shell mesh with atlas UVs. These payloads were not re-decoded here (out of
    time budget; prior extraction notes exclude them from git). The geometry-relevant fact: **MC3 never wraps a
    generic vinyl onto an ill-fitting silhouette — it authors 1,094 per-car vinyl texture overrides and places
    logos via 14 fixed slots (`m_logoIdx[0..13]`)** [DATA: `iso-mc3-data.md` §2.2/§3.2; counts cross-checked there].

---

## 5. What this means for judging 2-5 Racer parts (audit criteria)

Derived checks that MC3's own data satisfies and that can be run headlessly on 2-5 Racer's `CarKit` builder output or
on renders (all thresholds are MC3-observed bands, mark as design targets not laws):

- **Seam attachment check:** for each generated part, compute its bounding box and the measured body surface at the
  slot seam. Require the part's inner face to lie within ≤2 voxels (≈0.056 m) inside the body surface over the whole
  seam (MC3: rear/front seam plane identical to stock within 0.02 m) and to overlap the stock region by ≥60% of
  longitudinal extent for full-replacement styles; flag partial overlay styles separately with their own support
  surface check. Fail if any seam vertex is >1 voxel above the surface (floating) or >3 voxels inside (buried).
- **Protrusion envelope check:** front nose shift −0.18…+0.05 m (6.5 voxels max) relative to stock; rear +0.00–0.11 m;
  width growth ≤0.13 m per side (5 voxels); hood rise ≤0.20 m; spoiler rise ≤0.29 m. Clamp outliers rather than
  letting a part stretch the composite preview (as `CarPreview.Render` already frames from stock body).
- **Symmetry check:** for full-skin parts, |minX + maxX| ≤ 0.15 voxel (MC3 ≤4 mm); mirror all left/right detail
  placement. Single-side add-ons only where the style is explicitly asymmetric.
- **Clearance check:** lowest skirt/lip vertex 0.06–0.19 m above ground (2–7 voxels), never below the wheel contact
  plane; wheel radius = arch centre height; rotor radius ≤0.84 × rim radius (8% radial clearance) → in 2-5 Racer
  terms, max rim radius fit ≤ wheel-arch radius, and tyre outer radius ≤ arch radius + small tolerance; side skirts
  span ~0.70 × wheelbase and sit ~1.15–1.27 × half-track outward from centre.
- **Material-continuity check (blending):** every body-kit part should have a painted fraction (kit or body colour)
  and a dark/trim secondary, plus textured/emissive details where relevant. MC3's recipe — body paint on the main
  skin (94–96%), `black_matte` lower/trim (84–96% of bumpers, 42% skirts), `lit_textured` inserts (78–85% of bumpers,
  13% skirts), carbon option on hoods/spoilers (49% spoilers), chrome/strut material on spoilers (26%), emissive
  lamps on bumper options (13–28%) — is directly imitable with `Builder.With(...)` and the existing palette
  (`Carbon/Dark/Steel/Chrome`). Parts with a single flat colour read as bolted-on; parts with no body-colour share
  vanish into the bumper (compare 2-5 Racer iteration notes about dark slabs).
- **Detail-anchor check:** for each generated part, derive anchors from the part's own surface (exhaust tip x/y/z at
  the rear-bumper cutout, fog lamp positions at ±lx, ly, lz, lamp sub-bounds) and verify the detail geometry lies
  inside the part's bounds and sits on its outer face — MC3 stores these as child bones of the option bone, so when
  the bumper changes the tips/fogs move with it. 2-5 Racer's exhaust/canards/details should be recomputed per bumper
  style instead of fixed anchors.
- **Normalized wheel check:** since rims/tyres are normalized in MC3, resizing rim diameter should not change the
  outer tyre radius unless profile changes; check wheel/rim/tyre bounds stay symmetric about the axle, centered on
  the wheel joint, radius = half of y/z extent, width within 0.98–1.02× target, and tyre width/profile tuning does
  not penetrate body sides (offset ≤0.05 m in MC3 defaults).
- **Painter/vertex-colour check:** ensure part vertices carry neutral modulation only (0.5±0.1) and colour/material
  decisions come from material flags/gloss (2-5 Racer's `Gloss`/`Flags`/`Mode 127`), otherwise paint-tinting of
  factory-colour parts will produce dirty seams. Compare factory-colour following vs kit colour at the seam for
  luminance continuity (MC3 avoids a seam by making most of each bumper `carpaint` with dark only in recesses).
- **QA sampling/rubric:** grade per slot at front 3/4, side, rear 3/4, hood-top and (for spoilers) high rear views;
  check the 5 criteria above on bounding boxes first (cheap, deterministic), then image rubric: (a) part touches
  body with no sky/background gap under the seam, (b) painted main skin matches body colour/finish and dark trim
  contrasts, (c) proportion within the bands above, (d) details/symmetry/left-right consistency, (e) no penetration
  into wheels/arch or ground. MC3's per-car garage camera anchors (`*.mcgarage`) already give the view framing; for
  2-5 Racer use the existing front/side/rear/hood camera angles and normalise framing to stock body.

---

## 6. Gaps / uncertainties

- Only 21 of 94 carriers were geometry-measured in detail; the 3,989-socket count and 4,135 member-variant counts
  cover all 94. Some slot-parent names are ambiguous across classes (e.g. `sideskirts` on Bel Air/Charger holds
  short rear-quarter pieces; `blowers`/scoops split across level-named parents), so per-family counts in §2 exclude
  `blower`/`one-shot`/`mudflap`/chassis parts.
- The exact runtime mapping of `*Idx` to option bone order is inferred by prior report; this report groups by
  skeleton parent and does not rely on index numbering. Wheel sizing table float values were not re-derived from
  `SLES_537.17` (PAL); formulas and normalized mesh dims are from the reader + measured bounds, units inferred from
  metric width strings and `m_frontTireHeight` values.
- `decal.ppf`/`decal_g.ppf` payloads were not decoded here; vinyl UV/bbox/alpha coverage stats remain unmeasured.
- The material category `unmapped` for wheel pages reflects the carmodels material reader's known profile limits, not
  a missing material; shader behaviour and exact colour factors were not recovered.

---

## Actionable for 2-5 Racer audit

1. **Add a geometry seam/overlap assertion to the headless parts sheet/tests** (per car × style × slot): compute part
   bounds from `CarKit.Builder.Vertices` and compare with `CarFit` (`NoseX`, `RearX`, `TopAt`, `Hw`, `Yc`, `Nz`,
   `Hz`, wheel x/radius). Thresholds from MC3: seam inset ≤2 voxels, no gap >1 voxel, longitudinal coverage ≥60%
   for full styles, nose extension ≤0.18 m (≈6.5 voxels), width ≤0.13 m, hood rise ≤0.20 m, spoiler ≤0.29 m,
   symmetry |min+max| ≤0.15 voxel, min y ≥0.06 m (2 voxels) and ≥ wheel contact plane. Report failures per slot/style
   as a QA table (cheap, runs in the existing `--parts` path).
2. **Audit style generators against the colour-blocking recipe:** verify each slot outputs (i) painted main skin, (ii)
   dark secondary on ≥40% of parts (bumpers/skirts), (iii) a textured/lit insert or recess on bumpers/skirts, (iv)
   carbon/body split on hood/spoiler with chrome/steel mounts on wings, (v) emissive lamp/fog details on bumper
   options. This is the fastest way to fix "bolted-on box" and "vanishes into body" failures.
3. **Move detail anchors into the part generator:** compute exhaust tips, fog lamps, vents and (on spoilers) strut
   mounts from the generated bumper/part bounds, not fixed car anchors (MC3's `*_ext*`/`*_fog*` child bones per option
   are the direct precedent); add a check that detail boxes lie within the parent part's bounds and on its outer side.
4. **Encode wheel/tyre/stance constraints as measured fit rules per car:** keep wheels centred on the wheel joint,
   rim radius ≤ arch radius, tile outer radius = rim radius + sidewall (profile-driven), rotor radius ≤0.84 × rim
   radius, negative camber defaults bounded (±2.5° front / ±1.0° rear), offset within ±0.05 m; skirt length ≈0.70×
   wheelbase and skirt half-width ≈1.15–1.27× half-track. Check left/right and front/rear symmetry automatically.
5. **Upgrade paint finish tests to the MC3 model**: assert finish presets differ by stop distribution/fresnel/
   metallic highlight scale (not just flat colour) and that body-linked kit colour uses the same factory paint path
   as `carpaint` so seams match; add luminance continuity check across seam between body and body-colour parts.
6. **QA rubric weighting for Jev image grading:** first reject background/sky gap at seams and wheel/ground
   penetration (hard geometry fails), then score proportion within MC3 bands (bumper lip/skirts/wing/hood heights),
   colour blocking (painted vs dark coverage), detail placement/symmetry, and material richness (textured inserts,
   carbon/chrome). Sample 10–20 random cars × 5 styles per slot at standard views; keep visual defaults framed from
   stock body so tall parts do not mask fit errors.
