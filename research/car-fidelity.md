# Where car detail is lost

## Evidence at `4073470`

**Start with FR3D.** [The unified importer](../tools/import_unified.py#L247-L265) prefers FR3D over GLB. All 25 curated IDs have local FR3DCAR2 files. A read-only count of indexed triangles by first vertex, before filtering, found textured kind 11 on wheel nodes 1–4 in 23 cars and on body node 0 in all 25. Ten cars also have a paint vertex. These counts describe the available files in the sibling checkout. The shipped data carries no source hashes to establish which files generated it.

**The comparison can hide missing detail.** [The FR3D parser](../tools/fr3d_parser.py#L322-L413) substitutes fixed material colors, replaces textured wheels with radial bands when it finds a radius, and drops non-wheel livery textures if it finds any paint vertex. Otherwise it uses a 9×9 texel box for body livery. [The reference renderer](../tools/render_reference.py#L380-L385) calls the same conversion, so both sides can already lack the original spokes or graphics.

**Ten of 100 alternate paints change zero occupied voxels.** Comparing [runtime remaps](https://github.com/nicolas-found42/2-5-racer/blob/40734702e48d4b7f5c326564a46bfc238784957d/js/cars.js#L122-L143) with the palette indices in nonempty [RLE runs](https://github.com/nicolas-found42/2-5-racer/blob/40734702e48d4b7f5c326564a46bfc238784957d/js/cars_data.js) found all four variants on both Ford GTs, Camaro SS ’69 Rally and Miura Midnight identical to Factory at this stage. For example, [Ford GT](https://github.com/nicolas-found42/2-5-racer/blob/40734702e48d4b7f5c326564a46bfc238784957d/js/cars.js#L22) remaps 4, 40 and 6, all unused. Every car's Rally keys differ from its stored body and accent index union. [The generator](../tools/import_unified.py#L287-L339) and [feedback script](../tools/feedback_loop.py#L27-L28) target `js/cars_imported.js`, while [the game](https://github.com/nicolas-found42/2-5-racer/blob/40734702e48d4b7f5c326564a46bfc238784957d/js/cars.js#L4-L8) imports `js/cars_data.js`. This mismatch does not explain differences in Factory, which has an empty remap.

**GLB fallback reverses the Ford nose.** [The lookup](../tools/import_unified.py#L109-L122) resolves only the five Ford Racing 2 GLBs here. All five have positive Z front-right hubs and negative Z rear hubs. For example, the Ford GT has Z +1.225 m and −1.504 m respectively. [The fallback](../tools/glb_to_voxel.py#L642-L659) maps −Z to forward X. All five declare blended materials and none use vertex colors.

## Source selection and rendering

The [Frankenrace catalog](https://github.com/nicolas-found42/frankenrace/blob/9a3901ae181a6fce17d2bfd1d04f64130e7ae8e6/assets/cars/canonical_twins.json) lists alternative visual donors for seven roster entries. The Ford Racing 2 GT illustrates why a local FR3D alone is insufficient. Its original GLB has two white stripes and racing numbers. The local FR3D has a plain body. The [catalog-aware exporter](https://github.com/nicolas-found42/frankenrace/blob/9a3901ae181a6fce17d2bfd1d04f64130e7ae8e6/tools/carmodels/export_cars_3d.py#L1616-L1707) resolves all 25 GLBs, including those with different filenames.

[The runtime generator](../tools/car_surface.py) keeps 18 local FR3Ds. It exports the stock GLBs of the Ford GT, Focus WRC, NSX, 350Z, Charger, Skyline and Corvette to temporary FR3Ds without donor substitution. This also resolves the brown windscreen seen on the substitute 350Z. The [Ford transform](https://github.com/nicolas-found42/frankenrace/blob/9a3901ae181a6fce17d2bfd1d04f64130e7ae8e6/tools/carmodels/export_cars_3d.py#L966-L974) preserves the nose. In [Canvas](../js/stack.js), positive Y points down. With the nose facing right, the driver's right is down, so FR3D coordinates become (X, Z, Y).

The [source shader](https://github.com/nicolas-found42/frankenrace/blob/9a3901ae181a6fce17d2bfd1d04f64130e7ae8e6/crates/frankenrace-render3d/src/shaders.wgsl#L791-L840) treats kind 11 as textured and uses vertex alpha to select cutout thresholds. The generator uses five depth-tested projections to bake the shell for shadows, bounds and a load-failure fallback. The main renderer applies the cutout tests to individual fragments before writing depth. It uses source normals for fixed lighting. It approximates tint in display space, omits normal and roughness maps, and uses opaque glass. Live reflections and small lettering remain different from the [source renderer](https://github.com/nicolas-found42/frankenrace/blob/9a3901ae181a6fce17d2bfd1d04f64130e7ae8e6/crates/frankenrace-render3d/src/shaders.wgsl#L945-L1007). For an alternative GLB reader, the [Khronos material specification](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html#materials) describes linear factors, vertex colors and alpha handling.

[Paint variants](../js/cars.js) use panel flags on mesh vertices and separate palette ranges on the fallback shell. Textured panels share artwork with some windows and logos, so the generator limits repainting to shades close to the dominant upper-body color. Similar-colored details can still be tinted. The [road scale](../js/ui.js) is 7.5 game pixels per metre. The model density controls detail independently of that scale.

## Why the wiper trim broke up

At [7e7e6d6](https://github.com/nicolas-found42/2-5-racer/blob/7e7e6d6fba79115f792553963bd9bfaf0c304fbc/js/stack.js#L124-L159), a thin sliver of chrome could color a whole surface cell. The live renderer stamped each cell across a 2 × 2 square in height order. At an oblique angle this alternately buried and enlarged the edge. More cells per metre still left bright flecks. The same mechanism affected the stripes and roll bar.

![Source triangles, first pass with bright specks and the corrected AC 427](car-fidelity/trim.png)

The AC 427 crops use the same 45° camera, Factory paint, 36 pixels per metre and no outline. In a 240 × 180 frame centered at (120, 117), the [browser test](../tests/ui-check.mjs) follows nine columns below the windshield. Peak red along the grey trim ranged from 52 to 72 in the reference, 38 to 171 in the first pass and 46 to 67 after the fix. Red distinguishes the trim from the blue glass. The check catches both lost trim and exaggerated highlights.

[Object Space EWA Surface Splatting](https://cgl.ethz.ch/Downloads/Publications/Papers/2002/p_Ren02.pdf) and [High-Quality Surface Splatting on Today’s GPUs](https://www.cs.umd.edu/~zwicker/publications/HighQualitySurfaceSplatting-PBG05.pdf) describe separating visibility from filtering overlapping samples. Weighted surface samples still fragmented this edge in trials. Since the source triangles are available, [the live renderer](../js/car_mesh.js) projects them directly. It keeps the nearest visible material at each point of a 3 × 3 grid per pixel, breaks depth ties in source order and applies a tent filter across neighboring samples. It uses the same code for every model.

Each car has one gzip-compressed mesh shared by its paints. It contains indexed, fixed-point positions and UVs, vertex lighting, material flags and a 1024 × 1024 indexed texture. The exporter retains every triangle. In a comparison on the five densest models, dropping faces hidden at 24 headings changed individual pixels at intermediate angles. The game reuses the projected player sprite for the translucent pass through scenery to avoid a second rasterization and keep pitch, squash and bumps aligned. A failed fetch or unsupported decompression falls back to the coarser shell for that session.

## Comparison at 45 degrees

The rows follow garage order. The reference projects the selected triangles directly with a depth buffer at three samples per axis per output pixel. It shares the bake's material and lighting approximations. It uses the original full-resolution texture and uncompressed geometry. This comparison cannot validate the source shader itself.

![Stock source triangles at 36 pixels per metre](car-fidelity/source.png)

Both game sheets use Chrome, Factory paint, no outline, zero roll and pitch, and 24 pixels per metre. To reproduce, draw each [carModel](../js/cars.js) with [drawStackLive](../js/stack.js) at π/4 in a 160 × 120 cell centered at (80, 78). Use scale 1 at 4073470. For the new renderer, await `model.asset.ready`, confirm `model.asset.mesh` is present and use scale 24/36. Check the GT stripes, Focus logos, pickup bed and glazing.

![Game rendering at 4073470](car-fidelity/before.png)

![Game rendering with depth-tested triangles](car-fidelity/after.png)

## Regeneration

Run from the project root with sibling checkouts of [frankenrace](https://github.com/nicolas-found42/frankenrace/tree/9a3901ae181a6fce17d2bfd1d04f64130e7ae8e6) including its local assets and [carmodels](https://github.com/nicolas-found42/carmodels/tree/f3f1181859b27f1aabb773cc15b183b1f8abe9f2) including the dealership catalog and GLBs. These are offline inputs only. Add future IDs to `CURATED_PICKS` and the matching game specs, then regenerate and ship both `js/cars_data.js` and `data/cars/*.bin`. The 1956 F-100 and Crown Victoria were also baked and rendered at three angles in a temporary directory without adding either to the roster. The earlier importer and feedback script still describe the legacy RLE format.

```sh
uv run --no-project --python 3.12 --with numpy==2.5.5 --with numba==0.68.1 --with pillow==13.0.0 python -B tools/car_surface.py
node tests/verify-cars.mjs
node tests/ui-check.mjs
```
