# Plan: Import Cars from carmodels into 2-5-racer

## Goal

Import selected car models from the [carmodels](../carmodels) repository (1,833 GLB models from 6 racing games) into 2-5-racer, rendered in the game's voxel art style with matching physics stats and paint schemes.

## Background

### Source: carmodels repository

- **1,833 cars** in GLB (glTF 2.0 binary) format across 6 games
- **Location**: `carmodels/dealership/public/<game>/<CODE>.glb`
- **Catalog**: `carmodels/dealership/dealership/catalog.json` — name, year, bodyStyle, bhp, kg, topSpeed, agility, accel, speed, weight, liveries, paint RGB
- **Existing tooling**: `carmodels/tools/bake_models.py` already parses GLB files, extracts geometry, decodes PNG textures, and classifies parts (body/wheel/detail)

### Target: 2-5-racer

- **Voxel art style**: Every model is a 3D grid of colored voxels (`Vox` class, `js/10_vox.js`)
- **Rendering**: Voxels are sliced into horizontal layers, shaded, and stacked as sprites (`js/12_stack.js`) — this is the "sprite stacking" technique common in 2.5D games
- **Existing cars**: 6 cars defined in `js/11_cars.js` as spec objects with parameters (L, W, hood, roof, cab0, cab1, rakeF, rakeR, wr, wf, spoiler, power, top, grip, steer, loose, drive, paints)
- **Car dimensions**: L=25-30 voxels (length), W=13-15 voxels (width), ~8-12 voxels tall
- **Paint system**: 5 paint schemes per car, each with body/accent/accent2 colors and a style ('twin', 'center', 'side', 'split', 'band')
- **Physics stats**: power, top, grip, steer, loose (all ~0.8-1.3 range), plus drive type (fwd/rwd/awd)
- **No build step**: Game runs from static files. All conversion must happen offline; output is committed JS data.

---

## Research Findings

### Web Research

#### 1. Triangle-Box Overlap Test (Akenine-Möller SAT)

**Source**: [Akenine-Möller, "Fast 3D Triangle-Box Overlap Testing"](https://fileadmin.cs.lth.se/cs/Personal/Tomas_Akenine-Moller/code/tribox_tam.pdf)

The standard algorithm uses the **Separating Axis Theorem (SAT)** with 13 axis tests. The complete C source is available in [IfcOpenShell/voxelization_toolkit/tribox3.cpp](https://github.com/IfcOpenShell/voxelization_toolkit/blob/master/tribox3.cpp) (public domain).

**Key optimization**: The 9 cross-product tests (edge × box-axis) are executed FIRST because they are the fastest branch. The triangle normal test comes second. Box axis tests are implicit via the triangle AABB.

**Python implementations**:
- [SAT-based triangle-AABB in Python (gist)](https://gist.github.com/zvonicek/fe73ba9903f49d57314cf7e8e0f05dcf)
- [Vectorized NumPy version (gist)](https://gist.github.com/marmakoide/421b7e90083214ce9f334637df0717e7)

#### 2. Dominant Axis Projection

**Source**: [CMU 15-869 Lecture 26](http://graphics.cs.cmu.edu/courses/15869/fall2013content/lectures/26_voxelization/voxelization_slides.pdf)

Project each triangle along its **dominant normal axis** (largest absolute normal component) before rasterizing. Maximizes projected area, minimizes missed voxels.

#### 3. Surface vs Solid Voxelization

**Sources**: [MDPI Sensors review](https://pmc.ncbi.nlm.nih.gov/articles/PMC8707769/), [VoxSurf README](https://github.com/sylefeb/VoxSurf)

- **Surface voxelization**: Only mark voxels the triangle shell intersects. Fast, memory-efficient. **This is what we need** — sprite stacking only shows outer surfaces.
- **Solid voxelization**: Fill interior via flood fill or winding number voting. Not needed.

**VoxSurf interior filling** (for reference): Rasterize in all 3 axis directions, flip a bit on each surface crossing. Odd crossings = boundary. Vote across 3 directions for non-watertight meshes.

#### 4. Precision Parameter for Hole Reduction

**Source**: [karimnaaji/voxelizer](https://github.com/karimnaaji/voxelizer) (659 stars, MIT license)

The `precision` parameter reduces "holes artifact" in voxelization. Recommended value: `precision = voxelsize / 10`. For our 1-unit voxels: `precision ≈ 0.1`.

#### 5. Color Quantization for Voxel Art

**Sources**: [Median Cut (Wikipedia)](https://en.wikipedia.org/wiki/Median_cut), [Voxify3D paper](https://arxiv.org/html/2512.07834v1)

| Algorithm | Speed | Quality | Best For |
|---|---|---|---|
| **Median Cut** | Fast | Good | Quick palette extraction, preserves dominant colors |
| **K-Means** | Slow | Best | High-quality results when compute is available |
| **Octree** | Medium | Good | Balance for large images |

**Recommendation**: Median Cut to extract 16-32 color palette per car. Matches game's existing aesthetic (~8-12 colors per car).

#### 6. GLB Parsing with Python Stdlib

**Source**: [Kaitai Struct GLB format](https://formats.kaitai.io/gltf_binary/python.html)

GLB format: 12-byte header (magic, version, length) + chunks (length, type, data padded to 4-byte boundary). Straightforward with `struct`.

**Key glTF attributes**:
| Attribute | Type | Component | Purpose |
|---|---|---|---|
| `POSITION` | VEC3 | 5126 (float) | Vertex positions |
| `NORMAL` | VEC3 | 5126 (float) | Vertex normals (dominant axis) |
| `TEXCOORD_0` | VEC2 | 5126 (float) | UV coordinates |
| `COLOR_0` | VEC3/VEC4 | 5126 or 5121 | Vertex colors (× baseColorFactor) |
| `indices` | SCALAR | 5123 or 5125 | Triangle indices |

**Color formula**: `finalColor = baseColorFactor × baseColorTexture(uv) × COLOR_0` (linear → sRGB)

#### 7. Sprite Stacking Validation

**Sources**: [SpriteCook](https://www.spritecook.ai/blog/sprite-stacking-pixel-art), [Creative Bloq](https://www.creativebloq.com/3d/video-game-design/this-technique-for-making-2d-pixel-art-look-3d-is-blowing-peoples-minds)

The game's rendering approach (slice voxel model horizontally, stack with 1px offset, rotate each slice) is the well-established **sprite stacking** technique. Tools like MagicaVoxel export slice sheets natively.

### GH CLI Research: Awesome Lists & Linked Repos

#### Awesome Lists Discovered

**meshula/awesome-voxel** (207 stars) — https://github.com/meshula/awesome-voxel
Curated voxel coding resources. Key sections: Voxelizers, File I/O, Tools, Rendering.

**luisdnsantos/awesome-computer-graphics** (1056 stars) — https://github.com/luisdnsantos/awesome-computer-graphics
Computer graphics learning resources.

#### Key Repos from Awesome Lists

##### A. SAT/Triangle-Box Overlap Implementations

| Repo | Stars | Language | Relevance |
|---|---|---|---|
| [IfcOpenShell/voxelization_toolkit](https://github.com/IfcOpenShell/voxelization_toolkit) | 96 | C++ | Complete `tribox3.cpp` — Akenine-Möller SAT source (public domain) |
| [karimnaaji/voxelizer](https://github.com/karimnaaji/voxelizer) | 659 | C | Header-only voxelizer, MIT. References tribox2.txt. Has `precision` param for hole reduction |

**karimnaaji/voxelizer API**:
```c
vx_mesh_t* vx_voxelize(mesh, voxelsizex, voxelsizey, voxelsizez, precision);
// precision = voxelsize / 10 reduces "holes artifact"
// Outputs: cube mesh, point cloud, or RGBA8 3D texture
```

##### B. Surface Voxelizers

| Repo | Stars | Language | Key Finding |
|---|---|---|---|
| [sylefeb/VoxSurf](https://github.com/sylefeb/VoxSurf) | 181 | C++ | 3× 2D axis-aligned grid rasterization with integer arithmetic. Optional interior fill via winding number voting. 1024³ in ~1.5s. "Zero optimization" — easily hackable |
| [eisenwave/obj2voxel](https://github.com/eisenwave/obj2voxel) | 152 | C++17 | OBJ/STL→voxels with texture support. "No raytracing or slicing or OpenGL shenanigans. Fast and robust using just 3D intersections" |
| [Forceflow/cuda_voxelizer](https://github.com/Forceflow/cuda_voxelizer) | 655 | CUDA/C++ | Implements Schwarz & Seidel 2010 GPU voxelization paper. CPU fallback. Outputs .vox, .binvox, .obj, Morton grid. 64³ in 0.2ms GPU / 39.8ms CPU |

##### C. File Format Libraries

| Repo | Stars | Language | Relevance |
|---|---|---|---|
| [Eisenwave/voxel-io](https://github.com/Eisenwave/voxel-io) | — | C++17 | Zero-dependency voxel format reader/writer. Only lodepng + miniz-cpp single-header deps |
| [gromgull/py-vox-io](https://github.com/gromgull/py-vox-io) | 103 | Python | MagicaVoxel .vox parser/writer. "Old and outdated" → points to MidVoxIO |
| [midstreeeam/MidVoxIO](https://github.com/midstreeeam/MidVoxIO) | — | Python | Modern .vox IO (PyPI: `midvoxio`). `vox_to_arr()` → numpy (x,y,z,color). Also reads cameras/materials |
| [dimatura/binvox-rw-py](https://github.com/dimatura/binvox-rw-py) | 245 | Python | .binvox format (RLE). Reads as dense 3D numpy array or sparse coords |

##### D. Mesh → Voxel with Texture Support

**[Zarbuz/FileToVox](https://github.com/Zarbuz/FileToVox)** — includes **MeshToVox** sub-project:
- Loads OBJ, FBX, **GLTF**, STL files
- Supports textures and materials
- Exports directly to .vox
- Wiki: https://github.com/Zarbuz/FileToVox/wiki/7.-MeshToVox

**This proves GLTF→voxel with textures is feasible with existing tools.** Could potentially use MeshToVox directly instead of building our own converter.

##### E. Voxel Tools & Engines

**[vengi-voxel/vengi](https://github.com/vengi-voxel/vengi)** — MIT licensed
- Free open-source voxel art tools: editor (`voxedit`), format converter (`voxconvert`), palette converter (`palconvert`)
- Online builds: https://vengi-voxel.github.io/vengi/html5/voxconvert/
- Could be part of the pipeline for format conversion

**[MagicaVoxel](https://ephtracy.github.io)** — Industry-standard voxel editor
- .vox format spec: https://github.com/ephtracy/voxel-model/blob/master/MagicaVoxel-file-format-vox.txt
- Could be used for manual cleanup of auto-voxelized models (QA step)

#### GLB/glTF Python Ecosystem

| Repo | Stars | Relevance |
|---|---|---|
| [KhronosGroup/glTF-Blender-IO](https://github.com/KhronosGroup/glTF-Blender-IO) | 1718 | Official Blender glTF importer/exporter — reference for parsing patterns |
| [mmatl/pyrender](https://github.com/mmatl/pyrender) | 1476 | OpenGL renderer for glTF — useful for previewing before voxelization |
| [KhronosGroup/glTF-Tutorials](https://github.com/KhronosGroup/glTF-Tutorials) | 1257 | Official glTF tutorials |

### Existing Tools That Could Replace Custom Development

| Tool | What It Does | Could Replace? |
|---|---|---|
| **MeshToVox** (FileToVox) | GLTF→.vox with textures | Steps 1-5 (GLB parse, rasterize, texture sample) |
| **vengi voxconvert** | Convert between voxel formats | Format conversion utility |
| **MidVoxIO** | Python .vox read/write | Intermediate format I/O |
| **MagicaVoxel** | Manual voxel editing | QA/cleanup step for auto-voxelized models |

**Decision point**: Build custom Python converter (full control, stdlib-only, matches repo conventions) vs. use existing tools (faster initial results, external dependencies, less control over output format).

---

## Approach

### Phase 1: GLB → Voxel Converter (Python tool)

Create `tools/glb_to_voxel.py` in the 2-5-racer repo:

1. **Parse GLB** — stdlib-only parser using `struct` (header + JSON chunk + BIN chunk)
2. **Extract geometry** — read POSITION, NORMAL, TEXCOORD_0, COLOR_0, indices from all primitives
3. **Apply node transforms** — compose scene graph (matrix or TRS per node)
4. **Classify parts** — body vs wheels vs details via node `extras.sourceNames` (WHEEL_, HUB_, HELMET)
5. **Transform coordinates** — glTF Y-up → game X-forward/Y-across/Z-up
6. **Scale to voxel grid** — normalize bounding box to target dimensions (e.g., 26×13×12)
7. **Rasterize triangles** — Port Akenine-Möller SAT from `tribox3.cpp` with dominant-axis projection and `precision=0.1`
8. **Sample colors** — texture at UV centroid × baseColorFactor × COLOR_0, then Median Cut quantization to 16-32 colors
9. **Output JS data** — compact RLE-encoded voxel data as a JavaScript file

### Phase 2: Voxel Data Format

**Recommended: RLE-encoded raw voxel data**

```javascript
// Generated file: js/cars_imported.js
IMPORTED_CARS['focus_wrc'] = {
  sx: 26, sy: 13, sz: 12,
  // RLE: [flag, colorIdx, runLength] triplets, row-major (x fastest, then y, then z)
  data: [1, 0, 45, 1, 1, 12, 0, 0, 200, ...],
  // Color palette for paint remapping
  palette: [0xf0ede4, 0xe2452b, 0x27364f, 0x16161b, ...],
};
```

**Why RLE over base64**: Human-readable in diffs, compresses well for sparse surface-only data, allows easy color remapping for paint schemes. Similar to .binvox format (confirmed via dimatura/binvox-rw-py).

### Phase 3: Paint System Integration

1. **Extract dominant colors** during conversion using Median Cut on sampled texture colors
2. **Classify palette entries** — body paint (most saturated large-area color), accents (secondary saturated), windows (dark blue), tires (near-black), lights (emissive yellow/red), chrome (light gray)
3. **Generate 5 paint variants** by hue-shifting only the body color entries, preserving accents/windows/tires/lights
4. **Store as palette remap tables**:

```javascript
IMPORTED_CARS['focus_wrc'].paints = [
  { name: 'Factory',    remap: { 0: 0, 1: 1, 2: 2, 3: 3, ... } },  // identity
  { name: 'Rally Red',  remap: { 0: 5, 1: 1, 2: 2, 3: 3, ... } },  // body color index 0→5
  { name: 'Midnight',   remap: { 0: 8, 1: 1, 2: 2, 3: 3, ... } },
  // ... 5 total
];
IMPORTED_CARS['focus_wrc'].palette = [
  0x2456c9, // 0: original body blue
  0xf4d23c, // 1: accent yellow
  0x27364f, // 2: window
  0x16161b, // 3: tire
  // ... variant body colors appended:
  0xd9483b, // 5: rally red
  0x1d1d24, // 8: midnight
];
```

### Phase 4: Physics Stats Mapping

| Catalog field | Game stat | Mapping function |
|---|---|---|
| `bhp` / `kg` | `power` | `0.8 + 0.5 * normalize(bhp/kg, min=0.03, max=0.35)` |
| `topSpeed` | `top` | `0.8 + 0.5 * normalize(topSpeed, min=100, max=350)` |
| `agility` | `steer` | `0.9 + 0.25 * agility` (already 0-1) |
| `speed` | `grip` | `1.15 - 0.3 * speed` (faster cars = less grip, more power) |
| `weight` | `loose` | `1.2 - 0.4 * weight` (heavier = worse on loose) |
| `bodyStyle` | `drive` | hatch/wagon→fwd, coupe/sedan→rwd, suv/truck/awd→awd |
| `group` | `price` | CLASSIC→3k, SPORT→8k, SUPER→15k, HYPER→26k |

### Phase 5: Car Spec Integration

```javascript
// In js/11_cars.js:
const IMPORTED_CAR_SPECS = [
  { id: 'focus_wrc', name: 'Focus WRC', tag: 'World Rally Championship winner.',
    price: 18000, source: 'ford-racing-2', code: 'FOCUS_WRC',
    power: 1.02, top: 0.98, grip: 1.05, steer: 1.08, loose: 1.10, drive: 'awd',
    voxelData: 'focus_wrc', paints: [ /* 5 generated schemes */ ] },
];
CARS.push(...IMPORTED_CAR_SPECS);
CARS.forEach(c => CAR_BY_ID[c.id] = c);
```

Modify `carModel()`:

```javascript
function carModel(id, paintIdx) {
  const key = id + ':' + paintIdx;
  if (!_carModelCache[key]) {
    const sp = CAR_BY_ID[id];
    let m;
    if (sp.voxelData && IMPORTED_CARS[sp.voxelData]) {
      m = buildImportedCarVox(IMPORTED_CARS[sp.voxelData], paintIdx % sp.paints.length);
    } else {
      m = buildCarVox(sp, sp.paints[paintIdx % sp.paints.length]).toModel({ noGround: true });
    }
    m.name = key;
    _carModelCache[key] = m;
  }
  return _carModelCache[key];
}

function buildImportedCarVox(data, paintIdx) {
  const v = new Vox(data.sx, data.sy, data.sz);
  const paint = data.paints[paintIdx];
  const palette = data.palette;
  let idx = 0;
  for (let i = 0; i < data.data.length; i += 3) {
    const flag = data.data[i], colorIdx = data.data[i + 1], count = data.data[i + 2];
    if (flag === 0) { idx += count; continue; }
    const mappedIdx = paint.remap[colorIdx] ?? colorIdx;
    const color = palette[mappedIdx];
    for (let j = 0; j < count; j++) {
      const x = idx % data.sx;
      const y = Math.floor(idx / data.sx) % data.sy;
      const z = Math.floor(idx / (data.sx * data.sy));
      v.set(x, y, z, color, flag);
      idx++;
    }
  }
  return v.toModel({ noGround: true });
}
```

### Phase 6: Build Import Tool

Create `tools/import_cars.py`:

1. Read manifest `tools/import-manifest.json`:
```json
{
  "cars": [
    {"game": "ford-racing-2", "code": "FOCUS_WRC", "id": "focus_wrc", "name": "Focus WRC", "L": 28, "W": 14},
    {"game": "gran-turismo", "code": "_a-a7r", "id": "alpha_a7r", "name": "Alpha A7R", "L": 26, "W": 13}
  ]
}
```
2. For each car: run GLB→voxel conversion, generate paints, map stats
3. Output `js/cars_imported.js` and print spec entries to paste into `js/11_cars.js`
4. Validate by opening `#gallery:car` in browser

---

## Alternative Approach: Use Existing Tools

Instead of building a custom Python converter, we could pipeline existing tools:

```
GLB (carmodels) → MeshToVox → .vox → MidVoxIO → Python script → js/cars_imported.js
                      ↓
              MagicaVoxel (manual QA/cleanup)
```

**Pros**:
- MeshToVox already handles GLTF + textures + materials
- MagicaVoxel provides visual QA and manual cleanup
- MidVoxIO handles .vox parsing in Python
- Faster initial results

**Cons**:
- External dependencies (MeshToVox is C#, MidVoxIO needs numpy)
- Less control over output format and optimization
- .vox format has 256-color palette limit (may need adjustment)
- Doesn't match repo's stdlib-only Python convention

**Recommendation**: Start with custom Python converter for full control and zero dependencies. Keep existing tools as fallback/validation path.

---

## Implementation Steps

### Step 1: GLB Parser & Geometry Extractor
- [ ] Create `tools/glb_to_voxel.py` with stdlib-only GLB parsing (header, JSON chunk, BIN chunk)
- [ ] Implement accessor reading for POSITION, NORMAL, TEXCOORD_0, COLOR_0, indices
- [ ] Implement node transform composition (matrix + TRS quaternion)
- [ ] Implement scene graph traversal with transform accumulation
- [ ] Handle bufferView byteStride for interleaved data
- [ ] Test with FOCUS_WRC.glb — verify vertex counts match models.json records

### Step 2: Coordinate Transform & Scaling
- [ ] Convert glTF Y-up right-handed to game X-forward/Y-across/Z-up: `(x,y,z)_gltf → (z, x, -y)_game`
- [ ] Compute bounding box of all world-space vertices
- [ ] Calculate non-uniform scale to fit target voxel dimensions (preserve aspect ratio, letterbox)
- [ ] Center model in voxel grid
- [ ] Verify nose points +X in game space (rotate 180° around Z if needed)

### Step 3: Triangle → Voxel Rasterization (Akenine-Möller SAT)
- [ ] Port `triBoxOverlap()` from `tribox3.cpp` to Python (public domain, direct translation)
- [ ] Implement dominant-axis projection: find `argmax(|n.x|, |n.y|, |n.z|)` per triangle
n- [ ] For each triangle: compute AABB in voxel space, iterate only voxels in that box
- [ ] Apply `precision=0.1` (voxelsize/10) to reduce holes artifact
- [ ] Mark intersected voxels as solid (flag=1)
- [ ] **Surface-only**: do NOT flood-fill interior (saves memory, matches sprite-stack rendering)
- [ ] Handle thin geometry: if a triangle is thinner than 1 voxel, expand its AABB by 1 cell
- [ ] Test with cube, sphere, then full car model

### Step 4: Texture Color Sampling & Quantization
- [ ] Decode embedded PNG textures from GLB BIN chunk (reuse `model_png.py` patterns)
- [ ] For each voxel, find contributing triangle, sample texture at UV centroid
- [ ] Compute final color: `baseColorFactor × texture(uv) × COLOR_0` (linear → sRGB)
- [ ] Collect all sampled colors, apply **Median Cut** to reduce to 16-32 color palette
- [ ] Map each voxel to nearest palette entry
- [ ] Classify palette entries: body (most saturated), accent (2nd saturated), window (dark blue), tire (near-black), light (bright yellow/red), chrome (light gray)

### Step 5: Part Classification & Cleanup
- [ ] Tag wheel voxels using node names (WHEEL_, HUB_) or spatial position (low Z, at wheel X positions)
- [ ] Tag light voxels: emissive materials or bright saturated colors at front/rear
- [ ] Tag window voxels: dark blue colors in upper Z range
- [ ] Set voxel flags: lights→flag=2 (emissive), windows→flag=3 (flat), body→flag=1 (solid)
- [ ] Remove helmet/driver nodes (HELMET in sourceNames)
- [ ] Remove interior geometry below body line (not visible in sprite stack)

### Step 6: Paint Scheme Generation
- [ ] Identify body color palette indices (most saturated, largest area)
- [ ] Generate 5 variants by hue-shifting body colors: original, +120°, +240°, desaturated, darkened
- [ ] Create remap tables: `{ originalBodyIdx: variantBodyIdx, ... }` for each paint
- [ ] Append variant colors to extended palette
- [ ] Name paints to match game aesthetic (e.g., 'Factory', 'Rally', 'Midnight', 'Sunset', 'Mint')

### Step 7: Physics Stats Mapping
- [ ] Read `catalog.json` for car metadata (bhp, kg, topSpeed, agility, speed, weight, bodyStyle, group)
- [ ] Implement normalization functions (see Phase 4 table)
- [ ] Map bodyStyle → drivetrain (hatch→fwd, coupe→rwd, suv→awd)
- [ ] Map group → price tier
- [ ] Generate character tag from bodyStyle + stats

### Step 8: JS Data Generation
- [ ] Design RLE encoding: `[flag, colorIdx, runLength]` triplets, row-major order
- [ ] Generate `js/cars_imported.js` with voxel data, palette, paint remaps
- [ ] Generate car spec entries as JS object literals
- [ ] Implement `buildImportedCarVox()` in `js/11_cars.js`
- [ ] Update `carModel()` to check `IMPORTED_CARS` first

### Step 9: Integration & Testing
- [ ] Add imported car specs to `CARS` array in `js/11_cars.js`
- [ ] Test in gallery: `#gallery:car` — verify all paints render at both angles
- [ ] Test in garage UI — buy, select, repaint
- [ ] Test physics on each surface (tarmac, gravel, snow, ice)
- [ ] Test ghost car rendering (translucent, no outline)
- [ ] Verify save/load preserves ownership and paint selection
- [ ] Compare side-by-side with existing cars for visual consistency

### Step 10: Polish
- [ ] Tune voxel resolution per body style (sports cars: 30×14×10, trucks: 28×16×14)
- [ ] Optimize RLE: sort by z-layer for better run lengths
- [ ] Add imported cars to career mode progression (assign to rallies)
- [ ] Update README.md car table
- [ ] Update gallery filter to include imported cars
- [ ] Write `tools/import-manifest.json` with curated car selection

---

## File Changes Summary

### New files:
- `tools/glb_to_voxel.py` — GLB→voxel converter (stdlib only)
- `tools/import_cars.py` — batch import tool reading manifest
- `tools/import-manifest.json` — curated list of cars to import
- `js/cars_imported.js` — generated voxel data + paint remaps (not hand-edited)
- `docs/plan-import-cars-from-carmodels.md` — this plan

### Modified files:
- `js/11_cars.js` — add `buildImportedCarVox()`, update `carModel()`, append imported car specs
- `README.md` — update car table with imported cars

### Dependencies:
- **Python 3 stdlib only**: `struct`, `json`, `math`, `pathlib`, `zlib` (for PNG decode)
- **PNG decoding**: Minimal decoder for RGB/RGBA 8-bit PNGs (reuse patterns from `carmodels/tools/model_png.py`)
- **No new JS dependencies**: Game remains zero-dependency

---

## Algorithm Reference

### Akenine-Möller Triangle-Box Overlap (SAT, 13 axes)

Source: [tribox3.cpp](https://github.com/IfcOpenShell/voxelization_toolkit/blob/master/tribox3.cpp) (public domain)

```
For triangle (v0, v1, v2) and box (center c, half-size h):

1. Translate: v0 -= c, v1 -= c, v2 -= c  (move box to origin)

2. Compute edges: e0 = v1-v0, e1 = v2-v1, e2 = v0-v2

3. Test 9 cross-product axes FIRST (fastest branch):
   For each edge e and each box axis (X,Y,Z):
     axis = e × box_axis
     project triangle and box onto axis
     if separated → no overlap

4. Test triangle normal axis:
   planeBoxOverlap(normal, vert, maxbox)

5. Box axis tests (X,Y,Z) are implicit via triangle AABB

If all tests pass → overlap.
```

**Key macros from tribox3.cpp**:
- `AXISTEST_X01(a,b,fa,fb)` — edge 0 × X axis
- `AXISTEST_X2(a,b,fa,fb)` — edge 2 × X axis
- `AXISTEST_Y02(a,b,fa,fb)` — edge 0 × Y axis
- `AXISTEST_Y1(a,b,fa,fb)` — edge 1 × Y axis
- `AXISTEST_Z12(a,b,fa,fb)` — edge 1 × Z axis
- `AXISTEST_Z0(a,b,fa,fb)` — edge 0 × Z axis

### Median Cut Color Quantization

```
1. Collect all sampled RGB colors from voxels
2. Put all colors in one bucket
3. While bucket count < target palette size (16-32):
   a. Find bucket with largest color range (max-min per channel)
   b. Sort bucket by longest axis (R, G, or B)
   c. Split at median into two buckets
4. Each bucket's average color = one palette entry
5. Map each original color to nearest palette entry (Euclidean RGB)
```

### Dominant Axis Projection

```
Given triangle normal n = (nx, ny, nz):
  ax = |nx|, ay = |ny|, az = |nz|
  if ax >= ay && ax >= az:  project onto YZ plane (drop X)
  if ay >= ax && ay >= az:  project onto XZ plane (drop Y)
  else:                      project onto XY plane (drop Z)
```

### Precision Parameter (Hole Reduction)

From karimnaaji/voxelizer: `precision = voxelsize / 10`

For our 1-unit voxels: `precision = 0.1`

This expands the triangle slightly during intersection testing to catch edge cases where a triangle passes very close to a voxel corner but doesn't quite intersect.

---

## Risks & Mitigations

| Risk | Mitigation |
|---|---|
| Voxel resolution too low for recognizable cars | Start with larger cars (trucks, SUVs at 28×16), tune per body style; use dominant-axis projection + precision=0.1 to minimize gaps |
| Texture sampling produces noisy colors | Median Cut quantization to 16-32 colors; classify and clean palette entries |
| SAT test too slow in pure Python | Bounding-box culling per triangle; batch process; only test voxels in triangle's AABB; port optimized tribox3.cpp order (9 cross-tests first) |
| File size too large for many cars | RLE compression (surface-only = sparse data, similar to .binvox); limit to ~12-20 cars initially |
| Physics stats feel wrong | Playtest each car; tune normalization ranges iteratively |
| Coordinate system bugs | Visual verification in `#gallery:car` at multiple angles; compare with known-good existing cars |
| Thin geometry creates holes | Expand triangle AABB by 1 voxel cell; minimum 1-voxel thickness enforcement; precision=0.1 |
| Performance impact at runtime | Cars cached after first build; same `drawStackLive` path as existing cars |
| .vox 256-color palette limit (if using existing tools) | Our custom RLE format has no palette limit; use extended palette for paint variants |

---

## Success Criteria

1. At least 6 imported cars are drivable in the game
2. Cars are visually recognizable as their real-world counterparts
3. Cars match the game's voxel art style (outlines, shading, proportions)
4. Physics stats produce distinct, balanced handling characteristics
5. Paint schemes work in the garage UI with 5 variants each
6. Gallery view (`#gallery:car`) displays imported cars correctly at both angles
7. No performance regression in frame rate
8. Save/load preserves imported car ownership and paint selection
9. Conversion tool runs with Python stdlib only (no pip install)
10. SAT implementation matches reference behavior from tribox3.cpp
