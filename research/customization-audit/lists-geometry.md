# Awesome-list scout: geometry validation for attached parts (lists-geometry)

Date: 2026-12-20. Sub-agent slug: `lists-geometry`. Research only: no code was edited, built or
tested; all star counts and last-push dates are a `gh api repos/<owner>/<repo>` snapshot taken
2026-12-20. Lists were fetched from `raw.githubusercontent.com/<owner>/<repo>/HEAD/README.md`
(ad-si uses `readme.md`); every list and source file cited below was opened in this run.

Angle: libraries, algorithms and repos that help **detect floating / intersecting / gapped parts**,
conform parts to a host surface, compute offsets / clearances / decal projection, or validate fit
on arbitrary bodies — mapped onto 2-5 Racer's procedural `CarKit` parts and the Voxel/CAR3 car meshes.

## 1. Lists traversed (6 primary lists + 1 stub)

| # | Awesome list | ★ / last push | Licence | Sections opened & relevant entries | Yield for this audit |
|---:|---|---|---|---|---|
| 1 | [jslee02/awesome-collision-detection](https://github.com/jslee02/awesome-collision-detection) | 1,049 / 2026-12-15 | CC0-1.0 | **Libraries** (FCL, coal/HPP-FCL, Bullet, MuJoCo, PhysX, Parry, OpenGJK, Tight-Inclusion, pytorch_volumetric); **Mesh Processing** (libigl, CoACD, cinolib, bounding-mesh); **Papers** (triangle-triangle tests, penetration depth, SDF collision, nearest neighbor); [COMPARISONS.md](https://github.com/jslee02/awesome-collision-detection/blob/HEAD/COMPARISONS.md) feature/shape matrices | Best index for mesh–mesh **distance / collision / penetration** queries; COMPARISONS says mesh shapes are supported by FCL/coal/Bullet/MuJoCo/PhysX/Parry/pytorch_volumetric and that libccd/OpenGJK are convex-only ([COMPARISONS.md:34-56](https://github.com/jslee02/awesome-collision-detection/blob/HEAD/COMPARISONS.md#L34-L56)); licences listed there: FCL/coal BSD-3-Clause, Bullet Zlib, Parry Apache-2.0, OpenGJK GPL-3.0. |
| 2 | [atkirtland/awesome-computational-geometry](https://github.com/atkirtland/awesome-computational-geometry) | 140 / 2026-09-19 | CC0-1.0 | **Libraries**: CGAL, Wykobi, **geometry3Sharp**, UIUC Computational Geometry Software Libraries, Geometric Tools, GeoLib, S2, hull.js, Unity computational-geometry library | Surfaces a **C#** option, `gradientspace/geometry3Sharp` ("Boost-licensed C# library for geometric computing", list line 56); and general primitive/distance references. |
| 3 | [mlightcad/awesome-cad](https://github.com/mlightcad/awesome-cad) | 271 / 2026-12-19 | MIT | Desktop 3D CAD (FreeCAD, Blender, OpenSCAD, SolveSpace, **DabbleCAD** "remesh, repair, and print analysis", FreeShape "interference check"); Code-driven CAD (**Manifold** CSG/SDF); Specialized tools (ModelViewer "Mesh repair, shrink wrap, subdivision and surface analysis (CGAL)"); **Mesh Processing & Boolean Engines** (CGAL, libigl, Manifold, OpenVDB) | Best list for **booleans, repair and surface analysis**; also names UI-level "interference check" and "print analysis" workflows (list lines 257-301, 952-985, 1000-1024). |
| 4 | [ad-si/awesome-3d-printing](https://github.com/ad-si/awesome-3d-printing) | 2,220 / 2026-11-25 | CC0-1.0 | CAD Tools (Blender, OpenSCAD, FreeCAD, OwlCAD "print check"), Slicers, Online Tools (Polyvia3D "viewer, and repair tool", STLFixer "STL inspection and repair", Meshdiff "compare two versions of a 3D model", SimplexGen "repair, retopology, boolean") | Tools/services list only: **no geometry libraries or source repos** for fit checks (readme.md lines 120-179, 385-447). Useful as vocabulary ("print check / repair / diff"), not as code candidates. |
| 5 | [CadQuery/awesome-cadquery](https://github.com/CadQuery/awesome-cadquery) | 200 / 2026-12-10 | CC0-1.0 | CLIs (`mesh2cad`, self-check against input mesh); Extensions (assembly-mesh-plugin; **argus-diff** "Geometric diff and CI for STEP/mesh files ... mass/interference gates, GitHub Action"); Misc (`ObjectDNA` fit point clouds of brackets/enclosures to editable CAD); `mesh2cad` | Gives concrete **CI gate patterns** for geometry regressions: face/body change detection, mass/interference gates, a machine-readable manifest with exit codes (list lines 16-43; entries not source-opened). |
| 6 | [zishun/awesome-geometry-processing](https://github.com/zishun/awesome-geometry-processing) | 178 / 2026-03-22 | none detected | General Libraries (CGAL, CinoLib, Geogram, Geometry Central, LibIGL), GUI, Mesh Generation, **Boolean Operations** (CGAL, Geogram tetrahedral booleans, libigl mesh arrangements), Geodesic Distance, Others (Instant Meshes, mmg, ShapeOp) | Core geometry-processing library index; already traversed in depth in [research/customization-v3/lists-geometry.md]( /Users/nicolas/Documents/github/2-5-racer/research/customization-v3/lists-geometry.md), re-fetched here. No fit-validation section. |
| — | [jduckles/awesome-procedural-cad](https://github.com/jduckles/awesome-procedural-cad) | stub | — | README opened: 16 lines, only lithophane services and laser-cut box generators | No usable entries. Procedural-modelling lists were already covered by [customization-v3/lists-procedural.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/lists-procedural.md) (12 lists, 0 validation libraries). |

## 2. Findings from the lists

1. **No opened list has a section for "part attachment / floating-part / clearance audit" on arbitrary
   car-like bodies.** The usable material is scattered across collision detection (distance, penetration,
   CCD), CAD kernels (booleans, interference gates), and geometry processing (Hausdorff distance,
   winding numbers, offset surfaces, repair).
2. The collision list's companion matrix is the clearest guide to what each library actually supports:
   collision + distance + CCD are marked Yes for FCL, coal, Bullet, MuJoCo, PhysX, Parry; distance-only for
   OpenGJK and libccd (convex only); mesh shapes Yes for FCL/coal/Bullet/MuJoCo/PhysX/Parry/pytorch_volumetric
   ([COMPARISONS.md:16-56](https://github.com/jslee02/awesome-collision-detection/blob/HEAD/COMPARISONS.md#L16-L56)).
3. The CAD list's blurb for **Manifold** says "Robust handling of non-manifold geometry" (list lines 415-419), but
   Manifold's own README states the opposite guarantee boundary: *"you'll get an error status if the imported
   mesh isn't manifold. We provide a `Merge` function to fix slightly non-manifold meshes, but in general you
   may need one of the automated repair tools that exist mostly for 3D printing."*
   ([README.md:71](https://github.com/elalish/manifold/blob/master/README.md#L71)). Trust the README over the list blurb:
   2-5 Racer's multi-shell CAR3 soups may need cleaning before Manifold booleans.
4. **C# support is rare.** Of all opened lists, only atkirtland's computational-geometry list names a
   full C# geometry library (`geometry3Sharp`), and Manifold's README lists a C# NuGet binding
   (`ManifoldNET`, external maintenance) ([README.md](https://github.com/elalish/manifold/blob/master/README.md)).
   FCL/coal's OpenGJK is also listed as having C# bindings in the collision comparison table (line 25 of
   `COMPARISONS.md`), but OpenGJK is a minimum-distance (convex) library, not a mesh boolean.
5. **CI-gating precedents** appear only in the CAD/CadQuery lists (`argus-diff`: mass/interference gates +
   PR comment action; `caddiff`: `diff_manifest.json` + exit codes for CI; Meshdiff in the 3D-printing list:
   visual model diff). None is a drop-in C# in-game check; they are templates for a JSON audit manifest and
   exit-code thresholds.
6. **What 2-5 Racer already computes is a good foundation, but current tests only cover bounds and
   distinctness.** `tools/car_fit.py` measures voxel cells and writes `fit.json` with top/nose/rear/side
   grids and wheels (docstring lines 1-16; write/check lines 374-394); `tools/car_mesh_fit.py` decodes CAR3
   triangles (positions, tri indices, colour, flags) and measures wheel centre/tyre radius/rim/faces/arch gap
   (lines 1-27, 80-125); `CarFit.cs` exposes `TopAt`, `NoseX`, `RearX`, `SideAt`, `Clearance`
   ([CarFit.cs:108-141, 85-86](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/CarFit.cs#L108-L141));
   `CarKit.Builder` accumulates generated `Vertices`, `Indices` and `Boxes` per build
   ([CarKit.Mesh.cs:27-31](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs#L27-L31)).
   In `CustomizeTests.cs`, `InBounds` checks only that vertices stay inside padded bounds and boxes <= 600
   (lines 21-28), and `EveryGeometryOptionStaysInsideThePaddedBoundsOnEveryCar` / `EveryShapeOptionIsDistinctOnEveryCar`
   check bounds and distinctness across the catalog (lines 31-81) — no gap, penetration or island check was found in
   the files opened. `PartsSheet.Run` renders contact sheets per car/option for visual review
   ([PartsSheet.cs:7-48](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/PartsSheet.cs#L7-L48)).

## 3. Ranked candidate repos

Ranking is by expected value for reading source and porting an **audit** into 2-5 Racer's C# pipeline:
native C# / permissive licence / small readable API first. Every "source paths opened" file was fetched
from the default branch this run.

| # | Repo (★, language, licence, last push) | Source paths opened | What it gives the audit | Exact criterion / test to adapt |
|---:|---|---|---|---|
| 1 | [gradientspace/geometry3Sharp](https://github.com/gradientspace/geometry3Sharp) (1,908 ★, C#, **BSL-1.0**, 2026-01-09) | `spatial/DMeshAABBTree.cs`, `queries/MeshQueries.cs`, `queries/MeshValidation.cs`, `spatial/MeshSignedDistanceGrid.cs`, `spatial/BasicProjectionTargets.cs`, `mesh_ops/MeshAssembly.cs`, `mesh_ops/MeshAutoRepair.cs`, `mesh_ops/MeshBoolean.cs`, `mesh_ops/MeshICP.cs` | Pure C# BVH over triangle meshes: nearest-triangle/vertex queries, mesh–mesh intersection and nearest-pair, inside/winding-number tests, signed-distance voxel grid, mesh projection target, connected-solid decomposition and repair — directly portable or referenceable with no native dependency. | **Gap:** per generated part triangle/vertex, `DMeshAABBTree3.FindNearestTriangle` ([line 122](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L122)) / `FindNearestTriangles(otherTree, … out distance)` ([line 818](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L818)) against the stock body mesh; fail when P95 nearest-point distance > 0.5 voxel or max > 1.5 voxels. **Penetration:** `TestIntersection(IMesh)` ([line 447](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L447)) and `FindAllIntersections(otherTree)` ([line 677](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L677)); note the source warning that it *"does not return coplanar intersections"* ([lines 672-676](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L672-L676)) — add a separate coplanar/z-fight test. **Embedding:** `IsInside(p)` ([line 969](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L969)) / `WindingNumber(p)` ([line 1076](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L1076)); `MeshSignedDistanceGrid` ([lines 40-118](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/MeshSignedDistanceGrid.cs#L40-L118)) gives signed distance/depth. **Detached islands:** `MeshAssembly.Decompose()` separates `ClosedSolids` and `OpenMeshes` ([MeshAssembly.cs:41](https://github.com/gradientspace/geometry3Sharp/blob/master/mesh_ops/MeshAssembly.cs#L41)); **snapping:** `MeshProjectionTarget.Project` ([BasicProjectionTargets.cs:32-56](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/BasicProjectionTargets.cs#L32-L56)). |
| 2 | [elalish/manifold](https://github.com/elalish/manifold) (2,519 ★, C++, **Apache-2.0**, 2026-12-20; C# binding `ManifoldNET` listed) | `include/manifold/manifold.h`, `src/manifold.cpp`, `README.md` | Industrial robust CSG/boolean + exact measurement APIs: `MinGap`, `WindingNumber`, `RayCast`, `Volume`, `BoundingBox`, `SplitByPlane`, `Status`; ideal as an **offline ground-truth auditor** (or via ManifoldNET) once per-shell meshes are manifold. | **Penetration:** `(part ^ body).Volume()` ([manifold.h:197, 232-240](https://github.com/elalish/manifold/blob/master/include/manifold/manifold.h#L197-L240)); pass if intersection volume ≤ small fraction of part volume. **Gap/float:** `MinGap(body, searchLength)` returns 0 if solids intersect, otherwise min gap in `[0, searchLength]` ([manifold.h:198](https://github.com/elalish/manifold/blob/master/include/manifold/manifold.h#L198); [manifold.cpp:1289-1310](https://github.com/elalish/manifold/blob/master/src/manifold.cpp#L1289-L1310)); flag gaps > 1.5 voxels. **Embedded:** `WindingNumber(points)` returns 0 outside, 1 inside a non-overlapped manifold; values ≠ 0/1 signal overlap/inversion ([manifold.cpp:1323-1345](https://github.com/elalish/manifold/blob/master/src/manifold.cpp#L1323-L1345)). **Clearance carving:** `TrimByPlane`/`SplitByPlane` for axle/arch clearance checks. Caveat: non-manifold import yields `Error` status ([README.md:71](https://github.com/elalish/manifold/blob/master/README.md#L71)); verify `Status()` before trusting a result. |
| 3 | [mikedh/trimesh](https://github.com/mikedh/trimesh) (3,779 ★, Python, **MIT**, 2026-12-19) | `trimesh/proximity.py`, `trimesh/intersections.py`, `trimesh/repair.py`, `trimesh/registration.py`, `trimesh/graph.py`, `trimesh/comparison.py`, `trimesh/boolean.py` | Python batch-audit workbench; can be fed decoded CAR3 triangles (`tools/car_mesh_fit.py` decode gives `xyz, tri, colour, flags`) to measure all cars offline and calibrate thresholds; MIT is safe for tooling. | **Signed distance & sampling:** `proximity.closest_point(mesh, points)` ([line 142](https://github.com/mikedh/trimesh/blob/main/trimesh/proximity.py#L142)) and `signed_distance(mesh, points)` ([line 239](https://github.com/mikedh/trimesh/blob/main/trimesh/proximity.py#L239)) — note sign convention: **outside negative, inside positive** (docstring lines 243-245); classify part samples inside body fraction and max outside gap. **Thin/vanishing parts:** `proximity.thickness(mesh, points, method="max_sphere"|"ray")` ([line 558](https://github.com/mikedh/trimesh/blob/main/trimesh/proximity.py#L558)). **Clearance slices:** `intersections.mesh_plane` ([line 16](https://github.com/mikedh/trimesh/blob/main/trimesh/intersections.py#L16)), `mesh_multiplane` ([line 205](https://github.com/mikedh/trimesh/blob/main/trimesh/intersections.py#L205)), `slice_faces_plane` ([line 410](https://github.com/mikedh/trimesh/blob/main/trimesh/intersections.py#L410)) at wheel-centre x and centreline to measure skirt–ground, tyre–arch and bumper–wheel gaps. **Broken/non-watertight:** `repair.broken_faces` ([line 186](https://github.com/mikedh/trimesh/blob/main/trimesh/repair.py#L186)), `fill_holes` ([line 215](https://github.com/mikedh/trimesh/blob/main/trimesh/repair.py#L215)), `stitch` ([line 279](https://github.com/mikedh/trimesh/blob/main/trimesh/repair.py#L279)); connected components in `graph.py`. **Registration (optional):** `registration.mesh_other` ([line 48](https://github.com/mikedh/trimesh/blob/main/trimesh/registration.py#L48)), `icp` ([line 335](https://github.com/mikedh/trimesh/blob/main/trimesh/registration.py#L335)) if fitting template parts to measured surfaces. |
| 4 | [flexible-collision-library/fcl](https://github.com/flexible-collision-library/fcl) (1,785 ★, C++, BSD-3-Clause per `LICENSE` file opened, 2026-12-15) | `include/fcl/narrowphase/distance_request.h`, `include/fcl/narrowphase/distance.h`, `include/fcl/narrowphase/collision_request.h`, `include/fcl/geometry/bvh/BVH_model.h` | Reference semantics for signed distance between triangle-mesh BVH models: `DistanceRequest` has `enable_nearest_points`, `enable_signed_distance`, `rel_err`/`abs_err`, `distance_tolerance`; header explains positive distance only outside collision and a workaround for negative distance (negated penetration depth, max over contacts) when `enable_signed_distance` is set ([distance_request.h:50-112](https://github.com/flexible-collision-library/fcl/blob/master/include/fcl/narrowphase/distance_request.h#L50-L112)). `BVHModel` loads triangle soups (`beginModel`/`addSubModel`/`endModel`, [BVH_model.h:97-112](https://github.com/flexible-collision-library/fcl/blob/master/include/fcl/geometry/bvh/BVH_model.h#L97-L112)). | **One signed metric per part–body pair:** distance > 0 = nearest clearance; distance < 0 = penetration depth (max contact). Use as formal definition if reimplementing a signed mesh-mesh test; C++/offline, not a C# dependency. Caveat: repo licence metadata shows NOASSERTION, but the opened `LICENSE` text is the BSD 3-clause agreement. |
| 5 | [CGAL/cgal](https://github.com/CGAL/cgal) (6,168 ★, C++, GPL-3.0-or-later/LGPL-3.0-or-later per-file per prior v3 report; repo metadata NOASSERTION; 2026-12-18) | `Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h`, `…/self_intersections.h`, `…/connected_components.h` | Authoritative definitions and implementable algorithms for **Hausdorff distance / conformity** and repair/segmentation diagnostics; GPL/commercial — treat as algorithm reference, reimplement metrics in C#. | **Max gap (floating tip):** one-sided `approximate_Hausdorff_distance(tm1, tm2)` = farthest sampled point of part from body ([distance.h:1136-1185](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L1136-L1185)); `approximate_symmetric_Hausdorff_distance` = max of both directions ([lines 1195-1213](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L1195-L1213)); `bounded_error_Hausdorff_distance` gives a guaranteed bound with `error_bound` ([lines 2469-2530](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L2469-L2530)); `bounded_error_symmetric_Hausdorff_distance` ([lines 2556-2575](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L2556-L2575)). **Self-intersection:** `does_self_intersect(tmesh)` ([self_intersections.h:800, 868](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/self_intersections.h#L800-L871)). **Islands/parts:** `connected_components`, `number_of_connected_components`, `keep_largest_connected_components` ([connected_components.h:203, 306, 390](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/connected_components.h#L203-L390)). |
| 6 | [libigl/libigl](https://github.com/libigl/libigl) (5,147 ★, C++; opened headers carry **MPL-2.0** notice, repo metadata GPL-3.0, 2026-12-04) | `include/igl/point_mesh_squared_distance.h`, `include/igl/winding_number.h`, `include/igl/fast_winding_number.h`, `include/igl/offset_surface.h`, `include/igl/AABB.h`, `include/igl/connected_components.h`, `include/igl/remove_duplicate_vertices.h`, `include/igl/segment_segment_intersect.h` | Compact header algorithms for point-to-mesh distance, winding numbers on triangle soups (regular + fast Barill et al. 2018), and marching-cubes offset surfaces; good for validating our in-house C# distance/winding reimplementation. | **Gap samples:** `point_mesh_squared_distance(P, V, F, sqrD, I, C)` returns squared distance, closest primitive and closest point per query ([header lines 13-60](https://github.com/libigl/libigl/blob/main/include/igl/point_mesh_squared_distance.h#L13-L60)); handles degenerate triangles. **Inside/outside on imperfect soup:** `winding_number(V, F, O, W)` for a triangle mesh/soup ([winding_number.h:24-45](https://github.com/libigl/libigl/blob/main/include/igl/winding_number.h#L24-L45)); fast approximation via `fast_winding_number` ([fast_winding_number.h:7-35](https://github.com/libigl/libigl/blob/main/include/igl/fast_winding_number.h#L7-L35)). **Offset envelope / clearance:** `offset_surface(V, F, isolevel, s, signed_distance_type, SV, SF, GV, side, S)` extracts an iso-level surface from a signed-distance grid ([offset_surface.h:11-57](https://github.com/libigl/libigl/blob/main/include/igl/offset_surface.h#L11-L57)); useful as a reference for a 1–2 voxel outward shell/widebody or clearance envelope test. Note the licence discrepancy between opened file headers (MPL-2.0) and GitHub metadata (GPL-3.0) — verify per-file before copying code. |

## 4. Top-candidate skim notes (what was actually confirmed in source)

1. **geometry3Sharp** — best fit for 2-5 Racer because it is C#, permissive BSL-1.0
   ([gh metadata](https://github.com/gradientspace/geometry3Sharp); source headers read
   *"Distributed under the Boost Software License, Version 1.0"*, e.g.
   [`MeshBoolean.cs:1-10`](https://github.com/gradientspace/geometry3Sharp/blob/master/mesh_ops/MeshBoolean.cs#L1-L10)),
   and it already separates the exact operations an attachment audit needs:
   `DMeshAABBTree3.FindNearestTriangle` / `FindNearestTriangles` for distance,
   `TestIntersection` / `FindAllIntersections` for triangle overlap, `IsInside` / `WindingNumber` for
   containment, and `MeshAssembly.Decompose` to split connected shells into `ClosedSolids` and
   `OpenMeshes` ([MeshAssembly.cs:17-70](https://github.com/gradientspace/geometry3Sharp/blob/master/mesh_ops/MeshAssembly.cs#L17-L70)).
   `MeshAutoRepair` contains repair heuristics (duplicate/coincident-edge cleanup, erosion iterations)
   ([MeshAutoRepair.cs:19-70](https://github.com/gradientspace/geometry3Sharp/blob/master/mesh_ops/MeshAutoRepair.cs#L19-L70)).
   Caveats confirmed in source: `FindAllIntersections` skips coplanar intersections; `MeshBoolean.Compute`
   carries developer TODOs (*"no good for coplanar regions…"*) and asserts closed inputs, so do not use it as
   the primary penetration-depth oracle ([MeshBoolean.cs:25-76](https://github.com/gradientspace/geometry3Sharp/blob/master/mesh_ops/MeshBoolean.cs#L25-L76)).
2. **Manifold** — strongest correctness semantics for offline checks: `MinGap` is implemented as bbox
   early-out → boolean intersection test (return 0 if non-empty) → BVH nearest gap up to `searchLength`
   ([manifold.cpp:1289-1310](https://github.com/elalish/manifold/blob/master/src/manifold.cpp#L1289-L1310));
   `WindingNumber` distinguishes outside (0), inside (1), overlapping/inverted regions (other values)
   ([manifold.cpp:1323-1345](https://github.com/elalish/manifold/blob/master/src/manifold.cpp#L1323-L1345));
   `RayCast` and `Volume` are in the public header ([manifold.h:197-200](https://github.com/elalish/manifold/blob/master/include/manifold/manifold.h#L197-L200)).
   Caveat: manifold inputs only; CAR3 car soups are multi-shell/non-manifold, so test whether part shells and
   body shells close cleanly or repair first.
3. **trimesh** — easiest way to run a **catalog-wide audit script** without touching the C# game: decode CAR3
   directly (same binary layout as `tools/car_mesh_fit.py` lines 19-50), then use `signed_distance`,
   `thickness`, `mesh_plane`, `repair.broken_faces`, and graph components. Watch the sign convention (outside
   negative, inside positive) and do not rely on `trimesh.boolean` without an external backend.
4. **FCL** — the header's own documentation gives the canonical signed-distance contract: positive distance
   when separate; with `enable_signed_distance=true` negative distance is the negated **maximum penetration
   depth over contacts** (workaround via penetration computation) ([distance_request.h:62-92](https://github.com/flexible-collision-library/fcl/blob/master/include/fcl/narrowphase/distance_request.h#L62-L92)).
   Use this wording in the audit report/manifest so "penetration" is unambiguous.
5. **CGAL** — supplies the textbook metric for "does the part follow the host surface": one-sided and
   symmetric Hausdorff distance with sampling (`sample_triangle_mesh`) and bounded-error variants; plus
   `does_self_intersect` and component counting. Port only the metric definitions, not code (GPL/commercial).
6. **libigl** — concise algorithm references for point-set-to-mesh distances (`point_mesh_squared_distance`),
   winding numbers (`winding_number`, `fast_winding_number`), and voxel signed-distance -> marching-cubes
   `offset_surface`. Useful for validating a C# reimplementation on the same sampled point sets.

## 5. Gaps, caveats, unverified items

- **No library was executed against repo data** (research-only run: no build/test/run). Threshold numbers
  proposed in §3 are starting points to calibrate against `PartsSheet` renders and `fit.json` units
  (voxel units; e.g. wheel radius ~12.9, rim ~11.3, arch gap ~0.5 in `49_coupe` in
  [fit.json](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Assets/fit.json), single-line JSON).
- **List-only entries not source-opened:** `argus-diff`, `caddiff`, `Polyvia3D`, `STLFixer`, `Meshdiff`,
  `SimplexGen`, `OwlCAD`, `DabbleCAD`, `ModelViewer`, `CoACD`, `Coal`, `Parry`, `OpenGJK`, `OpenVDB`. Their
  descriptions above are only what the opened lists say.
- **Fetch failures noted:** `CGAL`'s `repair.h` and `orient_polygon_soup.h` raw paths returned empty/404 from
  `raw.githubusercontent.com` during this run, so only `distance.h`, `self_intersections.h` and
  `connected_components.h` were verified; `libigl/intersect_other.h` 404'd, so libigl notes rely on the
  headers listed in the table. CGAL per-file licence was not re-opened this run (repo metadata NOASSERTION;
  prior report `research/customization-v3/lists-geometry.md` cites `Installation/LICENSE`).
- **Licence checks performed this run:** geometry3Sharp BSL-1.0 (`gh api`) and Boost licence header in
  `MeshBoolean.cs`; Manifold Apache-2.0 (`gh api`) and README; trimesh MIT (`gh api`); FCL `LICENSE` text
  opened (BSD 3-clause) though metadata shows NOASSERTION; libigl header notice MPL-2.0 vs metadata GPL-3.0;
  CGAL metadata NOASSERTION; lists: collision CC0-1.0, computational-geometry CC0-1.0, awesome-cad MIT,
  awesome-3d-printing CC0-1.0, awesome-cadquery CC0-1.0, zishun none detected, jduckles stub not queried.
- **No awesome list surveyed here is automotive-specific or offers a turnkey "attached-part validator"**;
  the practical path is a small in-house audit built from geometry3Sharp-style BVH distance/containment
  queries, cross-checked offline with trimesh/Manifold.

## Actionable for 2-5 Racer

1. **Add a pure-C# `PartFitAudit`** (no renderer dependency) that builds a BVH over the stock car triangles
   and, for each generated `CarKit.Builder` part across the 1,241 non-bike cars × every slot option, computes
   per-part: (a) P95/max nearest distance to host surface, (b) intersecting-triangle count / inside-sample
   fraction, (c) connected-component count and max distance of each island to host. Port/reference
   `geometry3Sharp` (`DMeshAABBTree3.FindNearestTriangle/FindNearestTriangles/TestIntersection/IsInside`,
   `MeshAssembly.Decompose`) — BSL-1.0, C#; alternatively use it behind a `tools/` console audit.
2. **Use a signed mesh–mesh metric for penetration**, with FCL's contract: positive distance = clearance,
   negative = negated maximum penetration depth when `enable_signed_distance` ([distance_request.h:62-92](https://github.com/flexible-collision-library/fcl/blob/master/include/fcl/narrowphase/distance_request.h#L62-L92)).
   Flag parts whose penetration depth > ~1 voxel or whose intersection volume / part volume > ~10 %, and
   parts whose part samples are > 50 % inside the body ("vanished into body").
3. **Add the missing coplanar/z-fight test.** `geometry3Sharp.FindAllIntersections` skips coplanar overlaps
   ([DMeshAABBTree.cs:672-676](https://github.com/gradientspace/geometry3Sharp/blob/master/spatial/DMeshAABBTree.cs#L672-L676)),
   while the projector resolves depth with `if (z <= depth[j] + .0001) continue`
   ([CarProjector.cs:104](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs#L104)).
   Render/scan a depth-difference mask around part pixels (or test triangles for near-parallel overlap within
   ~0.25 voxel) and fail on speckled/depth-close overlaps; keep the existing `Pick` buffer path
   ([CarProjector.cs:145-146](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs#L145-L146))
   for mapping flagged pixels back to body locations.
4. **Use `fit.json` wheel records and `CarFit` surfaces for clearance rules:** compare part vertices against
   tyre radius/face/inner/arch-gap/mid fields (`WheelFields` in [CarFit.cs:69-84](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/CarFit.cs#L69-L84);
   `tools/car_mesh_fit.py` lines 17-27, 80-125) and `Clearance` ([CarFit.cs:86](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/CarFit.cs#L86));
   require ≥0.5 voxel static clearance from tyres and ground; mirror-symmetry check around `yc` with ≤0.25 voxel
   vertex error. Also test "thin/vanishing": minimum part thickness via ray/max-sphere test (trimesh
   `thickness`, [proximity.py:558](https://github.com/mikedh/trimesh/blob/main/trimesh/proximity.py#L558)).
5. **Batch-calibrate offline with trimesh (MIT) or Manifold (Apache-2.0)** using the decoded CAR3 triangles
   and exported part meshes; compute signed-distance/inside fractions, `mesh_plane` wheel-arch and centreline
   slices, and Manifold `MinGap`/intersection volume to pick stable thresholds per body type (kei/sedan/pickup/
   van/supercar/off-roader) before encoding them in C# tests.
6. **Turn thresholds into CI gates and a manifest**, following the CAD-list precedents (`argus-diff`
   interference gates; `caddiff` `diff_manifest.json` + exit codes): emit per-car/per-option metrics JSON,
   fail the suite when any car regresses, add a test beside `CustomizeTests.InBounds`
   ([CustomizeTests.cs:21-32](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/CustomizeTests.cs#L21-L32)),
   and pair the numeric gate with `PartsSheet` contact sheets + Jev visual rubric for the rendered side.
