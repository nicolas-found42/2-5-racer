# Feedback Loop Research: Voxel Car Import Pipeline

**Date:** 2026-12-18
**Pipeline:** `tools/glb_to_voxel.py` (GLB/fr3d → voxel grid) → `js/cars_imported.js` → sprite-stack renderer (`js/12_stack.js`)
**Current issues:** missing wheels, noisy/pixelated surfaces, white patches, holes
**Existing assets:** `tools/feedback_loop.py` (metrics), `tools/render_voxel_preview.py` (PNG previews), `tools/import_cars.py` (batch, 71 cars in `tools/import-manifest.json`)

---

## 1. Current-State Diagnosis (grounded in the actual code)

Before prescribing fixes, here is what the converter already does and where each symptom originates.

| What `glb_to_voxel.py` already does | Where | Gap that causes symptoms |
|---|---|---|
| SAT triangle-box overlap (`tri_box_overlap`, Akenine-Möller) | line 257 | Correct/conservative — not the hole source |
| `precision=0.1` AABB expansion | line 985, 686 | Present, but see correction in §7 |
| Picks color triangle by **max outward dot product** | `sample_colors`, ~line 731 | **Heuristic, not area-based** → white patches & noise (§4) |
| Samples texture at 4 points (3 verts + centroid), averages | ~line 791 | Vertex UVs can land on atlas highlights/background → **white patches** |
| Median Cut → **48 colors** | line 821 | OK, but no spatial smoothing → **noise** |
| `fill_interior` fills **vertical (z) columns only** between min/max solid z | line 833 | Does **not** fill horizontal (x/y) gaps or enclosed cavities → **holes** in sprite slices |
| Wheel classification via `WHEEL_`/`HUB_` node names | line 555 | Wheels dropped if thin/scaled out of grid or overwritten → **missing wheels** |
| No triangle subdivision | — | Large triangles can under-cover curved/thin regions (obj2voxel subdivides, §8) |

**Root-cause summary**
- **White patches** → per-voxel triangle chosen by "outward dot" can select a small highlight/decal/interior triangle over the large body triangle; 4-point UV averaging can pull in white atlas background or specular highlights.
- **Noisy/pixelated surfaces** → adjacent voxels sample unrelated texels (no spatial coherence) and there is no post-quantization smoothing pass.
- **Holes** → `fill_interior` only closes vertical columns; horizontal gaps and enclosed cavities survive into the z-slices that the sprite-stacker renders.
- **Missing wheels** → thin tire geometry + heuristic color/triangle selection + no wheel-region preservation pass.

---

## 2. Research Area Findings

### 2.1 Visual regression testing for game assets
Game studios automate visual QA by **capturing screenshots of defined, repeatable states and diffing them against approved baselines inside CI**. Key practices:
- **Determinism first:** freeze time, pause animations, seed RNG, and ensure all assets are loaded before capture, otherwise diffs are noise. ([TestDriver guide](https://testdriver.ai/articles/visual-regression-testing-for-game-studio-teams-complete-guide/), [Bugnet](https://bugnet.io/blog/setting-up-automated-regression-tests-for-game-builds))
- **Tolerance-based comparison,** not pixel-perfect: perceptual metrics (SSIM, perceptual hash) or thresholded pixel diffs absorb cross-GPU/platform jitter. ([PxShot](https://pxshot.dev/blog/visual-regression-testing-screenshot-comparison/))
- **Tiered testing:** fast smoke checks first, full visual regression after; automated flags still get **human review**, and reference images are updated in the same PR when a change is intentional.
- **Engines/tools:** Unreal's `FAutomationTestScreenshotCompare`; third-party PixelEagle, PxShot, Allscreenshots.

**Takeaway for this pipeline:** we already render deterministic PNGs (`render_voxel_preview.py`, `feedback_loop.py` → `/tmp/voxel_preview`, `/tmp/voxel_feedback`). The missing piece is a **golden-baseline diff**: commit known-good preview PNGs and fail the import when a car's render drifts beyond a threshold.

### 2.2 Voxelization quality metrics (measurable)
The literature converges on three families: **topological consistency** (holes, connected components, genus), **geometric accuracy** (surface distance error), and **attribute/color coherence**. ([MDPI Sensors voxelisation review](https://pmc.ncbi.nlm.nih.gov/articles/PMC8707769/), [Mesh quality survey, Computer Graphics Forum 2023](https://onlinelibrary.wiley.com/doi/10.1111/cgf.14779))
- **Connectivity:** 6- vs 26-connectivity changes how holes/surfaces are represented; a "26-hole" is a tunnel only visible under 26-connectivity. Good voxelization preserves the source mesh's component/hole count.
- **Hole detection** is done via topological analysis (count empty voxels fully enclosed by solid).
- **Color coherence** = consistency of color across a surface; for us, low variance between neighboring surface voxels.

**Takeaway:** the metrics already sketched in `feedback_loop.py` (holes, wheel presence, body %, noise, white patches) map directly onto these families. §3 formalizes them and adds the missing ones (connected components, per-slice fragmentation, palette utilization, SSIM).

### 2.3 Screenshot comparison tools — how they work
All are **pixel-level diffs in a perceptual color space** with a tunable threshold. Primary source: [mapbox/pixelmatch README](https://github.com/mapbox/pixelmatch).

| Tool | Engine | Threshold meaning | Notes |
|---|---|---|---|
| **pixelmatch** | YIQ perceptual delta | `threshold` 0–1, **default 0.1**; per-pixel, not % of image | `includeAA` (ignore anti-aliased px), `diffMask`, `alpha`. Returns mismatch **count** — compare against `width*height` for a % |
| **Resemble.js** | similar perceptual | color/brightness thresholds | More tunable; can ignore regions |
| **BackstopJS** | wraps pixelmatch | `misMatchThreshold` (% of pixels) | Per-test config; CLI + config-file driven |
| **Percy** | cloud, perceptual/AI | service-side | Adds layers to suppress rendering-jitter false positives |

**pixelmatch API (from README):**
```js
const numDiffPixels = pixelmatch(img1, img2, diff, width, height, { threshold: 0.1 });
// threshold: 0..1 perceptual color difference; smaller = more sensitive; default 0.1
```
**Takeaway:** for a zero-dependency repo, **pixelmatch is the right tool** — it's a single small JS file, runs in Node against the PNGs we already produce, and the `threshold` + mismatch-count model fits a CI gate. BackstopJS/Percy are heavier than this repo's conventions warrant.

### 2.4 Render-compare-iterate loops for procedural generation
The standard agentic loop is **Generate → Render → Evaluate → Iterate**, where Evaluate is an automated score (metrics and/or a vision-language "critic" model) and the loop repeats until a quality threshold or max iterations. ([3DCodeBench](https://arxiv.org/html/2606.01057v1), [Vision-Guided Iterative Refinement](https://arxiv.org/html/2604.05839), [PCG Benchmark](https://arxiv.org/pdf/2503.21474), [dream-loop gated critic](https://alphasignal.ai/repo/dream-loop-gives-coding-agents-a-gated-critic-loop-for-aaa-3d-visuals))
- A **critic** (often a VLM) compares renders to references and emits structured feedback that steers the next iteration.
- Failure modes are **logged** to tune the generator/prompts over time.

**Takeaway:** our loop is the same shape but with **deterministic programmatic metrics instead of a VLM critic** — cheaper, reproducible, and matches the repo's zero-dependency ethos. A VLM critic can be an optional later tier for "does this look like the real car."

### 2.5 MagicaVoxel / Qubicle validation approaches
- **Qubicle** exports with a **"Manifold" vs "Non-Manifold"** meshing option; non-manifold reduces poly count but yields non-watertight meshes. Choose Manifold when watertightness matters. ([Qubicle docs discussion](https://steamcommunity.com/app/454550/discussions/0/357286119105283505/))
- **Blender MagicaVoxel importer** offers a **"Greedy (Watertight)"** mode that removes T-junctions and closes the mesh. ([Blender extension](https://extensions.blender.org/add-ons/blender-magicavoxel/))
- Ecosystem cleanup/validation tools: **V-Optimizer**, **Vox Cleaner**, and generic **watertight/manifold mesh checkers**. ([V-Optimizer](https://vailor1.itch.io/v-optimizer), [Vox Cleaner](https://www.thestrokeforge.xyz/vox-cleaner))

**Takeaway:** the transferable idea is **watertight/manifold validation as a QA gate**. We can't run MagicaVoxel in CI, but we *can* compute the voxel equivalent (enclosed-cavity count, component count, boundary-edge ratio) programmatically — see §3. MagicaVoxel remains useful as a **manual cleanup step** for worst offenders.

### 2.6 Awesome lists & voxelizer repos (gh cli)
`gh search repos "awesome voxel" --limit 5` → top hit **meshula/awesome-voxel** (curated voxel resources). Its Voxelizers section (fetched via `gh api`) lists: **obj2voxel**, **VoxSurf**, **SdfGen**, **karimnaaji/voxelizer**, **FileToVox**, **VoxelPanda**, plus MagicaVoxel tooling. This confirms the plan doc's shortlist and adds **SdfGen** (signed-distance-field voxelization — inherently gap-free) as a candidate.

### 2.7 Voxelization artifact reduction / gap filling (academic)
- **Schwarz & Seidel 2010, "Fast Parallel Surface and Solid Voxelization on GPUs"** — conservative surface voxelization that marks *all* voxels overlapped by triangles; can produce a **6-separating (gap-free, connected)** surface. This is the canonical fix for holes. ([ACM TOG](https://dl.acm.org/doi/10.1145/1866158.1866201), [paper PDF](https://pure.mpg.de/rest/items/item_3567670_1/component/file_3591686/content))
- **Delgado Díez et al. 2024** — surface voxelization with **equidistant scanlines + dedicated gap detection** that considers neighboring voxels the scanline misses, explicitly to reduce hole artifacts. ([Computer Graphics Forum](https://onlinelibrary.wiley.com/doi/full/10.1111/cgf.15195))
- **Conservative rasterization** (Zhang et al. 2007; Hasselgren et al.) — capture every voxel a polygon touches, not just center-covered ones, to avoid gaps. ([PDF](https://wo1fsea.github.io/files/About_NavMesh/P1_Conservative_voxelization.pdf))

**Takeaway:** we already do conservative SAT overlap; the gap that remains is **post-process cavity/gap filling** and (optionally) guaranteeing a 6-separating surface. A flood-fill-from-outside cavity fill is the cheap, robust win.

### 2.8 karimnaaji/voxelizer, Forceflow/cuda_voxelizer, obj2voxel — quality techniques
- **karimnaaji/voxelizer** (header-only C, MIT): exposes a **`precision` factor explicitly commented "to reduce 'holes' artifact."** ⚠️ **Correction to the plan doc:** the README example uses `precision = 0.01` with `voxelsize = 0.025` — i.e. precision *smaller* than the voxel size (~0.4×), **not** "voxelsize/10". Our `precision=0.1` on 1-unit voxels (0.1×) is in a reasonable range but the "voxelsize/10" rule in `docs/plan-import-cars-from-carmodels.md` is not what the source says. ([README via gh api](https://github.com/karimnaaji/voxelizer))
- **Forceflow/cuda_voxelizer**: implements **Schwarz & Seidel 2010**; **surface voxelization by default**, optional **`-solid`** (needs watertight input); outputs `.vox/.binvox/.obj/morton`; CPU fallback. Confirms surface-vs-solid choice and the Schwarz & Seidel lineage. ([README via gh api](https://github.com/Forceflow/cuda_voxelizer))
- **obj2voxel** (Eisenwave): the most directly actionable. Two techniques we lack:
  1. **Triangle subdivision** — "Triangles are subdivided into smaller triangles if their bounding boxes are large" before per-voxel cutting. Helps large/thin triangles cover curved regions without gaps.
  2. **Area-weighted color selection** — when multiple triangles occupy one voxel, weights = *area of the triangle section inside the voxel*; **`max` mode picks the largest-area triangle** (avoids blend artifacts like "a magenta edge between a red and blue triangle"), **`blend` mode averages**. ([README via gh api](https://github.com/Eisenwave/obj2voxel))

**Takeaway:** replacing our "max outward dot product" triangle pick with obj2voxel's **area-weighted `max`** is the single highest-leverage fix for **white patches and noise** — it deterministically prefers the dominant (largest) surface over small highlight/decal/interior triangles.

---

## 3. Metrics That Can Be Computed Programmatically

All operate on the decoded voxel grid (`flags`, `colors`, `palette`) exactly as `feedback_loop.py` already does. **Bold = already implemented; plan to keep/tune. Others are net-new.**

| Metric | What it detects | How to compute | Target |
|---|---|---|---|
| **Hole count** | interior cavities / see-through | empty voxel with ≥5 of 6 face-neighbors solid | ~0 after fill |
| **Enclosed-cavity count** (net-new) | sealed air pockets `fill_interior` misses | flood-fill empty space from grid border (6-conn); any empty voxel not reached = cavity | 0 |
| **Connected components** (net-new) | fragmented model / floating bits | 6-connectivity labeling over solid voxels | 1 (body) or known small N |
| **Per-z-slice fragmentation** (net-new) | holes that show in sprite-stack slices | for each z, 2D 4-connectivity component count of solid px | low, stable across z |
| **Wheel presence** | missing wheels | solid-voxel count in 4 wheel regions (bottom ~35% z, front/rear × left/right) | each region > threshold |
| **Color noise** | pixelated/noisy surfaces | mean RGB distance between adjacent solid voxels | lower is better; set per-car baseline |
| **Color coherence / mode-filter residual** (net-new) | isolated off-color voxels | # voxels whose color differs from the majority of their 6 neighbors | near 0 after smoothing |
| **White-patch count** | white patches | solid voxels with r,g,b all > 200 (and not classified light/chrome) | ~0 |
| **Body-color dominance** | wrong part colored as body | % solid voxels whose color ∈ body set | within expected band |
| **Palette utilization** (net-new) | banding / wasted palette | # of 48 median-cut entries actually used | high (else lower target size) |
| **SSIM / pixelmatch diff vs golden** (net-new) | visual regression | render preview PNG, diff vs committed baseline (pixelmatch threshold 0.1, or SSIM) | < allowed mismatch % |

**Implementation note:** cavity fill + component labeling + per-slice fragmentation are all simple BFS/union-find over the grid — stdlib-only, consistent with repo conventions.

---

## 4. Tool Recommendations & Setup

1. **pixelmatch (recommended) — golden-image visual regression.**
   - Zero-dep, single file, runs in Node against existing preview PNGs.
   - Setup: `npm i pixelmatch pngjs` (or vendor the single file). Script: render each car → `pixelmatch(current, golden, diff, w, h, {threshold:0.1})` → fail if `numDiffPixels / (w*h) > allowedPct`. Commit goldens under `tests/golden/`.
   - Why not BackstopJS/Percy: heavier, config/server-oriented, against the repo's no-build-step convention.
2. **Keep + extend `tools/feedback_loop.py`** as the metrics gate (add cavity fill, components, per-slice fragmentation, palette utilization from §3). It already renders previews and flags HOLES/NO_WHEELS/NOISY/WHITE_PATCHES/LOW_BODY.
3. **obj2voxel techniques (port, don't adopt the tool):** area-weighted `max` color selection + triangle subdivision. Port the *idea* into `glb_to_voxel.py` (stdlib Python) rather than adding a C++ dependency.
4. **MagicaVoxel as manual QA/cleanup** for the worst cars (not in CI). Optional `.vox` round-trip via `midvoxio`/`py-vox-io` if a manual edit path is wanted.
5. **Optional later tier:** a VLM "critic" that scores rendered previews against reference photos (the render-compare-iterate pattern, §2.4) — only after programmatic metrics are green.

---

## 5. Proposed Feedback-Loop Workflow

```
GLB/fr3d ──► glb_to_voxel.py ──► voxel grid ──► cars_imported.js
                  │                  │
                  │                  ├─► feedback_loop.py (metrics gate)
                  │                  │      ├─ holes / cavities / components / per-slice fragmentation
                  │                  │      ├─ wheel presence / body% / noise / white-patches / palette util
                  │                  │      └─ renders preview PNGs
                  │                  │
                  │                  └─► pixelmatch vs tests/golden/*.png (visual-regression gate)
                  │
                  └─► on metric/threshold failure: auto-apply fixes, re-run, iterate (≤ N passes)
                         ├─ hole/cavity  → flood-fill cavities + morphological close per z-slice
                         ├─ white/noise  → switch triangle pick to area-weighted max; spatial (mode) color filter
                         ├─ missing wheel→ preserve wheel nodes in bounds; min 1-voxel thickness; wheel-region top-up
                         └─ still failing → quarantine car + write to a review list (human/MagicaVoxel)
```

**Loop rules (from §2.1/§2.4):**
- **Deterministic renders** (fixed camera/light/scale) so diffs are meaningful.
- **Tiered gates:** fast metrics on every import; golden-image diff + human review on merge.
- **Iterate with a cap** (e.g. 3 auto-fix passes), then **quarantine + log** the failure mode rather than looping forever.
- **Update goldens in the same PR** when a visual change is intentional.
- **Log failure modes** to tune thresholds and the converter over time.

**Suggested immediately-actionable changes to `glb_to_voxel.py` (highest leverage first):**
1. **Area-weighted `max` triangle selection** per voxel (replace outward-dot) — kills white patches & much noise. (obj2voxel, §2.8)
2. **Barycentric UV sampling at the voxel center** (not 4-point vertex/centroid average) for spatially coherent color. 
3. **Post-quantization mode filter** over surface voxels (majority of 6 neighbors) — de-noises pixelated surfaces.
4. **Flood-fill cavity fill + per-slice morphological close** — replaces/augments column-only `fill_interior` to kill holes. (Schwarz & Seidel 6-separating goal, §2.7)
5. **Triangle subdivision for large-AABB triangles** — better coverage of thin/curved regions (obj2voxel, §2.8).
6. **Wheel-region preservation pass** — ensure wheel nodes are in bounds, enforce min thickness, and top-up wheel voxels before coloring.

---

## 6. References (primary sources)
- pixelmatch README (threshold/includeAA/diffMask): https://github.com/mapbox/pixelmatch
- karimnaaji/voxelizer README (`precision` "holes" artifact): https://github.com/karimnaaji/voxelizer
- obj2voxel README (subdivision + area-weighted max/blend coloring): https://github.com/Eisenwave/obj2voxel
- Forceflow/cuda_voxelizer README (Schwarz & Seidel; surface vs `-solid`): https://github.com/Forceflow/cuda_voxelizer
- meshula/awesome-voxel (voxelizer list): https://github.com/meshula/awesome-voxel
- Schwarz & Seidel 2010, Fast Parallel Surface and Solid Voxelization on GPUs: https://dl.acm.org/doi/10.1145/1866158.1866201
- Delgado Díez et al. 2024, scanline + gap-detection surface voxelization: https://onlinelibrary.wiley.com/doi/full/10.1111/cgf.15195
- MDPI Sensors, Voxelisation Algorithms and Data Structures: A Review: https://pmc.ncbi.nlm.nih.gov/articles/PMC8707769/
- Mesh quality assessment survey (Computer Graphics Forum 2023): https://onlinelibrary.wiley.com/doi/10.1111/cgf.14779
- Visual regression in game studios: https://testdriver.ai/articles/visual-regression-testing-for-game-studio-teams-complete-guide/ , https://pxshot.dev/blog/visual-regression-testing-screenshot-comparison/
- Render-evaluate-iterate / critic loops: https://arxiv.org/html/2606.01057v1 , https://arxiv.org/html/2604.05839 , https://arxiv.org/pdf/2503.21474
- Qubicle manifold export / Blender MagicaVoxel watertight mode: https://steamcommunity.com/app/454550/discussions/0/357286119105283505/ , https://extensions.blender.org/add-ons/blender-magicavoxel/

---

## Appendix: Correction to existing plan doc
`docs/plan-import-cars-from-carmodels.md` states the karimnaaji/voxelizer rule as "`precision = voxelsize / 10`" (→ 0.1 for 1-unit voxels). The primary-source README example actually uses `precision = 0.01` with `voxelsize = 0.025` (~0.4× voxelsize). Treat "voxelsize/10" as an unverified heuristic; the citable fact is only that `precision` reduces the "holes" artifact. Consider re-tuning `precision` empirically against the hole metric in §3 rather than relying on the doc's ratio.
