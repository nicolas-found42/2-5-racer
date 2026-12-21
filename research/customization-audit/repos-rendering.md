# Rendering deep dive: CPU/SkiaSharp techniques for blending additive parts into flat-shaded voxel cars

Slug: `repos-rendering`. Date: 2026-12-20. Scope: read source of the rendering/contact-shadow/decal/glass/paint
references from `lists-rendering.md` and the new repositories not covered by the prior
`research/customization-v3/repos-rendering.md`, then extract implementable CPU/SkiaSharp algorithms and Jev
rubric criteria for 2-5 Racer. Research only: no game code edited, nothing built or run, no git state changed.

Method: primary source was read in clones under
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-repos-rendering-audit/` (new,
shallow, commit SHA from `git rev-parse HEAD`), the existing read-only clone
`research/customization-v3/repos/overbright/` (inspected with `git show HEAD:<path>` because its working tree is
sparse), and the prior clones under `research/customization-v3/repos/`. Grounding read of current 2-5 Racer
sources: `CarProjector.cs`, `CarShade.cs`, `CarShade.Livery.cs`, `CarKit.cs`, `CarKit.Mesh.cs`, `CarPreview.cs`,
`EffectFx.cs`, `Renderer.Frame.cs`, `PartsSheet.cs`. Five reference screenshots were opened as images (paths in
§5). GitHub URLs are linked at the pinned commit where a SHA was recorded; line numbers are the files as read.

## 1. Repos read

| # | Repo | Commit | Licence | Files / lines opened |
| ---: | --- | --- | --- | --- |
| 1 | [j0braun/overbright](https://github.com/j0braun/overbright) | `526595b9a7dd24c18d2a3cf1786cef28dfbad7aa` | **GPL-3.0** (technique reference only; do not paste code) | `crates/ob-render/src/render/car_paint.wgsl`, `car_glass.wgsl`, `car.wgsl` (parts), `ssao.wgsl`, `enh/post/ssao.rs` (header/constants), `docs/notes/graphics/car-look.md` (§ "Spots like raindrops", § "Darkening settings"), `car-paint-enhanced.md`, `neon-quality.md` |
| 2 | [Fewes/VertexColorBaker](https://github.com/Fewes/VertexColorBaker) | `39eecd8c4083ec5a0d5410bba310e9577df337c3` | MIT | `Resources/VertexColorBaker.compute` (120 l, full), `Scripts/VertexColorBakeConfig.cs` (defaults), `README.md` |
| 3 | [keijiro/ContactShadows](https://github.com/keijiro/ContactShadows) | `a12e89529a68e679194fcdde7f6777d72e0241fc` | no LICENSE file in clone; README describes an experimental example — reimplement the idea, do not copy | `Assets/ContactShadows/Shaders/Raytrace.cginc` (56 l, full), `Shaders/ContactShadows.shader` (pass list), `README.md` |
| 4 | [mrdoob/three.js](https://github.com/mrdoob/three.js) + [spite/THREE.DecalGeometry](https://github.com/spite/THREE.DecalGeometry) | three.js `dev` files fetched raw 2026-12-20; spit-e clone HEAD `5a18fc5697124a87865dca1d4204508e6bb1d4` | MIT (both) | `examples/jsm/geometries/DecalGeometry.js` (420 l; projector box clip, UV mapping), `examples/webgl_decals.html` (material flags), `THREE.DecalGeometry/src/THREE.DecalGeometry.js` (max-angle facing cull), `THREE.DecalGeometry/README.md` |
| 5 | [marcofugaro/three-projected-material](https://github.com/marcofugaro/three-projected-material) | `b19a3361b5f365ffef7ce31bf6b488d838727a52` | MIT | `src/ProjectedMaterial.js` (constructor + fragment injection, l 214–253), `README.md` |
| — | Prior v3 sources re-opened only for calibration lines | glsl-studies, demo-2025-car-paint, Unity_Carbon_Fiber, 3dsMax-OSL-Shaders (already fully read in `customization-v3/repos-rendering.md`) | MIT / none / MIT / Apache-2.0 | `glsl-studies/metals/lib/03_metallic_flake_clearcoat_car_paint.glsl` l 72–112, `demo-2025-car-paint/src/Carpaint/CarPaintMaterial.ts` l 50–58,112–130, `Unity_Carbon_Fiber/Assets/Shaders/CarbonFiber.shader` l 94–106, `3dsMax-OSL-Shaders/OSL/ADN-Stable/Weave.osl` l 70–105 |

Not read / not repeated: the paint/pigment/pearl ports already in `customization-v3/repos-rendering.md`; overbright
files outside the listed paths; AirSticker/driven-decals beyond file listings; no timing or rendering was run.

## 2. Top 5 repos

| Rank | Repo | Why it matters for the audit | Directly implementable idea |
| ---: | --- | --- | --- |
| 1 | **overbright** (GPL-3.0; concepts only) | A working car renderer with explicit fixes for the exact visual defects 2-5 Racer has: isolated "raindrop" paint flakes, flat/tinted glass, SSAO/contact darkening additive underglow, blocky/cutoff underglow, and a written matched-frame QA protocol. | Filtered flake mean + LOD fade; Fresnel glass formula; depth-only 12-tap SSAO + glow/body exclusion; glow-mask/area metrics and matched-frame region-mean thresholds. |
| 2 | **Fewes/VertexColorBaker** (MIT) | Complete, tiny bake shader that turns AO and curvature into per-vertex colour for procedural hard-surface meshes. | Combined car+part mesh bake: sphere-ray convexity (edge highlight) and hemisphere-ray visibility (crease AO), with exact parameter model. |
| 3 | **mrdoob/three.js + spite/THREE.DecalGeometry** (MIT) | The canonical projector-box decal construction: clip to box planes, map UVs from box coordinates, reject faces turning away or grazing. | Pixel-time projector predicate: box bounds + facing threshold `fz >= minFacing*|f|`; mesh-route depth bias flags (`polygonOffset -4`, `depthWrite false`) if decals become geometry. |
| 4 | **keijiro/ContactShadows** (experimental; no LICENSE file) | Minimal screen-space ray-march along the light using depth only, with explicit rejection depth so contact darkening stays local. | Post-z pass in `CarProjector` using its existing 3× depth buffer: march `p + L*(i + noise*2)`, occlude when `bias < diff < rejectionDepth`. |
| 5 | **marcofugaro/three-projected-material** (MIT) | Shows the exact projector acceptance test and alpha composite in shader form, including separate `textureScale/offset` and "cover" aspect logic. | `inTexture && facingProjector` gate and `tex.rgb*a + dst*(1-a)` blend for decals/numbers, so they never wrap onto backs or outside the intended wrap box. |

## 3. Deep findings (claims with sources)

### 3.1 Baked per-vertex AO + convexity/curvature (VertexColorBaker)

1. **The bake is two ray tests per vertex.** Source:
   [VertexColorBaker.compute l 85–119](https://github.com/Fewes/VertexColorBaker/blob/39eecd8c4083ec5a0d5410bba310e9577df337c3/Resources/VertexColorBaker.compute#L85-L119).
   The vertex is first pushed along its normal by `_SurfaceBias` (l 89). **Curvature** fires `_SampleCount` rays in a
   full sphere (`RayTest(position, dir, _CurvatureMaxDist) < 0`, l 91–98), counts rays that **miss** the mesh
   (so the value is high at exposed convex corners and low in concave creases), normalises, applies
   `smoothstep(_CurvatureRange.x, _CurvatureRange.y, convexity)` (l 100), then `lerp(color, convexity, channelMask)`
   (l 102). **Occlusion** flips each ray into the hemisphere of the normal (`dir *= sign(dot(dir, normal))`),
   bends it toward the normal by `_OcclusionRayBias` (`normalize(lerp(dir, normal, bias))`), counts rays that
   **miss** within `_OcclusionMaxDist` (l 104–113), and raises the fraction to `_OcclusionExponent` (l 115).
   **Important: the stored "occlusion" channel is actually open visibility (1 = unoccluded, 0 = fully occluded)**, because
   it counts misses; invert it if used as an AO multiplier. (The README says "the average of the ray hits determine the final occlusion value", but the shader itself counts misses — trust the shader.)
2. **Default parameter values are small in surface units.** `sampleCount = 64`, `surfaceBias = 0.000001`,
   `curvatureMaxDist = 0.01`, `occlusionMaxDist = 1`, `occlusionRayBias = 0.01`, `occlusionExponent = 2`
   ([VertexColorBakeConfig.cs l 17–39](https://github.com/Fewes/VertexColorBaker/blob/39eecd8c4083ec5a0d5410bba310e9577df337c3/Scripts/VertexColorBakeConfig.cs#L17-L39)).
   The ray/triangle test is a Möller–Trumbore-style intersection with the triangle list
   ([compute l 25–71](https://github.com/Fewes/VertexColorBaker/blob/39eecd8c4083ec5a0d5410bba310e9577df337c3/Resources/VertexColorBaker.compute#L25-L71)).
3. **2-5 Racer mapping.** `CarKit.Compose` already assembles body + parts + wheels into one `CarMeshData` and
   builds a voxel occupancy list `cells` for the composite ([CarKit.cs:110–155](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.cs:110)). Because parts are flat-shaded boxes/lofts with a normal
   per triangle ([CarKit.Mesh.cs:73–104](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:73)), a sphere-ray query against the composite voxel
   grid is enough — no BVH needed. Practical scale: 1 voxel = 1 model unit, so use `curvatureMaxDist ≈ 0.75–1.0`
   voxel and `occlusionMaxDist ≈ 1.0–2.0` voxels, 12–24 cosine-weighted rays per vertex, `surfaceBias ≈ 0.05`,
   `rayBias ≈ 0.05`, `occlusionExponent ≈ 2`. Bake both channels for **every vertex of body and kit** so the
   crease is dark on the body side and bright on the part's exposed lip. Caching is safe: the composite mesh is
   already keyed by geometry + body in `CarKit.Cache` ([CarKit.cs:56–73](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.cs:56)).
4. **Audit criterion (borrow as Jev rubric).** At every part–body junction, the interior crease must darken within
   ~1–2 voxels and the outer sun-facing edge must carry a thin highlight; a part meeting the body with the same
   brightness on both faces and no crease shading fails ("bolted-on box"). Occlusion must be local: pixels >3 voxels
   from any seam must be unchanged relative to the un-baked render (no whole-panel darkening).

### 3.2 Screen-space contact shadows and SSAO inside `CarProjector`

5. **Contact shadow ray-march is depth-buffer only.** [Raytrace.cginc l 38–53](https://github.com/keijiro/ContactShadows/blob/a12e89529a68e679194fcdde7f6777d72e0241fc/Assets/ContactShadows/Shaders/Raytrace.cginc#L38-L53):
   reconstruct the view-space origin from raw depth (`vp0`), step `vp_ray = vp0 + _LightVector * (i + offs*2)`
   (l 41; `offs` is a noise offset, l 30), project the ray sample back to a UV, read depth there (`vp_depth.z`),
   and mark occluded when `diff = vp_ray.z - vp_depth.z > 0.01*(1-offs)` **and** `diff < _RejectionDepth`
   (l 49–52). The rejection depth is what keeps shadows local to the pair of surfaces instead of stretching across
   the car (README: fills gaps between objects and shadow-bias gaps).
6. **Overbright's SSAO is a concrete 12-tap recipe that works from depth alone.** [ssao.wgsl l 41–44](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/crates/ob-render/src/render/ssao.wgsl#L41-L44):
   `TAPS = 12`, `BIAS = 0.15`, `INTENSITY = 1.0`, `MAX_PIXELS = 48`. The taps are a golden-angle spiral
   (l 85–98). Per tap: world/view-space vector `v` to the depth-reconstructed neighbour, `falloff = max(0, 1 - |v|²/radius²)`,
   `elevation = dot(v, n)/|v|`, contribution `max(0, elevation - BIAS) * falloff` (l 125–140). The screen-space reach is
   capped (`reach = min(radius * proj.y * 0.25 * size.y / pos.z, MAX_PIXELS * ...)`, l 185) and each pixel turns the
   spiral by interleaved-gradient noise (l 191). The result is `ao = clamp(1 - sum/(TAPS*(1-BIAS)), 0, 1)` (l 200),
   then a 4×4 depth-weighted blur (l 218–240) and a 2×2 depth-weighted upsample (l 285–325). Normals come from
   depth slopes of the nearer neighbour each way (rs description; source header).
7. **Overbright explicitly excludes the car body and underglow from AO.** [ssao.wgsl `glow_share` l 252–283](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/crates/ob-render/src/render/ssao.wgsl#L252-L283):
   the car's body box takes no occlusion (`body = (1 - smoothstep(0,0.08,outside)) * smoothstep(-h.z+0.04,-h.z+0.14,q.z)`;
   l 270–272) and the underglow footprint cancels occlusion (`footprint = 1 - smoothstep(0, 0.35+0.15*h.y, length(e))`,
   l 276–280). The written rule in [car-look.md l 463–465](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L463-L465)
   is: **"Occlusion darkens what surfaces reflect, never light emitted over them"**, and two layers representing the
   same occlusion (shadow texture, contact shadows, SSAO under the car) must not multiply. Before the fix, screen-space
   AO dimmed the car's paint, glass and lamps (street car box −2.2 % → −0.3 % after excluding the body; [car-look.md l 471–475](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L471-L475)).
8. **Where 2-5 Racer can plug this in.** `CarProjector.Project` already clears and fills a float depth buffer
   `Depth[size*size]` at 3× supersampling ([CarProjector.cs:50–56](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:50), [CarProjector.cs:102–113](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:102)).
   Today it has **no post-z shading pass**: colour is final when each triangle writes it, and `Resolve` only box/tent
   filters coverage ([CarProjector.cs:162–205](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:162)). Two cheap additions:
   - **Option A (recommended, cheapest):** after all triangles are rasterised and before `Resolve`, run an 8–12 tap
     spiral AO per covered sample using `depth[]` only. Use projected pixel coordinates as the "view" space: sample
     neighbours in the 3× buffer, derive a normal from depth slopes (or store a tiny normal/material buffer at the same
     time as `depth[j] = z`), radius `≈ 1.5 voxels * ss * scale` capped at 6–12 final pixels (analogous to
     `MAX_PIXELS`), `BIAS` 0.15, strength 0.5–0.8. Multiply covered **surface** samples only (skip glass flag 127 and
     lamp/tinted zones) and keep underglow sprites outside the pass.
   - **Option B (part-aware, no 2D ambiguity):** voxel ray-march in `CarKit.Compose` from each vertex toward the light
     `L = normalize(-.35,-.38,.86)` (the existing projector light direction, [CarProjector.cs:69](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:69))
     over `composite.Cells`, accumulating a soft contact factor with distance falloff over 1–3 voxels.
   - Audit thresholds: a spoiler/bumper overhang must cast a visible local darkening on the body/ground underneath
     whose luminance drop decays to 0 within ~3 voxels; the mean luminance of whole flat body panels must not drop
     more than ~1–2 %; underglow region mean channel and glow-pixel count must change by < ~2 % when AO is enabled
     (overbright's post-fix table in [car-look.md l 514–521](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L514-L521): Contact Shadows −0.6 % mean R / −1.3 % area,
     SSAO −0.6 % / −1.6 % vs the old −18.5 % / −25.1 % and −13.1 % / −21.0 %).

### 3.3 Parking-light / edge highlights on flat-shaded parts

9. **Fresnel rim lighting is the wrong tool on boxes; convexity baking is the right one.** Every 2-5 Racer kit face
   has one constant normal ([CarKit.Mesh.cs:99–104](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:99)), so any `(1 - N·V)^p` Fresnel term is uniform across the
   *whole face* and jumps only at polygon boundaries — the "breaks down for objects like cubes" failure noted in
   `lists-rendering.md` §3.3. VertexColorBaker's curvature channel is per-vertex convexity from sphere rays
   (§3.1); a bevel or edge vertex has many escaping rays, a flat panel interior has few (rays hit the same plane,
   though coplanar hits need back-face/surface-bias handling) and a concave crease has few escaping rays.
10. **Implementable edge-highlight recipe (CPU, mesh-builder time).** For each vertex of the composite mesh:
    `edge = smoothstep(curvRange.x, curvRange.y, misses / rays)` (l 91–102). At shading time store it as a vertex
    channel (or per-triangle interpolated attribute) and add
    `hl = edgeGain * edge * max(0, dot(n, lightDir))` to the shaded colour, applied **only on the sun-facing side**
    and optionally scaled down on glass/lamps. `edgeGain` should produce a local lift of ~8–15 % on edge strips
    (the value proposed in `lists-rendering.md` §3.3/§6; **untuned**). The same channel multiplied by
    `max(0, dot(n, viewDir))` can act as the "parking light" sheen that picks out spoiler blades and bumper lips
    without brightening whole faces. Alternatively insert explicit 1-voxel bevel strips along the leading edge of
    front/rear/skirt parts using `Shade(rgb, 1.08–1.15)` ([CarKit.Mesh.cs:24](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:24)).
11. **Audit criterion.** On a 320-px cell: (a) the highlight is a thin continuous line along the part's outermost
    lip, not a full-face brightness shift; (b) it is strongest on the top/sun-facing edge and weak underneath;
    (c) a same-colour part still separates from the body panel (luminance/edge delta at the seam); (d) no bright
    halo around the part silhouette.

### 3.4 Window / lamp tint and glass readability

12. **Overbright's glass shader is the model for tinted glass that stays readable.** [car_glass.wgsl l 21–55](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/crates/ob-render/src/render/car_glass.wgsl#L21-L55):
    native tint colour+alpha `c = car_colour(in)` stay the base (`c.rgb * a`, l 55); Schlick Fresnel
    `F = 0.04 + 0.96*(1 - n·v)^5` (l 24, 38); the blend is
    `rgb = c.rgb*a + behind*(1-a)*(1 - 0.5*F) + env*(F*0.5)` (l 55), with `env` a reflection lookup along the
    reflected view ray. Window bend `0.018` vs lamp cover `0.035` (l 21, 42); glass is sorted far-to-near and
    composited on a copy of the scene (header l 5–16). Lamps are therefore rendered as a different glass kind
    (thicker bend) rather than sharing window tint.
13. **Current 2-5 Racer glass/tint path and its gap.** In `CarProjector`, glass pixels (`mode == 127`) get
    `gloss + sky * (.045 + .05*ch) * 255 + light * texel` with `sky` the interpolated horizon term
    ([CarProjector.cs:116–124](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:116)); `eye` (N·V) is already computed per vertex
    ([CarProjector.cs:70–75](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:70)) and passed to `CarShade.Pixel`, but the sky term is not.
    Tint then does a flat opacity mix `k = 0.55 + Tint*0.05` (0.60–0.75, special 8 = 0.75) toward `TintRgb*0.6` plus
    a brightness-only sheen `max(0, lum-60)*0.4` for glass ([CarShade.cs:77–84](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:77)). Head/tail lamps are detected
    **before** tint and return early ([CarShade.cs:70–74](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:70), [CarShade.cs:87–91](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:87)) so lamps are not
    tinted; workshop glass panes overwrite the pixel and return **before** the tint block
    ([CarShade.cs:58–66](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:58)), which is a tint-consistency edge case to test.
14. **CPU/SkiaSharp port for 2-5 Racer.** Pass the interpolated `sky` into `CarShade.Pixel` (one extra argument from
    `pr[a+5]` already available at [CarProjector.cs:118](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:118)). For glass pixels:
    `F = 0.04 + 0.96*pow(1-clamp(eye,0,1),5)`; `reflect = sky * 255 * 0.5 * F`; replace the flat `sheen` with
    `(r,g,b) = Lerp(tintedBase, white-ish sky colour, 0.5*F)` (or add `reflect*(0.55,0.7,1.0)` tinted by sky).
    Keep the tint opacity axis (`k`) so darker tints still reduce `behind`; keep lamp and pane exclusions explicit.
    Expected visual: dark tinted glass gets a brighter grazing-angle reflection band (especially roof/quarter windows
    on the turntable) instead of reading as flat dark paint.
15. **Reference screenshot check.** [nm3-window-tinting-2.jpg](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/images/ref-mc3/selected/nm3-window-tinting-2.jpg) (Midnight Club 3,
    Color Shop): the green car's side and front glass are much darker than the body but retain visible sky/body
    reflections and stay clearly separated from the green paint and chrome window trim. Jev criterion: tinted glass
    must be the darkest large surface on the body yet keep at least one highlight/value gradient and lens/lamp
    zones remain un-tinted and brighter than glass.

### 3.5 Paint finish calibration

16. **Overbright decomposes every finish into four axes.** [car-paint-enhanced.md l 13–25](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-paint-enhanced.md#L13-L25)
    lists (clearcoat x, flake y, pearl z, crisp env w): Gloss `1.0, 0, 0, 1`; Metallic `0.8, 1.0, 0, 1`;
    Pearl `0.8, 0.6, 1.0, 1`; Candy (two-tone custom paint) `1.0, 0.35, 1.6, 1`; Chrome `0.35, 0, 0, 1`;
    everything else (glass, plastics, rubber, lights, decals) native `0,0,0,0`.
17. **Filtered metallic flake is the direct fix for "raindrop" sparkle.** [car_paint.wgsl l 28–39 and l 104–128](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/crates/ob-render/src/render/car_paint.wgsl#L28-L39):
    `FLAKE_CELL = 0.004 m` (~1.5 px at the 1080p turntable), `FLAKE_MEAN = 0.4*0.18`, `FLAKE_POWER = 3`,
    `FLAKE_SPREAD = 0.8` (±40 %), `FLAKE_GRAIN = 0.02` (±1 %). Each pixel computes its footprint
    `max(|dpdx(pos)|,|dpdy(pos)|)` (l 45) and a LOG2 cell size (`lod = max(log2(footprint*1.5/FLAKE_CELL),0)`, l 110),
    blends two octaves (`l0` and `l0+1`, l 119–126) so nothing pops, and fades out by octave 6
    (`fade = exp2(-0.6*lod)*(1-smoothstep(4,6,lod))`, l 113). The glint is the *mean* lobe
    `FLAKE_MEAN * pow(r·l, FLAKE_POWER)` (l 117), not an on/off per-cell glint. The doc explains the defect it
    replaced: one random tilted normal per 4 mm cell with an on/off glint produced isolated bright cells that read
    as water drops, amplified by Sharpen; after the fix the speckle metric (mean `|gray − median 3×3|`) went from
    7.65 to 5.54 vs 2.59 original / 5.25 paint-off ([car-look.md l 401–452](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L401-L452)).
18. **Clearcoat and pearl are also footprint-stable and luminance-aware.** Clearcoat lobe power is widened by the
    pixel normal spread: `coat_power = 96 / (1 + 96*spread*4)` and the lobe is re-normalised by
    `(coat_power+2)/(96+2)` so distant/large-pixel cars do not gain a broad sheen ([car_paint.wgsl l 84–96](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/crates/ob-render/src/render/car_paint.wgsl#L84-L96)).
    Pearl/candy shifts colour toward the specular tint at `edge = (1 - ndv)^3` and multiplies by current luminance
    `dot(colour, LUMA)` so **brightness is unchanged** ([car_paint.wgsl l 131–138](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/crates/ob-render/src/render/car_paint.wgsl#L131-L138);
    [car-paint-enhanced.md l 38–41](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-paint-enhanced.md#L38-L41)).
19. **Current 2-5 Racer finish code has the same failure class.** `CarShade.Finished` applies all finishes to
    already-lit `lt` and adds a per-pixel hash:
    - Metallic: `h = Hash(x*3.1,y*3.1,z*3.1)`, `lt *= .97+.06h`, `add = 3+8h`, and **`if (h > .985) add += 45*clamp(lt-.5,0,1)`**
      ([CarShade.cs:100–108](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:100)) — a sparse on/off
      bright-cell glint, the exact "raindrop cell" pattern overbright removed, plus a 1/3-voxel grain that can shimmer
      under the 3× down-sample and at sprite scale.
    - Pearl: hue rotation `Rotate(..., grazing*grazing)` plus a `Hash(x*2,y*2,z*2)` luminance multiplier
      ([CarShade.cs:109–112](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:109)) — not luminance-neutral and not
      footprint-filtered.
    - Matte/satin/chrome/candy are pure 1D curves of `lt` ([CarShade.cs:113–129](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:113)); they do not separate
      coat/flake/pearl/env response as the overbright table does, and `LiveryRgb` paint/vinyl/decal all feed the same
      `Finished` call ([CarShade.cs:48–56](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:48)), so decals inherit paint flakes/pearl.
20. **Calibration recipe (CPU-safe, no derivatives needed).** The projector already knows the output sprite scale
    (`o.Scale`, used at [CarProjector.cs:33–36](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:33)); pass a
    `pixelFootprintVoxels = 1 / scale` into `CarShade`. For metallic: cell size `≈ 0.5–1 voxel` grown to at least
    1.5 final pixels (`cell = max(0.6, 1.5*footprint)`), compute `glint = 0.072*pow(max(0, dot(n,h)), 3)` from the
    existing per-vertex light/reflection proxy (or `lt`), vary ±40 % per cell with `Hash`, add ±1 % grain, and fade
    the whole term with `exp2(-0.6*lod)*(1-smoothstep(4,6,lod))` where `lod = max(0, log2(footprint/cell))`.
    For pearl: `edge = pow(1 - clamp(eye,0,1), 3)`, rotate hue toward complementary/specular tint scaled by
    `0.45*edge*lum` so luminance stays constant; remove the `Hash(x*2...)` multiplier. For gloss and chrome, widen
    the highlight by footprint (reduce the `pow(...,32)` exponent as scale shrinks) rather than letting flat-face
    speculars pop.
21. **Reference screenshots.** [nfsu2_frame_paint_gloss_palette.jpg](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/images/ref-nfs/nfsu2_frame_paint_gloss_palette.jpg):
    black gloss coupe has a strong bright roof/hood reflection streak that defines form while glass remains distinct.
    [fh-fh5-vinyl-material.jpg](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/images/ref-forza/fh-fh5-vinyl-material.jpg):
    Forza exposes a **separate Matte–Gloss material slider for vinyl shapes** independent of body paint. Implication:
    at minimum, vinyl/decal pixels should not silently receive metallic flake/pearl body effects; ideally add a
    vinyl/decal finish parameter (matte .. gloss) or set decals to a flat/satin finish.
22. **Prior v3 calibration references (not repeated):** `glsl-studies` flake function uses 3×3×3 Worley cell
    search, footprint `fw = scale*footprint`, coverage `1 - smoothstep(.48, 2.15, fw)`, and a platelet mask
    ([03_metallic_flake_clearcoat_car_paint.glsl l 72–94](https://github.com/gokayfem/glsl-studies/blob/fbd8580b87b6b29578f3a4a0f9249128a7de64c9/metals/lib/03_metallic_flake_clearcoat_car_paint.glsl#L72-L94)); `demo-2025-car-paint` sets
    `roughness 0.2, metalness 1, clearcoat 1, clearcoatRoughness 0, aoMapIntensity 2` and pearl via
    `smoothstep(.1,.4,fresnel(view,normal,2))` ([CarPaintMaterial.ts l 50–53, 121–128](https://github.com/Faraz-Portfolio/demo-2025-car-paint/blob/0310c7d602c53c3b6e74eb9a618e4320a265c92f/src/Carpaint/CarPaintMaterial.ts#L121-L128));
    `Unity_Carbon_Fiber` multi-scale checker offsets `uv1/uv2/uv3` at 1×/2×/4× scale for a non-repeating twill
    ([CarbonFiber.shader l 97–106](https://github.com/AbsoluteStratos/Unity_Carbon_Fiber/blob/bd42468cdebe69637ea7f7c3d6e3f17192160d66/Assets/Shaders/CarbonFiber.shader#L97-L106));
    `Weave.osl` derives thread parity `(oddU ^ oddV) == 0` and sinusoidal bulge/shadow
    ([Weave.osl l 73–105](https://github.com/ADN-DevTech/3dsMax-OSL-Shaders/blob/4697d212a02e0732764793cb3cec581a321b33a7/OSL/ADN-Stable/Weave.osl#L73-L105)).
    For carbon-fabric kit parts, a 2×2 twill computed from car-space `(u,v)` with alternating thread parity plus a
    subtle sinusoidal shade gives readable contrast without texture memory; reference carbon should read darker and
    more anisotropic than body paint, not disappear into it.

### 3.6 Decal and vinyl projection without painting windows or creases

23. **Current projector gate and leaks.** `LiveryRgb` evaluates panel masks, vinyl, vinyl2, decal and race number
    from pixel car-space position/normal ([CarShade.Livery.cs:109–141](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs:109)). Side decal/number
    mapping (`SideQr`) only rejects top/end faces and clamps height `t = z/H` to `0.1..0.9`; it accepts any side
    face regardless of how squarely it faces outward and has no projector-box bounds
    ([CarShade.Livery.cs:175–186](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs:175)). `DecalHit`/`NumberHit` return
    boolean in/out with no antialiasing ([CarShade.Livery.cs:246–325](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs:246)); `Transform` applies scale, rotation,
    offset, mirror ([CarShade.Livery.cs:188–199](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs:188)). Paintable kit panels are flagged 128
    ([CarKit.cs:85–88](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.cs:85)) so they enter the same body path, which rotates the decal onto
    kit parts as well as body. Glass pixels are excluded by the projector's `body` mask
    ([CarProjector.cs:126–146](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:126)), but the mask is colour-based
    (chromaticity + brightness floor), not an explicit material flag; baked-window cars depend on the brightness floor
    and white/silver cars could in principle classify near-white lamp or trim texels as body (**not verified by
    render**).
24. **three.js/projected-material acceptance predicate.** `ProjectedMaterial` computes `uv` from projector clip
    coordinates, clamps `w` at 0, remaps by `widthScaled/heightScaled/textureOffset` (l 220–229), requires
    `isInTexture = min(uv) >= 0 && max(uv) <= 1` (l 231) and `isFacingProjector = dot(vSavedNormal, projectorDir) > 1e-7`
    (l 239–240), then composites `textureColor.a *= opacity; diffuseColor = textureColor*textureColor.a + diffuseColor*(1-textureColor.a)`
    (l 249–252) ([ProjectedMaterial.js l 214–253](https://github.com/marcofugaro/three-projected-material/blob/b19a3361b5f365ffef7ce31bf6b488d838727a52/src/ProjectedMaterial.js#L214-L253)).
    `THREE.DecalGeometry` clips every triangle against the six projector-box planes and computes UVs directly from
    box coordinates `(.5 + x/size.x, .5 + y/size.y)` ([DecalGeometry.js](https://github.com/mrdoob/three.js/blob/dev/examples/jsm/geometries/DecalGeometry.js)); the
    spit-e fork adds `maxAngle` culling `if (culling && fz < minFacing * sqrt(fx²+fy²+fz²)) continue`
    ([THREE.DecalGeometry.js l 202–208](https://github.com/spite/THREE.DecalGeometry/blob/5a18fc5697124a87865dca1d4204508e6bb1d4/src/THREE.DecalGeometry.js#L202-L208)) to keep decals off backsides and
    grazing surfaces (`minFacing = cos(maxAngle)`).
    The three.js example renders the decal mesh with `depthTest: true, depthWrite: false, polygonOffset: true,
    polygonOffsetFactor: -4` ([webgl_decals.html l 68–71](https://github.com/mrdoob/three.js/blob/dev/examples/webgl_decals.html#L68-L71)) — only relevant if 2-5 Racer ever
    emits geometric decal quads instead of pixel-time colouring.
25. **CPU pixel-time projector v2 for 2-5 Racer.** Keep pixel-time colouring (no z-fighting) and add, in
    `LiveryRgb` before `DecalHit`/`NumberHit`:
    1. **Box bounds:** derive decal-local coordinates `(q, r)` as today and depth coordinate `d` along the face
       normal; reject if `|q| > halfW`, `|r| > halfH`, or `|d| > halfD` (half sizes from the layer's scale × style
       extents); this alone stops a decal's bounding-box corners spilling outside an intentionally small projector.
    2. **Facing clip:** for side layers use `facing = abs(ny)` (or `ny*sideSign`) and reject `facing < cosMaxAngle`
       with `cosMaxAngle ≈ 0.5` (60°) for flanks, `nz > 0.65` for hood/roof/trunk; this prevents wrap onto chamfered
       faces, spoiler endplates and wheel-arch insets. It is the pixel-time equivalent of the `fz < minFacing*|f|`
       test (l 208).
    3. **Antialias edge:** scale the coverage by the sample footprint in `(q,r)` units: for a signed distance-like
       margin (inside minus distance to shape boundary), `coverage = clamp(0.5 + margin / w, 0, 1)` with
       `w ≈ footprint / H` (one supersample); multiply `DAlpha`/`V2Alpha`/`NAlpha` by coverage so silhouette edges
       are smooth after 3× resolve (the WGSL `cover(d)=clamp(0.5-d/max(fwidth(d),1e-4),0,1)` in overbright's
       `ambient_detail.wgsl` is the same idea).
    4. **Material exclusion masks:** pass a material class (body paint / glass / lamp / trim / kit-following) from
       the projector alongside `body, glass`; decal and number layers reject lamp and glass classes, and by policy
       reject door-handle/trim texels if flagged. Include workshop panes as glass; check both explicit glass
       (`mode == 127`) and baked window masks.
    5. **No bleed across seam lines:** either reject pixels in the decorative gap bands defined in `fit.json`
       (wheel arches, door shut lines) or accept that a decal spans a seam only when the projector covers both
       faces with valid facing; add a Jev fail sign for a decal crossing a window, lens, wheel arch or part crease.
26. **Reference screenshot.** [nfsu2_frame_decal_shop_slot1_hood.jpg](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/images/ref-nfs/nfsu2_frame_decal_shop_slot1_hood.jpg):
    the white trunk/rear-deck decal sits wholly inside the yellow body panel, stops cleanly before the rear glass /
    spoiler / lamps, follows the panel width and stays symmetric left/right; it does not paint over the window or
    the spoiler.

### 3.7 Material / palette contrast for additive parts

27. **Carbon/chrome/dark trim are distinct light materials, not just colours.** Overbright's `car-materials.md`
    documents that carbon parts wrongly took the paint light material and needed their own material to read as
    carbon, and lists the distinct material sets (paint, rim, glass, chrome, moldings, rubber, brake disc, decal,
    headlight glass, clear plastic, aluminum, dull plastic) matched to traces
    ([car-materials.md §Overview/Cause](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-materials.md)).
    In 2-5 Racer the kit constants are `Carbon 0x444b5a, Dark 0x2b303b, Deeper 0x181b23, Steel 0x626b79,
    Chrome 0xb0b8c4, Lamp 0xf2e9c8, Red 0xd62a2a, White 0xecedf0` ([CarKit.Mesh.cs:23](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:23));
    default `Gloss = 36` ([CarKit.Mesh.cs:34](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:34)). `Shade(rgb,k)` multiplies all channels by `k`
    ([CarKit.Mesh.cs:24](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:24)), and non-following kit parts are *not* passed through
    `CarShade.Finished` (only pixels classified `body` call `Pixel`→`Finished`, [CarShade.cs:48–56](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:48)), so a dark
    body-coloured or carbon part can merge with a dark body or read flat because it lacks the paint's finish response.
28. **Reference screenshot.** [nm3-spoilers-stock-installed.jpg](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/images/ref-mc3/selected/nm3-spoilers-stock-installed.jpg):
    the aftermarket hood is a darker, more matte grey than the surrounding silver-grey body, with a crisp dark shut
    line against the fender and a clear edge beside the headlight. It reads as a separate mounted panel instead of a
    recoloured copy of the body. Jev criteria: (a) a kit part in "body colour" mode must match the adjacent panel's
    paint finish response (same hue/value within a few levels under the same light); (b) a contrast kit part must be
    distinguishable from the body at 33 px by value or gloss (e.g. carbon/dark trim contrast ratio), not vanish into
    dark paint; (c) chrome/steel/rim faces should carry a brighter specular streak than paint; (d) every part–body
    join should show a shut-line/crease darkening and a sun-facing edge lip.

### 3.8 Underglow / additive glow composition

29. **Overbright's underglow defects and fixes.** [neon-quality.md l 8–47](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/neon-quality.md#L8-L47):
    the native `%s_NEON` mask is a 128×64 DXT1 grey texture whose 4×4 block plateaus show as stair-stepped glow
    edges/contour bands at large scale (l 16–23); the fix smooths texel luma with Gaussian σ 0.85 texel, upsamples
    with Mitchell–Netravali, keeps Rgba16Float, and **fades the outer 6 source texels to exactly 0** (with the fade
    repeated on mips) so the glow does not end in a straight cutoff line at the shadow grid border (l 33–39, 58–66).
    The bloom around neon is narrower/harder when taps are not scaled with SSAA (l 26–30). Additive glow must be
    drawn after SSAO/contact shadows and not multiplied by them; body and underglow footprint excluded (§3.2 claim 7).
30. **Current 2-5 Racer underglow.** `EffectFx.Underglow` draws two radial sprites: a soft falloff `pow(1-dist,1.7)`
    and a bright core `pow(1-dist,2.2)*1.1 + .35` near `dist < .28` ([EffectFx.cs:17–47, 51–67](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/EffectFx.cs:17)); the sprite alpha
    reaches 0 exactly at the quad circle (`if (dist >= 1) continue;`, line 29) so there is no hard square border,
    good. It is drawn `BlendMode.Plus` in the street ([Renderer.Effects.cs:24–29](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/Renderer.Effects.cs:24)), and
    explicitly **before the car** and over the shadow ([Renderer.Frame.cs:117–119](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/Renderer.Frame.cs:117)); in the turntable preview it
    is called with `additive = false` (`SrcOver`) and drawn in `PreviewBefore` before shadow/car
    ([EffectFx.cs:88–96](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/EffectFx.cs:88)). It is a single ellipse in ground
    coordinates ([EffectFx.cs:93–95](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/EffectFx.cs:93)): there is no wheel/tyre/body occlusion mask, no
    ride-height scaling in the width formula (`rx = max(4, stock.Sx*scale*.62)`, `ry = max(2, rx*.42)`), and the core
    additive may clip saturated neon channels to 255.
31. **Audit / implementation criteria for glow.** Additive sprite must: (a) use a radial mask fading to 0 at its
    quad boundary (already true); (b) be composited in the same order in preview and street (after shadow/AO, before
    car, `Plus` blend in both); (c) be attenuated where it overlaps the tyre contact patch / under body so it does
    not tint tyres or body paint (in CPU sprite terms, mask the sprite by the car's shadow footprint or draw the
    underglow before the car and skip pixels covered by body; the current before-car order is right in street);
    (d) scale glow width/height with stance drop / ride height so lowered cars have a tighter, brighter band;
    (e) clipped-channel ratio (`max(r,g,b) >= 254`) over the glow mask must stay below a threshold (e.g. <5 % of
    coloured pixels) and outer halo must not clip. Jev fail signs: straight cutoff edge, visible rectangular/elliptical
    hard border, colour washing to white, glow visible through the body/tyres when it should be occluded, preview and
    street looking different.

### 3.9 Visual QA against the reference screenshots (adapted from overbright's matched-frame protocol)

32. **Overbright's numeric QA harness is directly reusable as a 2-5 Racer render-audit template.**
    - **Region means:** crops for car, body, rim, glass/hood are compared between original and clone frame; the
      accepted table reports deltas of ~±1 level per channel ([car-look.md l 14–38](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L14-L38)).
    - **Look rules with pass bands:** Δmean ±2.5 (R1), Δp5 ≤ +1 (R2), Δp95 ±4 (R3), ΔRMS ≥ −2 (R4), Δsaturation
      ±0.02 (R5) ([car-look.md l 147–151](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L147-L151)).
    - **Speckle metric:** mean `|gray − median 3×3|` on the paint region, used to prove flakes are not droplets
      ([car-look.md l 424–439](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L424-L439)).
    - **Glow mask metrics:** mean brightness over the glow mask and glow pixel count, before/after each layer
      ([car-look.md l 511–525](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L511-L525)).
    - **Matched camera/pose** is essential: overbright fixes car-select cameras and compares pixels in the same pose
      ([car-look.md l 14–20](https://github.com/j0braun/overbright/blob/526595b9a7dd24c18d2a3cf1786cef28dfbad7aa/docs/notes/graphics/car-look.md#L14-L20)); 2-5 Racer's `CarPreview.RenderView` already takes an
      explicit `ang, elevation` and frames from the stock body so parts do not shift scale
      ([CarPreview.cs:33–65](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarPreview.cs:33)) — use stock-body framing as the fixed
      pose reference for stock-vs-kit diffs.
33. **Concrete 2-5 Racer audit protocol (implementable in `PartsSheet`/tests).**
    - **Cells:** for each sampled car render the same fixed set: stock, street kit, full kit, and single-category
      option sweeps at angles 0°, 90° (both flanks), 180°, 45° and elevation `Stack.Sq` at 320×240. Use
      `CarPreview.RenderView` with fixed `ang/elevation`; current `PartsSheet.Run` uses `CarPreview.Render` at one
      angle ([PartsSheet.cs:21–46](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/PartsSheet.cs:21)).
    - **Masks:** derive part mask = pixels differing between stock and kit cell on the same pose; glass mask from
      explicit `mode==127` rasterisation or colour/tint mask; ground contact band = pixels within 1–2 voxels below
      the part silhouette; glow mask = colored pixels outside the car silhouette/paint. Store the masks alongside
      images for Jev crops.
    - **Metrics per cell (all deterministic, CPU, no new deps):**
      1. *Paint stability:* mean ΔRGB of body-mask pixels vs stock (target ≤ ~1–2 levels for untouched panels;
         no global AO/shadows).
      2. *Seam contact:* luminance ratio across part silhouette boundary within a 1–2 px/~1-voxel band vs interior
         of the same paint; expect a dark crease (ratio < 1) or sun-facing edge lift, and no bright "halo" pixels.
      3. *Speckle:* mean `|gray − median 3×3|` in metallic/pearl paint region; compare against stock/gloss baseline
         (fail if metallic adds isolated high-contrast dots, e.g. > 1.5× gloss baseline).
      4. *Symmetry:* mean abs difference between left-flank and mirrored right-flank part masks at 90°/270°.
      5. *Decal containment:* count decal/vinyl-coloured pixels inside the glass/lamp mask (must be 0) and outside
         body panels (must be 0).
      6. *Tint readability:* glass region mean luminance < body region mean luminance, and glass p95−p5 spread
         > 0 (a highlight survives); lamp tint region unchanged by tint.
      7. *Finish rank order:* at fixed paint, mean highlight lift / contrast of finishes Gloss ≥ Matte and
         Chrome > Gloss, Pearl hue shift > 0 with mean luminance within ~±2 % of Gloss.
      8. *Glow:* mean channel and area of glow mask vs baseline, clipped-pixel share, and edge profile (must decay
         monotonically to 0, no step at mask boundary).
    - **Jev rubric (image-graded) mapped to sources:** R1 grounded junction (crease dark/edge lip, §3.1–3.3);
      R2 local occlusion restraint (no whole-panel darkening, no halo; overbright/SSAO-artifacts); R3 edge highlight
      thin, sun-facing, continuous (VertexColorBaker curvature); R4 part/body material continuity or deliberate
      contrast (overbright paint-type table + MC3 hood reference); R5 decal containment/facing/AA/left-right
      symmetry (projected-material + DecalGeometry maxAngle + NFSU2 decal reference); R6 finish stability at size
      (filtered flake/speckle metric, no raindrop dots, satin/chrome no banding); R7 glass/tint readability
      (Fresnel glass + MC3 tint reference); R8 underglow bounds/additive control (neon-quality + glow metrics);
      R9 silhouette separation for same-colour parts; R10 cross-view/turntable stability (no popping speculars);
      R11 palette contrast for dark/carbon/chrome/rubber parts (overbright materials + MC3 hood reference);
      R12 no paint-finish artifacts on decals/vinyl (Forza separate vinyl material reference).

## 4. Gaps, cautions and unverified items

- **Licences.** overbright is **GPL-3.0**; use its documents/notes and shader structure as technique references,
  reimplement independently in C# and do not copy code/constants verbatim into a differently licensed codebase
  without checking compatibility. VertexColorBaker, three-projected-material, three.js and spit-e DecalGeometry are
  MIT (keep notices if code is copied). ContactShadows has no LICENSE file in the clone; treat as an experimental
  reference and reimplement the short ray-march idea. Prior v3 repos: glsl-studies MIT, Unity_Carbon_Fiber MIT,
  3dsMax-OSL-Shaders Apache-2.0, demo-2025-car-paint **no licence reported** (formula reference only).
- **No measurements on 2-5 Racer.** All thresholds (AO radius 1–2 voxels, ray counts, facing cosines 0.5/0.65,
  edge gain 8–15 %, speckle ratio 1.5×, glow clip <5 %) are proposed starting points derived from source
  descriptions and overbright's measured tables, not tuned or verified against 2-5 Racer renders.
- **Reference screenshots are older/compressed** (MC3 PS2/480p-era, NFSU2 480p, Forza 1080p) and come from the
  existing `research/customization-v3/images/ref-*` corpus; use them for qualitative rubric criteria only, not
  pixel thresholds.
- **Unverified claims:** white/silver 2-5 Racer cars' colour-based `body` mask could classify near-white lamp/trim
  texels as paintable (CarProjector.cs:126–146); workshop pane tint skip on `CarShade.cs:58–66`; exact ray cost of
  per-vertex baking on 1,241 cars (recommend cache + 12–24 rays/voxel grid instead of 64 rays against full triangle
  lists). Overbright files were read via `git show` from a shallow clone at commit `526595b`; some page ranges were
  read selectively (header/constants/key functions), not every overbright file.

## 5. Actionable for 2-5 Racer audit

Prioritised for the customization-audit polish pass; all are CPU/SkiaSharp and fit the existing pipeline.

1. **Bake `ao` and `edge` (convexity) per vertex in `CarKit.Compose`/`Builder`.** Use the existing composite voxel
   grid (`mesh.Cells`) instead of triangle lists: 12–24 rays per vertex, sphere rays within ~1 voxel for `edge`
   (convexity), hemisphere rays within 1–2 voxels for `ao` (visibility), `surfaceBias 0.05`, `rayBias 0.05`,
   `exponent 2`; store in two new float slots per vertex or in the vertex colour/mode data. Remember VertexColorBaker
   counts **misses** (1 = open), so invert to get AO. Cache with the composite mesh.
2. **Add the post-raster AO/contact pass in `CarProjector.Project` before `Resolve`.** After the triangle loop, run
   an 8–12 tap golden-spiral AO on the existing 3× depth buffer (`Depth[size*size]`), radius ~1.5 voxels capped at
   6–12 final pixels, bias 0.15, strength ~0.6; optionally derive normals from depth slopes. Multiply only covered
   surface samples (skip glass/lamp/body-emissive pixels and never darken additive glow); target <1–2 % change on
   untouched flat panels and clearly visible 1–2 voxel dark crease under spoilers/bumpers/skirts. If simpler: add a
   light-direction ray-march (ContactShadows style) from mesh builder voxels.
3. **Shade seams with `ao` × diffuse + `edge` × sun-facing highlight.** Multiply the existing `light`/ambient term
   in `CarProjector.Project` by interpolated `ao`; add `edge * max(0,dot(n,L))` additive lift on part/body edges
   (and optional view-facing "parking-light" term). Do not use whole-face Fresnel on boxes. Verify thin continuous
   highlight, no halo, local crease only.
4. **Upgrade the projector-time decal system** (`CarShade.Livery.cs`): add projector-box bounds (q/r/depth),
   facing-normal clip (`|ny| >= 0.5` side, `nz >= 0.65` top), one-sample AA coverage in `(q,r)`, material-class
   exclusions (no glass/lamp/workshop pane/trim), and mirror-consistent left/right QA. Keep pixel-time colouring;
   no geometry decals needed. Test the NFSU2 hood-decal reference case: decal within panel, zero pixels on glass/lights.
5. **Glass/tint:** pass interpolated `sky` into `CarShade.Pixel`, replace brightness-only `sheen` with Schlick
   Fresnel `F = .04 + .96*(1-eye)^5` blending toward the sky/reflection term (scaled ~0.5*F), keep tint opacity
   `k`, keep lamp exclusion and make workshop panes respect tint. Add a glass/body contrast + highlight-presence
   test using the MC3 tint reference as rubric.
6. **Recalibrate finishes in `CarShade.Finished`:** replace metallic sparse glint (`h > .985`, +45) and hash grain
   with footprint-aware filtered mean glint (`~0.072*(r·l)^3`, ±40 % spread, ±1 % grain, two-octave LOD fade) so
   metallic has no isolated "raindrop" dots at 320-px cell or turntable scale; make pearl luminance-neutral with
   `(1-eye)^3*0.45`; align matte/satin/chrome/candy/pearl parameter response with the overbright table; stop
   applying metallic flake/pearl to vinyl/decal pixels, or add a separate vinyl finish parameter (Forza reference).
7. **Under glow:** draw additive (`Plus`) after shadow/AO and before the car in both street and turntable preview
   (`PreviewBefore` currently passes `additive=false`); mask out body/tyre contact; scale ellipse with stance drop
   and ride height; add a check that glow pixels do not clip channels or show a hard boundary; keep glow out of AO
   darkening.
8. **Material/palette contrast:** ensure carbon/dark/steel/chrome/rubber kit parts have distinct light-material
   response (not just a tinted body pixel): e.g. carbon gets twill anisotropy/darker diffuse, chrome gets strong
   sky/sun contrast, rubber/trim stays matte; verify in tyre/rim/hood kit tests that same-colour parts still read
   and contrasting parts separate from body paint without becoming floating dark boxes.
9. **Encode the deterministic render-audit harness + Jev rubric R1–R12** in `PartsSheet`/headless tests: matched
   stock-vs-kit crops at fixed angles, paint-stability Δ, seam-band crease/edge metric, speckle metric, left/right
   symmetry, decal-in-glass count (must be 0), tint contrast/highlight, finish rank order, glow mean/area/clip,
   and furnish Jev with the 320-px cells plus mask overlays and the five reference screenshots cited in §3.
