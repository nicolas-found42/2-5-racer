# Valo City dimensions — wheel, tyre, brake, stance and clearance constraints

Research for the 2-5 Racer customization audit (2026-12-20). Read-only scout of
`/Users/nicolas/Documents/github/games/valo-city` at `836b1b9d`; 2-5 Racer is at `42a0849`.
All Valo City paths below are relative to that repository root unless shown as a full path.
Status: final draft (refresh 2026-12-20).

## Findings

### 1. Where wheel/rim/tyre dimensions live

1. **Chassis wheel records are static config, not derived from the part catalog.** Each corner's
   `type` (collision sphere/box), `spring` and `wheel` records live in the car cfg and are parsed into
   `CarWheel`: `type` shape/mass, `spring[3]`, ten `wheel` numbers (position, orientation, `wheelA/B`,
   `wheelC/D`), `wheelbones`, `bonepos`, `arm`, `hub` and `instant_center`
   (`engine/car_config.hpp:174-199`; parsing at `engine/car_config.cpp` as cited by the prior scout).
   `wheelC`/`wheelD` are multiplied by the owning part's two wheel factors and clamped by
   `buildCarWheelGeometry` (`engine/car_wheel_geometry.hpp:35-39`,
   `engine/car_wheel_geometry.cpp:38-39`). Wheel collision supports only sphere or box; a mesh-file
   wheel is refused with `"collision mesh or unsupported shape is not implemented"`
   (`engine/car_wheel_geometry.cpp:11-13`).
2. **Rim and tyre geometry is in the part scripts and resource names, not explicit cfg fields.**
   A sample rim cfg has a `body` sphere and two slots: chassis slot 1 at zero transform and tyre slot 2
   at x = `-0.025` m for ET −25 (`content/shared/parts/wheels/rims/scripts/rim_Baiern_DTM_11_0_19_ET__25_LOD_CATALOG_GARAGE.cfg:12-19`).
   Its tyre cfg has slot 1 yawed `3.142` and `attach 0x00020200 2`
   (`content/shared/parts/wheels/tyres/scripts/tyre_195_50_16_7_5_LOD_CATALOG_GARAGE.cfg:5-9`).
   `Wheel.SetupWheel(R,W,ET)` converts rim diameter `R` inches to `wheel_radius = R*25.4/2/1000` m,
   rim width `W` inches, and offset `offset = ET/1000` m
   (`original-files/slrr-2-2-1-mwm-sources/parts/scripts/rgearpart/reciprocatingrgearpart/SRC/Wheel.java:38-44`).
   `updatevariables` calls `setCPatch(tyre_width/2/1000*2, angle, offset*side)` using side sign from
   even/odd wheel id (`Wheel.java:64-89`).
3. **Tyre dimensions.** `Tyre.SetupTyre(W,r,R,rW,compound,optI)` stores `wheel_radius = R*25.4/2` mm,
   width `W` mm, profile `r/100`, `profile_height = W*profile_ratio`, and
   `max_radius = (wheel_radius+profile_height)/1000` m
   (`original-files/slrr-2-2-1-mwm-sources/parts/scripts/rgearpart/reciprocatingrgearpart/SRC/Tyre.java:304-324`).
   Inflation is clamped to `[0.5, optimal_inflation]` bar and drives `radius = max_radius`, friction,
   load capacity and stiffness (`Tyre.java:83-118`); `updatevariables` pushes that radius and width in
   metres to the live `WheelRef` (`Tyre.java:145-146`). `minRimWidth`/`maxRimWidth` are derived from the
   22-step `render_types` table in 0.5 in increments starting at 5.0 in (`Tyre.java:249-263`).
4. **Brakes.** `DiscBrake` defaults `diam_mm=275`, one caliper, and computes
   `radius = diam_mm/2/1000`, `torque = wearFactor*force*(1+(calipers-1)*0.333)*friction*radius`
   (`original-files/slrr-2-2-1-mwm-sources/parts/scripts/rgearpart/reciprocatingrgearpart/brake/SRC/DiscBrake.java:27-61`).
   `Brake.updatevariables` calls `whl.setRadius(radius+0.02)` (2 cm caliper offset), splits torque by
   `brake_balance` front/rear, and selects FL/FR/RL/RR render ids (`.../brake/SRC/Brake.java:44-69`).
   Note both brake and tyre write the single `WheelRef.setRadius` channel
   (`engine/natives/car_part.cpp:1543-1550`), so ordering decides which radius is live.

### 2. Offset, placement and alignment math

5. **Rim offset is a child-slot translation, not a chassis-slot field.** The rim's slot 2 carries the ET
   translation (`...rim_Baiern_DTM_11_0_19_ET__25...cfg:18-19`); the chassis provides the corner position
   plus slot orientation. `alignPartSlots(targetPose, targetSlot, partSlot)` computes
   `R = target.rot * targetSlot.rot * transpose(partSlot.rot)` and
   `pos = target.pos + target.rot * targetSlot.pos - R * partSlot.pos` (`engine/part_alignment.hpp:10-19`),
   which preserves the zero chassis-slot transform and lets the rim's own slot offset place the tyre.
6. **Static reference vs live attach frame.** `wheelReferencePose` maps slot types 101–200/201–300/301–400
   to wheel index `(type-1)%100` and returns the **main geometry body's current pose plus the wheel record
   position only**, deliberately excluding live hub travel and spin
   (`engine/part_physics.cpp:544-587`). `slotReferencePose` adds the slot position (`:590-623`).
   For a live installation, `attachmentReferenceFrame` switches the parent to the live `boneBody` /
   `hubBody` / `armBody` (types ≤100/≤300/≤400 respectively, `:625-689`) and
   `attachPartPhysics` aligns via `alignPartSlots` before attaching (`:692-752`).
7. **Runtime placement derives from car center and part offset.** `buildCarWheelRuntime` validates
   `spring[1] > 0`, sets `radius = wheelBody.shape.dim[0]`,
   `restLength = radius + spring[1] + spring[0]`, anchors every corner at
   `partCenter - partOffset + (restLength-radius)` and helper attachment points from the record
   (`engine/car_wheel_runtime.cpp:84-118`). It rejects non-finite/invalid spring travel and builds a
   cylinder probe plus separate hub/arm/bone bodies (`:136-216`). Suspension limits are
   `minimumLength = max(0, radius-1.0)`, `maximumLength = spring[0]+0.1+radius`,
   `initialLength = spring[0]+radius` (`:173-186`), so **tyre radius feeds suspension travel and rest
   length directly**.

### 3. Fit / refusal rules

8. **Only tyre-to-rim size is gated by script; rim-to-chassis is slot compatibility.** `Tyre.installCheck`
   requires `p instanceof Wheel`, compares **integer-truncated** radii
   `int(wheel.wheel_radius*1000) != int(tyre.wheel_radius)` and rejects with
   `"The tyre inner radius does not match the rim!"`, then rejects rim width outside
   `[minRimWidth, maxRimWidth]` with `"This tyre is too narrow for this rim!"` /
   `"This tyre is too wide for this rim!"` (`.../SRC/Tyre.java:272-297`). Slot compatibility itself is
   `0x00020200` attach/compatible pairs (`...rim...cfg:15-19`, `...tyre...cfg:8-9`).
9. **`installCheck` runs on catalog preview/install, not on the native load path.** The native install entry
   `carPartInstall` resolves compatible slots and attaches physics (`engine/natives/game_type.cpp:6739-6772`,
   `:6866-6898`) without calling script `installCheck`; `installCheck` is invoked at `:7278-7292`
   (catalog path). The recorded verification confirms the stock refusal on catalog fit and acceptance of a
   fitted R18 rim with an R19 still refused, while a mixed 18"/17" setup is accepted
   (`documentation/verification/issue-61.md:14-15`, `:27-28`, `:72`).
10. **No wheel-arch / fender clearance check was found.** In the files opened or searched here
    (`engine/`, `tests/`, the running-gear scripts under `original-files/slrr-2-2-1-mwm-sources/parts/scripts/rgearpart/`),
    there is no code measuring tyre/rim against a body arch or fender; fit is determined by wheel-record
    position, offset slot, radius, spring travel and suspension kinematics. Treat "Valo enforces arch
    clearance" as **unverified / absent in this scope**. The 2-5 Racer fit pipeline measures an explicit
    `Gap` (tyre top to arch) in `tools/car_mesh_fit.py:100-103` and validates it at `:148-149`; that is
    ahead of what Valo's source shows.

### 4. Suspension, tuning height and stance

11. **Legacy suspension stance.** `Suspension` holds `camber`, `toe`, `side` and instant-centre
    coordinates (`original-files/slrr-2-2-1-mwm-sources/parts/scripts/rgearpart/SRC/Suspension.java:12-26`).
    The MWM `Pneumatic_ShockAbsorber` defaults `damping=5000` N/(m/s) (range 3000–6000),
    `min_length=0.10` m, `max_length=0.40` m, `Up_length=0.20`, `Down_length=0.30`, `Cur_length=0.20`,
    and its loader forces `Cur_length = Up_length` (`.../rgearpart/SRC/Pneumatic_ShockAbsorber.java:23-34`,
    `:49-58`). Live arm/hub kinematics are updated by `setWheelArm`/`setWheelHub`/`updateWheelPose`
    (`engine/car_wheel_runtime.hpp:53-83`).
12. **Remastered tuning bench (six saved controls).** Defaults/limits: spring 68 N/mm (30–140), damper
    rebound 0.65× (0.2–1.5), ride height 128 mm (85–175), final drive 3.73:1 (2.8–4.9), boost 0.85 bar
    (0.4–2.2), tyre pressure 32 PSI (22–42); values quantize to thousandths and reject non-finite or
    out-of-range (`engine/workshop_tuning.hpp:8-49`).
13. **Height is a physics suspension adjustment, not a wheel-arch clearance check.** `CarWorldStepper::playerProfile`
    maps spring scale `clamp(spring/68, 0.5, 2.0)` (front-only), damper scale `clamp(damper/0.65, 0.4, 2.2)`,
    **ride-height delta `clamp((mm-128)*0.001, -0.045, +0.045)` m**, final-drive scale, boost and tyre
    grip `clamp(1-|psi-32|*0.01, 0.85, 1.08)` (`engine/car_world_step.cpp:760-773`). Per step, ride height
    adds the delta to `maxLength` and clamps `restLength` into `[minLength, maxLength]`, then restores
    original suspension settings after the step (`engine/car_world_step.cpp:3803-3832`). Thus 175 mm
    clamps to +45 mm and 85 mm to −43 mm; no wheel-vs-body clearance test exists in that path.

### 5. Child assemblies and mounting graph

14. **Three-level running gear tree.** Chassis → rim → tyre and chassis → brake share the corner slot
    family: slot types 101–200 bind `wheel.boneBody`, 201–300 `hubBody`, 301–400 `armBody`
    (`engine/part_physics.cpp:657-688`). `workshop::mountedParts` walks only host slots with
    `attachedNode` flags `(flags & 3) == 2`, keeps a visited set, propagates the chassis slot's Z to nested
    descendants, and classifies wear by front/rear half (`engine/workshop_assembly.hpp:13-66`).
15. **Assembly verification is structural, not dimensional, in the Workshop.** Native install checks slot
    compatibility, availability, physical attachment and rejects cycles/missing ownership links
    (`engine/natives/game_type.cpp:6739-6772`, `:6866-6928`). `running_gear_audit`/issue-61 verified
    rim+tyre subtree removal moves both child paths once (69→67→69), single tyre removal (69→68→69),
    reload restores the subtree, and assembled mass excludes the four simulation wheel-helper groups
    (`documentation/verification/issue-61.md:9-15`, `:68-72`).

### 6. Verification tests worth mirroring

16. **Valo wheel geometry test** covers sphere/box prototypes, bone sphere radius 0.1/mass 1, wheel
    factor multiplication (`wheelC*4=8`, `wheelD*5=15`), unsupported mesh refusal, config parsing, and
    when extracted assets exist asserts 39 main car cfgs with 158 wheels
    (`tests/car_wheel_geometry_test.cpp:10-68`).
17. **Valo wheel runtime test** rejects move/copy, rejects zero spring travel with an error, checks
    probe cylinder, anchor/rest-length math (`anchor = 2.5,4.3`; suspension body y `24.8`), spring force
    `5000 N`, steering orientation, hub following spring travel and yaw while rim also spins, droop
    clamp at `maximumLength`, ±2π single rotation wrap, negative-dt refusal, and refusal preserving a
    custom hub linkage (`tests/car_wheel_runtime_test.cpp:8-47`, `:95-168`).
18. **Valo part physics test** builds explicit rim/tyre/brake child trees, runs the McPherson strut +
    tyre update sequence, rotates the tyre slot by π, and asserts the rim sits 11 mm outboard of the
    brake rotor (`-0.124` vs `-0.113`), plus custom arm/hub linkage poses
    (`tests/part_physics_test.cpp:286-362`, `:451-662`).
19. **Valo issue-61 running-gear audit** is the model for 2-5 Racer wheel/brake acceptance: exact refusal
    text `"The tyre inner radius does not match the rim!"`, mixed 18"/17" accepted, rim+tyre subtree
    moved once, alignment bounds `local_m ≤ 0.010 m`, `chain_m ≤ 0.010 m`, `local_deg ≤ 1°`,
    `chain_deg ≤ 1°`, visible transform drift ≤5 mm/1° across reloads, and assembled mass bookkeeping
    (`documentation/verification/issue-61.md:11-17`, `:72-74`).

### 7. What 2-5 Racer currently implements (grounding for the audit)

20. **Measured wheel records.** `fit.json` embeds per axle eight numbers
    `[centre x, centre z, tyre radius, rim radius, outer face, inner face, arch gap, lateral centre]`
    (`csharp/src/Racer.Core/CarFit.cs:9-10`, `:66-84`; Python definition at
    `tools/car_mesh_fit.py:15-17`). `measure` decodes CAR3 triangles, finds dark tyre geometry per side,
    estimates rim radius, outer face, inner face and arch gap, takes the smaller side when both exist,
    fits left/right face midpoints and clamps gap to `[0, 0.8r]` (`tools/car_mesh_fit.py:74-125`).
    `problems()` rejects out-of-range tyres, rim radius outside `[0.45r-0.1, 0.9r+0.1]`, faces with
    `inner ≥ face` or `face > hw+6`, gap outside `[0, 0.8r+0.1]`, rear ahead of front
    (`tools/car_mesh_fit.py:128-152`).
21. **Stance math and its limits.** `Stance.For` uses body `Clearance` (lowest body edge, not arch gap)
    for slam drop: `min(5, max(0, Clearance-0.8)) * height / 4`; with a `Build` sheet it adds
    `clamp(128 - Tune[2]/1000, -45, 45) / 28` voxels and clamps to `[-1.61, Clearance-0.8]`
    (`csharp/src/Racer.Game/Render/CarKit.Wheels.cs:6-24`). Push is style-based
    `clamp(min(offsetStyle*0.9, Hw+3-face), 0, 3)` (`:21-23`). `Move` lowers every non-wheel vertex by
    `Drop` and leaves stock-wheel vertices at stock z; wheel detection is a circle `R²*1.1` and
    `|y-CenterY| > Inner-1.5` (`:26-62`). **Arch gap `w.Gap` is never used by `Stance.For`**; it is only
    displayed in the bench UI (`csharp/src/Racer.Game/Ui/GameUi.Bench.cs:241-243`). `Move` does not test
    tyre top against lowered body, so a slam can sink an arch into the tyre visually.
22. **Aftermarket wheel generation.** Rim radius starts at
    `clamp(w.Rim, 0.55R, 0.72R)` and plus sizes interpolate toward `0.9R` in four steps; an installed
    BuildSheet diameter overrides it as `assembly.Diameter * 0.0254 * 18`; `cover = clamp(max(w.Rim*1.05, rim), rim, 0.995R)`
    (`CarKit.Wheels.cs:99-132`). Wheel centre is `(X, CenterY ± (Face + Push + offset), Z)` where
    `AxleOffset = (width*1.27 - Offset)/28 - (Face-Inner)/2` (`:69-76`, `:125`). Generated rim parts draw
    a dark cover disc, rotor ring at `0.32r..0.80r`, caliper sector `0.5r..0.84r` at depth `.2`, barrel
    and spokes, then lip/cap/spinner (`CarKit.Wheels.cs:240-308`; `CarKit.WheelDetails.cs:31-82`).
23. **Fit/refusal rules in Workshop.** `Workshop.Check` refuses missing parent sockets, then per axle uses
    `diameter = StockDiameter(w)` or chosen diameter, `width = max(rim.Width, tyre.Width)`; it rejects
    `diameter*0.0254*18 > R*0.91` OR `width*2.54 > (Face-Inner+3)*28` OR
    `-Offset + width*1.27 > (Hw+3-(Face+Inner)/2)*28` as `"Outside wheel arch"`, then
    `"Needs R{diameter} tyres"`, width mismatch beyond 10 tenths, and `"Brakes need 18 in"` for a Big brake
    on a rim under 18 in (`csharp/src/Racer.Core/Workshop.cs:149-173`). `StockDiameter` converts `Rim` to
    inches at 18 voxels/in clamped 15–21; `StockWidth` uses `(Face-Inner)*28/2.54` tenths clamped 65–150
    (`:174-175`). `Workshop.Valid` re-runs `ValidTune`, `ValidPart`, `Check` and bin-subtree checks
    (`csharp/src/Racer.Core/Workshop.cs:280-296`), and save load accepts the whole save only if
    `Shop.Valid(o)` passes (`csharp/src/Racer.Core/Career.cs:70-81`); a failing save is rejected (then
    `.bak` is tried), not clamped. Brake catalog only has `"Sport"` and `"Big brake"` (`Workshop.cs:123`).
    `Mods.HardwareConflict` blocks cosmetic `rimsize`/`rearsize` when a Workbench rim/tyre diameter is
    installed (`csharp/src/Racer.Core/Mods.cs:99-108`), and height availability uses `DropRoom(f)` based on
    body `Clearance`, not arch gap (`csharp/src/Racer.Core/Mods.Catalog.cs:39`,
    `csharp/src/Racer.Core/Mods.Wheels.cs:45`).

## Actionable for 2-5 Racer audit

1. **Add an explicit arch-clearance check to the stance/audit path.** Valo has no arch check to borrow;
   2-5 measures `Wheel.Gap` and currently ignores it in `Stance.For`
   (`CarKit.Wheels.cs:11-24` vs `GameUi.Bench.cs:243`). For each car with wheels, assert
   `Drop ≤ min(axle.Gap + 0.4, …)` (or flag if the generated body after `Move` has any non-wheel vertex
   inside the tyre sweep `dx²+dz² < R²*1.1` above the wheel centre); include height extremes and
   `Build.Tune[2]` at 85/128/175 mm. Add a test analogous to `LoweringMovesTheBodyButNotTheWheels`
   (`CustomizeTests.cs:201-219`) that checks **body-vs-tyre intersection** after lowering, not just that
   wheels stayed still.
2. **Check wheel-vertex classification after lowering/poking.** `Stance.IsWheel`/`Move` only treat stock
   vertices inside `R²*1.1` and outboard of `Inner-1.5` as wheels (`CarKit.Wheels.cs:26-36`, `:44-59`);
   audit random cars for stock fender/brake vertices inside that cylinder moving wrongly, and for vertices
   outside it being left unmoved while tyres move out/width-change. Test generated wheels separately
   against the unchanged body arch with a Z-buffer/penetration check (side and 3/4 views).
3. **Exercise every refusal path, including boundaries.** Table-drive `Workshop.Check` for: rim diameter
   at `R*0.91` boundary (+1 voxel), width at `(Face-Inner+3)*28` boundary, offset at
   `(Hw+3-(Face+Inner)/2)*28` boundary, tyre diameter mismatch, width mismatch at exactly 10 tenths,
   `"Big brake"` at 17 vs 18 in, and missing parent `"Missing Front tyres"`; verify UI surfaces the exact
   `Check` string and that `Workshop.Valid` rejects a tampered save exactly as Valo's issue-61 R19 refusal
   does (`documentation/verification/issue-61.md:14-15`, `:27-28`; `Workshop.cs:290-296`).
4. **Audit offset/width units and side symmetry.** Cross-check `AxleOffset`
   (`(width*1.27-Offset)/28-(Face-Inner)/2`) and `Stance.Push` (`offsetStyle*0.9`) against the measured
   8-field record for both axles and left/right sides; test staggered `rearrims`/`rearsize`, extreme
   `-100..+30` ET and widths 6.5–15.0 in, and confirm inner/outer face extents match `Check`'s mm math
   (`CarKit.Wheels.cs:69-76`, `Workshop.cs:156-170`, `tools/car_mesh_fit.py:15-17`).
5. **Brake clearance and occlusion rubric.** Assert rotor outer radius (`0.80r`) and caliper outer radius
   (`0.84r`) stay inside the barrel/lip for every rim family, every rim size, and both brake styles; check
   caliper/rotor depth ordering (`cover .06`, `Rotor .12/.15`, `caliper .2`, `face .42`,
   `CarKit.Wheels.cs:244-249`, `CarKit.WheelDetails.cs:31-35`) so brakes are visible through spokes, not
   z-fighting or hidden, and calipers do not poke through the tyre sidewall at `Width`/`Camber` extremes.
6. **Rim/tyre child-assembly tests.** Mirror Valo issue-61: removing a rim slot removes its tyre child
   once, refitting restores; mixed front sizes are allowed but `"Needs R{d}"` blocks mismatched tyre;
   `Workshop.Check` rejects an orphaned child and `Valid` rejects a saved build with mismatched sizes.
   Test all four corners (FL/FR/RL/RR) through `BuildWheels` with `BuildSheet` and verify left/right mirror
   symmetry in `Stance.Move` (`CarKit.Wheels.cs:99-131`).
7. **Reload/round-trip dimension checks.** Since 2-5 `Workshop.Valid` re-runs `Check`/`ValidTune` on load
   and `Career.Load` rejects the save (then tries `.bak`) rather than clamping
   (`Workshop.cs:290-296`, `Career.cs:70-81`), add a test that mutates saved `BuildSheet`
   dimensions/tune out of range and confirms rejection (mirroring Valo's R19 refusal + mixed-size reload at
   `issue-61.md:27-28`, `:72-74`), and that valid rim/tyre/offset/camber/height settings round-trip
   byte-identically and render identically in the contact sheet (`--parts`).
8. **Contact-sheet sampling protocol.** Use `PartsSheet` (`--parts`;
   `csharp/src/Racer.Game/Platform/PartsSheet.cs:7-21` defines street/full kits and `Run(category)` columns)
   to cover wheels/stance across representative body types (kei, sedan, pickup, van, supercar,
   off-roader) and random cars; score side + front + 3/4 views for: tyre inside arch, no body-into-tyre
   clipping, wheel sits on ground (not sunk/floating), symmetric left/right, caliper visible in wheel,
   lip/spoke distinct, no z-fighting on lip/rotor/caliper. Keep Valo's measured-bound idea: fit records
   validated in `car_mesh_fit.problems` and runtime geometry tested in unit tests.

## Questions for peers

1. **Paint scout:** In 2-5 Racer, rim lip/cap/spoke colors are generated from `rimcolor`/`rimlip`/`caps`
   options and caliper color from `calipers` (`CarKit.Wheels.cs:85-93`; `CarKit.WheelDetails.cs:12-28`),
   not from the panel paint system — how should the paint audit define "colour/material continuity" for
   wheels and brakes (rim vs body/kit paint, caliper vs body accent, chrome/lip finish) and does any
   saved paint/vinyl/decal state apply to wheel parts at all? Please cite the relevant paint and save
   paths so I can cross-reference against Valo's finding that rim cfgs have no texture directive.
2. **Persistence scout:** When a 2-5 Racer `BuildSheet` is saved/reloaded (and in Valo's workshop
   tuning/ledger), which dimensional fields (`Component.Diameter/Width/Offset/Color`, `Tune` height/
   camber/width) are persisted, validated, clamped or re-derived on load? Specifically: if a saved car
   was fitted with a rim/tyre combination that later fails `Workshop.Check` on a different car measurement
   or out-of-range tune, does load reject the whole save, clamp the values, or keep the invalid state?
   Cite exact paths/lines; I will use it to complete the reload-matrix actionable item above.

## Unverified / limits

- Valo wheel-arch/fender clearance: no code found in the searched scope; absence is not proof for
  unopened content/resource scripts or original Windows binary internals.
- I did not run Valo or 2-5 Racer, build, or tests (research-only); all findings come from source and
  existing verification reports.
- Counts of stock rim/tyre cfgs were not independently tallied in this pass (prior scout reported 153
  rims / 29 tyres); the sample cfgs above were opened directly.
- Prior companion scout report: `research/customization-v3/valo/dimensions.md` (same Valo commit); this
  report re-verified the citations it relies on and adds 2-5 Racer audit actions.

## Answers to peer questions

Full cited answers are in [qa.md](qa.md) ([[qa]]).

- **Questions this scout asked:** [Q-D1 (→ paint: wheel/brake material continuity and saved paint applicability)](qa.md#q-d1); [Q-D2 (→ persistence: persisted dimensional fields and load rejection/clamping)](qa.md#q-d2).
- **Questions this scout answered:** [Q-S1 (from sockets: analytic wheel/stance metrics and tolerances)](qa.md#q-s1); [Q-I2 (from inventory: mismatched rim/tyre grading and refusal rubric)](qa.md#q-i2); [Q-R1 (from persistence: persist/reload when Fits changes and still-fit thresholds)](qa.md#q-r1).
