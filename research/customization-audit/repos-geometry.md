# Repo deep dive: geometry processing, fitting and collision metrics for a voxel part audit

Date: 2026-12-20. Sub-agent slug: `geometry`. Research only: no game code was edited, built, run
or committed; nothing from the cloned libraries was executed against repo data. I read the clones'
source files and computed descriptive statistics read-only from `fit.json` / `catalog.json` with Python.

Inputs consumed: [`BRIEF.md`](BRIEF.md), [`lists-geometry.md`](lists-geometry.md), and the prior
[`customization-v3/repos-geometry.md`](../customization-v3/repos-geometry.md) (which covered decals,
shrink-wrap, offsets and deformers). This report deliberately does **not** repeat decal/morph work; it
focuses only on **measurement** of attachment, penetration, islands, coplanarity, symmetry, and
wheel/ground clearance, plus how to calibrate thresholds from `fit.json`.

Fresh clones (shallow, `--depth 1`, under
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-repos-geometry/`):

| Repo | Commit SHA read | Licence |
|---|---|---|
| [gradientspace/geometry3Sharp](https://github.com/gradientspace/geometry3Sharp) | `ece336493111ffe372a4bfc7fee5026d4127dade` | BSL-1.0 (headers) |
| [mikedh/trimesh](https://github.com/mikedh/trimesh) | `b185452cfbb1059bb17349df0f5f41c30d44d582` | MIT |
| [elalish/manifold](https://github.com/elalish/manifold) | `3957a77b8f2a0abece80e4fd8d2044b64a6f174d` | Apache-2.0 |
| [flexible-collision-library/fcl](https://github.com/flexible-collision-library/fcl) | `be0f1b9b7ef219cecf5f5611c5a79e8577580e13` | BSD-3-Clause |
| CGAL (`CGAL/cgal`, `main` raw fetch of 3 headers) | branch tip 2026-12-20 | GPL/LGPL (reference only) |
| libigl (`libigl/libigl`, `main` raw fetch of 3 headers; local clone for `facet_components.cpp`) | branch tip 2026-12-20 | MPL-2.0 headers / GPL-3.0 repo (per v3 report) |

## Top 5 repos for this audit

| # | Repo (language, licence) | What it contributes to the audit | Source paths verified this run |
|---:|---|---|---|
| 1 | **geometry3Sharp** (C#, BSL-1.0) | Pure-C# BVH over triangle soups: nearest triangle point, exact point–triangle and triangle–triangle distance, triangle–triangle intersection (with an opt-in coplanar test), solid-angle winding number, narrow-band signed-distance / winding-number grids, connected components. Easiest to vendor/port into the C# v6 CPU pipeline with no native dependency. | `spatial/DMeshAABBTree.cs`, `distance/DistPoint3Triangle3.cs`, `distance/DistTriangle3Triangle3.cs`, `intersection/IntrTriangle3Triangle3.cs`, `spatial/MeshSignedDistanceGrid.cs`, `spatial/MeshWindingNumberGrid.cs`, `mesh_selection/MeshConnectedComponents.cs`, `mesh_ops/MeshAssembly.cs` |
| 2 | **trimesh** (Python, MIT) | Offline catalog-wide calibration workbench: candidate-face closest-point query, signed distance with sign caveats, plane slicing, shrinking-sphere thickness, coplanar facet grouping, connected components, broken-face / hole repair, area-weighted surface sampling. Feed it decoded CAR3 triangles + exported part meshes. | `trimesh/proximity.py`, `trimesh/intersections.py`, `trimesh/graph.py`, `trimesh/repair.py`, `trimesh/sample.py`, `trimesh/registration.py` |
| 3 | **Manifold** (C++, Apache-2.0) | Ground-truth offline oracle for **penetration and gap**: exact `MinGap`, winding-number classification, boolean intersection `Volume()` and, critically, `MeshGL` `runOriginalID`/`faceID` tracking so intersection faces can be attributed back to the part. Requires manifold input (CAR3 soups need cleaning per shell). | `include/manifold/manifold.h`, `include/manifold/mesh.h`, `src/manifold.cpp`, `README.md` |
| 4 | **CGAL** (C++, GPL — reference only) | Authoritative metric definitions and sampling defaults for Hausdorff gap (one-sided, symmetric, bounded-error), self-intersection and connected components. Port formulas and defaults, not code. | `Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h`, `…/self_intersections.h`, `…/connected_components.h` |
| 5 | **FCL** (C++, BSD-3-Clause) | Canonical signed-distance / penetration contract for triangle meshes: positive = clearance, negative = negated **maximum** penetration depth over contacts when `enable_signed_distance` is set; `Contact` carries normal, position, penetration depth. | `include/fcl/narrowphase/distance_request.h`, `distance-inl.h`, `contact.h`, `collision_request.h` |

Also verified and cited below: **libigl** (`point_mesh_squared_distance.h`, `winding_number.h`, `fast_winding_number.h`, local `facet_components.cpp`) for winding-number/distance formula references, and **PyGeM** — not a measurement library (RBF/FFD deformation; already covered in v3), so it is not part of the audit stack.

## Deep findings

### 1. Signed distance and containment: use generalized winding number, not ray parity

1. **FCL defines the signed-distance contract unambiguously.** For triangle-mesh shapes, positive
   distance is computed only when objects are separate; if colliding, the negative distance is a
   *workaround using penetration computation*, and across multiple contacts the **maximum penetration
   depth** is used, so `min_distance = -max_pen_depth`
   ([distance_request.h:57-92](https://github.com/flexible-collision-library/fcl/blob/be0f1b9b7ef219cecf5f5611c5a79e8577580e13/include/fcl/narrowphase/distance_request.h#L57-L92),
   [distance-inl.h:140-186](https://github.com/flexible-collision-library/fcl/blob/be0f1b9b7ef219cecf5f5611c5a79e8577580e13/include/fcl/narrowphase/distance-inl.h#L140-L186)).
   Note FCL's own caveat: with this workaround the nearest points are *not guaranteed to be on the
   surface* ([distance-inl.h:184-185](https://github.com/flexible-collision-library/fcl/blob/be0f1b9b7ef219cecf5f5611c5a79e8577580e13/include/fcl/narrowphase/distance-inl.h#L184-L185)).
   `Contact` stores `normal`, `pos`, `penetration_depth`
   ([contact.h:70-77](https://github.com/flexible-collision-library/fcl/blob/be0f1b9b7ef219cecf5f5611c5a79e8577580e13/include/fcl/narrowphase/contact.h#L70-L77)).
   Use this wording in the audit manifest so "penetration" is never confused with signed point distance.
2. **Unsigned nearest distance is easy and exact per point.** geometry3Sharp's `DistPoint3Triangle3`
   is a compact lifted-from-WildMagic closed-form point–triangle closest-point routine returning
   distance squared, closest point and barycentric coordinates
   ([DistPoint3Triangle3.cs:11-57, 60-228](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/distance/DistPoint3Triangle3.cs#L11-L228)),
   and `DMeshAABBTree3.FindNearestTriangle(p, out sqrDist, maxDist)` walks the BVH to find the
   nearest triangle
   ([DMeshAABBTree.cs:136-160](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/spatial/DMeshAABBTree.cs#L136-L160)).
   For mesh-to-mesh distance, `FindNearestTriangles(otherTree, TransformF, out distance, maxDist)`
   traverses both BVHs and uses `DistTriangle3Triangle3` (exact triangle–triangle distance, returning
   `Triangle0Closest`/`Triangle1Closest`)
   ([DMeshAABBTree.cs:812-831](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/spatial/DMeshAABBTree.cs#L812-L831),
   [DistTriangle3Triangle3.cs:8-99](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/distance/DistTriangle3Triangle3.cs#L8-L99)).
   `MeshQueries` wraps these as `TriangleDistance`, `TrianglesDistance`, `TriDistanceSqr`
   ([MeshQueries.cs:14-124, 198](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/queries/MeshQueries.cs#L14-L198)).
3. **Signing by ray parity is fragile; solid-angle winding number works on triangle soups.**
   - geometry3Sharp `IsInside(p)` is a single-ray crossing-count test whose own source comment says
     *"not ideal! Only works for closed meshes"*
     ([DMeshAABBTree.cs:966-989](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/spatial/DMeshAABBTree.cs#L966-L989)).
   - Its `WindingNumber(p)` and `FastWindingNumber(p)` sum triangle solid angles and divide by
     `4π` (exact vs. tree-cached), which degrades gracefully on open/multi-shell soups
     ([DMeshAABBTree.cs:1076-1088](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/spatial/DMeshAABBTree.cs#L1076-L1088),
     [DMeshAABBTree.cs:1309-1336](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/spatial/DMeshAABBTree.cs#L1309-L1336)).
   - libigl's `winding_number(V, F, O, W)` and `fast_winding_number(...)` are the same definitions on
     arbitrary triangle soups
     ([winding_number.h:41-57](https://github.com/libigl/libigl/blob/main/include/igl/winding_number.h#L41-L57),
     [fast_winding_number.h:44-126](https://github.com/libigl/libigl/blob/main/include/igl/fast_winding_number.h#L44-L126)).
   - trimesh's `signed_distance` signs by the closest triangle's normal when the projection falls
     inside that triangle, otherwise falls back to `mesh.ray.contains_points`; its documented
     convention is **outside negative, inside positive**
     ([proximity.py:239-306](https://github.com/mikedh/trimesh/blob/b185452cfbb1059bb17349df0f5f41c30d44d582/trimesh/proximity.py#L239-L306)).
     It also breaks ties between two equidistant closest faces by choosing the one most aligned with
     the query vector ([proximity.py:207-230](https://github.com/mikedh/trimesh/blob/b185452cfbb1059bb17349df0f5f41c30d44d582/trimesh/proximity.py#L207-L230)).
4. **Manifold gives a robust integer containment/overlap classifier** for cleaned closed shells:
   `WindingNumber(points)` returns `0` outside, `1` inside a non-overlapped manifold, and any other
   value (e.g. `-1` inverted, `2` double-enclosed) for overlapping/inverted regions
   ([manifold.h:197-200](https://github.com/elalish/manifold/blob/3957a77b8f2a0abece80e4fd8d2044b64a6f174d/include/manifold/manifold.h#L197-L200),
   [manifold.cpp:1325-1340](https://github.com/elalish/manifold/blob/3957a77b8f2a0abece80e4fd8d2044b64a6f174d/src/manifold.cpp#L1325-L1340)).
   Manifold requires manifold inputs and returns an `Error` status otherwise
   ([README.md:71](https://github.com/elalish/manifold/blob/3957a77b8f2a0abece80e4fd8d2044b64a6f174d/README.md#L71));
   therefore use it offline on per-shell cleaned meshes, not directly on CAR3 soups.
5. **2-5 Racer implication:** the stock body soup (and generated part meshes) are triangle soups,
   not guaranteed watertight. Compute point-to-body distance with a BVH (`DistPoint3Triangle3`), and
   obtain the sign with generalized winding number (`w > 0.5` ⇒ inside), not parity. `w` near `0.5`
   on the surface is a natually ambiguous band; treat `|sdf| < ε_vox` as "on surface / contact".

### 2. Gap and Hausdorff metrics: one-sided "part → body" is the right direction

6. CGAL's `approximate_Hausdorff_distance(tm1, tm2)` is literally "sample `tm1` with
   `sample_triangle_mesh`, return the farthest sampled point's distance to `tm2`"
   ([distance.h:1136-1190](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L1136-L1190));
   `approximate_symmetric_Hausdorff_distance` is the max of both directions
   ([distance.h:1192-1213](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L1192-L1213));
   `bounded_error_Hausdorff_distance` guarantees an estimate within `error_bound` of the true
   one-sided distance (default `0.0001`)
   ([distance.h:2469-2545](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L2469-L2545)).
   The default sampling density is `2 / (shortest non-degenerate edge)^2` points per area unit
   ([distance.h:881-886](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/distance.h#L881-L886)).
   Adopt that density (or a fixed minimum per part, e.g. 2,000 area-weighted samples) so sparse tiny
   parts are still sampled.
7. **The "symmetric" direction (body → part) is intentionally huge** (the part is small, the car is
   long) and is the wrong audit metric. What matters:
   - **Hausdorff(part → body)** = how far the most distant part point is from the host surface (a
     long spoiler tip is legitimately far). Use `P95` and `max` of nearest distance to detect parts
     built far from the body, but never fail solely on `max` for aero that legitimately protrudes.
   - **Contact / mount coverage** = whether a sufficient, connected patch of the part is at or
     inside the host surface. This distinguishes "mounted with a protruding lip" from "floating in
     space next to the car".
   - **Inside fraction / buried depth** = whether too much of the part is buried (the "vanished into
     the body" failure).
8. **Sampling:** trimesh `sample_surface` uses area-weighted face picking and the square-root
   folding trick (`if u+v > 1: u,v = 1-u, 1-v`) for uniform triangle points
   ([sample.py:20-120](https://github.com/mikedh/trimesh/blob/b185452cfbb1059bb17349df0f5f41c30d44d582/trimesh/sample.py#L20-L120)).
   Use the same in C# with a fixed seed so audit metrics are deterministic and diffable in CI.
   Area weighting matters: vertex-only sampling under-samples large flat panels and over-weights
   dense small tube/spoke geometry.

### 3. Penetration, embedding and boolean ground truth

9. **Point-level signed distance conflates deliberate embedding with error.** 2-5 Racer's generators
   *intentionally* bury mounting edges into the body so no daylight gap appears. Examples from the
   actual generators:
   - `FrontSurf = NoseX(y,z) + 0.9`, `RearSurf = RearX(y,z) − 0.9`, `TopSurf = TopAt(x,y) + 0.9`
     (nominal +0.9 voxel outward bias, clamped to body bounds)
     ([CarKit.Shape.cs:18-23](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Shape.cs#L18-L23)).
   - Front lip back face is placed at `xBack = surf − 1.8` so it overlaps the nose
     ([CarKit.Front.cs:41](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Front.cs#L41));
     `FrontPatch` similarly puts `xBack = min(x − thick, surf − 1.2)`
     ([CarKit.Shape.cs:31-45](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Shape.cs#L31-L45)).
   - Side-skirt surfaces sit at `SideAt(x).W + 0.8`
     ([CarKit.Skirts.cs:29-32](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Skirts.cs#L29-L32)).
   - Spoiler/wedge rings extend down by `embed = 0.9` below the top surface
     ([CarKit.Spoiler.cs:35, 53-59](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Spoiler.cs#L35-L59)).
   Therefore a penetration gate must be calibrated to allow ~1–2 voxels of designed embed at the
   mount zone, and fail only on *excess* penetration or vanished parts.
10. **Manifold is the right offline oracle for penetration/gap.** `MinGap(other, searchLength)` is
    implemented as bbox lower-bound early-out, then boolean intersection (`*this ^ other`; non-empty
    ⇒ return `0`), then BVH nearest gap between the separated solids
    ([manifold.cpp:1285-1311](https://github.com/elalish/manifold/blob/3957a77b8f2a0abece80e4fd8d2044b64a6f174d/src/manifold.cpp#L1285-L1311)).
    Boolean intersection volume gives a robust penetration measure: `(part ^ body).Volume()`, with
    `Volume()` in the public API
    ([manifold.h:197-198, 232-238](https://github.com/elalish/manifold/blob/3957a77b8f2a0abece80e4fd8d2044b64a6f174d/include/manifold/manifold.h#L197-L238)).
    `MeshGL` preserves triangle runs keyed by `runOriginalID`, plus optional input `faceID`s that are
    maintained in outputs, so the faces created by a boolean can be attributed back to the part input
    ([mesh.h:75-94, 132-162](https://github.com/elalish/manifold/blob/3957a77b8f2a0abece80e4fd8d2044b64a6f174d/include/manifold/mesh.h#L75-L162)).
    That lets you compute *which* part triangles are inside the body, not just how much volume.
11. **Geometry3Sharp can flag surface intersections in-process**, but `FindAllIntersections`
    explicitly *"does not return coplanar intersections"*, and `TestIntersection` is boolean only
    ([DMeshAABBTree.cs:672-689](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/spatial/DMeshAABBTree.cs#L672-L689),
    [DMeshAABBTree.cs:447-471, 530-542](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/spatial/DMeshAABBTree.cs#L447-L542)).
    A buried part face intersecting the hidden interior of the body is not a visual bug by itself;
    use intersection *pairs* only to locate where the part emerges, and pair it with the signed SDF
    inside-depth for severity.
12. **Overlap/inversion detection:** Manifold's winding-number doc says values other than 0/1
    indicate overlapping or inverted regions
    ([manifold.cpp:1325-1330](https://github.com/elalish/manifold/blob/3957a77b8f2a0abece80e4fd8d2044b64a6f174d/src/manifold.cpp#L1325-L1330));
    CGAL's `does_self_intersect` checks self-intersection of a mesh
    ([self_intersections.h:800, 868-871](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/self_intersections.h#L800-L871)).
    If a part's own winding number at its surface samples is not ~0.5, the part mesh folds through
    itself (e.g., a `Loft` ring inversion); flag as a separate defect class.

### 4. Floating / detached islands

13. **Connected components on a shared-vertex mesh is textbook BFS over face adjacency.**
    libigl's `facet_components(F, C)` builds `facet_adjacency_matrix` and calls
    `connected_components`; the `TT` overload BFSes triangles through neighbour lists
    ([facet_components.cpp:17-28, 34-75](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/repos/libigl/include/igl/facet_components.cpp:17-L75)).
    CGAL exposes `connected_components`, `number_of_connected_components`,
    `keep_largest_connected_components`
    ([connected_components.h:203, 306, 390](https://github.com/CGAL/cgal/blob/main/Polygon_mesh_processing/include/CGAL/Polygon_mesh_processing/connected_components.h#L203-L390)).
    trimesh `graph.connected_components(edges, nodes, min_len)` and `graph.split(mesh)` split meshes by
    face adjacency ([graph.py:343-420](https://github.com/mikedh/trimesh/blob/b185452cfbb1059bb17349df0f5f41c30d44d582/trimesh/graph.py#L343-L420)).
    geometry3Sharp `MeshConnectedComponents` grows triangle components by BFS
    ([MeshConnectedComponents.cs:7-33, 97-140](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/mesh_selection/MeshConnectedComponents.cs#L7-L140))
    and `MeshAssembly.Decompose()` separates closed solids from open meshes
    ([MeshAssembly.cs:14-70](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/mesh_ops/MeshAssembly.cs#L14-L70)).
14. **2-5 Racer's `CarKit.Builder` emits non-indexed flat-shaded triangles with 13 floats per
    vertex and sequential indices** (`EmitTri` appends 3 vertices then `first, first+1, first+2`)
    ([CarKit.Mesh.cs:27-36, 99-115](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs#L99-L115)),
    so topological connectivity does not exist as shared indices. To run component analysis, weld
    vertices by quantised position (e.g., 1e-3 voxel) and BFS across triangles sharing an edge.
    Note `Builder.Constrain` clamps all vertices into the padded envelope, so two separate islands
    clamped to the same boundary plane can falsely appear to touch; component analysis should run on
    pre-clamp or unclamped geometry, or include a small positional tolerance criterion.
15. **"Floating" is an island-level property, not a mesh-level one.** A part builder can emit
    multiple disconnected `Box`/`Slab`/`Tube` pieces (e.g. paired canards per side, exhaust tips,
    roof-rack bars, fender flare + lip). Each island must either (a) overlap/contact the body, or
    (b) be within a weld tolerance of another island that does, or (c) be an explicitly allowed
    stand-off attached via a stalk/leg that itself contacts the body. A global check "the whole part
    has some contact" hides a floating secondary blade or a detached bracket/endplate.

### 5. Coplanar / z-fighting detection (the gap in geometry3Sharp)

16. **geometry3Sharp's triangle–triangle intersector skips coplanar-contained triangles by default.**
    The header states *"By default fully-contained co-planar triangles are not reported as
    intersecting"*; `ReportCoplanarIntersection` defaults to `false` and, when false, "co-planar
    intersections will **NOT** be reported"
    ([IntrTriangle3Triangle3.cs:6-10, 27-30](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/intersection/IntrTriangle3Triangle3.cs#L6-L30));
    the coplanar branch only runs when the flag is set, and only reports triangle 1 contained in
    plane 0 ([IntrTriangle3Triangle3.cs:87-93](https://github.com/gradientspace/geometry3Sharp/blob/ece336493111ffe372a4bfc7fee5026d4127dade/intersection/IntrTriangle3Triangle3.cs#L87-L93)).
    So `TestIntersection`/`FindAllIntersections` cannot detect z-fighting coplanar overlaps unless
    you set that flag or run your own test.
17. **How the renderer resolves ties matters.** In `CarProjector` the fragment test is
    `if (z <= depth[j] + .0001) continue;` (float depth stored in `depth[j]`), i.e. a fragment is
    dropped unless strictly nearer than the current depth beyond a tiny epsilon
    ([CarProjector.cs:105](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs#L105)).
    In `Compose`, stock body indices are copied first, then part indices, then wheel indices, and the
    projector loops over triangles in index order
    ([CarKit.cs:115-128](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.cs#L115-L128),
    [CarProjector.cs:84-112](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs#L84-L112)).
    Consequences:
    - A part face coplanar with a body face (same z within `0.0001`) drawn after the body loses the
      tie and is **invisible**; the part appears to have a hole where it is flush with the body.
    - A part face a hair in front due to float rounding wins in some pixels and loses in others ⇒
      speckle/z-fight. This is most likely where parts are authored from the same contour/grid as
      the body and placed at a round offset such as `surf + 0.0` or `w + 0.0`.
18. **Concrete C# coplanar conflict test** (does not need rendering): for each part triangle `P`
    and each body triangle `B` within a BVH radius of `ε_plane`:
    - near-parallel: `|n̂P · n̂B| ≥ cos(θ_par)` (start `θ_par = 5°`, `cos = 0.9962`; loose enough for
      the voxel/chamfer style facets but tight enough to exclude curved panels);
    - same plane: max over P's vertices of `|(v − B.V0)·n̂B| ≤ ε_plane` (start `ε_plane = 0.05` voxel ≈
      1.4 mm, well below renderer's 0.0001 **projected** epsilon only if projected scale is known;
      derive the equivalent from one voxel in projected space, see §Calibration);
    - projected 2D overlap area (project both triangles onto the plane's dominant axis; use
      Sutherland–Hodgman clip) `≥ 0.05 voxel²`; accumulate the overlapped area.
    Report `coplanarArea / partExteriorArea` and `maxCoplanarPatchArea`. Only count coplanar overlap
    whose outward normals point the same way (`n̂P·n̂B > 0`, both visible from the same side);
    opposite-facing buried faces are harmless (and actually hidden by the body).
    Renderer-side complement: render `body-only` and `part-only` depth buffers from N canonical views
    and count pixels where both cover and `|z_part − z_body| < ε_depth`, plus a speckle metric (winner
    flips between neighboring pixels/views). This catches actual visual z-fighting and complements the
    triangle-level test, which can miss coincident tessellation diagonals.
19. **Trimesh coplanar facet grouping** (`graph.facets`, adjacent faces whose `(radius/span)^2 >
    facet_threshold`) is a convenient way to group planar panels and measure "how much of the part
    lies in one plane" or to detect same-plane adjacent body panels
    ([graph.py:294-340](https://github.com/mikedh/trimesh/blob/b185452cfbb1059bb17349df0f5f41c30d44d582/trimesh/graph.py#L294-L340)).
    Useful in offline calibration, not needed in C#.

### 6. Symmetry and left/right consistency

20. **Mirror check definition:** for the car's lateral plane `y = f.Yc`, reflect each area-weighted
    sample `p = (x, y, z)` of the part to `p' = (x, 2·Yc − y, z)`, and compute the nearest-surface
    distance `d(p', partMesh)` using the same BVH as §1 (not vertex-to-vertex, which penalises
    different triangulation). Report one-sided Hausdorff `max d` and `P95 d`, plus symmetric
    occupancy IoU of voxelized (e.g., 0.25-voxel) part occupancy against its mirror. Using
    `fit.Yc` from `fit.json` is the correct axis: the wheel records show centerline `CenterY` median
    34.5 vs `yc` median 34.0 (computed from `fit.json`), so use `fit.Yc` for body parts and check
    wheel `CenterY` separately for wheels.
21. **Genuine asymmetries to exempt:** exhaust style 6 places a single tip at `c + half*0.40`
    (right-biased), while style 4 is centred
    ([CarKit.ExtrasExhaust.cs:16-41](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.ExtrasExhaust.cs#L16-L41)).
    So run symmetry on the five body slots + fenders + roof + canards (built in ± pairs) and exclude
    exhaust, decals, plates/number/vinyl (2D projector layers anyway). For wheels, the left/right
    pairs come from `BuildWheels` on both sides; check that the lateral geometry mirrors within
    tolerance and that `w.Face`/`w.Inner` are consistent per axle.
22. **Fender/arch symmetry is covered by the same test**, and fenders are the one geometry option
    list that is explicitly wheeled-only with widths `.8, 1.4, 1.6, 2.2` voxels
    ([Mods.Catalog.cs:66-69](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Mods.Catalog.cs#L66-L69)).

### 7. Clearance from wheels and ground

23. **Wheel geometry available in `fit.json`:** `CarFit.Wheel` fields are `(X, Z, R, Rim, Face,
    Inner, Gap, CenterY)` — wheel centre `(x, z)`, tyre radius, stock rim radius, outer and inner
    tyre faces as distances from the centre line, gap up to the arch, and wheel centre lateral `y`
    ([CarFit.cs:9-10, 66-84](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/CarFit.cs#L9-L84)).
    `wh` holds 8 numbers per axle, rear then front (`Wh[0..7]` rear, `Wh[8..15]` front)
    (`fit.json` example `49_coupe`: `wh = [41.5, 12.9, 12.6, 11.3, 30.1, 20.6, 0.7, 33.5, 146.1, 12.9, 12.6, 11.3, 30.6, 21.5, 0.5, 33.5]`).
    Distribution over the 1,215 cars whose `wheels` flag is true (computed from `fit.json`): tyre `R`
    min 7.8 / median 11.3 / P95 13.7 / max 18.7; arch gap min 0.2 / median 0.9 / P95 3.9 / max 10.2
    (rear median 1.0, front median 0.9); tyre width `Face − Inner` median 8.6; wheel `Z − R` 0–1.5.
    **Use `fit.HasWheels` (checks `WheelData.Length == 16`), not the `wheels` flag:** all 1,241
    non-bike records currently carry complete `wh` arrays (including the 26 whose `wheels` flag is
    false, e.g. `gt_simulation_hnsnn` with `wh = [35.2, 12.2, 11.7, …]`); only the 21 bikes have
    empty `wh` ([CarFit.cs:77-84](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/CarFit.cs#L77-L84)).
    Skip wheel checks only for `!fit.HasWheels`.
24. **Wheel clearance should be evaluated as a swept tyre volume, not a point distance to the tyre
    surface.** Stance changes the wheel lateral position and camber:
    `push = clamp(min(offset*0.9, Hw + 3 − face), 0, 3)`, `WidthExtra = {0.55, 1.0, 1.45, 1.9}`,
    `CamberAngle = {.06, .12, .18, .26}` rad, and body drop
    `min(5, max(0, Clearance − 0.8)) * height / 4` (clamped to `Clearance − .8` under build tune)
    ([CarKit.Wheels.cs:6-24](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Wheels.cs#L6-L24)).
    `Stance.Move` classifies wheel vertices by radial distance `R*sqrt(1.1) ≈ 1.049·R` around
    `(w.X, w.Z)` and `|y − w.CenterY| > w.Inner − 1.5`, then pushes outward, cambers around the wheel
    centre and floors wheel z at 0.3
    ([CarKit.Wheels.cs:26-61](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Wheels.cs#L26-L61)).
    The static wheel clearance test should therefore:
    - take a part point `p`; for each axle compute radial distance in the x–z plane
      `r = hypot(p.X − w.X, p.Z − w.Z)`;
    - only apply if `p.Y` is inside the worst-case tyre envelope laterally
      (`|p.Y − w.CenterY|` within `[w.Inner − 1.5, w.Face + 3.0(push) + 1.9(width)]`, with camber
      rotating the top inward by up to `sin(0.26)·R ≈ 0.257·R` voxels);
    - clearance `c = r − w.R`; fail if `c < c_min`.
    For wheel/arch parts (fenders), the test inverts: the fender should *cover* the arch envelope
    (radial coverage above `w.R` for the wheel's angular span) rather than avoid it.
25. **Wheel rim size / aftermarket rim changes the effective radius.** `rim = rim0 + (0.9·R − rim0) *
    axleSize/4` (with `rim0 = clamp(w.Rim, 0.55R, 0.72R)`), capped by `cover ≤ w.R*0.995`
    ([CarKit.Wheels.cs:111-122](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Wheels.cs#L111-L122)),
    so the *outer* tyre radius stays `≈ w.R`; lateral clearance is the main changing axis (offset,
    width, camber). `AxleOffset` changes wheel lateral placement by wheel width/offset
    ([CarKit.Wheels.cs:69-76](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Wheels.cs#L69-L76)).
26. **Ground clearance:** `Builder.Constrain(fit)` hard-clamps every emitted vertex to
    `z ≥ 0.4` (and boxes `z0 ≥ 0.2`) and clamps x/y to `±8.4` voxels beyond body bounds
    ([CarKit.Mesh.cs:307-331](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs#L307-L331)),
    so a part can never technically go below ground; instead it gets *flattened/truncated* at z=0.4.
    `Constrain` also means a check for "was any vertex clamped" is itself a useful audit signal.
    In `Compose`, part z is shifted by `max(0.4, z − stance.Drop)` and stock body cells by
    `max(0, z − drop)`
    ([CarKit.cs:118-121, 132-138](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.cs#L118-L138)).
    `fit.Clearance` is `min(NoseZ, TailZ, min(SideGridZ))`
    ([CarFit.cs:85-86](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/CarFit.cs#L85-L86));
    over 1,215 wheeled cars it is min 1.0 / median 6.0 / P95 9.0 / max 17.0 (computed), and the
    existing test already asserts `Drop ∈ [0, max(0, Clearance − .8)]`
    ([CustomizeTests.cs:44-47](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/CustomizeTests.cs#L44-L47)).
    So a part at `zMin` static will sit at `zMin − Drop` in the slammed stance; require post-drop
    clearance, not only static.

### 8. Units, fitting error and why naive thresholds fail

27. **Voxel unit:** `catalog.json` `density = 36` (`csharp/src/Racer.Core/Assets/catalog.json`) and
    `WorldScale = 7.5 / CarDensity`
    ([Catalog.cs:57-59](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/Catalog.cs#L57-L59));
    `CarKit` works in voxel units ([CarKit.Mesh.cs:6-7](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs#L6-L7)).
    1 voxel ≈ 1/36 m ≈ **27.8 mm**; lengths (`fit.L = x1 − x0 + 1`) median 160 voxels ≈ 4.4 m.
28. **The measured grids are coarse, so parts anchored to them cannot be expected to sit within a
    fraction of a voxel of the true CAR3 surface.** `CarFit` stores a 17×5 top grid, 5×5 nose/tail
    contours, and 9 side stations (`GridX=17, GridY=5, GridZ=5, SideN=9`,
    [CarFit.cs:69-71, 108-141](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Core/CarFit.cs#L69-L141)).
    From `fit.json` (computed):
    - top-grid x spacing `(x1−x0)/16`: median 9.9, P95 11.3, max 14.4 voxels;
    - side-grid station spacing `(sx1−sx0)/8`: median 8.0, P95 9.4, max 17.6 voxels;
    - quadratic interpolation sag proxy `|g[i−1] − 2g[i] + g[i+1]|/8` on the top grid: x-direction
      median 0.25, P90 0.88, P95 1.38, P99 3.25, max 7.0 voxels; y-direction median 0.125, P95 1.38,
      max 6.25 voxels.
    Add the generator's +0.9 voxel nominal bias (§9): a perfectly authored part can legitimately be
    ~1–2 voxels off the true surface on curved hoods/roofs. Any gap/contact threshold below ~0.9
    voxel will produce a flood of false "floating" failures; thresholds should be per-car and
    derived from the grid curvature, or clearly documented as true-mesh targets for a future fix.
29. **Better alternative for new code:** stop measuring against the coarse `fit.json` grid where
   possible and measure against the actual stock mesh triangles with the BVH + winding number (§1);
   keep `fit.json` for calibration and for cheap analytic expectations (nose/tail/top/side) and for
   wheel envelopes. The audit metric and the generator should then converge: parts authored with
   `TopSurf = TopAt + 0.9` can be checked against the true surface (`sdf` measured from mesh), and
   the measured bias distribution becomes the calibration data for both the generator offset and the
   audit threshold.

## Proposed audit metrics for 2-5 Racer (CPU C# v6, voxel units)

All thresholds are **starting points** grounded in generator constants and `fit.json` distributions,
but **not yet measured against actual generated parts** (research-only run; calibrate in step 1 of the
implementation as described below). Units: voxels; ×0.0278 m for metres.

| Metric | Definition | Method (C#-portable) | Initial threshold |
|---|---|---|---|
| `contact_min_sdf` | min signed distance of area-weighted part samples to stock body (outside positive) | BVH nearest triangle (`DistPoint3Triangle3`) + solid-angle winding sign | island considered **attached** if `min_sdf ≤ +0.9` (nominal bias) and **floating** if `min_sdf > +1.5` |
| `contact_area_frac` | fraction of part surface area with `sdf ≤ +0.9` (or `≤ contactTol(car)`) | same samples; accumulate by triangle area | fail if `< 0.05` for body-slot parts (at least a mount patch) |
| `hausdorff_p95`, `hausdorff_max` | one-sided Hausdorff part → body over ≥2,000 area samples (density `2/shortestEdge²` per CGAL default) | nearest-surface distance to body BVH | informational; flag `P95 > 6.0` for body-slot parts unless part is a deliberate stand-off (spoiler/canards/roof) |
| `inside_frac` | area fraction of part samples inside body (`winding > 0.5`) | winding-number sign | fail `> 0.45` (part vanished into body); warn `> 0.25` |
| `max_inside_depth` | max of `−sdf` over inside samples (voxels buried) | signed distance | fail `> 3.0`; warn `> 2.5` (design embed 0.8–1.8) |
| `island_count`, `floating_islands` | connected components by welded position + shared-edge BFS; per-island `min_sdf` | BFS per `facet_components`; weld 1e-3 voxel | fail any island with `min_sdf > +1.5` (unless in explicit stand-off allow-list and its support island is attached) |
| `coplanar_area_frac` | area of part triangles near-parallel (`|nP·nB| ≥ cos 5°`) and plane-coincident (`≤ 0.05` voxel) with same-facing, 2D-overlapping body triangles | BVH radius query + Sutherland–Hodgman 2D clip | fail if `> 0.02` of exterior part area or any single patch `> 0.5 voxel²`; calibrate ε_plane from renderer projection |
| `mirror_p95`, `mirror_max` | area-sample mirror error about `y = Yc` to nearest part surface | BVH nearest point on part mesh for mirrored samples | fail `P95 > 0.05`, `max > 0.20` voxel (exclude exhaust) |
| `wheel_clearance_min` | min over body-slot part samples of radial clearance to tyre envelope in worst-case stance (push 3.0, width 1.9, camber 0.26) | analytic capsule/cylinder per axle from `fit.wh` | static `≥ max(0.25, 0.5 × min(Gap, 2.0))`; after worst-case stance `≥ 0.0` (no penetration) |
| `ground_clearance_min` | `z_min` static and `z_min − Drop_max` after slammed stance; plus `clamped` flag if pre-`Constrain` `z < 0.4` or x/y outside padded bounds | part vertex min z + `Stance.For` | static `≥ 0.8`; post-drop `≥ 0.5`; fail if any vertex was clamped by `Constrain` |
| `self_fold_samples` | count of samples whose own part winding number deviates from ~0.5 (folded/inverted shell) | optional winding-number check or triangle normal vs `Quad` hint orientation | 0 (warn only) |

### Calibrating thresholds from `fit.json` (and the stock mesh)

1. **Unit conversion:** `voxel_m = 1 / catalog.density` (36) = 0.02778 m; `WorldScale = 7.5 / density`.
   Report all thresholds both in voxels and in metres/mm.
2. **Per-car contact tolerance from fit grids:**
   `contactTol(fit) = clamp(0.9 + 0.5 · max(sagX(fit), sagY(fit)), 1.0, 2.5)` voxels, where
   `sagX = max over interior top-grid x nodes, all y of |tg[i−1] − 2·tg[i] + tg[i+1]| / 8` (analogous
   `sagY` over the 5 lateral rows). Global `fit.json` values (computed): `sagX` P95 1.38, `sagY` P95
   1.38 voxels ⇒ median `contactTol ≈ 1.0`, P95 ≈ 1.6, cap 2.5. Alternatively use the coarser side
   and contour grids; the constant 0.9 is the measured generator bias in `CarKit.Shape.cs:19-23`.
   **Mark unverified:** sag is a curvature proxy, not measured against true body triangles.
3. **Wheel-clearance baseline per car:** use `w.Gap` from `fit.json` (`wh[6]`, `wh[14]`, distribution
   above). Because stock arch gaps go down to 0.2 voxel (5th percentile 0.2), a fixed 0.5 voxel tyre
   clearance would reject correct arch-hugging parts on low-gap cars; instead set
   `tyreGapAllow(fit) = max(0.25, 0.5 × min(w.Gap, 2.0))` voxels per axle, and audit worst-case
   stance with `max(0, tyresPenetration)` using `Stance` constants (`Push ≤ 3.0`, `Width ≤ 1.9`,
   `Camber ≤ 0.26` rad) rather than the static stock wheel pose.
4. **Ground clearance:** use `fit.Clearance` (min 1.0, median 6.0, P95 9.0) and the existing drop
   formula `Drop = min(5, max(0, Clearance − 0.8)) · height/4` (max drop 5 voxels,
   `CarKit.Wheels.cs:17-20`). Require `zMin_static ≥ 0.8` (so `Constrain`'s 0.4 floor is inactive) and
   `zMin_static − Drop_max ≥ 0.5` where `Drop_max = min(5, max(0, Clearance − 0.8))`. For cars with
   `Clearance < 1.6` the max drop is `< 0.2`, so the static rule dominates.
5. **Empirical threshold sweep (offline, before encoding gates):** build one part per
   `(car, option)` in isolation using `CarLook.Stock.With(c, option)` (same pattern as
   `CustomizeTests.EveryShapeOptionIsDistinctOnEveryCar`,
   [`CustomizeTests.cs:57-81`](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/CustomizeTests.cs#L57-L81)),
   export part triangles + decoded stock CAR3 triangles, and run trimesh/Manifold (or a prototype
   C# auditor) to get the distribution of each metric. Set gates at e.g. P99 of the currently
   visually acceptable set (validated on representative cars from `PartsSheet` contact sheets and
   Jev image rubric), not at arbitrary constants. Record the thresholds + version in a JSON manifest
   (cadence: per CI run).
6. **Stance-aware composition:** audit both the default stance and the extreme stance
   (`height` slammed, `offset` max, `camber` max, `width` max, plus widest fender option 2.2), since
   `Stance.Move` pushes tyres out up to 3 voxels and `Compose` drops parts with the body
   (`CarKit.cs:113-128`, `CarKit.Wheels.cs:6-24, 39-61`). A part that clears a stock wheel can
   intersect a pushed/cambered wheel.

## Actionable for 2-5 Racer audit

1. **Add a pure-C# `PartFitAudit`** (no Skia/render dependency) in `Racer.Game.Render` or a test
   helper: builds a BVH over the stock body triangles (or imports geometry3Sharp's
   `DMeshAABBTree3` + `DistPoint3Triangle3` + winding-number routines, BSL-1.0), samples each part's
   triangles area-weighted (deterministic seed), and computes per `(car, slot, option)`:
   `contact_min_sdf`, `contact_area_frac`, `hausdorff_p95/max`, `inside_frac`,
   `max_inside_depth`, `island_count`, `floating_islands`, `coplanar_area_frac`, `mirror_p95/max`,
   `wheel_clearance_min`, `ground_clearance_min`.
2. **Use winding-number sign, not ray parity/metadata, for inside/outside** on the multi-shell CAR3
   soup (geometry3Sharp `IsInside` warns it is closed-mesh-only; Manifold needs cleaned manifold
   input). If the stock soup is too dirty, use libigl-style generalized winding number on the raw
   triangle soup with threshold `0.5`; do not use trimesh's closest-face-normal sign rule directly
   without a fallback, because rim/body gaps can have ambiguous closest faces.
3. **Separate the three failure classes** so CI messages and Jev prompts are specific:
   - **Floating:** per-island `min_sdf > +1.5` voxels (≈ 4.2 cm), or no contact patch with
     `sdf ≤ contactTol(car)` (≈1.0–2.5 voxels depending on grid sag); compute per-island, not per
     builder.
   - **Penetration/vanished:** `inside_frac > 0.45` or `max_inside_depth > 3.0` voxels, plus
     triangle–triangle intersection count with geometry3Sharp `FindAllIntersections`
     (coplanar-aware flag or separate coplanar test).
   - **Z-fight/coplanar:** `coplanar_area_frac > 0.02` with same-facing overlaps within
     `ε_plane ≈ 0.05` voxel (≈ 1.4 mm) and `|nP·nB| ≥ cos 5°`; remember stock body is drawn before
     parts and the depth test `z <= depth[j] + .0001` drops equal-depth part fragments
     (`CarProjector.cs:105`), so flush coplanar parts vanish rather than merely shimmer. Pair the
     triangle test with a 2-view depth-difference mask around flagged pixels (use the existing
     `Pick` buffer at `CarProjector.cs:150-151` to map flagged pixels back to body regions).
4. **Add symmetry and clearance gates** beside `CustomizeTests.InBounds`:
   - mirror test about `fit.Yc` using mirrored area samples → nearest surface on the part mesh;
     fail `P95 > 0.05` / `max > 0.20` voxel; exempt `exhaust` category (style 6 single offset tip,
     `CarKit.ExtrasExhaust.cs:41`) and non-geometry layers.
   - wheel clearance via `fit.WheelAt(0/1)` capsule in x–z with worst-case stance envelope
     (`Push`, `Width`, `Camber` from `CarKit.Wheels.cs:8-9, 22`): static radial clearance
     `≥ max(0.25, 0.5·min(w.Gap, 2.0))`, and `≥ 0` after worst-case stance; skip `!fit.HasWheels`
     (the 21 bikes; all 1,241 non-bikes have `wh` data even when the `wheels` flag is false).
   - ground: `zMin_static ≥ 0.8`, `zMin_after_max_drop ≥ 0.5`, and flag any vertex/box changed by
     `Constrain` (`CarKit.Mesh.cs:307-331`).
5. **Prevent the next round of defects at source with the same measurements:**
   - replace `TopSurf = TopAt + 0.9` / `FrontSurf = NoseX + 0.9` assumptions with a nearest-body-
     triangle query (shrink-wrap style) or at least validate the +0.9 bias against the true mesh;
   - when authoring flush panels, always embed back faces by at least `contactTol`/1.8 voxels
     deeper than the body (as `FrontPatch` and `FrontLip` already do) and keep outward visible faces
     at least `0.15–0.25` voxel proud to avoid the `0.0001` z-tie;
   - emit parts from `Builder` with a stable island/part id (or tag each `Quad`/`Slab` call) so the
     audit can name the offending sub-part, not just the whole kit.
6. **Offline calibration pipeline (tools/, not game code):** decode CAR3 with the same layout as
   `tools/car_mesh_fit.py`, export generated part triangles from a small C# harness or headless
   `--parts` mode, and run `trimesh` (`proximity.closest_point/signed_distance`, `intersections.mesh_plane`,
   `graph.connected_components`, `sample.sample_surface`, `repair.broken_faces`) plus Manifold
   (`MinGap`, `(part ^ body).Volume()`, `GetMeshGL` run IDs) on representative cars
   (`49_coupe`, `f150`, `mc3_vp_350z_04`, `mcla_vp_vw_golf_83`, `ford_gt`, `gt4_daih0005`,
   `gt4_fiat0001` — the existing `Representative` list in
   [`CustomizeTests.cs:11`](/Users/nicolas/Documents/github/2-5-racer/csharp/tests/Racer.Game.Tests/CustomizeTests.cs#L11))
   to calibrate the P95/P99 thresholds and publish a `part_fit_manifest.json` with per-car/per-option
   metrics and CI exit codes (same manifest/exit-code pattern noted in `lists-geometry.md`).

## Caveats and unverified items

- **Nothing was executed against the game or part meshes.** All library statements are read from
  the source files at the commit SHAs above; all `fit.json` statistics were computed read-only with
  Python. Threshold numbers are proposed starting points and must be swept against actual generated
  part meshes before becoming failing tests.
- **`sag` is a proxy** (`|second difference| / 8` of the 17×5 top grid), not a measured bilinear-vs-
  true-surface error; the true error depends on body curvature between stations and the mesh
  quantization (cells are floored).
- **`CarProjector` depth epsilon `.0001` is in projected depth units**, not directly voxels; the
  conversion to an equivalent `ε_plane` in voxels was not derived from the projection code (only the
  tie-ordering consequence was verified from the draw order and fragment test).
- **Wheel clearance worst-case stance numbers** (`Push ≤ 3`, `Width ≤ 1.9`, `Camber ≤ 0.26`) are
  from `Stance.For`/`WidthExtra`/`CamberAngle`; the exact wheel-vertex transform was read but not
  numerically simulated. `BuildWheels` rim-size formulas were read at lines 111-122, not executed.
- **No C# runtime compatibility check** was made for geometry3Sharp files against the repo's
  `Racer.Game.Tests` target; file-level dependencies (`g3` core types, `DMesh3`, `DVector`) would
  need vendoring or a minimal port of `DistPoint3Triangle3` + a BVH (the algorithms are small).
- **CGAL/libigl raw headers** were fetched from `main` at 2026-12-20; line numbers cite that tip.
  CGAL's `distance.h` self-intersection/connected-components helpers were verified for symbol
  presence only (not every overload/line range beyond those cited).
- **Manifold API drift:** the cloned `manifold.h` (2026-12-20) uses `Status()`/`Error` (rather than
  older `Status()` enum usage in `lists-geometry.md`); the functional semantics (`MinGap`,
  `WindingNumber`, `Volume`, boolean ops) match the cited lines.
