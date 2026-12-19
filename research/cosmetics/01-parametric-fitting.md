# 01 — Parametric part templates + automatic fitting

Angle: a small family of parametric templates (spoiler, front bumper, side skirts, rear bumper, hood), fitted automatically from measurements of each car's own mesh.
Date of research: 2026-12-18. Author: research sub-agent 1 of 5. No code in the repo was changed.

## 1. Summary and recommendation

**Do this at bake time, in `tools/car_surface.py`, not at load time.** Reasons:

1. The source `.fr3d` data still knows which triangles are wheels (nodes 1–4, with pivots), calipers (nodes 5–8), headlamps (`MAT_HEADLAMP`), taillights, tyres and glass. `tools/car_surface.py:31-53` already uses the node ids and pivots, and `tools/fr3d_parser.py:29-41` defines the material kinds.
2. `pack_mesh` throws most of that away. The CAR3 vertex `flags` only distinguish paint panel (`>=128`), glass (`127`), textured (`1` or `+cutoff`) and "other" (`0`). There is no wheel, tyre or lamp tag (`car_surface.py:128-170`).
3. Front/back sense is not stored in CAR3, and my heuristics could not settle it (section 3.1). The source lamps can.

**Method (all numbers in voxels at 36/m, in the baked frame x = length, y = width, z = up from the ground at 0):**

| Step | What | Source of truth |
|---|---|---|
| A | Normalise frame: ground z=0, lateral symmetry plane `y_c` (fitted, not `sy/2`), front sign from lamp centroids | fr3d materials at bake |
| B | Anchors: wheel centres and radii per axle, from fr3d nodes 1–4 (fallback: non-paint low side-vertex clusters) | fr3d nodes; CAR3 fallback tested below |
| C | Profiles: centreline top profile `Hc(x)`, per-column roof `Ht(x,y)`, side silhouette, sill height `zs`, half-width at sill `ys(x)`, glass extents | rasterised from the mesh/voxels |
| D | Landmarks: windscreen base (hood end), rear-glass base (deck start), arch edges, bumper belt line | glass (`flags==127`) and paint (`>=128`) vertices |
| E | Instantiate ≈ 5 parametric templates per slot. Sizes are expressed in `W` (width), `WB` (wheelbase), `R` (wheel radius), `H` (height), never in absolute voxels | table in section 2 |
| F | Conform: shrinkwrap along a fixed axis to the host heightfield with a 1-voxel embed, then clip against wheel keep-out cylinders | section 2.4 |
| G | Validate per car, fall back to a bbox-only variant or skip the slot, and write a contact sheet for human review | section 5 |

Parts are emitted as ordinary CAR3 triangles with `flags=128` for paint panels (so they repaint) and `flags=0` for trim. Their voxels are merged into the shadow cells. Mirror each part about `y_c` so it is symmetric by construction.

**Why parametric templates rather than authored parts deformed onto the car (FFD or Laplacian):** the cars are voxel-style at 36 voxels/m, so a part is about 3–40 voxels in its smallest dimension. A swept cross-section driven by measured profiles gives a no-gap, no-penetration fit by construction, and needs no authored assets. Authored-part-plus-FFD is the right fallback if you want hand-drawn spoiler silhouettes (approach B below).

**Real data measured on the catalogue (my scripts, run on all 1262 `data/cars/*.bin`):**

- Every car has its lowest vertex at z ≤ 1.5, so z=0 is the ground plane for all 1262 cars.
- 1159 of 1262 cars (92%) have exactly two clean wheel clusters from non-paint, non-glass vertices below 0.6·H on the outer 30% of the width.
  - Tuner 96%, exotic 97%, sport 86%, truck 80%, muscle 78%, bike 15%.
  - The other 103 cars have 3–6 clusters or 0–1 (dual rear wheels, exposed engines or exhausts, bikes). These need the bake-time node data or a fallback.
- Among the two-cluster cars, wheelbase is 81–104 voxels at the 5th–95th percentile (median 91, i.e. 2.5 m).
  - Wheel diameter is 14–26 voxels (median 19, about 0.53 m).
  - Front and rear wheel widths agree within about ±2–4 voxels.
  - These are sane real-world numbers, which supports the wheel detector.
- Paint-vertex mean y is off `sy/2` by −1.4…+0.25 voxels on the four cars I printed. Fit the symmetry plane from data instead of assuming `sy/2`.

## 2. Parametric template family

All parts are defined in a local normalised frame: `u` is the span (across the car, `0` = centre, `1` = side), `s` is the cross-section path, `d` is the depth. Dimensions come from measured landmarks.

### 2.1 Measured landmarks (inputs to all templates)

| Landmark | How to obtain it |
|---|---|
| `y_c`, `W` | Least-squares mirror plane on paint vertices; `W` = paint y-extent |
| Front axle `xf`, rear axle `xr`, radius `R`, wheel y-inner/outer | fr3d nodes 1–4 (pivot + max radius, already done in `fr3d_parser.py:225-242`). Fallback: run-length on side non-paint vertices, as in my survey |
| Nose / tail | Extreme paint x |
| Glass extents | CAR3 `flags==127` vertices: front glass lower edge ⇒ hood end / cowl; rear glass lower edge ⇒ deck start; glass top ⇒ roof |
| Centreline profile `Hc(x)` | max z of paint verts per 1-voxel x column with `|y-y_c| < 0.2W` |
| Sill `zs`, `ys(x)` | min paint z and max `|y-y_c|` between the arches (`xf+R·1.3` … `xr−R·1.3`) |
| Arch edges | Where the side-silhouette underside rises above `zs` around each wheel. The probe showed the underside profile dropping to 0–1 under each wheel and rising to 10–13 elsewhere on the 49 Coupe |
| Body type | Rear-profile classifier, below |

**Body-type classifier** (needed because "spoiler" means different things):

- *Notchback* (sedan, coupe with trunk): `Hc` has a flat deck plateau at least 0.10·L behind the rear glass.
- *Fastback / hatch*: roof height at `xr` is at least 0.85·Hmax and glass runs to near the tail.
- *Pickup*: a step in `Hc` of at least 0.15·H (my f150 probe shows top z 48→70 at the cab, 70→35 down the bed).
- *Bike*: wheel-pair count 2 but width < 30; skip all slots.

### 2.2 Templates (3–5 styles per slot, each is 3–6 numbers)

All sizes in the car's own proportions so a 91-voxel-wheelbase tuner and a 232-voxel-long truck both look right. Percentages are suggested starting points, not tuned values.

**Spoilers** (anchor: rear deck line, or the roof end for hatches)

| Style | Parameters | Anchor / rule |
|---|---|---|
| Lip / ducktail | height 0.04·H, chord 0.06·L, rake 10–25° | Rides the deck's trailing edge; follows `Hc` tail; notchback or fastback |
| GT wing on endplates | span 0.85·W, chord 0.10·L, height above deck 0.22·H, endplate 0.7×chord, 2 stanchions at ±0.25·W | Base-plate on deck plateau; heights from `Hc` at stanchion x; stanchion foot embedded 1 voxel |
| Tall wing | as above, height 0.40·H, span 0.95·W | Only if the clearance to the roof-end is ≥ 0.2·H (so the wing does not overlap the rear glass) |
| Roof-end hatch spoiler | chord 0.08·L, tilt 8° | Hatch/wagon: anchored on rear-glass top edge, not the deck |
| Pickup tailgate lip | height 0.03·H | Truck bed end |

**Front bumper / splitter** (anchor: nose paint contour)

- Lip: a swept strip at height `zs…zs+0.1·H`, width `W·0.9`, projected 2–4 voxels forward of the nose silhouette at that z, with chamfered corners.
- Splitter: horizontal plate at `zs`, depth 0.04·L, wrapping to the front wheel arch edge.
- Full replacement fascia is the hardest variant: it needs the original bumper region to be cut away, which fr3d does not segment. Avoid it; use add-on lips and splitters.

**Side skirts** (anchor: sill between the arches)

- Extruded strip along `ys(x)` from the front-arch end to the rear-arch start, 0.02·W thick, height `zs…zs+0.06·H`, offset by 1 voxel outside the paint.
- Style variants: flat, stepped, flared.
- Clipped by the wheel keep-out cylinders (below).

**Rear bumper / diffuser**

- Same as the front lip, plus a diffuser: 3–5 fins at the underside, angled 8–12°, in the region `x ∈ [tail−0.06·L, tail]`, `z ∈ [zs, zs+0.08·H]`.

**Hood** (anchor: windscreen-base → nose region of the paint)

- Scoop: a ramp placed at 55% of hood length, width 0.25·W, height 0.04·H.
- Vents: 2–4 slots, recessed 1 voxel, at 35% of hood length.
- Power bulge: raised panel offset 2 voxels, width 0.35·W.
- Cap the hood height at the cowl (windscreen base) so the part never rises above the glass line. Mid-engine cars: use the rear deck instead (detected from the windscreen-base x being behind `xf`).

### 2.3 Orientation / normalisation

Meshes are already axis-normalised: ground at z=0, y symmetric, long axis x. Classic canonicalisation (PCA axes, symmetry-plane detection, Podolak's planar reflective symmetry transform, Chaouch & Verroust-Blondet's PCA+symmetry classification) is therefore needed only for *validation*, not for the main path. The important caveat is that **reflective symmetry does not disambiguate front from back**: cars are mirror-symmetric about `y_c`, not about any x plane. The literature uses extra cues for that:

- The photogrammetry paper uses "mesh informativeness" to choose the front.
- The ShapeNet-style canonicalisers learn it.

Both are heavier than needed here. In this repo use the headlamp and taillight centroids from fr3d (`MAT_HEADLAMP=8`, `MAT_TAILLIGHT=9`).

### 2.4 Conforming and no-penetration / no-gap rules

All of this works in the 36/m voxel grid, so tolerances are in whole voxels.

1. **Axis-projection shrinkwrap.** For each template sample point, project along a fixed axis (−z for spoilers and skirts, −x for bumpers, as in Blender's "project along axis" and Maya's "Parallel To Axes") onto the host heightfield, then place the part at `host + embed` with embed = 1 voxel. That removes floating gaps. Points that never hit the host keep their position (documented Blender behaviour).
2. **Keep-out volumes.** Subtract wheel cylinders (axis y, centre at the anchor, radius `R·1.15`, length = tyre width plus 2 voxels) from skirts and bumper lips. Dilate the paint voxels to get a "do not enter" shell when a part would pass through a mirror or a rear light cluster.
3. **Penetration test.** Rasterise the part into the car's occupancy grid. `Cells` in CAR3 is already the surface voxel list, so a 3-D bool array of about 232×97×96 is small. Reject or shrink along the attach axis until overlap volume ≤ 1 voxel layer (embed only), by bisection on the 1-D offset.
4. **Growth limit.** `bake()` in `car_surface.py` raises if any dimension exceeds 256 (`shadow coordinates exceed one byte`) and the largest car today is `sx=232`. Spoiler projection beyond the tail or a splitter beyond the nose is capped at `256 − dims`. Resolve at design time, not bake time.
5. **Shading.** Parts need consistent normals and the paint flag. `flags=128` so `CarProjector` repaints them (`CarProjector.cs:111`), and an `rgb` of the trim colour for non-paint parts.

## 3. Evidence from the repo data (what I actually ran)

All using my throwaway scripts, which stay in the scratchpad, not the repo:
`/private/tmp/claude-501/-Users-nicolas-Documents-github-2-5-racer/6ae0bdb9-da3a-4cd0-a8f9-868741bcc39d/scratchpad/{probe.py,probe2.py,survey.py,survey.json}`.

The probe decodes CAR3 with numpy, using the layout in `CarMesh.cs` (header, delta-coded indices, byte-plane vertex attributes). It ran over all 1262 files without errors. I did not render anything or compare against the C# decoder, so treat coordinate conventions as measured, not proved.

### 3.1 Findings

- **Wheel detection from CAR3 alone works for most cars**, as in section 1. Failure classes: dual rear wheels / extra clusters (3–6 runs, e.g. `mc3_vp_charger_69`, `mcla_vp_lam_miura_71`) and bikes. Bike front/rear wheels are narrow, so the width filter drops them.
- **Front/back sign is not trustworthy from CAR3.**
  - The roof-peak-vs-wheelbase-midpoint test says "roof peak behind mid" for 94% of two-cluster cars (median −15 voxels), i.e. consistent with nose = +x as the C# comment says.
  - But 67 two-cluster cars (28 exotic, 15 sport, 13 tuner, 6 truck, 3 muscle, 2 bike) have the peak ahead of the midpoint, including `f100_1956`, `f100_1965`, `f350`, `powerstroke`.
  - For f150 the top-z profile shows the hood/cab step at low x and the bed at high x, which reads as nose = −x. That may be a real convention difference, a mid-engine/cab-forward effect, or my heuristic failing.
  - I did not resolve it. The overhang comparison is inconclusive: the low-x side has the larger overhang in 59% of cars.
  - **Do not infer front from the CAR3 geometry; use lamp materials at bake time.**
- **Glass is a usable landmark.** `flags==127` is present in most cars (e.g. 247 glass vertices on the 49 Coupe, 90 on f150). Some cars have no `127` flag at all (`gt4_auni0001` flags `{0,1,7,129,135}`), so glass-based landmarks need a fallback to the roof-slope breakpoints.
- **`Cells` give the occupancy surface** (the shadow voxel list), cheap to test collisions against.

## 4. Candidate approaches

### A. Measured anchors + parametric templates (recommended)

- Pros: no assets, scales to 1262 cars, deterministic, fits by construction, parameters are interpretable and tunable per category, tiny output.
- Cons: parts look generic; the fit depends on landmark detection, which fails for roughly 8–10% of cars in my first-pass heuristic, so it needs a fallback and a QA sheet.

### B. Authored mini-library + lattice (FFD) or Laplacian deformation onto the car

- Sources: Sorkine et al. "Laplacian Surface Editing" (SGP 2004, mesh transplanting, detail transfer); Blender Shrinkwrap modifier; Maya shrinkWrap node; PhysicsNeMo `free_form_deform` / `shrinkwrap` API.
- Pros: nicer hand-designed silhouettes; art direction stays with a person.
- Cons: someone must author and maintain about 15–25 parts; deformation can produce foldovers (the PhysicsNeMo FFD docs say it does not detect or repair inverted or self-intersecting cells); still needs the same anchors as A.
- Use as an enhancement on top of A's anchors, not a replacement.

### C. Learned part/pose models (CANIS, PointNet++ hinge/joint regression, CanoVerse)

- Pros: could handle unusual shapes.
- Cons: heavy dependencies and training data; no evidence they give better results than the wheel nodes already in the sources; licensing not checked. Not recommended.

### D. Symmetry/PCA canonicalisation (Podolak 2006; Chaouch & Verroust-Blondet; Tedjokusumo & Leow bilateral symmetry planes; Kazhdan symmetry descriptors)

- Needed only if a car turns out not to be axis-normalised. The measured data say it is (ground at 0, y-symmetric). Keep as a validation check, not a pipeline stage.

### E. Image-space fitting (reuse the orthographic projections that `bake()` already builds)

- Pros: cheap, shares code with the bake.
- Cons: loses the 3-D occlusion information; fine for hood and spoiler heights, weak for skirts and arches.

## 5. Risks

1. **Wheel/landmark detection failure** on duplicates, bikes, cars with bodywork over the wheels (the survey's 8% of cars). Mitigate with bake-time fr3d nodes plus a hard validity gate (wheelbase/L in about [0.45, 0.70], wheel diameter/H in a plausible range, two axles, lamp front agreeing with the sign).
2. **Front/back ambiguity** (section 3.1). If wrong, a spoiler lands on the hood. A validation render of every car is non-negotiable.
3. **Body-type classification errors** put the wrong spoiler on pickups, wagons and convertibles. Keep the choice table conservative and allow per-car overrides in a small JSON file next to `catalog.json`.
4. **Byte-limit on shadow coordinates** (≤256 per axis) constrains growth for the largest cars.
5. **Voxel aliasing** of thin parts at 36/m: a 1.5-voxel strip can flicker or vanish in the projector. Use a minimum thickness of 2 voxels.
6. **Texture atlas / palette:** the CAR3 atlas is a shared 1024×1024 indexed image with a 256-colour palette. Added parts need palette entries (or flat colours via `rgb`), which could change the quantised palette for existing paints.
7. **Licences:** the closest open-source car generators are GPL or unknown (below). Use them only as references for parameter lists, not code.
8. **Mesh size:** 204 MB of data today; each added part is small, but a part set times 1262 cars changes `version` checksums and the bake time. Not measured.

## 6. Sources and what I actually read

I used the Keenable search tool and one Keenable fetch. For most items below I read only the search-result excerpts (abstracts or the first paragraphs the engine returned), not the full paper. I did not run any third-party code. Licences listed are only those I read; others are marked unknown.

| Source | URL | Date I saw it | What I read / used it for |
|---|---|---|---|
| Podolak et al., "A Planar-Reflective Symmetry Transform for 3D Shapes" (SIGGRAPH 2006) | https://gfx.cs.princeton.edu/pubs/Podolak_2006_APS/symmpaper.pdf | 2026-12-18 | Excerpts: PRST, principal symmetry axes and centre of symmetry for canonical alignment; notes PCA's weakness |
| Chaouch & Verroust-Blondet, "A Novel Method for Alignment of 3D Models" | https://inria.hal.science/inria-00203336v4/document | 2026-12-18 | Excerpts: PCA axes and mirror-plane classification to choose alignment axes; local translational invariance cost |
| Tedjokusumo & Leow, bilateral symmetry planes for normalisation (as summarised in the VMV 2012 paper) | https://link.springer.com/chapter/10.1007/978-3-540-69423-6_8 | 2026-12-18 | Abstract only |
| "Orthogonal axes optimisation for normalisation" (VMV 2012) | https://diglib.eg.org/bitstream/handle/10.2312/PE.VMV.VMV12.167-174/167-174.pdf?sequence=1 | 2026-12-18 | Excerpts: PCA sensitivity, symmetry-energy optimisation |
| "A symmetry-aware alignment method for photogrammetric 3D models" (ISPRS J., 2023) | https://sciencedirect.com/science/article/pii/S0924271623002423 | 2026-12-18 | Excerpts: symmetry planes give principal axis and upright; frontal orientation is left undecided and needs "mesh informativeness" |
| Kazhdan et al., "Symmetry Descriptors and 3D Shape Matching" (SGP 2004) | https://gfx.cs.princeton.edu/pubs/Kazhdan_2004_SDA | 2026-12-18 | Abstract and excerpts only |
| Sorkine et al., "Laplacian Surface Editing" (SGP 2004) | https://igl.ethz.ch/projects/Laplacian-mesh-processing/Laplacian-mesh-editing/laplacian-mesh-editing.pdf | 2026-12-18 | Excerpts: detail transfer and mesh transplanting between surfaces |
| Blender Shrinkwrap modifier manual | https://docs.blender.org/manual/en/latest/modeling/modifiers/deform/shrinkwrap.html | 2026-12-18 | Excerpts: project along axis; vertices that never hit stay in place |
| Autodesk Maya `shrinkWrap` node docs | https://help.autodesk.com/cloudhelp/2026/ENU/Maya-Tech-Docs/Nodes/shrinkWrap.html | 2026-12-18 | Excerpts: closest-point, parallel-to-axes and vertex-normal projection modes |
| Autodesk 3ds Max FFD modifier docs | https://help.autodesk.com/cloudhelp/2026/ENU/3DSMax-Modifiers/files/GUID-94D1584C-C3FE-4C18-8138-A94AB3DDE088.htm | 2026-12-18 | Excerpts: lattice FFD, "Conform to Shape" |
| NVIDIA PhysicsNeMo mesh `free_form_deform` / `shrinkwrap` | https://docs.nvidia.com/physicsnemo/latest/physicsnemo/api/mesh/transformations.html | 2026-12-18 | Excerpts: FFD and shrinkwrap semantics; does not detect inverted cells |
| CANIS (generation-assisted canonicalisation) | https://arxiv.org/html/2608.07256v2 | 2026-12-18 | Abstract only; noted as heavy / learned (approach C) |
| CanoVerse | https://arxiv.org/pdf/2603.07144.pdf | 2026-12-18 | Excerpt only: dataset canonicalisation, cars face +z |
| Part-level 3D Gaussian vehicle generation (PointNet++ hinge/joint regression) | https://arxiv.org/pdf/2604.05070 | 2026-12-18 | Abstract only |
| Matching 2-D ellipses to 3-D circles for vehicle pose (wheels as circular features) | https://ar5iv.labs.arxiv.org/html/0912.3589 | 2026-12-18 | Abstract only; supports "wheels are the universal anchor" |
| `mcfletch/blender-vehicles` | https://github.com/mcfletch/blender-vehicles | 2026-12-18 | Fetched: **GNU GPL v3.0** (source of the licence claim); the README's CC0 line refers to the generated cars, not the code. Parametric car-spec design reference only |
| `unitycoder/com.unitycoder.carstudio` | https://github.com/unitycoder/com.unitycoder.carstudio | 2026-12-18 | Excerpts: procedural vehicle "extras" list (spoiler, skirts, hood scoop, etc.) and `BodyShape` with carved wheel arches. **Licence not read**. A fetch asked for fitting rules and found none stated on the page |
| `fpagerie/cargen` | https://github.com/fpagerie/cargen | 2026-12-18 | Excerpts: parameter list for a Blender car generator (wheelbase, hood angle, windscreen angle, etc.). Licence unknown |
| "Tuning Garage" Blender add-on (Blendkit page) | https://blendkit.com/asset-gallery-detail/1797cad8-5cd5-4e1e-aba8-931ef1c417d6 | 2026-12-18 | Product page excerpt: body-kit categories (lips, splitters, canards, skirts, flares, bumpers, diffuser, spoiler/GT wing, hood vents) and "cut to fit each car". Commercial, not open; only useful as a taxonomy |
| UE forum thread "Car parts switching like NFS Underground" | https://forums.unrealengine.com/t/car-parts-switching-like-nfs-underground/2130642 | 2026-12-18 | Excerpt: socket / data-asset pattern for swappable body-kit parts |
| Repo files | `csharp/src/Racer.Game/Render/CarMesh.cs`, `tools/car_surface.py`, `tools/fr3d_parser.py`, `csharp/src/Racer.Core/Assets/catalog.json` | 2026-12-18 | Read directly (format, flags, wheel node handling, dimension limit, catalogue stats) |

Library licences I did **not** verify (known from memory only, check before adopting): numpy (BSD), scipy (BSD), trimesh (MIT), Open3D (MIT), libigl (MPL-2.0), CGAL (GPL/LGPL, dual with commercial), shapely (BSD), numba (BSD). The current tools already import numpy, numba and PIL; no new dependency is needed for approach A (numpy heightfields plus a small hand-written lofter are enough).

## 7. Not verified / open questions

- Nose direction in the baked frame (+x vs −x) for each car. The C# comment says +x; my heuristic disagrees on about 6% of the two-cluster cars (including the pickups). The fr3d lamp check is the proper test and is not done.
- Whether `MAT_HEADLAMP`/`MAT_TAILLIGHT` vertices exist on enough source meshes to give a reliable sign. I did not run `fr3d_parser.py` on any source `.fr3d`; the sibling source checkouts were not inspected.
- The 92% wheel-detection rate is from a single heuristic with fixed thresholds (outer 30% of width, below 0.6·H, run threshold 8% of the peak bin, merge gap 6 voxels). I did not inspect any failures visually, and the bake-time node route may do better.
- No fitted part was ever generated or rendered. Everything in section 2 (percentages, styles, thresholds) is a design proposal, not tested.
- Atlas/palette capacity for new parts, the performance of the projector with extra triangles, and bake-time cost over 1262 cars are not measured.
- Whether `Cells` (the shadow voxels) include interior voxels or only visible-surface voxels. I treated them as surface cells.
- I did not find an open-source project that automatically fits body kits to arbitrary car meshes. The result lists show manual / per-model workflows (sockets, authored kits) or generate the whole car parametrically. This is a limited search (a handful of queries), not an exhaustive one, and no awesome-list traversal beyond what the search returned.

## 8. Suggested next step (about a day)

1. In `car_surface.py`, emit a sidecar per car: wheel centres/radii, lamp centroids, glass extents and the fitted `y_c`. No change to the CAR3 format yet.
2. Write `tools/car_parts.py` with the landmark extractor, two spoiler styles, front lip and side skirts, and a voxel penetration/gap check.
3. Render a contact sheet for all 1262 cars (via the existing `render_reference.py`) and look for failures by category.
4. Add the remaining styles, the per-car override JSON, and the CAR3 merge.
