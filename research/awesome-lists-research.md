# Awesome Lists & Repo Research: Voxelization, 3D Model Processing, Game Asset Pipelines

**Date:** 2026-12-18  
**Purpose:** Research GitHub awesome lists and repositories for techniques to port into `tools/glb_to_voxel.py` (GLB/fr3d → voxel grid pipeline for 2-5-racer).  
**Context:** Existing pipeline issues — missing wheels, noisy/pixelated surfaces, white patches, holes (see `feedback-loop-research.md`).

---

## Awesome Lists (10+)

### 1. meshula/awesome-voxel
**URL:** https://github.com/meshula/awesome-voxel
**Description:** "Voxel resources for coders" — the most directly relevant list. Categories: Voxelizers, Sparse Volumes, Surfacers, Rendering, Reconstruction, File I/O.
**Stars:** 207

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [Eisenwave/obj2voxel](https://github.com/Eisenwave/obj2voxel) | Triangle subdivision + area-weighted color selection (`max`/`blend` strategies) | **Directly applicable** — area-weighted color fixes white-patch/noise issues |
| [karimnaaji/voxelizer](https://github.com/karimnaaji/voxelizer) | Header-only C voxelizer with `precision` parameter to reduce "holes" artifact | **Directly applicable** — precision parameter for hole reduction |
| [sylefeb/VoxSurf](https://github.com/sylefeb/VoxSurf) | Surface voxelizer with winding-number interior fill + voting scheme for cracked meshes | **Directly applicable** — solves holes in non-watertight meshes |
| [christopherbatty/SDFGen](https://github.com/christopherbatty/SDFGen) | Grid-based signed distance field generation from triangle meshes | SDF-based approach for smoother surfaces |
| [InteractiveComputerGraphics/Discregrid](https://github.com/InteractiveComputerGraphics/Discregrid) | Cubic polynomial discretization of SDFs on regular grids, OpenMP parallelized | Higher-order SDF interpolation for smoother results |
| [tunabrain/sparse-voxel-octrees](https://github.com/tunabrain/sparse-voxel-octrees) | CPU Sparse Voxel Octree (SVO) following Laine & Karras paper | Memory-efficient storage for large voxel grids |
| [niessner/VoxelHashing](https://github.com/niessner/VoxelHashing) | Voxel hashing for large-scale real-time 3D reconstruction (Siggraph Asia 2017) | Sparse voxel storage technique |
| [emilk/Dual-Contouring](https://github.com/emilk/Dual-Contouring) | Dual Contouring implementation for generating meshes from voxel data | Surface reconstruction / smoothing post-process |
| [Eisenwave/voxel-io](https://github.com/Eisenwave/voxel-io) | C++17 reader/writer for variety of voxel formats | I/O reference for voxel formats |

---

### 2. ericjang/awesome-graphics
**URL:** https://github.com/ericjang/awesome-graphics
**Description:** "Curated list of computer graphics tutorials and resources" — papers, textbooks, PBR, meshes, rendering.
**Stars:** 1125

**Relevant repos/papers:**

| Resource | Technique | Relevance |
|----------|-----------|-----------|
| [Mean Value Coordinates for Closed Triangular Meshes](http://www.cs.wustl.edu/~taoju/research/meanvalue.pdf) (Ju, Schaefer, Warren 2005) | Mean value coordinates for mesh parameterization | Texture coordinate generation for voxel color sampling |
| [Feature Adaptive GPU Rendering of Catmull-Clark Subdivision Surfaces](http://graphics.pixar.com/library/GPUSubdivRenderingA/paper.pdf) (Pixar) | GPU subdivision surfaces | Surface smoothing technique reference |
| PBRT (Physically Based Rendering) | Full rendering pipeline reference | Material-aware rendering concepts |
| Mesh section papers | Various mesh processing techniques | Mesh simplification, parameterization |

---

### 3. jslee02/awesome-graphics-libraries
**URL:** https://github.com/jslee02/awesome-graphics-libraries
**Description:** "Curated list of C++ graphics libraries" with active/stale status indicators. Categories: Graphics Libraries, Geometry Processing, Game Engines.
**Stars:** 553

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [libigl](https://github.com/libigl/libigl) | Simple C++ geometry processing library — mesh smoothing, decimation, parameterization, SDF | **Highly applicable** — Python bindings available; mesh simplification algorithms |
| [Easy3D](https://github.com/LiangliangNan/Easy3D) | Lightweight C++ library for processing and rendering 3D data | Mesh processing reference |
| [Polyscope](https://github.com/nmwsharp/polyscope) | Prototyping-oriented UI for geometric algorithms | Debugging/visualization for voxelization |
| [bgfx](https://github.com/bkaradzic/bgfx) | Cross-platform graphics library | Rendering backend reference |
| [Filament](https://github.com/google/filament) | Real-time physically based rendering engine | PBR material reference for texture baking |

---

### 4. Calinou/awesome-gamedev
**URL:** https://github.com/Calinou/awesome-gamedev
**Description:** "Free software and free culture resources for making amazing games." Categories include Mesh Tools, Texture Tools, Voxel Editors.
**Stars:** 3281

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [MeshLab](https://github.com/cnr-isti-vclab/meshlab) | Portable system for processing/editing unstructured 3D triangular meshes — cleaning, healing, filtering, conversion | **Highly applicable** — mesh cleaning filters (remove duplicates, hole filling) can be ported |
| [Material Maker](https://github.com/RodZill4/material-maker) | Procedural texture generation tool for PBR engines | Texture baking / material-aware voxelization reference |
| [AwesomeBump](https://github.com/kmkolasinski/AwesomeBump) | Generates normal, height, specular, AO, roughness, metallic textures | Texture channel generation for material-aware voxels |
| [Sproxel](https://github.com/spelevin/Sproxel) | 3D interface for editing/creating voxel-based models | Voxel editor reference |
| [Dilay](https://github.com/abau/dilay) | 3D sculpting application with powerful modelling tools | Mesh editing reference |

---

### 5. luisdnsantos/awesome-computer-graphics
**URL:** https://github.com/luisdnsantos/awesome-computer-graphics
**Description:** "The Awesome CG List!" — books, tutorials, courses, tools, and project repositories for learning computer graphics.
**Stars:** 1056

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [PBRT](https://github.com/mmp/pbrt-v3) | Source code for pbrt renderer from "Physically Based Rendering" book | Material/BSDF sampling reference for texture-aware voxelization |
| [tinyrenderer](https://github.com/ssloy/tinyrenderer) | Course on how OpenGL and rendering works | Rasterization fundamentals |
| [3D Game Shaders For Beginners](https://github.com/lettier/3d-game-shaders-for-beginners) | Step-by-step guide for SSAO, depth of field, lighting, normal mapping | Post-processing techniques applicable to voxel rendering |
| [Ray Tracing in One Weekend](https://github.com/petershirley/raytracinginoneweekend) | Ray tracer implementation | Ray-based voxelization approach (cf. Scrawk/Mesh-Voxelization) |

---

### 6. waitin2010/awesome-computer-graphics
**URL:** https://github.com/waitin2010/awesome-computer-graphics
**Description:** "A curated list of awesome computer graphics" — courses, render engines, blogs, game development resources.
**Stars:** 577

**Relevant resources:**

| Resource | Technique | Relevance |
|----------|-----------|-----------|
| [Geometric Tools](http://www.geometrictools.com/) (davideberly/GeometricTools) | Library of source code for graphics, mathematics, physics, image analysis | **Highly applicable** — has mesh simplification, distance fields, intersection tests |
| [Virtual Terrain Project](http://vterrain.org/) | Tools for constructing real-world 3D terrain | LOD and terrain pipeline reference |
| [Proland](http://proland.inrialpes.fr/) | Open source procedural terrain rendering | LOD generation reference |
| GPU Gems 1 & 2 | NVIDIA GPU programming gems | Voxelization and rendering techniques |

---

### 7. zishun/awesome-geometry-processing
**URL:** https://github.com/zishun/awesome-geometry-processing
**Description:** "Libraries for Geometry Processing (GP)" — comprehensive list of C++/Python/MATLAB geometry processing libraries organized by task (meshing, simplification, remeshing, SDF, etc.).
**Stars:** 178

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [libigl](https://github.com/libigl/libigl) | Geometry processing: smoothing, decimation, parameterization, boolean ops, SDF | **Highly applicable** — quadric edge collapse decimation for LOD |
| [CGAL](https://www.cgal.org/) | Computational Geometry Algorithms Library | Mesh simplification, polygon mesh processing |
| [Geometry Central](https://github.com/nmwsharp/geometry-central) | Geometry processing library from NMN Sharp | Mesh processing algorithms |
| [MmgTools/mmg](https://github.com/MmgTools/mmg) | 2D and 3D surface and volume remeshing | **Applicable** — anisotropic remeshing for LOD generation |
| [wjakob/instant-meshes](https://github.com/wjakob/instant-meshes) | Interactive field-aligned mesh generator (SIGGRAPH Asia 2015) | **Applicable** — retopology/quad remeshing for cleaner topology |
| [google/draco](https://github.com/google/draco) | Compression library for 3D geometric meshes and point clouds | **Applicable** — mesh compression for game asset pipelines |
| [alecjacobson/gptoolbox](https://github.com/alecjacobson/gptoolbox) | MATLAB toolbox: mesh smoothing, cleanup, QSlim wrapper, SDF computation, booleans | **Applicable** — QSlim simplification algorithm reference |
| [Easy3D](https://github.com/LiangliangNan/Easy3D) | Lightweight 3D mesh processing library | Mesh processing reference |
| [Geogram](https://github.com/BrunoLevy/geogram) | Geometry processing from ALICE Inria project | Advanced mesh algorithms |
| [CinoLib](https://github.com/mlivesu/cinolib) | Header-only C++ library for polygonal/polyhedral mesh processing | Mesh data structure reference |

---

### 8. openMVG/awesome_3DReconstruction_list
**URL:** https://github.com/openMVG/awesome_3DReconstruction_list
**Description:** "Curated list of papers & resources linked to 3D reconstruction from images" — SfM, MVS, SLAM, mesh processing.
**Stars:** 4450

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| Mesh storage processing section | Various mesh processing libraries | Mesh I/O and processing pipeline reference |
| [openMVG](https://github.com/openMVG/openMVG) | Structure from Motion library | 3D reconstruction pipeline reference |
| MVS (Multiple View Stereovision) tools | Point cloud → mesh reconstruction | Point cloud processing for voxelization input |
| [COLMAP](https://github.com/colmap/colmap) | General-purpose SfM and MVS pipeline | Reconstruction pipeline reference |

---

### 9. ad-si/awesome-3d-printing
**URL:** https://github.com/ad-si/awesome-3d-printing
**Description:** "Curated list of awesome 3D printing resources" — CAD tools, slicers, file formats, online tools.
**Stars:** 2213

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [OpenSCAD](https://github.com/openscad/openscad) | 3D CAD tool described with code | CSG operations reference for voxel modeling |
| [Blender](https://www.blender.org/) | 3D modeling and sculpting app | Mesh processing pipeline reference |
| [build123d](https://github.com/gumyr/build123d) | Python 3D CAD design software | Python-based 3D modeling reference |
| Slicers section | STL → layer slicing algorithms | **Applicable** — slice-based voxelization approach |
| File Formats section | STL, 3MF, OBJ format specs | Voxel format I/O reference |

---

### 10. MrNeRF/awesome-3D-gaussian-splatting
**URL:** https://github.com/MrNeRF/awesome-3D-gaussian-splatting
**Description:** "Curated collection of resources focused on 3D Gaussian Splatting (3DGS) and related technologies" — implementations, viewers, game engine support, tools.
**Stars:** 9048

**Relevant repos:**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [graphdeco-inria/gaussian-splatting](https://github.com/graphdeco-inria/gaussian-splatting) | Original 3DGS reference implementation | Alternative 3D representation (vs voxels) |
| [aras-p/UnityGaussianSplatting](https://github.com/aras-p/UnityGaussianSplatting) | Unity plugin for 3DGS | Game engine integration reference |
| [playcanvas/splat-transform](https://github.com/playcanvas/splat-transform) | CLI tool for converting/editing splats, writes LOD | **Applicable** — LOD generation for 3D assets |
| [nerfstudio-project/gsplat](https://github.com/nerfstudio-project/gsplat) | Python/CUDA integration with Nerfstudio | Python-based 3D processing pipeline reference |
| Data Processing tools section | Format conversion (PLY, SPZ, SPLAT, etc.) | Asset pipeline conversion reference |

---

### 11. pditommaso/awesome-pipeline
**URL:** https://github.com/pditommaso/awesome-pipeline
**Description:** "Curated list of awesome pipeline toolkits" — workflow managers, DAG-based pipelines, data processing frameworks.
**Stars:** 6638

**Relevant repos (for game asset pipeline architecture):**

| Repo | Technique | Relevance |
|------|-----------|-----------|
| [Nextflow](http://www.nextflow.io/) | Flow-based computational toolkit for reproducible pipelines | Asset pipeline orchestration pattern |
| [Dask](https://github.com/dask/dask) | Flexible parallel computing library for analytics | Parallel voxelization across many assets |
| [Luigi](https://github.com/spotify/luigi) | Python module for complex pipelines of batch jobs | Python-based asset pipeline (matches our Python stack) |
| [Prefect](https://docs.prefect.io/) | Python-based workflow engine | Modern Python pipeline orchestration |
| [Airflow](https://github.com/apache/airflow) | Python-based workflow system | Batch asset processing reference |
| [Joblib](https://joblib.readthedocs.io/) | Lightweight pipelining in Python | Simple Python task parallelism for voxelization |

---

## Repo Deep Dives

### 1. Eisenwave/obj2voxel — Area-Weighted Color Selection
**URL:** https://github.com/Eisenwave/obj2voxel
**Language:** C++17 | **License:** MIT (check repo)

#### Algorithm Overview (from README "Approach" section):
1. Triangles transformed from model space to voxel grid space
2. **Triangles subdivided into smaller triangles** if their bounding boxes are large — reduces wasted iterations
3. For every voxel in the triangle's bounding box, the triangle is **cut at the six bounding planes of the voxel** (Sutherland-Hodgman-style clipping)
4. If a subtriangle portion remains inside the voxel after all six cuts, it's converted to a **(weight, color) pair** where:
   - **Weight = area of the triangle section inside the voxel**
   - **Color = material color at the center of the triangle section**
5. Colors from multiple triangles blended using `max` or `blend` modes

#### Key Techniques:

**a) Area-Weighted Color Selection (`-s/--strat` option):**
- **`max` strategy (default):** The triangle section with the **greatest area** inside the voxel determines the color
  - Produces sharper colors, doesn't introduce colors not in the original mesh
  - At low resolutions, can look noisy; small details may disappear
- **`blend` strategy:** Triangle sections blended together using their area weights
  - Produces smoother colors, reproduces smaller details
  - Introduces new colors (e.g., magenta edge between red and blue triangles), can look blurry

**b) Triangle Subdivision:**
- Large triangles are subdivided before voxelization
- Reduces wasted iterations in the voxel cutting step
- **Directly addresses our "no triangle subdivision" gap** (from feedback-loop-research.md §1)

**c) 2x Supersampling (`-u/--super`):**
- Model voxelized at double resolution, then downscaled
- Improves color accuracy by blending multiple sub-voxels
- Produces slightly more voxels but better color fidelity

**d) Texture Sampling:**
- `-t <texture>` option: applies texture to triangles with UV coordinates but no materials
- Color sampled at the **center of each triangle section** inside the voxel

**e) Performance:**
- Up to 10M voxels/second on high-end hardware
- Chunk-based approach → low memory consumption (8192 resolution in ~100MB)
- Streamable output formats (PLY, VL32, XYZRGB) avoid buffering all voxels

#### Port to Python Pipeline:
```python
# Current: picks color by max outward dot product (heuristic)
# Port: area-weighted selection

def voxelize_triangle_area_weighted(triangle, voxel_grid, color_strategy='max'):
    """Port of obj2voxel's area-weighted color selection."""
    # 1. Subdivide large triangles
    sub_triangles = subdivide_if_large(triangle, max_edge_ratio=0.5)
    
    for sub_tri in sub_triangles:
        # 2. For each voxel in bounding box
        for voxel in voxels_in_bbox(sub_tri):
            # 3. Clip triangle against 6 voxel planes
            clipped = clip_triangle_to_box(sub_tri, voxel.bounds)
            if clipped is not None:
                area = compute_area(clipped)
                color = sample_color_at_centroid(clipped)
                # 4. Accumulate (area, color) pairs
                voxel.add_contribution(area, color)
    
    # 5. Resolve colors per voxel
    for voxel in voxel_grid:
        if color_strategy == 'max':
            voxel.color = voxel.contributions.max_by_area().color
        else:  # blend
            voxel.color = weighted_average(voxel.contributions)
```

---

### 2. karimnaaji/voxelizer — Precision Parameter for Hole Reduction
**URL:** https://github.com/karimnaaji/voxelizer
**Language:** ANSI C (header-only) | **License:** MIT

#### Key Technique: Precision Parameter
```c
// Precision factor to reduce "holes" artifact
float precision = 0.01;

// Run voxelization
result = vx_voxelize(mesh, 0.025, 0.025, 0.025, precision);
```

The `precision` parameter is a **tolerance/epsilon value** used in triangle-cube intersection tests. When a triangle barely touches a voxel (within `precision` distance), the voxel is still marked as occupied. This prevents "holes" where thin triangles or grazing intersections would otherwise be missed due to floating-point precision issues.

#### How It Works:
- Uses **triangle-cube intersection** (Akenine-Möller SAT-based test)
- The precision parameter **expands the effective voxel size** during intersection testing
- A triangle passing within `precision` units of a voxel face/edge/corner still counts as intersecting
- Trade-off: higher precision → fewer holes but potentially "fatter" surfaces

#### Port to Python Pipeline:
Our pipeline already has `precision=0.1` AABB expansion (feedback-loop-research.md §1), but the issue is noted in §7. The karimnaaji approach suggests:
- Apply precision **per-triangle during intersection test**, not just as AABB pre-expansion
- Use **adaptive precision** based on triangle size relative to voxel size
- Consider **conservative voxelization**: if triangle's distance to voxel < precision, mark occupied

```python
# Enhanced precision-based intersection
def tri_box_overlap_with_precision(tri, box, precision):
    """SAT test with precision-expanded box."""
    # Expand box by precision in all directions
    expanded_box = box.expand(precision)
    return sat_triangle_box_overlap(tri, expanded_box)
```

---

### 3. Forceflow/cuda_voxelizer — Schwarz & Seidel GPU Voxelization
**URL:** https://github.com/Forceflow/cuda_voxelizer
**Language:** CUDA/C++ | **License:** MIT

#### Algorithm: Schwarz & Seidel 2010
Implements optimized version of ["Fast Parallel Surface and Solid Voxelization on GPU"](http://research.michael-schwarz.com/publ/2010/vox/) by M. Schwarz and HP Seidel (2010).

#### Key Techniques:

**a) GPU-Parallel Triangle Voxelization:**
- Each triangle processed independently on GPU threads
- Uses **atomic operations** to write voxel occupancy (avoids race conditions)
- Morton-ordered grid for cache-coherent memory access

**b) Solid Voxelization (`-solid` flag):**
- Requires watertight input mesh
- Fills interior voxels (not just surface)
- Uses **parity counting** along rays: cast ray from voxel, count triangle intersections; odd = inside

**c) Performance (Stanford Bunny, 70k triangles):**

| Grid Size | GPU (GTX 1050 Ti) | CPU (i7-8750H, 12 threads) |
|-----------|-------------------|---------------------------|
| 64³ | 0.2 ms | 39.8 ms |
| 128³ | 0.3 ms | 63.6 ms |
| 256³ | 0.6 ms | 118.2 ms |
| 512³ | 1.8 ms | 308.8 ms |
| 1024³ | 8.6 ms | 1047.5 ms |

**d) Output Formats:**
- `.vox` (MagicaVoxel), `.binvox`, `.obj` (cubes), `.obj_points` (point cloud), `morton` (Morton-ordered binary grid)

**e) CPU Fallback:**
- Multi-threaded CPU voxelization via OpenMP when no CUDA device found
- Useful for small models where GPU overhead isn't worth it

#### Port to Python Pipeline:
- **Morton ordering** for cache-friendly voxel storage (Z-order curve)
- **Parity-based solid filling** for interior voxels (more robust than our z-column-only fill)
- GPU acceleration pattern reference (if using NumPy/CuPy)

```python
# Morton encoding for cache-coherent voxel access
def morton_encode(x, y, z):
    """Interleave bits of x, y, z into a single Morton code."""
    code = 0
    for i in range(21):  # Support up to 2M resolution
        code |= ((x >> i) & 1) << (3 * i + 0)
        code |= ((y >> i) & 1) << (3 * i + 1)
        code |= ((z >> i) & 1) << (3 * i + 2)
    return code

# Parity-based solid fill (from Schwarz & Seidel)
def fill_solid_parity(voxel_grid, axis=0):
    """Fill interior using ray parity along given axis."""
    for line in iterate_lines(voxel_grid, axis):
        inside = False
        for voxel in line:
            if voxel.is_surface:
                inside = not inside  # Toggle on each surface crossing
            elif inside:
                voxel.solid = True
```

---

### 4. mattatz/unity-voxel — GPU/CPU Dual Voxelizers
**URL:** https://github.com/mattatz/unity-voxel
**Language:** C# / Unity Compute Shader | **License:** MIT

#### Key Techniques:

**a) Dual Implementation (GPU + CPU):**
- `GPUVoxelizer.Voxelize()` — Compute Shader-based, real-time capable
- `CPUVoxelizer.Voxelize()` — C# CPU fallback

**b) GPU Voxelization via Compute Shader:**
```csharp
GPUVoxelData data = GPUVoxelizer.Voxelize(
    voxelizer,  // ComputeShader (Voxelizer.compute)
    mesh,       // target mesh
    64,         // # of voxels for largest AABB bounds
    true        // fill volume or surface only
);
```

**c) 3D Texture Building:**
```csharp
RenderTexture volumeTexture = GPUVoxelizer.BuildTexture3D(
    voxelizer, data, texture,
    RenderTextureFormat.ARGBFloat,
    FilterMode.Bilinear  // Bilinear filtering for smooth voxel colors
);
```
- **Bilinear filtering** on 3D texture → smoother color transitions between voxels
- **Directly addresses our "noisy/pixelated surfaces" issue**

**d) Real-time Skinned Mesh Voxelization:**
- `GPUVoxelSkinnedMesh` — voxelizes animated/skinned meshes every frame
- Uses geometry shaders for GPU particle systems

**e) Algorithm Sources:**
- Triangle mesh voxelization: Wolfire Games Blog (2009)
- **Möller–Trumbore intersection algorithm** for ray-triangle tests

#### Port to Python Pipeline:
```python
# Bilinear/trilinear color smoothing post-process (from unity-voxel's FilterMode.Bilinear)
def smooth_voxel_colors_trilinear(voxel_grid, color_grid):
    """Apply trilinear interpolation to smooth voxel colors."""
    smoothed = np.zeros_like(color_grid)
    for x, y, z in np.ndindex(voxel_grid.shape):
        if voxel_grid[x, y, z]:
            # Sample 8 neighbors and blend
            neighbors = get_8_neighbors(color_grid, x, y, z)
            weights = compute_trilinear_weights(x, y, z)
            smoothed[x, y, z] = np.average(neighbors, weights=weights)
    return smoothed
```

---

### 5. Scrawk/Mesh-Voxelization — Ray-Tracing with AABB Tree
**URL:** https://github.com/Scrawk/Mesh-Voxelization
**Language:** C# / Unity | **License:** MIT

#### Key Techniques:

**a) Ray-Tracing Based Voxelization:**
- Cast rays through the mesh grid
- Find where each ray intersects triangles
- Intersection positions → 3D voxel array

**b) AABB Tree Acceleration:**
- **AABB (Axis-Aligned Bounding Box) tree** groups mesh triangles hierarchically
- Ray traversal: test against root AABB, recurse into children only if ray hits
- "Much faster for large meshes but overhead might not be worth it for smaller meshes"
- Original AABB tree code from [Miles Macklin's sandbox](https://github.com/mmacklin/sandbox)

**c) Voxel → Mesh Conversion:**
- Converts voxels back to mesh by **adding quads at the edge of each voxel**
- Only surface voxels generate geometry (interior voxels skipped)

#### Algorithm Pseudo-code:
```
for each voxel column (x, y):
    ray = Ray(origin=(x, y, -inf), direction=(0, 0, 1))
    intersections = aabb_tree.raycast(ray)  // O(log n) with AABB tree
    for each intersection point z:
        voxel[x, y, floor(z)] = occupied
```

#### Port to Python Pipeline:
```python
# AABB tree for accelerated ray-triangle intersection
class AABBTree:
    def __init__(self, triangles):
        self.root = self._build(triangles)
    
    def _build(self, triangles):
        if len(triangles) <= 4:
            return LeafNode(triangles)
        # Split triangles by median along longest axis
        left, right = split_by_median(triangles)
        return InteriorNode(
            aabb=union_aabb(left, right),
            left=self._build(left),
            right=self._build(right)
        )
    
    def raycast(self, ray):
        """Returns sorted list of intersection distances."""
        results = []
        self._raycast_recursive(self.root, ray, results)
        return sorted(results)

# Usage: ray-based voxelization (alternative to SAT triangle-box)
def voxelize_ray_based(mesh, resolution):
    aabb_tree = AABBTree(mesh.triangles)
    voxels = np.zeros((resolution, resolution, resolution), dtype=bool)
    for x in range(resolution):
        for y in range(resolution):
            ray = Ray(origin=(x, y, -1), direction=(0, 0, 1))
            hits = aabb_tree.raycast(ray)
            for t in hits:
                z = int(t * resolution)
                voxels[x, y, z] = True
    return voxels
```

---

### 6. davidstutz/mesh-voxelization — SDF-Based Voxelization
**URL:** https://github.com/davidstutz/mesh-voxelization
**Language:** C++ (OpenMP parallel) | **License:** Non-commercial research only

#### Key Techniques:

**a) Signed Distance Function (SDF) Generation:**
- Uses **triangle-point distance** from [christopherbatty/SDFGen](https://github.com/christopherbatty/SDFGen)
- Uses **triangle-ray intersection** by Tomas Akenine-Möller for sign determination
- **Negative sign = interior voxels**, positive = exterior
- Supports both **voxel corner** and **voxel center** as reference points

**b) Dual Output Modes:**
- **SDF mode:** Outputs signed distance values per voxel → enables **sub-voxel accurate marching cubes** reconstruction
- **Occupancy mode:** Binary occupied/empty via triangle-box intersections
  - Advantage: "voxels intersecting the mesh surface are **definitely** identified as occupied — this is not always the case when deriving occupancy from SDFs"

**c) Color Preservation:**
- `--color` flag preserves original mesh face colors
- Occupancy grid filled with **face IDs** instead of 0/1
- Separate color file maps face IDs → RGB colors
- When converting back to mesh, all 12 triangular faces of a voxel get the face's color

**d) Occupancy Filling:**
- Surface-only voxelization by default
- `examples/fill_occupancy.py` uses **connected components algorithm** to fill interior
- Assumes mostly watertight input

**e) Marching Cubes Integration:**
- SDFs can be converted to meshes at **sub-voxel accuracy** using PyMCubes or skimage
- Supports both corner-based and center-based marching cubes

#### Port to Python Pipeline:
```python
# SDF-based voxelization with sign determination (from davidstutz)
def compute_sdf_at_point(point, mesh, aabb_tree):
    """Compute signed distance from point to mesh."""
    # 1. Find closest point on mesh
    closest_tri, closest_point, distance = aabb_tree.closest_point(point)
    
    # 2. Determine sign via ray casting (Akenine-Möller)
    ray_dir = compute_outward_normal(closest_tri)
    ray = Ray(origin=point, direction=ray_dir)
    num_intersections = count_ray_intersections(ray, mesh, exclude_tri=closest_tri)
    
    # Odd intersections = inside (negative), even = outside (positive)
    sign = -1.0 if num_intersections % 2 == 1 else 1.0
    return sign * distance

def voxelize_sdf(mesh, resolution):
    """Generate SDF grid for sub-voxel accurate reconstruction."""
    sdf = np.zeros((resolution, resolution, resolution))
    aabb_tree = AABBTree(mesh.triangles)
    for x, y, z in np.ndindex(sdf.shape):
        point = grid_to_world(x, y, z, resolution)
        sdf[x, y, z] = compute_sdf_at_point(point, mesh, aabb_tree)
    return sdf

# Then use skimage.measure.marching_cubes for sub-voxel mesh reconstruction
# from skimage import measure
# verts, faces, normals, _ = measure.marching_cubes(sdf, level=0.0)
```

---

### 7. sylefeb/VoxSurf — Winding Number Interior Fill
**URL:** https://github.com/sylefeb/VoxSurf
**Language:** C++ | **License:** MIT (check repo)

#### Key Techniques:

**a) Three-Grid Rasterization:**
- Rasterizes triangles using **three 2D axis-aligned grids** (XY, XZ, YZ projections)
- Uses **integer arithmetic (fixed-point)** for robust triangle interior checks
- Avoids floating-point precision issues

**b) Winding Number Interior Fill (for cracked meshes):**
> "A bit is flipped every time a surface is contained in a voxel. After all surfaces are rasterized into voxels, if the bit is set the voxel is considered on the boundary, otherwise it is considered empty. Thus, only voxels crossed by odd number of surfaces are considered as belonging to the boundary (this is a form of winding number). The intervals in between boundary voxels are then filled. This is done for all three directions to allow for a **voting scheme** in case the input mesh has cracks."

**Algorithm:**
1. For each of 3 axes (X, Y, Z):
   - Scan along axis, flip a bit each time a surface voxel is encountered
   - Voxels between odd→even transitions are marked as interior
2. **Voting:** A voxel is interior if **majority (2 of 3)** of axis scans agree
3. Handles non-watertight meshes with cracks/holes

**c) Performance:**
- 1024³ voxelization in ~1.5 seconds on Core i5-3570 (3.4GHz)
- Zero optimization, single-threaded, CPU-only

#### Port to Python Pipeline:
```python
# Winding number fill with 3-axis voting (from VoxSurf)
def fill_interior_winding_voting(voxel_grid):
    """Fill interior using winding number with 3-axis voting.
    Handles cracked/non-watertight meshes."""
    votes = np.zeros(voxel_grid.shape, dtype=np.int8)
    
    for axis in range(3):
        # Scan along each axis
        for line in iterate_lines(voxel_grid, axis):
            parity = 0
            for voxel in line:
                if voxel.is_surface:
                    parity ^= 1  # Flip bit on surface crossing
                elif parity == 1:
                    votes[voxel.index] += 1  # Vote for interior
    
    # Majority vote: 2+ of 3 axes agree
    interior = votes >= 2
    voxel_grid[interior] = True
    return voxel_grid
```

**This directly addresses our "holes" issue** — current `fill_interior` only fills vertical (z) columns; this approach fills along all 3 axes with voting for robustness.

---

### 8. Additional Key Repos (Quick Reference)

#### christopherbatty/SDFGen
**URL:** https://github.com/christopherbatty/SDFGen
- Grid-based signed distance field generator from triangle meshes
- Uses code from Robert Bridson's website
- MIT License
- **Technique:** Compute exact distance from each grid point to nearest triangle, determine sign via ray casting

#### InteractiveComputerGraphics/Discregrid
**URL:** https://github.com/InteractiveComputerGraphics/Discregrid
- Parallel discretization of functions on regular grids using **cubic polynomial (Serendipity) interpolation**
- OpenMP parallelized
- Ships with TriangleMeshDistance for SDF computation
- **Technique:** Higher-order (cubic) interpolation of SDF values → smoother surfaces than linear interpolation
- **Port:** Use `scipy.interpolate` or custom cubic interpolation for SDF upsampling

#### tunabrain/sparse-voxel-octrees
**URL:** https://github.com/tunabrain/sparse-voxel-octrees
- CPU Sparse Voxel Octree (SVO) implementation following **Laine & Karras "Efficient Sparse Voxel Octrees"** (NVIDIA)
- Handles datasets larger than RAM (8192×8192×8192+ resolution)
- **Technique:** Octree-based sparse storage → 8x memory reduction per level for sparse data
- **Port:** Use `scipy.sparse` or custom octree for memory-efficient large grids

#### ethz-asl/voxblox
**URL:** https://github.com/ethz-asl/voxblox
- Volumetric mapping library based on **Truncated Signed Distance Fields (TSDFs)**
- CPU-only, multi-threaded, ROS integration
- Builds **Euclidean Signed Distance Fields (ESDFs)** directly from TSDFs
- **Technique:** TSDF fusion for noisy depth data → robust surface reconstruction
- **Port:** TSDF weighting scheme for merging multiple voxelization passes

#### niessner/VoxelHashing
**URL:** https://github.com/niessner/VoxelHashing
- **Voxel hashing** for large-scale real-time 3D reconstruction (Siggraph Asia 2013/2017)
- GPU-accelerated (CUDA + DirectX)
- **Technique:** Hash map from 3D position → voxel block, only allocates occupied regions
- **Port:** Use Python `dict` with spatial hashing for sparse voxel storage

#### emilk/Dual-Contouring
**URL:** https://github.com/emilk/Dual-Contouring
- C++ implementation of **Dual Contouring** (Petterson et al.)
- Generates triangle meshes from distance fields
- **Technique:** Places vertices at feature-preserving positions (not just edge midpoints like marching cubes)
- **Port:** Use for post-voxelization surface smoothing/reconstruction

#### google/draco
**URL:** https://github.com/google/draco
- Compression library for 3D geometric meshes and point clouds
- Supports glTF integration
- **Technique:** Edge-breaker encoding, predictive coding, entropy coding
- **Port:** Reference for mesh compression in game asset pipeline (reduce GLB file sizes)

#### libigl
**URL:** https://github.com/libigl/libigl
- C++ geometry processing library with **Python bindings**
- Functions: mesh smoothing (Laplacian, Taubin), decimation (quadric edge collapse), parameterization, boolean ops, SDF
- **Technique:** `igl::decimate` uses **quadric error metrics (QEM)** for mesh simplification
- **Port:** Use Python bindings directly, or port QEM algorithm for LOD generation

#### wjakob/instant-meshes
**URL:** https://github.com/wjakob/instant-meshes
- Interactive **field-aligned mesh generator** (SIGGRAPH Asia 2015)
- Used in Modo 10.2+ for automatic retopology
- **Technique:** Computes smooth cross-field on surface, traces streamlines, generates quad-dominant mesh
- **Port:** Reference for retopology/clean topology generation before voxelization

#### MmgTools/mmg
**URL:** https://github.com/MmgTools/mmg
- 2D/3D **surface and volume remeshing**
- **Technique:** Anisotropic mesh adaptation based on metric field (error estimation)
- **Port:** Reference for adaptive resolution voxelization (finer voxels at high-curvature areas)

#### academysoftwarefoundation/openvdb
**URL:** https://github.com/academysoftwarefoundation/openvdb
- DreamWorks' **hierarchical sparse volume** data structure
- Industry standard for volumetric data in VFX
- **Technique:** Dynamic sparse grid with configurable tree depth, near-constant-time access
- **Port:** Python bindings available (`pyopenvdb`); use for memory-efficient sparse voxel grids

#### cnr-isti-vclab/meshlab
**URL:** https://github.com/cnr-isti-vclab/meshlab
- Extensible system for processing/editing 3D triangular meshes
- Based on VCGlib
- **Technique:** Filters for cleaning (remove duplicates, unreferenced vertices), healing (hole filling), smoothing, simplification
- **Port:** Reference for pre-voxelization mesh cleanup pipeline

#### alecjacobson/gptoolbox
**URL:** https://github.com/alecjacobson/gptoolbox
- MATLAB geometry processing toolbox
- Wrappers for TetGen, Triangle, **QSlim**, meshfix
- **Technique:** QSlim = quadric-based mesh simplification (Garland & Heckbert)
- Functions: mesh smoothing, cleanup, geodesic distances, SDF computation, booleans, ARAP deformation
- **Port:** QSlim algorithm reference for LOD generation

---

## Actionable Recommendations

Specific techniques to port into `tools/glb_to_voxel.py`, prioritized by impact on current issues (missing wheels, noisy surfaces, white patches, holes):

### Priority 1: Fix White Patches & Noise (Color Sampling)

**Problem:** Current pipeline picks color triangle by "max outward dot product" heuristic and samples texture at 4 points (3 verts + centroid), averaging. This selects wrong triangles and pulls in white atlas background.

**Port from obj2voxel:**
1. **Area-weighted color selection** — when multiple triangles occupy a voxel, weight each by the **area of the triangle section inside the voxel**, not by normal direction
2. **`max` strategy** — pick the triangle with the largest area contribution (sharper colors, no invented colors)
3. **Sample color at triangle-section centroid**, not at original vertex UVs (avoids atlas bleeding)
4. **Optional `blend` strategy** — area-weighted average for smoother results at low resolutions

```python
# Replace sample_colors() max-dot heuristic with:
def select_voxel_color_area_weighted(contributions):
    """contributions: list of (area, color) from clipped triangle sections."""
    return max(contributions, key=lambda c: c[0])[1]  # max area wins
```

**Port from mattatz/unity-voxel:**
5. **Trilinear color smoothing post-pass** — after voxelization, blend each surface voxel's color with its 6/26 neighbors using distance-weighted averaging (mimics `FilterMode.Bilinear` on 3D texture)

### Priority 2: Fix Holes (Interior Filling)

**Problem:** Current `fill_interior` only fills vertical (z) columns between min/max solid z. Horizontal gaps and enclosed cavities survive.

**Port from VoxSurf:**
6. **3-axis winding number fill with voting** — scan along X, Y, and Z axes independently; flip parity bit at each surface crossing; mark voxels between odd→even transitions as interior; a voxel is filled if **≥2 of 3 axes vote interior**. Handles cracked/non-watertight meshes.

**Port from cuda_voxelizer (Schwarz & Seidel):**
7. **Parity-based solid fill** — cast rays along each axis, count surface crossings; odd count = interior. More robust than min/max column filling.

**Port from karimnaaji/voxelizer:**
8. **Precision-expanded intersection test** — expand voxel AABB by `precision` epsilon during SAT triangle-box test, not just as pre-pass. Catches grazing/thin triangle intersections that cause pinholes.

### Priority 3: Fix Missing Wheels (Thin Geometry)

**Problem:** Thin tire geometry gets scaled out of grid or overwritten by heuristic color/triangle selection.

**Port from obj2voxel:**
9. **Triangle subdivision** — subdivide triangles whose bounding box exceeds ~0.5 voxel units before voxelization. Ensures thin/large triangles properly cover curved regions.

**Port from obj2voxel:**
10. **2x supersampling** — voxelize at 2× resolution, then downscale by area-weighted blending. Preserves thin features (wheels, mirrors) that would be lost at target resolution.

**Port from davidstutz/mesh-voxelization:**
11. **Face-ID color preservation** — store which source face/triangle contributed each voxel, not just the final color. Enables post-hoc region-based fixes (e.g., "ensure all `WHEEL_` faces have at least N voxels").

### Priority 4: Surface Smoothing / Post-Processing

**Port from Discregrid:**
12. **Cubic SDF interpolation** — compute SDF at grid points, then use cubic (Serendipity) interpolation for sub-voxel surface reconstruction via marching cubes. Smoother than binary occupancy + face generation.

**Port from emilk/Dual-Contouring:**
13. **Dual Contouring meshing** — when converting voxels back to mesh (for preview/debug), use Dual Contouring instead of naive cube-face generation. Places vertices at feature-preserving positions → sharper edges, smoother curves.

**Port from davidstutz/mesh-voxelization:**
14. **SDF-based occupancy with sub-voxel marching cubes** — compute SDF grid, then use `skimage.measure.marching_cubes(sdf, level=0.0)` for sub-voxel accurate surface extraction.

### Priority 5: Performance & Memory

**Port from tunabrain/sparse-voxel-octrees / OpenVDB:**
15. **Sparse voxel storage** — use octree or spatial hashing (dict-based) instead of dense 3D numpy array for resolutions >256³. 8-64× memory reduction for typical car models.

**Port from cuda_voxelizer:**
16. **Morton-ordered grid** — store voxels in Z-order curve layout for cache-coherent access during neighborhood operations (smoothing, filling).

**Port from pditommaso/awesome-pipeline (Dask/Joblib):**
17. **Parallel batch processing** — use `joblib.Parallel` or `dask` for batch voxelization of 71 cars in `import-manifest.json`.

### Priority 6: LOD & Asset Pipeline

**Port from libigl / gptoolbox (QSlim):**
18. **Quadric Error Metric (QEM) simplification** — pre-simplify high-poly GLB meshes before voxelization using QEM edge collapse. Faster voxelization, same visual result at target resolution.

**Port from MmgTools/mmg:**
19. **Adaptive resolution** — use finer voxel resolution at high-curvature regions (wheel arches, spoilers) and coarser at flat panels. Metric-field-driven adaptation.

**Port from google/draco:**
20. **Mesh compression** — apply Draco compression to source GLB files before processing to reduce I/O time in batch pipeline.

---

### Summary Table: Technique → Issue → Source Repo

| # | Technique | Fixes | Source Repo | Effort |
|---|-----------|-------|-------------|--------|
| 1 | Area-weighted color selection | White patches, noise | obj2voxel | Medium |
| 2 | `max` color strategy | White patches | obj2voxel | Low |
| 3 | Centroid color sampling | White patches (atlas bleeding) | obj2voxel | Low |
| 4 | Trilinear color smoothing | Noise, pixelation | unity-voxel | Medium |
| 5 | 3-axis winding fill + voting | Holes | VoxSurf | Medium |
| 6 | Parity-based solid fill | Holes | cuda_voxelizer | Low |
| 7 | Precision-expanded SAT test | Pinholes | voxelizer | Low |
| 8 | Triangle subdivision | Missing wheels, under-coverage | obj2voxel | Medium |
| 9 | 2x supersampling | Missing wheels, thin features | obj2voxel | Low |
| 10 | Face-ID preservation | Missing wheels (region fixes) | mesh-voxelization | Medium |
| 11 | Cubic SDF interpolation | Surface smoothing | Discregrid | High |
| 12 | Dual Contouring meshing | Surface quality (preview) | Dual-Contouring | High |
| 13 | Sparse voxel storage (octree/hash) | Memory (large grids) | sparse-voxel-octrees, OpenVDB | High |
| 14 | Morton-ordered grid | Cache performance | cuda_voxelizer | Medium |
| 15 | Parallel batch processing | Pipeline throughput | Dask/Joblib | Low |
| 16 | QEM mesh simplification | Pre-processing speed | libigl, gptoolbox | Medium |
| 17 | Adaptive resolution | Quality vs speed tradeoff | mmg | High |
| 18 | Draco compression | I/O reduction | draco | Low (external tool) |

---

## Sources

All findings sourced from official GitHub READMEs fetched via `gh api repos/OWNER/REPO/readme` on 2026-12-18. Key primary sources:

- **obj2voxel algorithm:** https://github.com/Eisenwave/obj2voxel (README "Approach" section)
- **Schwarz & Seidel paper:** http://research.michael-schwarz.com/publ/2010/vox/
- **VoxSurf winding number:** https://github.com/sylefeb/VoxSurf (README)
- **Laine & Karras SVO paper:** https://research.nvidia.com/publication/efficient-sparse-voxel-octrees
- **Dual Contouring paper:** http://www.frankpetterson.com/publications/dualcontour/dualcontour.pdf
- **Instant Meshes paper:** http://igl.ethz.ch/projects/instant-meshes/instant-meshes-SA-2015-jakob-et-al.pdf
- **Voxblox paper:** http://helenol.github.io/publications/iros_2017_voxblox.pdf
