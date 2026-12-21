# Forza Motorsport 4 (Disc 1) — part geometry, materials and attachment/fitting scout

Date: 2026-12-20. Read-only scouting for the 2-5 Racer customization audit, continuing
`research/customization-v3/iso-fm4-disc1-data.md` and `iso-fm4-disc1-ui.md`.
Sources opened (read-only): ISO `/Users/nicolas/Documents/github/carmodels/games/forza-4/raw/fm4-disc-1.iso`
via the retained Disc-1 extraction at `/Users/nicolas/Documents/github/carmodels/games/forza-4/cars/disc1/Media/`
(same files/sizes as the prior report's XDVDFS offsets) and prior readers in
`/Users/nicolas/Documents/github/carmodels/tools/` (`forza_zip.py`, `forza_model.py`).
No asset was modified or copied into the repository. Scratch scripts/json live in
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-iso-fm4-d1-geometry/scratch/` (≈0.4 MB).

Method: `forza_zip.iter_zip` (stored + XMem LZX method 21) + `forza_model.decode(data, lod=0)` over
`Media/cars/<code>.zip` members `<code>_lod0.carbin` (exterior) and `<code>_cockpit.carbin` (hoods, glass, interior),
and read-only SQLite (`mode=ro`) over `Media/db/gamedb.slt`. Section bounds below are in native carbin axes
(metres; +x right, +y up, −z forward), computed from decoded vertex positions min/max. All items marked
**(inference)** are interpretation, not runtime-observed.

## 1. Where customization geometry lives (verified)

1. **Body kits are per-car mesh sections inside the car's own LOD0 carbin, not shared assets.**
   `Media/cars/NIS_240SX_94.zip` has 33 members; `nis_240sx_94_lod0.carbin` (8,507,433 B compressed,
   3.4 MB read as 56 sections / 207 draws) holds `body`, `bumperFa..bumperFg`, `bumperFrace`, `bumperFrameF/R`,
   `bumperRa..bumperRg`, `skirtLb..Lg` + `skirtRb..Rg` (stock skirt absent — folded into `body`, matching the
   prior report), `exhaustLa..Lg`, `winga/b/f/wingrace`, lights/glass/trunk/undercarriage and a `wheel` placeholder.
   `nis_240sx_94_cockpit.carbin` holds `hooda`, `hoodf` plus cockpit/gauges. `nis_240sx_94.carbin` (4.2 MB)
   decodes to 0 LOD0 draws — the playable LOD0 is the `_lod0.carbin` member, not the base-name member.
   `bumperFrameF/R` (1,206 / 616 tris, material `bumper_frame`) are hidden crash-structure meshes behind the
   fascia, spanning z[−1.924,−1.712] and z[1.920,2.130], i.e. the visual bumper wraps over a separate frame.
2. **Variants are same-space replacements that occupy the stock part's bounding region.** Across 12 sampled
   zips (`NIS_240SX_94`, `HON_IntegraR_00`, `MAZ_RX7SpiritR_02`, `TOY_SupraRZ_98`, `DOD_SRT4ACR_05`,
   `TOY_CelicaST205_94`, `HON_S2000_03`, `TOY_YarisS_08`, `NIS_Versa_09`, `AUD_Q7_09`, `TOY_Prius_11`,
   `MAZ_Miata_94`; 63 front, 43 rear, 23 skirt, 15 hood, 39 wing variants) **hood** variants stay inside the
   stock hood bbox to a median 3.1 mm (p25 1.2, p75 9.0, max 49.4 mm) while triangle count grows a median
   +62 % (range −68…+209 %). **Front bumpers** centre on the stock footprint: ×-reach toward the cabin differs
   from stock by ≤5 mm for 52/63 variants (0 for the median), 10 variants extend 18–258 mm further back to
   cover the whole fender/grille area, and front-most z protrudes a median 11 mm (p75 49, max 152 mm) with
   some recessed up to 79 mm. **Rear bumpers** show a bimodal attach reach: 28/43 within ±14 mm of stock,
   15/43 extend 205–475 mm forward (full cover units that replace the rear valance region). **Skirts** are
   replacement or extension: 20/23 start within 2 mm of the stock z-end (3 extend ~0.39–0.46 m toward the
   arch); half-width delta is −95…+10 mm, bottom edge drops a median 20 mm (up to 76 mm). **Wings** mount at
   the stock deck location: bottom-y delta median −1 mm (p25 −12, p75 +6, −373…+56 mm), top height median
   +46 mm (up to +272 mm), half-width median +54 mm (up to +270 mm); one `wingz` is a 2-triangle stub
   (effectively "no wing"). → Criterion: a procedural part should **replace and overlap** the stock seam,
   not sit flush next to it.

## 2. Concrete quality measurements from FM4 kit geometry

3. **Complexity budget per variant** (LOD0 triangles, measured): front bumper 5,116–24,971 (median 14,745);
   rear bumper 4,814–45,986 (median 7,952; the 46k outlier is Integra `bumperRb` with 39,358 tris of
   `plastic2` trim); skirts 558–4,462 (median 1,516); hoods 3,366–10,278 (median 4,452); wings 2–12,622
   (median 3,964). A bumper is ~2–5× a skirt/hood in triangle budget, consistent with its large curvature,
   vents and lower lip.
4. **Bumpers are mostly painted surface plus a fixed trim vocabulary.** Material split by triangle share
   (medians): front bumper **61 % paint** (body/body_2/body_3; p25 48 %, p75 72 %, range 33–92 %),
   **14 % dark trim/accent** (p25 5 %, p75 23 %, max 46 %), chrome median 0 % (p75 8 %, max 22 %), and
   **4–15 distinct materials per variant** (median 9). There is no paint-less bumper (min 33 % paint);
   typical FM4 bumper material set: `body`/`body_2`, `black`, `plastic2`, `matte_colors`, `frame`, `bottom`,
   `rubber_trim`, `grille1`/`grille2`/`grille1_alpha`/`grille2_alpha`, `chrome`/`chrome_2`/`chrome_3`,
   `reflector`/`textured_reflector`, `detail_glass_clear`/`_amber`, `head_light`, `emblem`, `carbon_fiber`,
   `race_kit_red`. Measured on NIS_240SX_94 `bumperFa` (17,708 tris): body 9,484 · body_2 40 · chrome 2,352 ·
   plastic2 2,698 · matte_colors 828 · frame 272 · textured_reflector 668 · detail_glass_amber 1,152 · emblem 158.
   `bumperFrace` differs from `bumperFa` by +1,614 tris and adds `carbon_fiber` 698 + `race_kit_red` 168
   (splitter/canard accent) while keeping the same base panels — evidence for an "accent-over-stock-base"
   variant concept.
5. **Hoods are paint-dominant and in-place** (median 88 % paint; e.g. `hooda` 2,752 tris → `hoodf` 4,452 tris
   in NIS_240SX_94 with `body` 1,770 + `body_2` 2,280 + `frame` 334/`plastic2` 68; RX-7 `hoodb` is 94 %
   `carbon_fiber` 3,332 + `plastic2` 58 — a fully unpainted carbon hood using the carbon_fiber material).
   Wing paint median 79 %; race wings switch to `carbon_fiber` + `chrome` + `rubber_trim` (NIS `wingrace`:
   1,838 tris = carbon_fiber 1,236 / chrome 548 / rubber_trim 54). `body_2`/`body_3` are valid built-in
   body-shader materials present in `Media/Shaders/Cars/shaders_v16.fxobj` alongside `StripePaintScale`,
   `PaintColor`, `PaintScale`, `PristinePaintScale` — **(inference)** a secondary/stripe paint channel, used
   on stock wings, trunk lids and kit panels.
6. **Left/right symmetry is near-exact but not guaranteed by the shipped data.** Skirt pairs
   `skirtL?`/`skirtR?` match in triangle count in 20/23 variants; exceptions are `TOY_Prius_11` `skirtLb`/`skirtRb`
   (1,316 vs 1,318 tris) and `skirtLe`/`skirtRe` (1,446 vs 1,448), `TOY_YarisS_08` `skirtLa`/`skirtRa`
   (1,552 vs 1,584); `DOD_SRT4ACR_05` `skirtLe`/`skirtRe` bounds are mirrored within 2–3 mm. → Audit tolerance:
   mirrored bounds ≤ ~3 mm and tri-count difference ≤ ~2 %, not bit-identical.

## 3. Materials, shaders and per-car shader overrides

7. `Media/Shaders/Cars/CustomCarShaders.xml` binds 145 material names 1:1 to techniques (e.g. `carbon_fiber`,
   `chrome`/`chrome2`, `brushed_metal`, `bump_metal`, `metal`/`metal2`, `plastic`, `smooth_plastic`,
   `matte_colors`, `rubber_trim`, `grille1..3` + `grille1_alpha`-style alpha grilles, `window`, `black_glass`,
   `detail_glass_clear/amber/red`, `head_light`, `tail_light`, `reverse_light`, `reflector`,
   `textured_reflector`, `emblem`, `badge`, `chrome_badge`, `rim_chrome`, `rim_brushed_metal(2)`,
   `rim_bump_metal(2..4)`, `rim_carbon_fiber(2,3)`, `rim_wheel_emblem`, `brake_chrome`, `brake_smooth_metal`,
   `brake_bump_metal(2..4)`, `brake_brushed_metal(2)`, `brake_carbon_fiber(2)`, `exterior_tread`, plus the
   4 special paints `Bentley_paint`, `Delorean_Paint`, `reventon_paint`, `sagaris_paint`). 159 `.fxobj` files sit
   next to it, including the 4 environment/master shaders `shaders_v16.fxobj`, `shaders_ui_v16.fxobj`,
   `shaders_slod_v16.fxobj`, `shaders_splitscreen_v16.fxobj` (+ debug variants).
8. `shaders_v16.fxobj` exposes the tunable parameters that define each family: `PaintColor`, `PaintScale`,
   `ShowBodyColor`, `StripePaintScale`, `SpecularAmount(2,3)`, `SpecularPower(2,3)`,
   `CarbonFiber{SpecularPower,SpecularColor,Scale}`, `Chrome{AmbientScale,DiffuseScale,BlurColorScale,MaxDiffuseShadowAmt,MaxReflectionShadowAmt}`, `Fresnel{Index,Scalar,Power,BiasA,Min,Max}`,
   `GlassColor`, `GlassMaxOpacity`, `GrilleColor`, `Plastic2NormalSampler`, `BumpScale1`, `GrilleScale`,
   `Glossiness`, `CubeScale`, `AmbientScale`, `BlurCubeScale/Level`, plus wheel-specific
   `tireDefConstants`, `tireDeformation`, `rimShadowMap(Variance)`, `dropShadowRim`, `dropShadowTire`,
   `blurRimTexBlendAmounts`, `blurRimGeomTexBlend` (spin-blur rim/tire shader path).
9. **Per-car `shadersettings.xml` overrides material constants.** Read from 4 zips: `NIS_240SX_94`
   sets `lights_glass` PaintScale 0.70 / GlassMaxOpacity 0.80 / GlassColor (0.9,1,1,1), `reflector`
   PaintScale 0.25 / CubeScale 0.16, `plastic2` UseDiffuseInsteadOfSH 0.36, `badge` FresnelIndex 1.0,
   `cockpit_bump_leather` bump 0.04, `cockpit_reflector` FresnelIndex 2.15. `HON_IntegraR_00` overrides
   `detail_glass_clear` GlassColor (0.5,0.5,0.5,0.6); `MAZ_RX7SpiritR_02` only one cockpit-gauge override (148 B file);
   `TOY_SupraRZ_98` `lights_glass` FresnelIndex 4.0, opacity 0.7, color (0.6,0.6,0.6,0). → Glass/lens
   gloss in FM4 is per-car data, not a global constant; a few cars carry almost no overrides.

## 4. Rims, tyres and wheel fit (measured)

10. **Shared wheel archives are normalized 15-inch bead templates.** Decoded LOD0 sections of
    `Media/wheels/5ZI_FNO1RC.zip!5zi_fno1rc.carbin` (8 draws, 9,240 tris), `AME_TorqThrust.zip` (7 draws,
    8,278 tris), `BBS_RE.zip` (7 draws, 8,550 tris):
    - All three have exact outer radius **0.1940 m** (= 15 in bead radius; matches `15 × 0.0127 = 0.1905`
      plus 3.5 mm bead clearance used by `forza_wheels.py`), and total axial width ~**0.214–0.229 m**
      (5ZI `outer_rim` x[−0.102,+0.112], `inner_rim` x[−0.096,+0.117]; AME outer_rim x[−0.105,+0.109]).
    - Material roles and geometry: `outer_rim` = lip flange, r 0.1876–0.1940 m (**6.4 mm radial lip**),
      480 tris in all three; `inner_rim` = barrel, 648–746 tris, spans full width; `rim` = face/spokes,
      3,510–3,686 tris; `chrome_rim` = center cap r 0.034–0.055 m, 80–200 tris; `wheel_black` = a 160-tri
      ring at r = 0.1940 m (x≈−0.10, the dark bead shadow between rim and tyre); `blur_lip` (1,440 tris) and
      `blur_rim` (1,840–2,720 tris) are radial-spin-blur proxies covering the lip/disc radius; `wheel_emblem`
      (5ZI, 6 tris) sits at the most outboard x. The **outboard face is at x ≈ −0.115 consistently across
      styles**, and style differentiation is the disc depth behind it: AME face x[−0.114,−0.032] (deep lip
      82 mm), BBS_RE x[−0.114,−0.069] (45 mm), 5ZI x[−0.115,−0.062] (53 mm). → Concrete rule for a rim
      generator: fix outer radius to the rim diameter + lip of ~6 mm, fix outer face plane, vary face/lip
      depth (0.03–0.08 m) and spoke geometry; add a dark bead ring at rim radius.
    - Embedded stock placeholder in car `_lod0.carbin` section `wheel` has the same schema without lip blur
      materials: NIS_240SX_94 `wheel` 6,707 tris, r = 0.194 in y/z (x[−0.111,+0.114]); RX-7 `wheel` 5,035 tris,
      r = 0.235 (17 in), x[−0.142,+0.122], mats `rim`/`inner_rim`/`outer_rim`/`wheel_black`.
11. **Tyre template** `wheels/tirea.zip!tirea.carbin` (2 draws, 3,040 tris): `sidewall` 2,080 tris
    x[−0.500,+0.500] (width 1.000 m), r 0.1940–0.2800 m; `tread` 960 tris, r to 0.2871 m. Both start exactly
    at bead radius 0.1940. Fit model from prior `forza_wheels.py` (re-verified against these bounds): scale
    width to `width_mm/1000`, scale radially about bead to `rim_in×0.0127 + 0.0035 … outer = rim + width×aspect/100`,
    and scale rim uniformly so its template radius maps to `rim_radius + 0.0035`. The bead clearance is
    3.5 mm and the tyre's inner pool radius equals the rim's outer radius — the sidewall visibly wraps the
    lip instead of floating on it.
12. **Stock tyre/wheel distributions across 503 `Data_Car`⋈`Data_CarBody` rows (`gamedb.slt`, read-only):**
    front tyre outer radius min 0.270 / p10 0.302 / median 0.324 / p90 0.344 / max 0.506 m; rear median
    0.328 (max 0.506). Front rim radius 0.165–0.292 m, median 0.229. **Rim radius / tyre outer radius**
    min 0.461 / p10 0.588 / median 0.691 / p90 0.730 / max 0.762 — i.e. realistic visual sidewall is
    24–54 % of radius, and a "90 % low-profile" cap for plus-sizing stays inside FM4's observed max of 76 %.
    Front aspect 25–90 (median 40); rear aspect median 40; front width 155–420 mm (median 235); rear width
    155–420 (median 255); **244/503 cars are staggered** (front/rear size differs, rear outer radius − front
    median 0, p90 +24, max +51 mm). Tyre width / outer radius median 0.72 (p10 0.63, p90 0.88). Ride height
    (front) 0.036–0.485 m, median 0.157; `wheel outer radius − stock ride height` median 0.166 m (p10 0.101,
    p90 0.244). Body: length 3.54–6.12 m (median 4.63), width 1.40–2.65 (median 1.99), height 1.15–2.27
    (median 1.54); wheelbase/front-track 1.27–2.32 (median 1.47); body width − front track outer median
    +186 mm (p10 +70, min −27 mm flush/overhang), rear median +174 mm. → Fit sanity bounds for procedural cars.
13. **Rim-size and tyre-width upgrade rows.** `List_UpgradeRimSizeFront` (1,822 rows; 494 cars with
    options): stock diameter 13–23 in; largest offered uplift up to +7 in (median max uplift +2 in); diameter
    options 14–24 in non-stock — FM4's UI only changes diameter while the fit code keeps tyre outer radius
    (i.e. aspect must shrink, matching `forza_wheels.py`'s bead radial scale; the upgrade table itself has no
    aspect column, so outer radius must be preserved at runtime — **inference** that the engine holds outer
    radius constant when fitting larger rims). `List_UpgradeCarBodyTireWidthFront` (2,133 rows, 514
    CarBodyIDs): stock→max delta median +30 mm, min 0 (some only widen, never narrow below stock).
14. **Offset and track metadata tables.** `WheelNormOffsets` (111 of 114 aftermarket rims): −0.065…+0.080
    (median |offset| 0.030 m; 93 positive, 2 zero, 16 negative), e.g. `WED_SA70` −0.065, `GEM_TurboSport`
    −0.045, `RO_R25` −0.030, `HRE_546R` +0.080, `OZ_SuperleggeraIII` +0.070, `MOT_TrackLite_1` +0.070.
    `WheelExceptions` = 30 rims, all also in `WheelNormOffsets` (fallback tags). `List_Wheels` aftermarket:
    `Lip`=1 on 20, `CenterCap`=1 on 29, `Logo`=1 on 4; `Type` is `'street'` on 31, blank on 83; stock rows
    never set Lip/CenterCap/Logo; `BrakeDrawOffset` = −0.05 on exactly 4 wheels, 0 elsewhere.
    **`CarTrackOffsets`** (170 rows, `Id` mostly matching `Data_Car.Id` — 169/170 in range 248–1473):
    per-car `FrontOffset` / `RearOffset` / `UpgradeFrontOffset` / `UpgradeRearOffset` in metres from
    −0.056…+0.055 (front) and −0.056…+0.055 (rear); zeros on 61/170 front, 92/170 rear; upgrade offsets
    zero on 111/105 rows, otherwise ±0.005–0.025. → FM4 combines a per-rim offset with a per-car track offset
    and a separate stock-vs-upgraded track offset; a procedural system needs the same two-level exception.
15. **Brakes** grid in `Media/brakes/` (120 `.rmb.carbin` files): `<size>_caliper_<2|4|6|8>`, `<size>_rotor_<steel|drilled|slotted|carbon>`, `<size>_drum`, `_LOD0` variants, sizes 7–16 in filename space;
    `List_UpgradeBrakes` (1,442 rows) uses `FrontBrakeSize` 8–17, `RearBrakeSize` 7–17, caliper pistons 0–8.
    Each car zip also ships hub-local per-corner caliper/rotor carbins
    (`<code>_caliper{lf,rf,lr,rr}_lod0.carbin`, `_rotor…`; e.g. NIS 22 KB calipers / 48 KB rotors;
    HON rotor 11 KB) plus `Data_Car.CaliperRGBFront/Rear` and `CaliperAngleFront/Rear` (NIS 0.543 / 0.776 rad)
    and per-car shader material families `brake_*`, `rim_*`.

## 5. Paint, livery-mask and fit metadata per car

16. `carattribs.xml` in each zip carries `Tires FrontTireScale/RearTireScale` (1.0 on sampled cars),
    `Damage/PartDropValues` for `bumperR`, `exhaustL`, `mirrorL/R`, `wing` (e.g. 0.3, 0.4, 0.1, 0.1, 0.3),
    damage scalars, and cockpit offsets. `physics/maxdata.xml` repeats fit data (`Wheelbase`, `FrontTrackOuter`,
    `RearTrackOuter`, `Front/RearStockRideHeight`, `BottomCenterWheelbasePos`), a `Collision/BoundingBox`
    (NIS MinX −0.8414 MaxX 0.8314 MinZ −2.2463 MaxZ 2.1500 MinY −0.1000 MaxY 1.0499), collision spheres and
    scrape boxes. → These are per-car clearance envelopes a generated body kit should stay inside (or
    update) to avoid collision ghosts.
17. `liverymasks/masks.xml` per car defines six projection regions `Front`, `Back`, `Top`, `Left`, `Right`,
    `Wing` with `xorigin/yorigin`, `top/bottom/left/right`, axis pair (`xAxis`, `yAxis`), `xScale/yScale`,
    `rotation` and `valid`. NIS_240SX_94 example: `Front` left −308 / right −25 / top 176 / bottom 260,
    `xAxis="-x" yAxis="+y"`; `Right` rotation 180 (`yAxis="-y"`), `Wing` rotation 90, `xAxis="-z" yAxis="+x"`.
    Mask textures `liverymasks/{front,back,left,right,top,wing}.tga` are **1024×1024, 32-bit TGA**
    (verified from TGA headers of `front.tga`/`top.tga` in NIS_240SX_94.zip; compressed sizes 84–107 KB).
    Body atlas `nodamage_lod0.xds` header begins 8-byte version/flags followed by 0xFF E7 FF... (Xenos
    texture container decoded by `forza_texture.py`); `colors` come from `Combo_Colors` (2,960 rows, 1–22
    per car, `Metallic` 0/1, `RGB`, `BaseTexture` mostly `nodamage.tga`, alternate atlases on 33 cars).
18. `Combo_Colors` + `List_ColorFinish` (`Normal`, `Metallic`, `CarbonFiber`) + 102 `List_SpecialColors`
    (two-tone scale/bias/power) map to the shader parameter families in `shaders_v16.fxobj`; `shadersettings.xml`
    overrides only ~5–10 material blocks per car (small XML). Paint is per-car atlas + colour record + shader
    block override, never geometry.

## Actionable for 2-5 Racer audit

1. **Seam-overlap criterion (replace, don't abut).** For every generated front/rear bumper, skirt, hood and
   wing, compute the part's overlap with the stock part's bounding region and its protrusion beyond the body:
   FM4 medians are ~0 mm extra reach (parts occupy the stock footprint), front protrusion median 11 mm
   (recessed parts allowed down to −79 mm), bumper bottom drop median 9–48 mm (max 146 mm), skirt bottom
   drop median 20 mm, wing base-y within ±12 mm of stock deck. Flag any part whose attachment edge does not
   stay inside the body/stock-part footprint or whose protrusion/drop is an outlier by >2× the interquartile
   spread; those are the "floating" / "bolted-on box" cases in 2-5 Racer.
2. **Auto-fix by extending the inner edge into the body.** In FM4 kits, 10/63 front and 15/43 rear variants
   extend 0.2–0.48 m inward precisely to cover the fender/valance; the remainder still close the seam with
   ≤5 mm of stock-footprint match. For procedural kits that currently hover or gap, add a 2–5 voxel
   (≈4–10 cm) inward overlap skirt at the attachment face; never leave a visible gap line next to a moving
   edge. Check left/right mirror symmetry to ≤3 mm bounds and ≤2 % triangle count (FM4 tolerance), since
   even shipped assets have 2–3 mm asymmetry.
3. **Material-ratio and multi-material rules for blending.** Real FM4 bumpers are 33–92 % (median 61 %)
   `body`/`body_2` paint plus 5–46 % dark trim/accents, 0–22 % chrome, and 4–15 distinct materials; hoods are
   ~88 % paint; race wings switch to `carbon_fiber` + `chrome` + `rubber_trim`; carbon hoods use the shared
   `carbon_fiber` material. Audit each 2-5 Racer part on these bands: paint share, presence of at least one
   dark trim/bezel material at openings, accent share 5–25 %, and consistent "kit finish" mapping to the same
   material vocabulary (`body_2` secondary paint, `carbon_fiber`, `chrome`, `black`/`matte`, `frame`).
   A part that renders as 100 % body colour at a seam is the failure mode FM4 avoided.
4. **Wheel/tyre fit rule-set with concrete numbers** (all extracted and ready to put into a test/fit
   check): rim outer radius must equal `diameter_in × 0.0127` and tyre inner bead radius `rim + 0.0035 m`;
   tyre outer radius `rim + width × aspect/100`; observed ranges: rim/outer ratio 0.46–0.76 (median 0.69),
   aspect 25–90, width/outer-radius 0.45–1.09, ride-height 0.04–0.49 m, wheel radius − ride height median
   0.166 m. Staggered front/rear sizes on ~49 % of cars; rear can be +51 mm taller. Rim generator structure:
   fixed 6.4 mm radial lip flange (`outer_rim`), 45–82 mm deep face/lip depth variant, dark `wheel_black`
   bead ring at rim radius, center cap 0.034–0.055 m, ~8–9 k tris per rim template; add the tyre sidewall
   starting exactly at the bead. Check offset arithmetic with a two-level offset (`CarTrackOffsets`
   per-car ±0.055 m + `WheelNormOffsets` per-rim −0.065…+0.080 m) and verify the four corners sit symmetrically
   and inside body width (body width − track outer median +186 mm; minimum −27 mm flush must not poke out).
5. **Paint/finish/blending audit criteria.** FM4 mixes (a) body paint, (b) secondary paint via `body_2`
   (stripes/two-tone, 102 special colours with two-tone scale/bias/power), (c) carbon fibre, (d) chrome/brushed
   metal, (e) matte/plastic trim, (f) glass/reflector lenses. Per-material shading parameters are constant
   families (`PaintScale`, `SpecularAmount/Power`, `FresnelIndex/Power/Scalar`, `CarbonFiberSpecularPower`,
   `ChromeAmbientScale/DiffuseScale`, `GlassColor/GlassMaxOpacity`, `GrilleScale`, `CubeScale`) with small
   per-car `shadersettings.xml` overrides (glass opacity 0.7–0.8, reflector CubeScale 0.16, plastic2 SH
   blend 0.36). Check that 2-5 Racer's kit parts share the body's paint/finish response (so colour and
   highlight continuity holds at the seam), that secondary-tone parts are handled by a second paint slot rather
   than a new colour, and that glass/lens/tint constants vary coherently with body tone (FM4 glass values
   0.5–0.9 white-ish alpha, never saturated).
6. **Car-specific clearance envelope.** Use `physics/maxdata.xml`-style collision bounds & wheel-arch
   clearance as the body-kit constraint: bumpers must stay inside the collision box laterally (kit widths up
   to +109 mm half-width in FM4 still track the body width — check `|x| ≤ body half-width + ~0.1 m`, except
   deliberate wide-body) and above the scrape clearance (kit min-y vs stock ride height; FM4 bumper min-y
   down to −0.09 m on sleek cars). Add a regression threshold per slot: kit geometry bbox overlap with
   stock footprint, protrusion, drop, width, tri budget (bumper 5k–25k, skirt 0.5k–4.5k, hood 3k–10k,
   wing 2k–12k) and material mix, as a numeric pre-check + Jev rubric for rendered cars.
7. **Livery/paint projection on kit panels.** FM4 ships per-car 1024×1024 mask TGAs + a 6-region
   projection map (front/back/top/left/right/wing with axis pairs, scale, rotation). For 2-5 Racer's
   procedural parts, the audit should verify the projector covers the new panels: extend the car-space
   parametric projection (already in `CarShade.cs`/`CarProjector.cs`) onto kit faces and test that vinyls
   and finishes wrap without seams/stretching at the kit-to-body boundary (compare coverage on stock vs
   kit pixels), and that mask/surface orientation flips (FM4 `Right` rotation 180, `Wing` rotation 90)
   don't mirror or shear patterns on left/right skirts or wings.
8. **Validation protocol for the audit.** Apply the above numeric checks in the headless contact sheet
   (`PartsSheet.cs --parts`) per generated part, then grade renders with Jev using a failure taxonomy
   anchored on FM4's observed conventions: floating/no-overlap, gap/flush edge, paint-only box, wrong material
   family (e.g. chrome/trim missing), rim/tyre bead gap or lip/face proportions off, offset poking past the
   arch or buried, asymmetry, and clearance to ground/arch. Sample random cars across body types; stratify
   rim size/aspect, staggered axles, and low/high ride height, since these are the regime edges measured in
   the 503-car database.
