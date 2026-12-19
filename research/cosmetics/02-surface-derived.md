# Cosmetic upgrades, angle 2: surface-derived generation

Date: 2026-12-18. Status: FINAL (second pass added verified shrinkwrap, FFD/cage, CGAL and Manifold licence facts).
Scope: research only. Nothing in the repo was changed. Part of a 5-agent effort; this file covers building parts FROM the car's own mesh.

## 1. Summary and recommendation

**Recommendation: do not run a general-purpose surface-processing pipeline (segmentation + offset shells + FFD) on the raw meshes. Use a bbox-normalised, ray-cast "height-field + profile" fit, derived from the car's own surface, to place and shape pre-authored/parametric part templates.** In other words: *template parts, surface-fitted by probing the mesh*, not parts *grown* from the mesh.

Why, in one paragraph. I decoded the real CAR3 data for 7 cars (see §2). The meshes are soups of 8 to 187 welded shells, with 1 to 15 % boundary edges and 1 to 10 % non-manifold edges. Vertex flag semantics also differ between source families (`gt_simulation_*` use flags 0/124/252; `mc3_*`/`gt4_*` use 0/1/7/127/128/129/135), so "panel" and "glass" bits cannot be trusted as labels across the 1262 cars. Anything needing a watertight/manifold input (CGAL Boolean ops, Manifold, signed-distance via closed surfaces, Poisson/Laplacian editing of the car) will fail or need heavy repair. Everything that needs only *point queries against the triangle soup* (closest point, ray hit, unsigned distance, generalized winding number) is robust. The robust set is exactly what a template-fitting approach needs.

### Concrete pipeline (Python, `tools/`, bake time; output is a small per-car JSON "fit" file, not new meshes)

All steps work in the car-local frame the bake already defines: x = length (nose +X), y = lateral, z = up, voxel units, density 36/m (`tools/car_surface.py` `bake`: coordinates shifted to min = 0, `sx,sy,sz` from catalog).

1. **Load triangles from the CAR3 file** (decoder already exists in C#; a ~15-line numpy port is enough; I wrote one for the probe). Drop glass range (flag 127) and wheel triangles for fitting. Wheels are findable without ML: `car_surface.load_mesh` already tags wheel nodes (`node_id` 1..8) at bake time, so persist a per-triangle `wheel` bit into a side file or re-derive it by fitting 4 cylinders. *(Wheel bit is not in CAR3 today: unverified that it is recoverable from CAR3 alone; easiest is to emit the fit from `car_surface.py` where `wheel` is in hand.)*
2. **Build "silhouette height-fields" by ray casting** (`trimesh.ray` or a numba z-buffer: `car_surface.rasterize` is already a z-buffer; reuse it). Needed fields:
   - `Ztop(x,y)`: highest surface per (x,y) cell excluding glass → hood, roof, deck lid profile.
   - `Ysil(x,z)`: outermost lateral extent per (x,z) → sill line, fender width.
   - `Xnose(y,z)`, `Xtail(y,z)`: extreme x per (y,z) → bumper silhouettes.
   Because these are probes of the soup, shell count, holes and non-manifold edges do not matter.
3. **Locate zones with geometric rules, not semantic ML.** Take the centreline profile `Ztop(x, y=mid)`. Windshield base = point where glass (flag 127 or the dark MATERIAL colour range) first appears going rearward from the nose, or fallback to the steepest rise in `Ztop`. Hood = x in [nose-bumper-end, windshield-base], |y| within fender width. Front bumper = x in [Xnose, Xnose − ~0.10·sx], z in [ground+ε, belt line]. Sill = lateral extremum band between front-wheel rear edge and rear-wheel front edge (wheel positions from step 1), z < ~0.35·sz. Rear bumper and deck lid mirror this. Spoiler mount = highest rear `Ztop` point behind the roof, flat-ish. This is rule-based "semantic labelling by position", which on 1262 *cars* (one category, similar topology) is far more reliable than general shape segmentation.
4. **Fit a parametric template to each zone** (small least-squares): hood scoop = a swept-profile bump lifted `h` above `Ztop` along the fitted centreline curve with width = fraction of fender span; skirts = extruded strip offset outward by `d` voxels from `Ysil`, thickness set, ends tapered into wheel arches; bumper lip = 2D profile extruded along `Xnose(y,z)` outline then offset forward/down; spoiler = wing on 2 uprights whose feet are *snapped onto* `Ztop` samples (ray down until hit).
5. **Emit parts as small triangle meshes in car space** (a few hundred tris each) with paint = car paint colour (sampled from the panel colour already estimated by `bake`) or contrasting trim. Add them to the CAR3 index stream, or keep them as a sibling `parts/<id>.bin`, or generate at load time in C# from the fit JSON.

Run time cost estimate (not measured): numba z-buffers at 3x supersample already run per car in `bake`; the extra fields are 3 more rasterisations. Fits are tiny.

### When to add a heavier step

- Only if hood **conforming** (replacement bonnet that follows the original surface within 1 voxel) is wanted: use **unsigned distance + closest-point projection (shrinkwrap)** of a template grid onto the hood patch, offset by `h`. Robust (point queries only). Do not use OpenVDB level-set offset for this: the offset surface of a soup of 100+ shells fuses windows/wheels and fills gaps, and needs the 36/m grid at 6000+ voxel² resolution per car.
- Only if "body kit that matches the body flares" is wanted: **RBF / FFD / cage warp of the template** driven by landmark correspondences from step 3 (e.g. template's 12 landmarks → measured landmarks). That is a 12-point thin-plate or Gaussian RBF solve, a few ms, no mesh-quality requirement on the car. This is the correct use of deformation: deform the *template*, never the car.

### What I recommend NOT doing

- General mesh segmentation / learned part labelling (PartField, SAMPart3D, P3-SAM, PartNet-trained nets) on the cars: heavy, GPU/model deps, trained on watertight or clean ShapeNet-ish meshes, and still do not give "sill" or "front bumper lip" as separately fit-able geometry. Mentioned only as a fallback to label a few outliers (§4).
- Shell/offset surfaces of the full car via SDF (OpenVDB `LevelSetFilter::offset`, `createLevelSetDilatedMesh`): will not give clean bumpers/hoods on a multi-shell soup; the zone isolation problem remains.
- Mesh Booleans (CGAL corefinement, Manifold) to union parts with the car: needs watertight, which these meshes are not. Not needed: the game draws overlapping triangles with a depth buffer.

## 2. Evidence from the actual data (I ran this)

Script: scratchpad `probe.py` (my own CAR3 decoder, numpy, run with `python3 -I`; vertices welded at 1/8 voxel; flags = attribute byte 14 of the 18-byte vertex record per `CarMesh.Decode`: xyz 6 bytes, uv 4, rgb 3, coat 1, flags 1, normal 3). Catalog: 1262 cars; categories tuner 491, exotic 411, sport 221, muscle 91, truck 35, bike 13. Catalog `sx` (length) range 73–232 voxels, median 160; `sy` 26–97, median 69; `sz` 31–96, median 48.

| car | tris | welded shells | boundary edges / total | non-manifold edges | distinct flag values |
|---|---|---|---|---|---|
| 49_coupe | 14,612 | 34 | 946 / 22,250 | 180 | {55, 255} |
| cobra | 13,930 | 51 | 672 / 21,078 | 218 | {55, 255} |
| gt_simulation_amisn | 14,442 | 8 | 168 / 20,971 | 680 | {0, 124, 252} |
| gt_simulation_mgtor | 15,708 | 10 | 280 / 21,820 | 1,816 | {0, 124, 252} |
| gt_simulation_h_vrn | 15,228 | 10 | 185 / 21,918 | 941 | {0, 124, 252} |
| mc3_vp_is300_04 | 24,078 | 172 | 3,746 / 37,560 | 423 | {0,1,7,127,128,129,135} |
| gt4_fdeu0005 | 10,106 | 187 | 2,586 / 16,074 | 335 | {0,1,7,127,129,135,252} |

Reading: (a) none is manifold/closed; (b) shell count spans an order of magnitude; (c) flag semantics are per-source-family, so labels cannot be read from CAR3 flags uniformly (the `127` glass range is consistent in the mc3/gt4 family; 49_coupe/cobra use a different scheme and show no 127 at all). Triangle counts are low (10–25k), so brute-force point queries are cheap.
Caveat: only 7 of 1262 cars were probed. The welded-shell count is approximate (position welding at 1/8 voxel). The "flags" meaning is inferred from `car_surface.pack_mesh`, not from per-family documentation.

Axis facts I relied on, read from `tools/car_surface.py`: `load_mesh` swaps source axes so canvas +Y is down; the bake renders views (x,y,z-depth) top, (x,z) side, so mesh x = length, y = lateral, z = height (up). The comment says "nose faces +X". Not verified per car that every car's nose is +X; a 1-line check (front = end with the lower, glass-free height profile and headlight-like colours) should be added before relying on it.

## 3. Candidate approaches: pros / cons for THIS data

Legend: R = robustness on non-watertight multi-shell soups. Effort = relative engineering cost for a tools/ + C# integration.

### A. Template parts + ray-cast probe fit (RECOMMENDED)
Pros: R = high (point/ray queries only); deterministic; tiny output; works in Python at bake or C# at load; parts are clean authored geometry; failure modes are bounded (clamp params).
Cons: parts look "bolted on" unless ground contact/snap logic is careful; 1262 shapes need rules that adapt (trucks, bikes, 13 bikes probably excluded); needs per-zone sanity checks.
Effort: low-medium.

### B. Shrinkwrap / closest-point projection of a template grid onto a car patch
Blender 5.3 manual (read, first 1.8k chars): the Shrinkwrap modifier "moves each vertex of the object being modified to the closest position on the surface of the given mesh (using one of the four methods available)", with snap modes On Surface / Outside Surface / Above Surface and an offset; the manual warns Inside/Outside decisions "are done based on the target normal and [are] not always stable near 90 degree and sharper angles", which is exactly the failure to expect on soup normals. Blender is GPL, so use it as a reference for the method only; reimplement with trimesh/numba closest-point or ray queries. With point queries on a soup this is robust.
Pros: conforming hood/skirt strips; no watertight need. Cons: needs a clean patch region mask first (zone rules from A); projection can snap onto the wrong shell (e.g. wiper, windshield frame) unless restricted by normal/ray direction and a z-window.
Effort: low once A exists.

### C. Offset / shell surfaces (explicit normal offset of the zone patch)
Pros: simple for a hood patch: vertex + n·h. Cons: soup normals are inconsistent (non-manifold, 1–10 % of edges), offset self-intersects at creases; open patch boundaries need skirts. Works acceptably only for a small, smooth, pre-isolated patch (hood centre). Use projected height-field offset instead of normal offset (offset in z for hood top, in y for sills).

### D. SDF / voxel offset and booleans (OpenVDB, marching cubes)
Facts read: OpenVDB `meshToLevelSet` signed conversion "requires a closed surface but not necessarily a manifold surface", tolerant of self-intersections and degenerate faces and independent of orientation (OpenVDB docs, MeshToVolume.h reference). `meshToUnsignedDistanceField` "does not require a closed surface". `LevelSetFilter::offset(ValueType, mask)` moves the level set by world distance and accepts an optional alpha mask; `fillet` rounds concave edges; `dilateSdf` is "not to be confused with morphological dilation" which is `LevelSetFilter::offset`. Release notes list `createLevelSetDilatedMesh` (dilate a triangle mesh by a radius) and a `-shrinkwrap` action that "robustly converts a soup of polygons into a watertight shrinkwrapped surface" in vdb_tool. License: Apache-2.0 (README states relicensed from MPL-2.0).
Pros: the only way to get watertight offsets and boolean unions from a soup; mask-driven offsets (`mask`) allow a zone-limited inflate. Cons: resolution-bound (36/m grid is also what the game uses, so features finer than a voxel are lost: matches the aesthetic but means fillets/lips below 1 voxel disappear); heavy dependency (pyopenvdb wheel availability on Apple Silicon not verified); shrinkwrapped soup bridges gaps between hood and windshield and fills wheel arches; zone isolation problem remains.
Effort: medium-high. Use only as an optional "closing" step or to compute a hull for clearance tests.

### E. Generalized winding number as inside/outside oracle
Jacobson, Kavan, Sorkine-Hornung, "Robust Inside-Outside Segmentation using Generalized Winding Numbers", SIGGRAPH 2013 (abstract read: handles many connected components, self-intersections, non-manifold pieces and open boundaries; only requires "reasonably consistent orientation"; signed distance "smoothly pass through zero" whereas winding number has a sharp jump; harmonic away from surface). Barill et al. 2018 "Fast Winding Numbers for Soups and Clouds" (abstract read: tree-based, triangle soups and point clouds; applications include voxelization, signing distances, defect-tolerant mesh booleans). Code in libigl as `igl::fast_winding_number` (per the project page). Newer arXiv 2605.01536 "The Antipodal Method" claims 22x average speed over Jacobson 2013 (abstract read only; not verified).
Use here: decide whether a candidate part sample is inside the car body (to cull hidden part pieces, to validate hood clearance), and to build a clean voxel occupancy from the soup. Orientation consistency of these meshes is unverified (winding number needs it; flat 2-sided panels or flipped normals would break it).
Effort: medium via libigl Python bindings (license MPL-2.0, `LICENSE.MPL2` read).

### F. FFD / cage / RBF / biharmonic warps, Poisson/Laplacian editing
Use on the TEMPLATE only. The car itself needs none. Sources read: Sederberg & Parry 1986 "Free-Form Deformation of Solid Geometric Models" (SIGGRAPH '86, abstract read: works on surface primitives of any type, trivariate Bernstein polynomials, local or global; https://people.eecs.berkeley.edu/~sequin/CS285/PAPERS/Sederberg_Parry.pdf). Eurographics 2024 "A Survey on Cage-based Deformation of 3D Models" (https://diglib.eg.org/bitstream/handle/10.1111/cgf15060/v43i2star_01_15060.pdf, snippets read): FFD expresses vertices by lattice parameter coordinates; for cages "only mean value coordinates are well-defined for arbitrary cages" among simple closed-form coordinates; Green coordinates (Lipman et al. 2008, abstract read) add shape preservation. Yu et al. 2004 Poisson mesh editing (abstract read, https://cs.jhu.edu/~misha/Fall07/Papers/Yu04.pdf) edits gradient fields of a mesh, i.e. needs a proper connected surface. Nealen et al. hybrid cage+ARAP (abstract read) notes cage methods are fast but need a cage that approximates the shape. Libigl provides biharmonic/ARAP deformation and bounded biharmonic weights (tutorial chapter on real-time deformation was named in the fetched intro; not read in detail). Laplacian/Poisson/ARAP editing needs a manifold connected mesh (cotan Laplacian per connected component); a 100-shell soup breaks the usual assumptions, so don't deform the car. For the template, a 12–27 point RBF (thin plate or Gaussian) is enough; implementable in ~40 lines of numpy/C#.
Pros: removes "bolted-on" look when a bumper template must follow a nose that is round vs flat. Cons: RBF can fold if landmarks are inconsistent; clamp displacement.

### G. Semantic part labelling of the car (learned or geometric)
- Datasets/papers read (abstracts/snippets): PartNet (Mo et al., arXiv 1812.02713: 26,671 models, 573,585 part instances, 24 categories; benchmark for fine-grained semantic/instance segmentation); CGPart (arXiv 2103.14098: 21 vehicle CAD models, per-mesh labels incl. `bumper_front`, `bumper_back`, `hood`, `trunk`, `roof`, `frame_left/right`); a car-part dataset (arXiv 1811.10837) listing labels incl. `left side sill`, `front bumper`, `hood`, `tailgate`; component-grouping+CRF labelling "Learning to Group and Label Fine-Grained Shape Components" (arXiv 1809.05050: labels *modelling components* of stock models; notes cars decompose "into shell, hood, wheels, seats" and components over-segment functional parts); Yi et al. 2017 hierarchical shape segmentation and labelling from online repositories (scene graphs + part names). Recent training-free/learned methods (PartField, SAMPart3D, P3-SAM, PartLLM, PartAgent arXiv 2611.32554, TaskPart arXiv 2612.11164, FlexPart arXiv 2610.23659) appeared in search results; I only read abstracts/snippets. They need GPU/model weights and VLM calls.
Pros: could label arbitrary meshes. Cons: heavy infra; granularity not guaranteed (a sill is a 5-voxel-high strip); unverified accuracy on these low-poly, textured, multi-shell racing-game meshes; and the game needs *geometry fits*, not labels. Not recommended except as a QA/fallback for outliers.

## 4. Libraries and licenses (checked where marked)

| Lib | Use | License | Verified how |
|---|---|---|---|
| trimesh (Python) | ray, closest point, proximity, mesh load | MIT | LICENSE.md fetched |
| libigl (C++, Python `igl`) | winding number, biharmonic/ARAP, cotan ops | MPL-2.0 | `LICENSE.MPL2` fetched; README v2.5.0 |
| OpenVDB | mesh→(unsigned) SDF, offset, dilate, fillet, shrinkwrap | Apache-2.0 | README + LICENSE fetched |
| geometry3Sharp (C#) | MeshSignedDistanceGrid, MeshBoolean, DMesh3, remesh | Boost 1.0 | LICENSE fetched; README: repo updating to .NET 8 in dotnet8 branch (Jan 2026 note) |
| Manifold | robust Booleans for *manifold* meshes (our own clean template parts only) | Apache-2.0 | LICENSE fetched; README says it operates on manifold meshes |
| CGAL (PMP, Booleans, repair) | corefinement, hole fill, shape diameter etc. | dual GPL/LGPL + commercial; foundation packages LGPL, higher-level packages GPL (which package is which not checked) | https://doc.cgal.org/latest/Manual/license.html read. Risk: GPL would infect a distributed tool |
| MeshLib, VCGlib/MeshLab/PyMeshLab, geometry-central | various | not checked | named on awesome lists only |

Awesome lists consulted (search snippets only): zishun/awesome-geometry-processing, CameronBrooks11/awesome-computational-design, loonghao/awesome-cg-pipeline, VVingerfly/awesome-cpp-libs, Hippogriff/Awesomelist-3d, jslee02/awesome-graphics-libraries, JohnClarking/CoolEngines (lists geometry3Sharp). Existing repo file `research/awesome-lists-research.md` also covers voxel-focused lists (VoxSurf, SDFGen, obj2voxel); not duplicated here.

## 5. Risks

1. **Orientation/frame assumptions** (nose +X, z up) are read from code comments, not checked across all 1262 cars.
2. **Glass/wheel identification** from CAR3 flags is inconsistent by source family; wheel bit is available only at bake time in `car_surface.py`.
3. **Outlier shapes**: 13 bikes, 35 trucks (open beds), open-wheel/exotics with hoods fused to fenders. Need per-category rules or an exclusion list.
4. **Visual fit tolerance** at 36 voxel/m is ~2.8 cm/voxel: small gaps (1 voxel) are visible as floating parts; need snap-to-surface and deliberate 0–1 voxel overlap.
5. **Overlap with existing livery/paint**: hood/spoiler paint should be sampled from the bake's panel colour, not from vertex colours (textured meshes).
6. **File size**: CAR3 is ~204 MB for 1262 cars; adding 5 parts of a few hundred tris is small, but regenerating CAR3 changes checksums (`CarMeshData.Load` verifies a version checksum), so ship parts as a separate file or generate at load time.

## 6. Unverified / not done

- No part was actually generated or rendered; the fit pipeline is a design, not tested. No timings measured.
- Only abstracts/snippets of FFD, cage, Poisson and winding-number papers were read, not full text. ARAP and bounded biharmonic weights papers were not opened; libigl's tutorial was only read at the intro level.
- pyopenvdb / libigl-python wheel availability for macOS arm64 not checked.
- Which CGAL packages are LGPL vs GPL not checked; MeshLib not evaluated; no search of g3sharp's DMesh3/MeshSignedDistanceGrid source (named from memory, not read).
- Whether a hood "scoop"/skirt/bumper template with a 12-landmark RBF looks good at 36 voxel/m is a hypothesis, untested.
- 7 of 1262 cars probed.
- arXiv ids in 2605–2612 range come from search results as returned; titles/abstracts read only from snippets.

## 7. Sources read (URL, access date 2026-12-18, what was read)

- https://github.com/zishun/awesome-geometry-processing (search snippet: lists CGAL, libigl, Boost.Geometry)
- https://github.com/JohnClarking/CoolEngines (snippet: geometry3Sharp, OpenVDB, CGAL, libigl)
- https://raw.githubusercontent.com/gradientspace/geometry3Sharp/master/README.md and /LICENSE (first 2.5k chars; Boost licence, dotnet8 branch note)
- https://raw.githubusercontent.com/AcademySoftwareFoundation/openvdb/master/README.md and /LICENSE (Apache-2.0; relicensed from MPL-2.0)
- https://openvdb.org/documentation/doxygen/MeshToVolume_8h.html and namespaceopenvdb_1_1v14__0_1_1tools.html (signed vs unsigned conversion semantics, `createLevelSetDilatedMesh`, `dilateSdf`, `distanceFieldToSDF`)
- https://openvdb.org/documentation/doxygen/classopenvdb_1_1v14__0_1_1tools_1_1LevelSetFilter.html and master LevelSetFilter.h (offset/fillet semantics, optional mask)
- https://openvdb.org/documentation/doxygen/changes.html and vdb_tool README (mesh2udf, shrinkwrap, close/open/dilate actions)
- https://raw.githubusercontent.com/libigl/libigl/main/LICENSE.MPL2, /README.md; https://libigl.github.io/tutorial/ (intro only)
- https://raw.githubusercontent.com/mikedh/trimesh/main/LICENSE.md (MIT)
- https://raw.githubusercontent.com/elalish/manifold/master/README.md (first 2.5k chars)
- https://doc.cgal.org/latest/Polygon_mesh_processing/ (first 3.5k chars: package reorganisation in 6.2; definition of polygon mesh as 2-manifold; defects not excluded combinatorially)
- https://igl.ethz.ch/projects/winding-number and the 2013 paper PDF abstract/snippets; https://dgp.toronto.edu/projects/fast-winding-numbers (abstract, libigl pointer)
- arXiv 1812.02713 (PartNet), 2103.14098 (CGPart), 1811.10837, 1809.05050, https://geometry.stanford.edu/lgl_2024/papers/yghksy-lhsslor-17/ (snippets/abstracts)
- Local files read: `csharp/src/Racer.Game/Render/CarMesh.cs`, `tools/car_surface.py` (lines 1-200), `csharp/src/Racer.Core/Assets/catalog.json` (stats only), `data/cars/*.bin` (7 cars decoded).
