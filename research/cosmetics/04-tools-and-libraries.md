# 04 — Tools and libraries for generating and fitting car cosmetic parts

**Angle:** walk awesome lists and the repos inside them for tools that could generate or attach spoiler, front bumper, side skirts, rear bumper and hood to 1262 cars automatically.
**Date:** 2026-12-18. **Scope:** research only, no repo changes.

## 1. Summary and recommendation

The pipeline is Python. `tools/car_surface.py` already holds each car as NumPy triangle arrays (`pos, normal, uv, color, kind, coat, wheel, atlas` from `load_mesh`). `bake()` turns them into a CAR3 file and `CarMesh.cs` only decodes that. Anything that can emit triangles into those arrays before `bake()` runs fits with no C# change. Everything below is judged on that basis.

**Top 3 stacks**

1. **Python: `trimesh` + `manifold3d` + NumPy/SciPy (all MIT or Apache-2.0).**
   - It runs in-process inside `car_surface.py`.
   - Parametric part generators (extrude a 2D profile, loft, box, cylinder) are written once and scaled per car.
   - `manifold3d` does the guaranteed-manifold booleans (cut wheel arches, fuse a part to the body).
   - trimesh provides ray casts and nearest-point queries against the source body mesh for fitting.
   - Install weight: about 185 MB for the throwaway venv with `trimesh[easy]` plus manifold3d, including SciPy, Shapely and so on. The two core wheels are tiny: manifold3d is 1–2 MB and trimesh is pure Python.
   - **Verified here:** `trimesh 5.2.5` + `manifold3d 4.0.0` + `numpy 2.5.5` installed under Python 3.13 on this arm64 Mac. A sphere-plus-box boolean union returned a watertight mesh in 0.01 s, and a ray hit came back correct.
   - **Recommended as the main path.**

2. **Blender 5.2 headless (`blender -b --python`), as a fitting and QA stage.**
   - Blender is already installed at `/opt/homebrew/bin/blender` (5.2.2 LTS).
   - It supplies Shrinkwrap (Nearest Surface Point, Project, Target Normal Project), the Boolean modifier (EXACT or MANIFOLD solver) and Geometry Nodes.
   - It is the best tool for conforming a hood panel or bumper skin to an arbitrary curved body.
   - It is GPL, but the Blender licence page says what you create with Blender (including data files) is yours to use freely, so exported meshes are not encumbered.
   - **Verified here:** a headless run in an empty factory scene applied a Shrinkwrap (PROJECT) modifier plus a Subdivision modifier and evaluated it. It also listed the Boolean solvers `['FLOAT', 'EXACT', 'MANIFOLD']`. It took about 0.04 s inside the script; process start-up was not timed.
   - Use it for the hardest part (hood) and for preview renders, not as the default per-car engine. It adds a subprocess, a 250 MB-class dependency and a mesh round-trip.

3. **`build123d` or `CadQuery` (OCCT B-rep, Apache-2.0), only if part quality needs real fillets.**
   - Authoring a spoiler or splitter as a B-rep gives true fillets, lofts and sweeps. You tessellate to triangles once and cache the result.
   - Both are headless Python libraries.
   - build123d 0.15.0 requires Python 3.12 or newer. CadQuery 2.8.0 requires 3.11 or newer.
   - **Not verified here:** I did not install either. Both are pure-Python wheels on PyPI that pull in the OCP wheels. Check the OCP wheel for your exact Python.
   - Defer until the NumPy/trimesh parts look too faceted.

**Do not adopt**

- MeshLib: source-available, free for non-commercial use only.
- libigl and PyMeshLab Python bindings: GPL-3.
- Open3D: MIT and fine, but redundant with trimesh.
- The commercial Blender car add-ons (Tuning Garage, Cargen): they are products, not libraries.
- Voxel editors: the game renders baked triangles, so a voxel tool does nothing here.

**Suggested shape of the integration**

- Write a `parts/` module in `tools/` with one function per part type: spoiler, front bumper, side skirt, rear bumper, hood. Each takes the body bounding box plus a few measured landmarks and returns triangle arrays.
- Take the landmarks from the body arrays already in memory: wheel positions from the `wheel` mask, roof and belt height from the top-view depth, and nose and tail from the bounding box.
- Append the part triangles to `pos, normal, uv, color, kind, coat, wheel` after `load_mesh` and before the `bake()` bounds and packing. Give them a `kind` that maps to paint or carbon in `MATERIAL_COLORS`.
- Use a trimesh ray cast or nearest-point query against the original body to sit each part on the surface.
- For the hood, fit a thin offset shell onto the hood triangles. Select those by position and normal, because there is no part labelling. Do it with `trimesh` vertex offset along normals, or with Blender Shrinkwrap if quality demands.

## 2. Table

| Tool | Licence (source) | macOS arm64 / runtime | Role in this pipeline | Verdict |
|---|---|---|---|---|
| **trimesh 5.2.5** | MIT (GitHub README) | Pure Python wheel, needs 3.10+. `trimesh[easy]` is documented as installing cleanly on macOS ARM. **Ran here under 3.13.** | Part construction, ray casts and nearest-point fit against the body, boolean front-end, export. | **Adopt (stack 1)** |
| **manifold3d 4.0.0** | Apache-2.0 (GitHub LICENSE) | 18 macOS wheels (arm64 and universal2), 1–2 MB each, cp310 and later. **Ran here.** | Robust booleans, plus SDF level-set and refinement. trimesh calls it as the boolean engine. | **Adopt (stack 1)** |
| NumPy / SciPy / Shapely 2.2.0 | BSD-style (Shapely listed as BSD-3-Clause on PyPI) | Wheels for Python 3.12 to 3.15. | Profile polygons, spline sampling, KD-trees for landmark queries. | Adopt as needed |
| **Blender 5.2.2 CLI** | GPL, but output is yours (blender.org/about/license) | Installed at `/opt/homebrew/bin/blender`. Headless via `-b`/`--python`. **Ran here.** | Shrinkwrap, Boolean (MANIFOLD solver), Geometry Nodes, preview renders. | **Adopt as fitting and QA stage (stack 2)** |
| **bpy 5.3.1 (PyPI)** | GPL-3.0 | One wheel only: `cp313-cp313-macosx_13_0_arm64`, 254 MB, requires Python 3.13.*. | Same as the Blender CLI but importable in Python. | Optional. The CLI is simpler. |
| build123d 0.15.0 | Apache-2.0 | Pure-Python wheel, Python 3.12+. OCP binary wheels needed. **Not installed.** | Fillets, lofts and sweeps for high-quality part profiles. | Defer (stack 3) |
| CadQuery 2.8.0 | Apache-2.0 | Pure-Python wheel, Python 3.11+. Docs list pip and conda installs. **Not installed.** | Same role as build123d, with a fluent API. | Defer (stack 3) |
| libigl Python 2.6.3 | Bindings are GPL-3 per its repo. Core C++ is MPL-2 (from memory, not rechecked). | cp312-abi3 arm64 wheel, 12 MB. | Boolean (`igl.copyleft.cgal`), Embree ray casting, signed distance. | Skip. GPL, redundant. |
| PyMeshLab 2025.7.post1 | GPL-3 | Wheels for 3.10 to 3.14, 65 MB. | Remeshing, repair, filters. | Skip. GPL, heavy. |
| MeshLib 3.2.0.75 | Source-available, free for non-commercial and educational use only (README) | `pip install meshlib` (21.7 MB arm64 wheel). NuGet `MeshLib` 3.2.0.75 (netstandard2.0). | Fast booleans, offset, remeshing. Python and C# bindings. | **Avoid unless the game stays non-commercial** |
| Open3D 0.20.0 | MIT (PyPI metadata) | Wheels for 3.10 to 3.14, about 54 MB. | Ray casting scene, SDF, ICP. | Skip, redundant with trimesh |
| `pyopenvdb` 0.1.4 / `openvdb` | pyopenvdb is MPL-2. The name `openvdb` does not exist on PyPI. | pyopenvdb is a 2020 py3-none-any stub, no macOS wheel. | Level-set offset and smoothing. | **Unavailable** via pip |
| fast-simplification 0.2.0, pyfqmr 0.5.0 | MIT | Small arm64 wheels, 3.10 to 3.14. | Decimate generated parts to a triangle budget. | Optional |
| mapbox-earcut 2.1.0 | ISC/MIT-style (PyPI licence field blank, unchecked) | Small arm64 wheels. | Triangulate profile caps. trimesh uses it. | Optional |
| geometry3Sharp 1.0.324 | Boost-1.0 (GitHub README) | NuGet: .NET Framework 4.5 and .NET Standard 2.0, last published 2019-03. | C# mesh generators, `DMeshAABBTree3` ray casts, `MeshSignedDistanceGrid`, projection and reprojection. | Fallback only, runtime in C# |
| geometry4Sharp 1.0.0 | BSL-1.0 (NuGet) | net6.0 and netstandard2.0, published 2022-11. | Same API, newer target. | Fallback only. Unverified on .NET 10. |
| ManifoldNET 1.0.7-alpha | Licence field blank | NuGet net8.0, published 2024-08. | .NET binding for Manifold. | Alpha, skip |
| SharpGLTF.Core 1.0.7 | MIT | NuGet with a net10.0 target, 2026-09. | Read or write glTF. Not needed. | Not needed |
| DeBroglie 2.1.0 | Link to repo LICENSE, not read | NuGet netstandard2.0. | Wave Function Collapse for tile layouts. | Wrong problem, skip |
| NetTopologySuite 2.6.0, Clipper2 2.0.0 | BSD-3-Clause (NTS). Clipper2 licence not read. | NuGet netstandard2.0. | 2D polygon booleans and offsets. | Only if parts move to C# |
| Tissue, Sverchok, Sorcar (Blender add-ons) | Not individually checked | Blender add-ons. | Computational design and node-based procedural modelling, listed in awesome-cg-vfx-pipeline. | Possible reference, not needed |
| Tuning Garage (Blender add-on) | Commercial, terms not read | Blender add-on (Blendkit, Superhive). | Marketing text lists front lips, splitters, canards, side skirts, fender flares, diffusers, spoilers, GT wings, carbon hoods and bumpers "cut to fit each car". | Proof the idea works. Not usable as a dependency. |
| Cargen, Vehicle Forge, 3D NPR Car Generator (Blender add-ons) | Cargen and NPR: commercial. Vehicle Forge: GPL per its Superhive page. | Blender 4.x to 5.2 per listings. | They build whole cars from scratch, not parts for an existing mesh. | Reference for part styles only |
| fpagerie/cargen | Not checked | Blender 2.8+ add-on. | Parametric car body from dimensions. | Reference for landmark names only |
| MagicaVoxel, Goxel, vengi, VoxelShop | MagicaVoxel is freeware and closed. Others not checked. | GUI editors. | Voxel art authoring. | Not relevant: the game renders baked triangles |
| TopoTopo (`topotopo-dev/topotopo`) | Not checked | Node and WebAssembly, headless, JSON graphs. | 200+ procedural geometry nodes with booleans, remeshing and SDFs. Its own libraries cover architecture, nature, props and street items, not vehicles. | Interesting but unproven. Skip. |

## 3. One-paragraph sketches

**Stack 1: trimesh + manifold3d.**

- A `parts.py` library defines each part as a profile and extrusion, scaled by landmarks. A front splitter is a swept thin wedge below the nose. A rear spoiler is two endplates plus an airfoil-section blade on two pylons. Side skirts are tapered boxes between the wheel arches. A bumper lip is a curved sheet fused to the front face.
- The landmarks come from the arrays already in `load_mesh`. For example, `pos[wheel]` gives axle positions, and the extremes of the other triangles give the nose, tail and rocker line. The top-view depth map that `rasterize` already computes gives the local roof and trunk height at any x/y.
- Booleans cut wheel-arch clearance and fuse parts to the body. Ray casts from a part's anchor points down onto the body give the contact height.
- Seeding the style from the car slug, plus a handful of parameter ranges, gives variety across 1262 cars.
- Everything stays in the existing NumPy-to-CAR3 path, so `CarMesh.cs` needs no change.

**Stack 2: Blender headless.**

- A script is run per car or per batch with `blender -b --factory-startup --python fit_parts.py -- <car.glb>`.
- It imports the body, builds each part (Geometry Nodes or plain primitives), then drives a Shrinkwrap modifier. "Nearest Surface Point" with an offset keeps a hood skin or bumper cover hugging the body. "Project" along an axis drops a spoiler base onto the trunk lid.
- The Boolean modifier with the MANIFOLD solver (confirmed present in 5.2.2) merges parts. The script exports a part-only mesh that Python then appends in stack 1.
- Because Blender can also render, the same stage can produce contact sheets for visual review of all 1262 cars.
- The cost is a subprocess per run and a GLB round-trip, so keep it to the hood and to QA.

**Stack 3: build123d/CadQuery.**

- Describe each part as a parametric solid: a sketch profile, then extrude, sweep along a rail and fillet. Tessellate it (STL or direct mesh) at a chosen tolerance, then hand the triangles to stack 1 for placement and booleans.
- This only pays off if hand-built NumPy profiles look too crude. It adds a large OCCT dependency for the offline tool only.

## 4. Awesome lists and primary sources read

All reads were done on 2026-12-18. "Search snippet only" means I saw the list through search results and did not read the full README.

| List or repo | What I read | URL |
|---|---|---|
| agmmnn/awesome-blender | Fetched (CC0). Notes Tissue (computational design), Sverchok, Geometry Nodes packs, Rigacar (car rigs), and headless-Blender tools such as FastMCP for Blender. | https://github.com/agmmnn/awesome-blender |
| zishun/awesome-geometry-processing | Search snippet only. | https://github.com/zishun/awesome-geometry-processing |
| atkirtland/awesome-computational-geometry | Search snippet only. | https://github.com/atkirtland/awesome-computational-geometry |
| CameronBrooks11/awesome-computational-design | Search snippet only. Lists libigl, Manifold, OCCT, pythonocc-core and scikit-geometry as geometry kernels. | https://github.com/CameronBrooks11/awesome-computational-design |
| CadQuery/awesome-cadquery, phillipthelen/awesome-build123d | Search snippets only. They list viewers and add-ons, not car tools. | https://github.com/CadQuery/awesome-cadquery |
| GameDev-Toolkit/awesome-GameDev-tool | Search snippet only. Lists DeBroglie (WFC for .NET), the SpaceshipGenerator Blender add-on, Goxel, MagicaVoxel and vengi. | https://github.com/GameDev-Toolkit/awesome-GameDev-tool |
| cgwire/awesome-cg-vfx-pipeline | Search snippet only. Lists Tissue, Sverchok and Sorcar. | https://github.com/cgwire/awesome-cg-vfx-pipeline |
| kchapelier/procedural-generation | Search snippet only. JavaScript-centric. | https://github.com/kchapelier/procedural-generation |
| meshula/awesome-voxel | Not re-read. See `research/awesome-lists-research.md` in this repo. | https://github.com/meshula/awesome-voxel |
| elalish/manifold | README fetched (Apache-2.0). | https://github.com/elalish/manifold |
| mikedh/trimesh | README fetched (MIT). | https://github.com/mikedh/trimesh |
| gradientspace/geometry3Sharp | README fetched (Boost-1.0). Says development paused for years and a `dotnet8` branch is in progress. It notes `MeshBoolean` is "not a robust mesh boolean". | https://github.com/gradientspace/geometry3Sharp |
| MeshInspector/MeshLib | README fetched. Source-available, free non-commercial. | https://github.com/MeshInspector/MeshLib |
| libigl python bindings | Repo and docs fetched. GPL-3. | https://github.com/libigl/libigl-python-bindings |
| PyMeshLab, CadQuery, build123d, Open3D | READMEs fetched. | https://github.com/cnr-isti-vclab/PyMeshLab and others |
| Blender manual: Shrinkwrap | Fetched. Modes: Nearest Surface Point, Project, Nearest Vertex, Target Normal Project. | https://docs.blender.org/manual/en/latest/modeling/modifiers/deform/shrinkwrap.html |
| Blender manual: command line, Python tips | Fetched. Confirms `--background` and `--python`. | https://docs.blender.org/manual/en/latest/advanced/command_line/arguments.html |
| blender.org licence | Fetched. User-created content is the user's own. | https://www.blender.org/about/license/ |
| PyPI JSON API | Queried for 20 packages: version, licence field, requires-python, macOS wheels and sizes. | https://pypi.org/pypi/<name>/json |
| NuGet registration API | Queried for versions, licences and target frameworks. | https://api.nuget.org/v3/registration5-gz-semver2/ |
| Car add-on listings | Tuning Garage (Blendkit and Superhive), Cargen (zegstore), Vehicle Forge (Superhive), NPR car generator (blenderartists). Read as search snippets. | e.g. https://superhivemarket.com/products/tuning-garage-car-tuning-generator-for-blender |

## 5. Notes, risks and unverified items

**What I ran (and only this)**

- `blender -b --factory-startup --python` on a throwaway script in the scratchpad. It applied Shrinkwrap and Subdivision to a primitive and printed the Boolean solver list. Output: `BLENDER_OK 5.2.2 LTS shrinkwrap verts 26 solvers ['FLOAT','EXACT','MANIFOLD']`.
- A throwaway venv at `/private/tmp/claude-501/-Users-nicolas-Documents-github-2-5-racer/b94ea39b-1498-4b6a-9a1c-9c7588912ccf/scratchpad/vt` (uv, Python 3.13, about 185 MB). It holds `trimesh[easy]`, `manifold3d`, `numpy`. Nothing was installed into the repo. Delete the venv when you are done with it.
- PyPI and NuGet read-only queries.

**What I did not test**

- None of this was run on a real car mesh from this repo. Fitting quality on a real car is unproven.
- No timing for Blender process start-up, so the per-car cost of stack 2 is unknown.
- build123d, CadQuery, libigl, Open3D, MeshLib and geometry3Sharp were not installed or run. Their entries rest on PyPI, NuGet and README text.
- I did not walk awesome-wavefunctioncollapse, awesome-geometry-nodes, awesome-csharp or awesome-dotnet. The awesome-GameDev-tool and awesome-computational-geometry snippets suggest C# geometry libraries exist, but none I saw targets vehicles.

**Risks specific to this repo**

- **Python version.** `python3` on this machine reports 3.15.3. Many wheels stop at cp314 (open3d, pymeshlab, fast-simplification), and `bpy` needs exactly 3.13. The project's real tooling Python (with Numba) is not something I checked. Pin the tools venv to 3.13 to keep every option open.
- **libigl wheels.** There is no cp313 or cp314 wheel, only a `cp312-abi3` one. abi3 should work on 3.13 but I did not test it.
- **Bounds and shadow data.** `bake()` derives `dims` from the full mesh and stores shadow voxels as bytes with a limit of 256 per axis. A tall spoiler or long splitter raises the dimensions. Check `max(dims) > 256` still holds and that `sx, sy, sz` in the catalog stay sensible.
- **Material kinds.** I only saw `MATERIAL_COLORS` for the kinds in `car_surface.py`. Whether a carbon or dark-plastic kind exists for new parts must be checked against `fr3d_parser.py`. The `panel` flag drives paint recolouring, so spoiler and hood skins need it set and splitters or skirts may not.
- **Hood has no labels.** The meshes carry no named parts. Hood fitting needs segmentation by position and normal, which may misfire on odd cars (open-wheelers, trucks, hatches). This is the main risk for stack 1 and the reason Blender is kept as a fallback.
- **Licensing.** trimesh, manifold3d, build123d, CadQuery and Open3D are MIT or Apache-2.0. Blender and libigl/PyMeshLab bindings are GPL, but only the offline tooling would use them and generated meshes are not covered by the GPL (Blender says so explicitly; for libigl I did not find equivalent text). MeshLib is the only one with a real commercial restriction.
- **Commercial add-ons.** Tuning Garage's "cut to fit each car" claim comes from marketing text. I did not see the code or terms and cannot confirm it works on arbitrary imported meshes.
- **PyPI metadata gaps.** Several licence fields were blank or truncated (manifold3d, libigl, mapbox-earcut). The manifold3d licence is from the GitHub LICENSE file. The mapbox-earcut licence is not confirmed.
- **bpy version mismatch.** The PyPI JSON API returned bpy 5.3.1 (uploaded 2026-12-08), while a cached PyPI page read through Keenable showed 5.2.6. I did not resolve this. The installed Blender app is 5.2.2.
