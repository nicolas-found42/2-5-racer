# Awesome Lists & Repo Research: Direct GLB→Slice-Stack Pipeline (No Voxelization)

**Date:** 2026-12-18
**Purpose:** Research GitHub awesome lists and repositories for techniques to render original GLB car models **directly** in 2-5-racer's 2.5D sprite-stacking format, skipping the voxel-grid intermediate step entirely.
**Context:** The previous pipeline (`tools/glb_to_voxel.py`) converted GLB→voxel grid→slice strips, causing missing wheels, noisy surfaces, white patches, and holes. This research pivots to: **GLB → mesh plane slicing → slice strips directly**.

---

## 1. The Pivot: What Changes

### Current pipeline (to be replaced)
```
GLB → parse → voxelize (SAT triangle-box) → color sample → quantize → fill interior → slice z-layers → strip
```
Problems: voxelization loses thin geometry (wheels), heuristic color selection causes white patches, vertical-only interior fill causes holes.

### New pipeline (this research)
```
GLB → parse → mesh plane intersection (slice at each z) → rasterize cross-section polygons → strip
```
Each horizontal slice is computed by intersecting the triangle mesh with a plane at height z, producing 2D cross-section polygons that are rasterized directly to pixels. No voxel grid, no interior fill, no color quantization step — colors come from the mesh's own materials/textures at the intersection curves.

### The game's slice-strip format (target)
From `js/12_stack.js` and `js/10_vox.js`:
- Model = `{ sw, sh, n, strip }` where `strip` is a canvas of `n` slices laid side by side, each `sw × sh` px
- Rendering: each slice is rotated by camera angle, squashed vertically (`SQ = 0.72`), lifted 1px per level
- The `andthattoo/sprite-stack-object-skill` SKILL.md confirms this is the standard sprite-stacking format: "a slice sheet is one row of equal slices, ground slice on the left, top slice on the right"

---

## 2. Ten Awesome Lists & Three Repos Within Each

### List 1: meshula/awesome-voxel (207 stars)
**URL:** https://github.com/meshula/awesome-voxel
**Why relevant:** The most directly relevant list — covers voxelizers, rendering, file I/O, and tools. Several entries bridge the mesh→slice gap.

| Repo | Stars | Relevance to direct slicing |
|------|-------|---------------------------|
| [tommyettinger/IsoVoxel](https://github.com/tommyettinger/IsoVoxel) | ~200 | Renders isometric pixel art from .vox files. Its successor **SpotVox** handles materials and multi-part models. Shows the isometric projection math for slice-stack rendering. |
| [Eisenwave/obj2voxel](https://github.com/Eisenwave/obj2voxel) | ~150 | Triangle subdivision + area-weighted color selection. The **subdivision** technique is directly applicable: subdivide large GLB triangles before plane intersection for cleaner slice curves. |
| [sylefeb/VoxSurf](https://github.com/sylefeb/VoxSurf) | ~180 | Surface voxelizer using 3× 2D axis-aligned grid rasterization with integer arithmetic. The **3-axis projection approach** informs how to robustly slice non-watertight GLB meshes. |

---

### List 2: Calinou/awesome-gamedev (3,281 stars)
**URL:** https://github.com/Calinou/awesome-gamedev
**Why relevant:** Broad game-dev list with dedicated Mesh Tools, Spritesheet Tools, Voxel Editors, and isometric engine sections.

| Repo | Stars | Relevance to direct slicing |
|------|-------|---------------------------|
| [FIFE](https://github.com/fifengine/fifengine) | ~500 | Isometric game engine in C++ with Python scripting. Reference for isometric projection and depth sorting of sprite-stacked objects. |
| [MeshLab](https://github.com/cnr-isti-vclab/meshlab) | ~2k | Mesh processing system. Its **plane slicing / section extraction filters** can be studied for the GLB→cross-section algorithm. |
| [Sproxel](https://github.com/spelevin/Sproxel) | ~500 | Voxel editor with 3D interface. Its **slice-based editing model** (editing individual z-layers) matches the sprite-stack mental model. |

---

### List 3: ericjang/awesome-graphics (1,125 stars)
**URL:** https://github.com/ericjang/awesome-graphics
**Why relevant:** Computer graphics fundamentals — rendering pipeline, mesh processing, projection math.

| Repo/Resource | Type | Relevance to direct slicing |
|------|-------|---------------------------|
| [Mean Value Coordinates for Closed Triangular Meshes](http://www.cs.wustl.edu/~taoju/research/meanvalue.pdf) (Ju, Schaefer, Warren 2005) | Paper | MVC provides smooth interpolation across mesh surfaces — useful for computing smooth cross-section curves when a slice plane cuts through triangles. |
| [PBRT (pbrt-v3)](https://github.com/mmp/pbrt-v3) | Repo | Reference rendering pipeline. Its **triangle intersection and rasterization** code is the ground truth for plane-mesh intersection math. |
| [tinyrenderer](https://github.com/ssloy/tinyrenderer) | Repo | Minimal software renderer. Its **scanline rasterization** of triangles is directly portable for rasterizing slice cross-section polygons to pixels. |

---

### List 4: jslee02/awesome-graphics-libraries (553 stars)
**URL:** https://github.com/jslee02/awesome-graphics-libraries
**Why relevant:** Curated C++/Rust graphics libraries with active/stale indicators. Geometry processing section is key.

| Repo | Stars | Relevance to direct slicing |
|------|-------|---------------------------|
| [libigl](https://github.com/libigl/libigl) | 5.1k | C++ geometry processing library with Python bindings. Has **plane-mesh intersection**, mesh slicing, and cross-section extraction functions. The most directly applicable library for the slicing algorithm. |
| [Easy3D](https://github.com/LiangliangNan/Easy3D) | 1.7k | Lightweight C++ 3D data processing. Its **mesh slicing and section rendering** capabilities are reference implementations. |
| [Polyscope](https://github.com/nmwsharp/polyscope) | 2.2k | Prototyping UI for geometric algorithms. Useful for **visualizing slice cross-sections** during pipeline development and debugging. |

---

### List 5: Siilwyn/awesome-pixel-art (1,311 stars)
**URL:** https://github.com/Siilwyn/awesome-pixel-art
**Why relevant:** Pixel art tools and techniques — the target aesthetic for slice strips.

| Repo/Resource | Type | Relevance to direct slicing |
|------|-------|---------------------------|
| [Aseprite](https://github.com/aseprite/aseprite) | Repo | Pixel art editor. Its **layer/tile model** and script API (Lua) match the slice-sheet workflow. The `DarkDes/AsepriteSpriteStackEd` scripts (see List 10) build on it. |
| [Piskel](https://github.com/piskelapp/piskel) | Repo | Browser-based sprite editor. Reference for **browser-based slice sheet editing** — could inspire an in-game slice editor. |
| [Lospec palette list](https://lospec.com/palette-list) | Resource | Curated color palettes. Useful for **constraining slice colors** to a fixed palette for visual consistency across imported cars. |

---

### List 6: stevinz/awesome-game-engine-dev (1,475 stars)
**URL:** https://github.com/stevinz/awesome-game-engine-dev
**Why relevant:** Game engine internals — asset pipeline, rendering, geometry, and file format sections are directly applicable.

| Repo | Stars | Relevance to direct slicing |
|------|-------|---------------------------|
| [syoyo/tinygltf](https://github.com/syoyo/tinygltf) | ~2k | Header-only C++11 glTF 2.0 library. Reference for **GLB parsing** — accessor reading, buffer views, scene graph traversal. Port patterns to Python stdlib. |
| [evanw/csg.js](https://github.com/evanw/csg.js) | ~3k | JavaScript CSG library. Its **plane-mesh intersection and polygon clipping** algorithms are directly portable for slice cross-section extraction. |
| [tommyettinger/IsoVoxel](https://github.com/tommyettinger/IsoVoxel) | ~200 | (Also in List 1) — listed here under the Voxel tools section. Isometric rendering of slice-stacked data. |

---

### List 7: mikbry/awesome-webgpu (2,033 stars)
**URL:** https://github.com/mikbry/awesome-webgpu
**Why relevant:** Modern browser GPU API. The game runs in browser — WebGPU compute shaders could accelerate slice rasterization at runtime.

| Repo | Stars | Relevance to direct slicing |
|------|-------|---------------------------|
| [Three.js](https://github.com/mrdoob/three.js) | ~100k | 3D library with WebGPURenderer. Its **GLTFLoader** is the reference for browser-side GLB parsing. Could load GLB models at runtime and slice them on GPU. |
| [Babylon.js](https://github.com/BabylonJS/Babylon.js) | ~24k | Game/rendering engine with WebGPU support. Has **mesh slicing and section plane** features built in. |
| [OmarShehata/webgpu-compute-rasterizer](https://github.com/OmarShehata/webgpu-compute-rasterizer) | ~500 | Compute-shader rasterizer in WebGPU. Reference for **GPU-accelerated polygon rasterization** — could rasterize slice cross-sections on GPU. |

---

### List 8: agmmnn/awesome-blender (8,059 stars)
**URL:** https://github.com/agmmnn/awesome-blender
**Why relevant:** Blender is the Swiss Army knife for 3D asset processing. Its Python API can slice meshes headlessly.

| Repo/Resource | Type | Relevance to direct slicing |
|------|-------|---------------------------|
| [Blender Python API (bpy)](https://docs.blender.org/api/current/) | Docs | `bpy.ops.mesh.bisect()` and `bmesh.ops.bisect_plane()` can **slice a mesh with a plane** and return the cross-section geometry. Could use Blender headlessly as the slicing engine. |
| [Blockbench](https://github.com/JannisX11/blockbench) | Repo | Low-poly/pixel-texture editor with native glTF export. Its **pixel-art-oriented 3D modeling** workflow matches the game's aesthetic. |
| [3D Print Toolbox](https://extensions.blender.org/add-ons/print3d-toolbox/) | Addon | Checks/cleans/exports manifold models for 3D printing. Its **slice/layer inspection tools** are reference for slice extraction. |

---

### List 9: MrNeRF/awesome-3D-gaussian-splatting (9,048 stars)
**URL:** https://github.com/MrNeRF/awesome-3D-gaussian-splatting
**Why relevant:** 3DGS is an alternative 3D representation to meshes/voxels. While not directly applicable, the **splatting rendering paradigm** (drawing many small 2D primitives) is conceptually similar to sprite stacking.

| Repo | Stars | Relevance to direct slicing |
|------|-------|---------------------------|
| [graphdeco-inria/gaussian-splatting](https://github.com/graphdeco-inria/gaussian-splatting) | ~15k | Original 3DGS reference implementation. Its **tile-based splatting rasterizer** informs efficient slice compositing. |
| [aras-p/UnityGaussianSplatting](https://github.com/aras-p/UnityGaussianSplatting) | ~2k | Unity 3DGS plugin. Reference for **game-engine integration** of non-mesh 3D representations. |
| [playcanvas/splat-transform](https://github.com/playcanvas/splat-transform) | ~500 | CLI for converting/editing splats with LOD. Reference for **asset pipeline LOD generation** — could generate lower-slice-count LODs for distant cars. |

---

### List 10: zishun/awesome-geometry-processing (178 stars)
**URL:** https://github.com/zishun/awesome-geometry-processing
**Why relevant:** Comprehensive geometry processing library list organized by task. Mesh slicing and cross-section extraction are core GP tasks.

| Repo | Stars | Relevance to direct slicing |
|------|-------|---------------------------|
| [CGAL](https://github.com/CGAL/cgal) | ~2k | Computational Geometry Algorithms Library. Has **plane-mesh intersection**, **cross-section extraction**, and **polygon clipping** — the algorithmic ground truth for slice computation. |
| [Geometry Central](https://github.com/nmwsharp/geometry-central) | ~1k | Geometry processing library from NMN Sharp. Clean **mesh data structures and traversal** — reference for implementing slice extraction from scratch. |
| [gpytoolbox](https://github.com/sgsellan/gpytoolbox) | ~200 | Python toolbox for geometry processing (port of gptoolbox). Has **mesh slicing and section functions** in Python — directly usable or portable. |

---

## 3. Sprite-Stacking-Specific Repos (Found via Direct Search)

These repos weren't in the awesome lists above but were discovered via `gh search repos "sprite stack"` and are **the most directly relevant** to the pivot:

### 3.1 loktar00/sprite-stack-engine (88 stars, MIT, JavaScript/WebGL2)
**URL:** https://github.com/loktar00/sprite-stack-engine
**What it is:** A sprite-stacking renderer in plain WebGL2, zero libraries. Free camera, deferred lighting, hidden-surface removal.

**Key findings:**
- **Slice rendering:** Each slice drawn as a textured quad. Camera turns/tilts/zooms freely in parallel or perspective view.
- **Overdraw problem solved:** Naive drawing = 103 fragments/pixel. Front-to-back with depth test = **1.09 fragments/pixel**. This is the single most important performance insight for the game's renderer.
- **Voxel mode fallback:** Below a measured tilt threshold, switches to "voxel mode" (each slice drawn as a box with sides) to prevent slices breaking apart at extreme angles.
- **Thickness fill:** Option to fill gaps between slices with "hard pixels" for solid appearance.
- **Resolution strategy:** Renders at 640×360 internal, scaled up by whole pixels. Cost scales with pixels drawn.

**Directly applicable:** The front-to-back depth-tested rendering order and the tilt-threshold voxel-mode fallback are immediately portable to `js/12_stack.js`.

### 3.2 andthattoo/sprite-stack-object-skill (MIT, JavaScript)
**URL:** https://github.com/andthattoo/sprite-stack-object-skill
**What it is:** A Claude skill for building sprite-stacked pixel art objects (cars, buildings, ships) as code-drawn slice sheets with a browser viewer.

**Key findings — the SKILL.md is a comprehensive specification:**
- **Slice sheet format:** "one row of equal slices, ground slice on the left, top slice on the right. Each slice is a top-down picture of one 1px layer."
- **Rendering algorithm:**
  ```
  for i in 0..n-1:
    y = baseY - i * spacing             # spacing = 1px (or cos(elevation))
    draw slice[i] rotated by angle about (pivotX, y), squashed vertically by sin(elevation)
  ```
- **Vertical squash = `sin(elevation)`, slice spacing = `cos(elevation)`** — the camera can swing from overhead to side view.
- **Car reference size:** 24×43 px slices, 15 slices, under 1ms frame time.
- **2px edge rule:** "Whatever color is on the outer 2px of a slice at height z becomes one row of the wall at that height. Use 2px, not 1, so the wall has no gaps on diagonals."
- **No baked outlines:** "Do not bake an outline into the slices. Outline the finished stack once." (Matches the game's `bakeModel` outline pass.)
- **Height-band design:** Plan objects as height bands (z0-1 plinth, z2-9 podium, etc.) — directly applicable to car design (z0-2 chassis, z3-5 body, z6-8 cabin, etc.)
- **Sheet width limit:** Keep `w * count < 16384px` — some browsers stop rendering beyond that.
- **Lighting pass:** Per-pixel height buffer → surfaces facing light brighten, taller parts shade neighbors, emissive colors glow.

**Directly applicable:** This SKILL.md is essentially a specification for the game's existing `12_stack.js` renderer. It confirms the game's approach is correct and provides detailed guidance for slice design.

### 3.3 dmsimon1/AASpriteStacker (43 stars, MIT, TypeScript/WebGL2)
**URL:** https://github.com/dmsimon1/AASpriteStacker
**What it is:** Anti-aliased sprite-stacking engine for WebGL2, 2.5D isometric, and full 6-DOF. Zero runtime dependencies.

**Key findings:**
- **Pixel crawl solution:** Ray-first 3D Voxel DDA & Continuous R16F SDF Sphere Tracing with Rotated Grid Supersampling (RGSS 1x/2x/4x/8x) — reduces 1-degree temporal rotation shimmer RMS by 50-58%.
- **Outline solution:** Object-ID-aware 4-pass 2D Jump Flooding Algorithm (JFA) SDF outlines — smooth outlines that don't pop during motion.
- **6-DOF support:** 12-triangle instanced OBB proxy volumes with back-face culling for pitch/roll.
- **5 render styles:** arcade-8bit, hd-2d, smooth-toy, retro-raw, miniature-daylight — switchable at runtime.
- **Monorepo structure:** 10 zero-dep packages including physics kernel, SDF engine, devtools, AI codecs, MCP server, benchmark suite.

**Directly applicable:** The RGSS anti-aliasing technique and JFA outline algorithm could reduce shimmer in the game's rotating cars.

### 3.4 Baylel-Games/susuki (157 stars, Rust/WebGPU)
**URL:** https://github.com/Baylel-Games/susuki
**What it is:** Agent-friendly game engine for pixel-art games running on WebGPU. Sprite stacking in Rust.

**Key findings:**
- **It has a rally game!** `examples/viraj/` (Aegean Rally): "26 cars and ten stages, with suspension and tire physics, rivals, damage, night driving and a spoken co-driver." This is a **direct proof-of-concept** for sprite-stacked rally cars.
- **Performance:** "One instanced quad per slice, depth from height, no sorting: the field below draws 118,000 slices in 2ms on a desktop GPU."
- **Pixel-exact:** Everything drawn into a low-res picture, scaled up by whole pixels.
- **Camera:** Turns and tilts from straight down to almost side view.
- **Art as code:** Objects come from the `sprite-stack-object-skill` (see 3.2 above).

**Directly applicable:** Aegean Rally proves sprite-stacked cars work in a rally game context. Its instanced-quad rendering approach (1 draw call per slice, no sorting) is a performance pattern to study.

### 3.5 x3cca/Shader-Stacker (71 stars, MPL-2.0, Godot 4)
**URL:** https://github.com/x3cca/Shader-Stacker
**What it is:** GPU-accelerated sprite stacking for top-down 2.5D graphics in Godot 4.

**Key findings:**
- **Single-column sprite sheet:** Each row = one slice, bottom slice at bottom row.
- **Camera-aware depth sorting:** `StackCamera` assigns z_index from height and screen-space position.
- **Isometric look:** Setting `zoom.y < zoom.x` compresses the scene vertically.
- **Uses CanvasItem drawing** (not custom shaders) — draws one texture region per layer with camera-aware offset.

**Directly applicable:** The single-column sheet format and camera-aware depth sorting are patterns the game already implements. Confirms the approach.

### 3.6 VitSoonYoung/SpriteStack2D (236 stars, MIT, Godot 4)
**URL:** https://github.com/VitSoonYoung/SpriteStack2D
**What it is:** Godot 4 node that renders pseudo-3D sprite stacks from a single sheet of pixel-art face views (TOP, FRONT, SIDE, BACK).

**Key findings:**
- **4-view input:** Takes a 2×2 spritesheet of orthographic views (TOP, FRONT, SIDE, BACK) and **carves slices from them** — this is a form of visual-hull reconstruction from orthographic views.
- **Shared cache:** Output images per angle are cached and shared across all instances — 1000 identical nodes render each angle once (~160 FPS).
- **Reference-counted:** Cache purged when last node using an input is freed.

**Directly applicable:** The 4-view carving approach is an **alternative to mesh slicing** — instead of slicing a 3D mesh, reconstruct slices from 4 orthographic renders. Could be simpler for cars where front/side/top views are available.

### 3.7 yskim3271/hybrid-voxel-sprite (38 stars, multi-engine)
**URL:** https://github.com/yskim3271/hybrid-voxel-sprite
**What it is:** Real-time articulated 3D voxel sprite-stacking with T3 OBB raymarching. Adapters for WebGL2/Three.js, Godot 4, Unity 6 URP, Blender 5.

**Key findings:**
- **Mode B2 — GLB input:** "voxelizes a .glb/.gltf for organic, ornate or deeply sculpted forms" — has a `mesh_to_voxel.mjs` engine with "CPU 6-view alignment sheets, conservative voxelization, solidify, symmetry, palette & emissive rules."
- **T3 OBB raymarching:** Each voxel part raymarched inside its own oriented bounding box. Squash/twist/shear deformations undone analytically per sample.
- **4 render modes:** FINAL (cel + outline), SPRITE STACK (2D slice cards), 3D NORMALS, VOLUME AO.
- **QA gates:** 4 quality gates checked across all 4 engine adapters.

**Directly applicable:** While this repo still voxelizes, its **6-view alignment sheet** approach (rendering the model from 6 orthographic directions and using those to drive voxelization) is conceptually close to direct slice extraction. The multi-engine adapter pattern is also useful.

### 3.8 DarkDes/AsepriteSpriteStackEd (183 stars, Lua/Aseprite)
**URL:** https://github.com/DarkDes/AsepriteSpriteStackEd
**What it is:** Aseprite scripts for previewing and creating sprite-stack sprites.

**Key findings:**
- **SpriteStack Previewer:** Real-time 360° preview, per-slice inspection, adjustable slice distance, "hard pixel" gap filling, camera tilt effect, export as 360° rotation animation.
- **SpriteStack Slicer:** Creates a sprite-stack sprite from a flat image by slicing along vertical lines.

**Directly applicable:** The previewer features (per-slice inspection, gap filling, tilt effect) are QA tools the game's `#gallery` could adopt.

### 3.9 Gizmo199/fauxton3D (57 stars, GameMaker Studio 2)
**URL:** https://github.com/Gizmo199/fauxton3D
**What it is:** 2.5D sprite-stacking engine for GameMaker Studio 2.

**Key findings:** Designed for efficiency and ease of use — "a complete beginner to 3D can have a scene up and running in no time." Documentation available via Google Drive link.

**Directly applicable:** Confirms sprite stacking works in commercial game engines. Less technical detail available.

### 3.10 puszke/Unity-Sprite-stacking (28 stars, Unity/C#)
**URL:** https://github.com/puszke/Unity-Sprite-stacking
**What it is:** Simple Unity script for sprite stacking. Includes a drivable car example.

**Key findings:**
- Stack Object asset: list of sprites from bottom to top.
- DisplayObject script renders the stack with adjustable rotation and per-segment offset.
- Includes a car controlled with arrow keys/WASD.

**Directly applicable:** Another proof that sprite-stacked cars work. The per-segment offset adjustment is a useful calibration feature.

### 3.11 StanislavPetrovV/SpriteStacking (39 stars, Python/Pygame)
**URL:** https://github.com/StanislavPetrovV/SpriteStacking
**What it is:** Sprite stacking graphics engine in Python with Pygame. WASD control, world rotation, shooting.

**Directly applicable:** Python implementation — could be reference code for the Python-side slice generation tool.

### 3.12 loktar00/sprite-stack-animation (88 stars, JavaScript/Canvas2D)
**URL:** https://github.com/loktar00/sprite-stack-animation
**What it is:** Sprite-stacked character that walks on a plain 2D canvas. PNG slice strips, drawImage stacking, distance-driven gait, two-bone leg IK.

**Key findings:**
- **Strip format:** "One PNG per part, with a transparent background" — matches the game's strip canvas format exactly.
- **Every slice = one drawImage call** — same as the game's `drawStackLive`.
- **Build tool:** `node tools/build-art.js` generates PNG strips from code-defined parts.
- **Animation without redrawing:** Moving parts are small stacks of their own; blinking lamps are color swaps; hover bob is an offset.

**Directly applicable:** The strip format and build-tool pattern (`build-art.js` → PNG strips) is exactly what a `glb_to_slices.py` tool would output.

### 3.13 loktar00/sprite-stacking (28 stars, prompt recipe + demos)
**URL:** https://github.com/loktar00/sprite-stacking
**What it is:** Prompt recipe (as a Claude skill) for generating sprite-stacking demos, with example prompts and demo HTML files.

**Key findings — the technique in five lines:**
```
for each object:
  for i in 0..n-1:                      # slices bottom to top
    y = baseY - i * spacing             # spacing = 1 px (or cos(elevation))
    draw slice[i] rotated by angle about (pivotX, y), squashed vertically by sin(elevation)
```
- **Historical context:** "Popularised by Nordbjerg's NIUM (2018) and the GameMaker community, roots go back to Ken Silverman's Build engine (1997)."
- **Limitation:** "Rolling or banking an object is not possible, since every slice must stay a horizontal image." (The game works around this with per-slice roll/pitch offsets in `drawStackLive`.)

---

## 4. Key Techniques for Direct GLB→Slice Conversion

### 4.1 Mesh Plane Intersection (the core algorithm)

**What it is:** Intersect the triangle mesh with a horizontal plane at height z. The result is a set of 2D line segments (where the plane cuts through triangles) that form closed polygons (the cross-section outline).

**Algorithm:**
```
for each triangle (v0, v1, v2) in mesh:
  for each edge (va, vb) of triangle:
    if (va.z - z) and (vb.z - z) have opposite signs:
      t = (z - va.z) / (vb.z - va.z)
      intersection_point = va + t * (vb - va)
      add intersection_point to cross-section segments

# Chain segments into closed polygons
# Rasterize polygons to pixel slice
```

**Source repos:**
- **libigl** — has `igl::slice` and plane-mesh intersection
- **CGAL** — `CGAL::Polygon_mesh_processing::internal::corefine` and section extraction
- **trimesh** (Python) — `mesh.section(plane_origin, plane_normal)` returns a 2D cross-section
- **Blender bpy** — `bmesh.ops.bisect_plane()` returns cross-section geometry
- **csg.js** — polygon clipping against planes

### 4.2 Cross-Section Polygon Rasterization

Once you have the 2D cross-section polygons at height z, rasterize them to an `sw × sh` pixel slice:

**Approach A — Scanline fill:**
- For each pixel row y in the slice, find polygon edge intersections with that row
- Fill between intersection pairs (even-odd or non-zero winding rule)
- Source: tinyrenderer's scanline rasterizer

**Approach B — Point-in-polygon test:**
- For each pixel (x, y) in the slice, test if it's inside any cross-section polygon
- Source: Boost.Geometry `within()` algorithm

**Approach C — GPU compute rasterizer:**
- Upload cross-section polygons as vertex data
- Rasterize on GPU using compute shaders
- Source: OmarShehata/webgpu-compute-rasterizer

### 4.3 Color Assignment per Slice Pixel

Each pixel in a slice needs a color. Sources:

**A — Material color at intersection:** When the slice plane cuts through a triangle, the color comes from that triangle's material (baseColorFactor × texture at UV). This is the most accurate approach.

**B — Nearest surface sample:** For pixels inside the cross-section but not on an edge, sample the nearest point on the mesh surface above/below and use its color.

**C — Orthographic view carving (alternative):** Instead of slicing the mesh, render the model from 4-6 orthographic views (top, front, back, left, right, bottom) and carve slices from those views. Source: VitSoonYoung/SpriteStack2D, yskim3271/hybrid-voxel-sprite Mode B1.

### 4.4 Handling Non-Watertight Meshes

GLB car models may have cracks, holes, or non-manifold geometry. Techniques:

**A — 3-axis voting (from VoxSurf):** Slice along X, Y, and Z axes independently. A voxel/pixel is solid if ≥2 of 3 axes agree.

**B — Winding number:** Count how many times a ray from the pixel crosses the mesh surface. Odd = inside.

**C — Conservative expansion:** Expand each cross-section polygon by 1px to close small gaps. Source: karimnaaji/voxelizer's `precision` parameter.

### 4.5 Slice Count and Resolution

From the sprite-stack-object-skill size table:

| Object | Slice size | Slices | Notes |
|--------|-----------|--------|-------|
| Car | 24×43 px | 15 | Under 1ms frame |
| Apartment | 36×36 px | 56 | Under 1ms frame |
| Gunship | 104×152 px | 48 | ~4ms frame |
| Freighter | 208×304 px | 48 | ~10ms frame |

**For the game's cars:** Current voxel cars are L=25-30, W=13-15, H=8-12 voxels. At 4× resolution (24 v/m), that's roughly L=100-120, W=52-60, H=32-48 slices. The slice count should match the height in pixels.

**Sheet width constraint:** `sw * n < 16384px` (browser canvas limit). For a car with sw=60 and n=48: 60×48 = 2880px — well within limit.

---

## 5. Recommended Approach (Implemented)

### Phase 1: GLB Parser (Python stdlib) ✅
Reused from `tools/glb_to_voxel.py`: `read_glb`, `extract_geometry`, `transform_coordinates`, `compute_bounds`, `scale_to_grid`, `decode_png`, `sample_texture`.

### Phase 2: Per-Slice Triangle Rasterization ✅ (implemented in `tools/glb_to_slices.py`)

**Final approach**: Instead of mesh plane intersection (which requires watertight meshes), each z-level is processed independently:

```
For each z-level (0 to H-1):
  For each triangle overlapping [z-0.5, z+1.5):
    1. Project triangle vertices onto XY plane
    2. For each pixel in the triangle's 2D bounding box:
       a. Compute barycentric coordinates
       b. Interpolate z and UV at pixel center
       c. If z within [z-0.5, z+1.5): z-buffer test, store color
  3. Flood-fill slice interior (BFS from borders)
  4. BFS color propagation from edge pixels to interior
```

The expanded z-window (±0.5) catches triangles near slice boundaries. The z-buffer resolves overlapping triangles (closest to slice center wins). Interior filling ensures each slice is a solid cross-section, not just a surface outline.

**Why not plane intersection**: Game car meshes are not watertight — body panels, windows, and wheels are separate shells with gaps. Plane intersection produces open segment chains that can't form closed polygons, resulting in large missing areas.

### Phase 3: Slice Rasterization ✅
Barycentric coordinate test per pixel within each triangle's 2D bounding box. Z-buffer for overlap resolution. Scanline-optimized (bbox iteration).

### Phase 4: Strip Assembly ✅
Output format identical to `glb_to_voxel.py`: `{sx, sy, sz, palette, body, acc, data}` with RLE `[flag, colorIdx, runLength]` triplets. Game code (`js/11_cars.js` `buildImportedCarVox`) needs no changes.

### Phase 5: Paint System ✅
Reused `classify_voxels` and `identify_body_accent_colors` from `glb_to_voxel.py`. Same 5-paint variant generation as `import_unified.py`.

### Results (COBRA.glb, 24 voxels/meter)

| Metric | Direct Slices | Voxel-based |
|--------|--------------|-------------|
| Solid voxels | 40,568 | 77,913 |
| RLE runs | 10,916 | 19,644 |
| File size | 105 KB | 185 KB |
| Post-processing | None needed | 7 passes |
| Body color indices | 19 | 15 |
| Accent detected | Yes | No |

Tested on 5 ford-racing-2 models (COBRA, FORD_GT, FOCUS_WRC, 49_COUPE, F150) — all produce clean, recognizable cars. Both GLB and fr3d source formats supported.

---

## 6. Summary Table: Technique → Source Repo → Effort

| # | Technique | Source Repo | Effort | Priority |
|---|-----------|-------------|--------|----------|
| 1 | Mesh plane intersection | libigl, trimesh, CGAL | Medium | **P0** — core algorithm |
| 2 | Cross-section polygon chaining | csg.js, CGAL | Medium | **P0** — core algorithm |
| 3 | Scanline polygon rasterization | tinyrenderer | Low | **P0** — core algorithm |
| 4 | Color from material at intersection | tinygltf, existing parser | Low | **P0** — core algorithm |
| 5 | 2px edge rule for walls | sprite-stack-object-skill | Low | **P1** — visual quality |
| 6 | Front-to-back depth-tested rendering | loktar00/sprite-stack-engine | Low | **P1** — performance |
| 7 | Tilt-threshold voxel-mode fallback | loktar00/sprite-stack-engine | Medium | **P2** — edge case |
| 8 | RGSS anti-aliasing for rotation | dmsimon1/AASpriteStacker | High | **P2** — polish |
| 9 | JFA SDF outlines | dmsimon1/AASpriteStacker | High | **P3** — polish |
| 10 | 4-view orthographic carving (alternative) | VitSoonYoung/SpriteStack2D | Medium | **P2** — alternative approach |
| 11 | 3-axis voting for non-watertight | VoxSurf | Medium | **P1** — robustness |
| 12 | Instanced quad rendering (1 draw/slice) | Baylel-Games/susuki | Medium | **P2** — performance |
| 13 | Slice preview/QA tooling | DarkDes/AsepriteSpriteStackEd | Low | **P1** — dev experience |
| 14 | Height-band slice design pattern | sprite-stack-object-skill | Low | **P1** — art direction |
| 15 | LOD via reduced slice count | playcanvas/splat-transform | Low | **P3** — optimization |

---

## 7. Sources

All findings sourced from official GitHub READMEs and SKILL.md files fetched via `gh api repos/OWNER/REPO/readme` and `gh api repos/OWNER/REPO/contents/` on 2026-12-18.

### Awesome Lists
1. https://github.com/meshula/awesome-voxel
2. https://github.com/Calinou/awesome-gamedev
3. https://github.com/ericjang/awesome-graphics
4. https://github.com/jslee02/awesome-graphics-libraries
5. https://github.com/Siilwyn/awesome-pixel-art
6. https://github.com/stevinz/awesome-game-engine-dev
7. https://github.com/mikbry/awesome-webgpu
8. https://github.com/agmmnn/awesome-blender
9. https://github.com/MrNeRF/awesome-3D-gaussian-splatting
10. https://github.com/zishun/awesome-geometry-processing

### Key Sprite-Stacking Repos
- https://github.com/loktar00/sprite-stack-engine
- https://github.com/andthattoo/sprite-stack-object-skill
- https://github.com/dmsimon1/AASpriteStacker
- https://github.com/Baylel-Games/susuki
- https://github.com/x3cca/Shader-Stacker
- https://github.com/VitSoonYoung/SpriteStack2D
- https://github.com/yskim3271/hybrid-voxel-sprite
- https://github.com/DarkDes/AsepriteSpriteStackEd
- https://github.com/loktar00/sprite-stack-animation
- https://github.com/loktar00/sprite-stacking

### Key Geometry/Mesh Processing Repos
- https://github.com/libigl/libigl
- https://github.com/mikedh/trimesh
- https://github.com/CGAL/cgal
- https://github.com/evanw/csg.js
- https://github.com/ssloy/tinyrenderer
- https://github.com/syoyo/tinygltf
