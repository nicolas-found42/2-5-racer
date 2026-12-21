# Awesome-list scout: rendering, shaders and visual polish for procedural car parts

Slug: `lists-rendering`. Date: 2026-12-20. Scope: scout awesome lists for rendering, shaders, game
graphics programming, paint/material rendering, decals, ambient occlusion/shadowing, outlines and
visual polish, then extract concrete, implementable techniques for making additive procedural parts
blend into a low-poly, flat-shaded car body. Research only: no code, build, test or git state changed.

Method: list READMEs were downloaded from `raw.githubusercontent.com` into the scratch folder
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-lists-rendering/` and read or
grep'd. Repository metadata (stars, last push, licence, default branch) came from `gh api repos/<owner>/<repo>`
on 2026-12-20 (point-in-time snapshot). "Opened" below means I read the README, article text or repo
source lines named; "list entry only" means I saw only the list's link/text and repo metadata, not the
project's code (**unverified**). Prior pass `research/customization-v3/lists-rendering.md` already
catalogued 12 general graphics lists and PBR car-paint shader repos; this pass prioritises list entries
that address *seam blending* (contact shadow, AO, curvature/bevel, edge/outline shading, decal
conforming, glass/tint, specular AA, dithering, glow).

## 0. Current implementation facts used for grounding

1. `CarProjector.Project` is an orthographic CPU rasteriser supersampled 3× and resolved with a tent
   filter; per vertex it computes `light = max(0, -.35nx - .38ny + .86nz)`, N·V `eye = ny*up + nz*sq`,
   a `sky` horizon ramp and a Blinn-style `sun = pow(max(0, 2*eye*NdotL + ...), 32)`, then interpolates
   `gloss`, `light`, `sky`, `eye` and three colour channels per pixel
   ([CarProjector.cs:59-74](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:59),
   [CarProjector.cs:83-154](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:83)).
   There is **no AO, no per-pixel curvature/bevel term and no contact occlusion between parts and body** in
   the shading path; the only shadow is the car's voxel footprint pushed sideways as a flat black bitmap
   ([CarProjector.cs:202-222](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:202)).
2. Additive parts are built as **flat-shaded triangles in boxes/lofts/tubes** with a constant normal per
   face and per-face colour `Shade(rgb, k)` plus a per-material `Gloss` and `Flags`
   ([CarKit.Mesh.cs:22-27](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:22),
   [CarKit.Mesh.cs:33-56](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarKit.Mesh.cs:33)).
   Because flat faces share no smoothing, a bolted-on part meets the body as a hard lighting jump with
   no soft occlusion in the crease.
3. Body/glass/vinyl/tint are recoloured per pixel in `CarShade.Pixel` from car-space position and normal;
   finishes (metallic grain+glints, pearl hue-shift, matte, satin, chrome, candy, colour-shift) are applied
   in `CarShade.Finished` to the already-lit luminance, with hash grains keyed at 2–3 voxels
   ([CarShade.cs:42-90](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:42),
   [CarShade.cs:92-132](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.cs:92)).
   Glass currently adds `sky * (0.045 + 0.05*ch) * 255` per channel ([CarProjector.cs:116-122](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarProjector.cs:116)).
4. Vinyls, second vinyl, decal and race number are 2D patterns in height-normalised per-face coordinates
   (side/top/end) at pixel time; the decal is an alpha mix `MixRgb(rgb, DecalRgb, DAlpha)` with no
   normal-facing clip beyond face selection
   ([CarShade.Livery.cs:105-136](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs:105),
   [CarShade.Livery.cs:151-175](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Render/CarShade.Livery.cs:151)).
5. Review artefacts are produced by `PartsSheet.Run` as a grid of stock / StreetKit / FullKit renders
   (`--parts`), one row per car, rendered through `CarPreview.Render`
   ([PartsSheet.cs:7-46](/Users/nicolas/Documents/github/2-5-racer/csharp/src/Racer.Game/Platform/PartsSheet.cs:7)).

## 1. Lists traversed

| # | List (URL) | Stars | Last push (UTC) | Licence | Sections actually read | What it yielded |
| ---: | --- | ---: | --- | --- | --- | --- |
| 1 | [Graphics-Programming-Virtual-Meetup/resources](https://github.com/Graphics-Programming-Virtual-Meetup/resources) | 261 | 2026-03-15 | CC0-1.0 | Rasterization, Software Rasterization, Shadow, Ambient Occlusion, Reflection, Transparency, Ray Marching/SDF, Line/Edge/Outline, Dithering, Voxel/Sprite Rendering, PBR, Textures, Bindless/Decals | Best single list for core shading building blocks: SSAO/GTAO papers, SSAO-artifacts post, 5-ways-outline article, blue-noise soft shadows, SDF soft shadows, dithering-for-banding, decals-in-deferred article. |
| 2 | [shlomif/awesome-graphics-programming](https://github.com/shlomif/awesome-graphics-programming) | 18 | 2022-12-18 | CC0-1.0 | Graphics Techniques: Normal Mapping, Shadow, AO, Reflection, Transparency, Ray Marching/SDF, Outline, PBR, Shader Programming | Older sibling of list 1 (shared entries); adds nothing new on materials, confirms the same core article set. |
| 3 | [JohnClarking/CoolEngines](https://github.com/JohnClarking/CoolEngines) | 114 | 2022-09-07 | GPL-3.0 | PostProcessing (AA, Bloom, Tone Mapping), Material/Shade Model (BSDF, SVBRDF), Stylize (NPR, Low Poly, Voxel), Transparency, VFX | Gives the effect/technique *repo* layer: SpecularAA, CMAA2/SMAA, Kawase light-streak bloom, bloom repos, toon/NPR families, low-poly flat shader, voxel magicavoxel shaders. |
| 4 | [Gforcex/OpenGraphic](https://github.com/Gforcex/OpenGraphic) | 2,295 | 2026-10-19 | none reported | Diffed against CoolEngines: Rendering Design, GI Collection, PostProcessing, Material/Shade, Stylize (NPR/Low Poly), VFX, Tools | Superset of CoolEngines with additional GI/AO/shadow and NPR entries (VXAO, aobaker, VertexColorBaker, capsule shadows, more toon pipelines). |
| 5 | [killop/anything_about_game](https://github.com/killop/anything_about_game) | 4,310 | 2026-12-15 | Apache-2.0 | Grep across headings and graphics/shader/effect sections: Glass, Rimlight, Outline, Decal, Ambient Occlusion, Shadow, MatCaps, Toon, Bloom | Richest index of practical effect implementations: ContactShadows, BNAO, aobaker, XeGTAO/ASSAO, Capsule AO LUT, VXAO, deferred screenspace decals article, kDecals, AirSticker, Normal Smoother, KinoBloom. Mostly Unity-oriented. |
| 6 | [naranyala/awesome-threejs-vfx](https://github.com/naranyala/awesome-threejs-vfx) | 8 | 2026-11-22 | none reported | Shaders & Materials, Post-Processing, Lighting, Geometry & Meshes, Toon/NPR/Stylized, Articles & Tutorials | Web/Three.js counterpart: lygia shader library, projected material/DecalGeometry links, toon outline repos, Kuwahara/feedback effects, blog/article sources. Small but current and on-topic. |
| 7 | [dawdle-deer/awesome-learn-gamedev](https://github.com/dawdle-deer/awesome-learn-gamedev) (queried via `notpresident35/awesome-learn-gamedev`) | 3,658 | 2026-12-19 | CC0-1.0 | Programming > Graphics; Technical Art; Shaders; VFX | Learning path rather than technique catalogue: Render Hell, graphics programming megalist, Catlike Coding, Cyanilux shader breakdowns, RenderDoc. Useful for "how to audit" / debugging resources, not formulas. |
| 8 | [MariusRatzka/awesome-computer-generated-images](https://github.com/MariusRatzka/awesome-computer-generated-images) | 8 | 2023-07-30 | CC0-1.0 | Contents, intro, tutorials, projects/repositories, papers | Mostly shader-art/learning links (Book of Shaders, Shadertoy, tinyrenderer, PBRT); no car/material or seam-blending entries. Noted for completeness. |

**Headline finding:** the generic lists (1–2, 7–8) index *foundations*; the effect indexes (3–6) contain
a dense, practical seam-blending toolkit that the previous pass did not extract — **vertex-baked AO +
curvature** (`VertexColorBaker`), **contact shadows** (`ContactShadows`), **screen-space AO families**
(XeGTAO/ASSAO/NNAO, plus the "Know your SSAO artifacts" checklist), **capsule AO shadows** and a
**SpecularAA** demo — none of which is car-specific, but all of which map onto a per-pixel CPU rasteriser
that already has a depth buffer, interpolated normals and flat-shaded procedural parts. There is still
**no awesome list with a dedicated "blending cosmetic parts into a body" or car-paint section**; all
candidates below are general rendering techniques adapted by hand.

## 2. Ranked candidate table

Ranking favours: (a) directly addresses a visible seam-defect class in 2-5 Racer (contact darkening,
hard-edge break, decal misfit, aliasing/banding, glow washout), (b) licence clarity, (c) cheapness to
implement inside `CarProjector`/`CarKit`/`CarShade` without external libraries.

| # | Technique / candidate | Found via list | Primary source (URL) | Licence; stars (2026-12-20) | Source opened? | Fit to 2-5 Racer & criterion to borrow |
| ---: | --- | --- | --- | --- | --- | --- |
| 1 | Vertex colour baker: bake AO + curvature into mesh vertex channels for hard-surface assets | #4 OpenGraphic GI; #5 killop AO | [Fewes/VertexColorBaker](https://github.com/Fewes/VertexColorBaker) | MIT; 121 | README fully opened | **Highest-value blend fix.** Bakes per-vertex AO (hemisphere ray average, max distance, ray bias, exponent) and curvature (sphere rays, convex/concave range, max distance) as post-process for procedural hard-surface meshes. Borrow the *parameters* as audit criteria: concave crease = dark AO, convex edge = bright curvature highlight; a part that meets the body must darken in the crease and catch a bevel highlight on its leading edge. |
| 2 | Contact shadows: screen-space ray-march along light using depth/rejection thickness | #5 killop Shadow | [keijiro/ContactShadows](https://github.com/keijiro/ContactShadows) | none reported (Unity example content, README grants free use); 294 | README fully opened | Directly about "filling gaps between objects and shadows caused by shadow bias". `CarProjector` already has a float depth buffer at 3× resolution: march each visible sample toward the sun in depth space to darken the body under a spoiler/bumper/skirt. Audit criterion: no light leak/halo between a part and the body; cap shadow length via rejection depth so contact stays local. |
| 3 | SSAO / GTAO: depth-buffer hemisphere occlusion with spatial blur & bent normals | #1 GPM AO; #5 killop AO; #4 OpenGraphic | [GameTechDev/XeGTAO](https://github.com/GameTechDev/XeGTAO), [GameTechDev/ASSAO](https://github.com/GameTechDev/ASSAO), press article [Know your SSAO artifacts](https://mtnphil.wordpress.com/2013/06/26/know-your-ssao-artifacts/) | MIT; 902 and 257; article unlicensed | XeGTAO README opened; SSAO-artifacts article opened (first half) | GTAO is the radiometrically-correct AO integral with an integrated spatial denoise, optional directional/bent-normal component and temporal accumulation; ASSAO is the adaptive cousin. The artifacts article says SSAO is often over-done and prefers baked per-vertex AO, and walks through depth-resolution/hemisphere artifacts. Borrow: sample count + radius + power as review levers; prefer *cheap local AO in creases*, not global darkening; avoid screen-edge/depth-discontinuity halos. |
| 4 | Baked AO / bent normals for low-poly meshes | #4, #5 | [Fewes/BNAO](https://github.com/Fewes/BNAO), [prideout/aobaker](https://github.com/prideout/aobaker) | MIT; 571; public domain (README); 253 | Both READMEs opened | BNAO bakes AO or bent normal maps from low-poly geometry, notes bent normals store "direction of least occlusion" and can occlude reflections better than scalar AO; aobaker raytraces AO maps with `--nsamples` (default 128) and `--gbuffer` diagnostics. Borrow as offline QA/reference generator and as evidence that AO must be *computed* for every car/part combination, not faked with a global tint. |
| 5 | Curvature/bevel highlights via rim Fresnel + baked curvature | #5 killop Rimlight; #1/#2 GPM Outline | [AdultLink/Rimlight](https://github.com/AdultLink/Rimlight) + [5 ways to draw an outline](https://alexanderameye.github.io/notes/rendering-outlines/) | MIT; 250; article repo no licence | Rimlight README opened; outline article opened (Rim Effects + Vertex Extrusion sections) | Rimlight fakes edge light via Fresnel; the outline article gives the explicit formula `pow(1 - saturate(dot(N,V)), P)` and warns it "breaks down for objects like cubes ... with sharp edges", causing uneven line widths. On a flat-shaded voxel car, a pure Fresnel rim on cube faces will highlight whole flat panels or fail at creases — so use *curvature baked per vertex* (#1) or thin geometric bevel strips for bevel highlights, and reserve Fresnel for soft rounded parts only. |
| 6 | Outline / edge shading for readability | #1/#2 GPM Outline; #6 threejs-vfx; #5 killop Outline | [5 ways to draw an outline](https://alexanderameye.github.io/notes/rendering-outlines/); [OmarShehata/webgl-outlines](https://github.com/OmarShehata/webgl-outlines); [JasonMa0012/OutlineNormalSmoother](https://github.com/JasonMa0012/OutlineNormalSmoother) | article site no licence; webgl-outlines MIT (417); normal-smoother MIT (97) | Article sections opened; both READMEs opened | Post-process outlines from normal+depth buffers; hard-edge outlines need smoothed "outline normals" stored in vertex colour ("solves the problem of Toon Outlines breaking at hard edges"). For 2-5 Racer this is the diagnostic that flat-shaded creases split outlines/gradients; useful as an *optional* subtle inner-edge darkening to separate kit parts from body, not as a cartoon outline everywhere. |
| 7 | Decal projection systems: projected material, decal geometry, mesh-generated stickers | #6 threejs-vfx; #5 killop Decal; #1 GPM Bindless/Decals | [marcofugaro/three-projected-material](https://github.com/marcofugaro/three-projected-material), deferred screenspace decals article ([martindevans](https://martindevans.me/game-development/2015/02/27/Drawing-Stuff-On-Other-Stuff-With-Deferred-Screenspace-Decals/)), [Kink3d/kDecals](https://github.com/Kink3d/kDecals), [AirSticker](https://github.com/CyberAgentGameEntertainment/AirSticker) | MIT; 713; article n/a; MIT; 536; MIT; 335 | Projected-material README, decals article (first ~third), kDecals & AirSticker READMEs opened | Confirms the three families (conforming mesh, screen-space/GBuffer projection, project-from-camera material) and their classic failure modes: z-fighting on conforming sheets, needing depth bias; screen-space needs GBuffer normals/depth. For 2-5 Racer's pixel-time planar decal, borrow the acceptance criteria: clip by projector box and facing normal, blend in car-space so it conforms across every body, alpha only where the surface faces the decal plane, no bleed across creases/part seams. |
| 8 | Specular AA: normal-map filtering to suppress specular aliasing | #3 CoolEngines PostProcessing | [TheRealMJP/SpecularAA](https://github.com/TheRealMJP/SpecularAA) | MIT; 94 | README opened (title line only) | Directly relevant to the metallic finish hash + `pow(...,32)` sun on 33-px sprites: high-frequency flake/grain aliases into flickering sparkle. Criterion: metallic flakes/glints must be stable across turntable frames and vanish or average out at sprite scale, not strobe. |
| 9 | Dithering to hide gradients/banding | #1 GPM Dithering | [Dithering on the GPU](http://alex-charlton.com/posts/Dithering_on_the_GPU/) and [Anisoptera banding with dithering](https://www.anisopteragames.com/how-to-fix-color-banding-with-dithering/) | articles | First article opened (~first third), second **unverified** | The article explains quantization introduces per-pixel error and banding at small steps. Relevant to 8-bit AO falloff, underglow halos and tinted chrome gradients on small sprites: add ordered/hash dither of ±0.5 LSB before quantizing smooth darkening/glow terms. |
| 10 | Capsule / analytic soft shadows and AO | #5 killop AO & Shadow; #4 OpenGraphic | [ConeSphereOcclusionLUT](https://github.com/knarkowicz/ConeSphereOcclusionLUT), analytic soft shadows (store link), [Unity-Capsule-Shadows](https://github.com/frostbone25/Unity-Capsule-Shadows) | LUT repo licence not checked; capsule-shadows WIP | **List entry only (unverified)** | Alternative to SSAO for wheel/tyre/arch occlusion: precompute a cone-sphere AO LUT and shade capsule proxies (wheel, tyre, mirror, exhaust). Borrow the idea of analytic capsule occlusion as a cheap way to ground wheels in arches without a full AO pass. |
| 11 | Bloom / emissive glow for underglow and lamps | #3 CoolEngines Bloom; #6 threejs-vfx Post; #5 killop bloom | [Unity_StarGlow (Kawase light-streak)](https://github.com/XJINE/Unity_StarGlow), [SE-Natural-Bloom-Dirty-Lens](https://github.com/sonicether/SE-Natural-Bloom-Dirty-Lens), [keijiro/KinoBloom](https://github.com/keijiro/KinoBloom) | per-repo licences not all checked | **List entry only (unverified)**; prior report `customization-v3/lists-rendering.md` §3.6 already extracted bloom parameters | Underglow needs an additive halo that (a) stays below the tyre/body silhouette brightness so it does not wash out paint, (b) scales with `CarShade.Neon` colour and ride-height/drop, (c) reads on dark ground only. Prior report's CPU recipe (bright-pass + small Gaussian, or radial falloff) plus dither (#9) is the path; this pass adds the Kawase/star-glow entry as a cheaper wide-streak option. |
| 12 | Toon/cel shading and stepped lighting families | #3 CoolEngines Stylize; #4 OpenGraphic Stylize; #5 killop Toon | UnityChanToonShaderVer2, MToon, Wind-Waker-Shader, FlatShader ([cjurjiu/FlatShader](https://github.com/cjurjiu/FlatShader)), Kuwahara example | FlatShader Unlicense (10); others per-repo | FlatShader README opened; rest **list entry only (unverified)** | Wind-Waker two-threshold ramp with blurred gradient, stepped PBR toon, Kuwahara filter (threejs example). Not recommended to reskin 2-5 Racer as cel-shaded, but the *two-threshold ramp* is a good audit reference for light falloff on parts: check that hood/skirt parts don't fall into a second unrelated lighting band. |
| 13 | Matcaps for chrome/metal reads | #5 killop MatCaps | [nidorx/matcaps](https://github.com/nidorx/matcaps) | not checked | **List entry only (unverified)** | Matcap-style sphere-map lookup is an alternative to procedural sky for chrome/rim faces, but conflicts with per-car paint finishes; low priority — only if chrome/rims look flat. |
| 14 | GPU Gems 20 texture bombing / SDF soft shadows / OIT transparency | #1 GPM | GPU Gems Ch.20; iq `rmshadows`; LearnOpenGL OIT; Pixar Compositing | books/articles | **List entry only (unverified)** | Supporting references: texture bombing for breaking up repeated carbon weave; SDF soft-shadow formula for procedural creases; OIT/Pixar compositing as the correctness reference for glass layers. Not first-pass work. |

## 3. Notes on the top techniques (with exact formulas/criteria)

### 3.1 Baked AO + curvature per vertex (VertexColorBaker, MIT)
Source: <https://github.com/Fewes/VertexColorBaker> README, opened fully.
- README: a Unity AssetPostprocessor that bakes AO and curvature into mesh vertex colour channels,
  "mainly intended for mid-poly workflows and procedural hard surface shaders."
- Curvature: "For every vertex, rays are fired inside a sphere and the result is used to approximate
  the curvature." Parameters: `Sample Count`, `Surface Bias` (offsets ray origin along normal to prevent
  self-occlusion), `Curvature Max Distance`, `Curvature Range` (remaps to concave-only or convex-only).
- AO: "For every vertex, rays are fired inside a hemisphere and the average of the ray hits determine
  the final occlusion value." Parameters: `Occlusion Max Distance`, `Occlusion Ray Bias`, `Occlusion
  Exponent` (darken/brighten the occlusion curve).
- Limitation stated: each mesh is baked separately, so meshes "cannot receive occlusion from each other".
- 2-5 Racer mapping: CarKit parts are built per car into one mesh with the body, so a bake over the
  *combined car+part mesh* (or a voxel-occupancy query around each part vertex) can include cross-part
  occlusion. Concretely: for every vertex of a part (and body near parts), cast N rays in the hemisphere
  against the assembled mesh/voxel occupancy within `Occlusion Max Distance` ≈ 1–2 voxels; store
  `ao` in the vertex; cast rays in a small sphere for `curvature`, store `convex` highlight weight.
  Shader: multiply the existing `light`/ambient term by `ao`; add `rim * convex` to modulate the
  `gloss`/`sun` term. No new passes at render time.
- Audit criterion to borrow: **crease darkness and edge highlight must exist on both sides of every
  part–body junction and scale with how deeply the part is recessed/blended** (a 0.5-voxel lip gets
  almost none; a deep bumper cut gets strong AO + a thin convex highlight on the outer edge).

### 3.2 Contact shadows (keijiro/ContactShadows) + SSAO/GTAO
Sources: <https://github.com/keijiro/ContactShadows> README (opened); <https://github.com/GameTechDev/XeGTAO>
README (opened); <https://mtnphil.wordpress.com/2013/06/26/know-your-ssao-artifacts/> (opened, first half).
- ContactShadows README: "used to fill gaps between objects and shadows that are caused by shadow
  bias. It uses a screen-space ray tracing technique to determine regions of shadows more precisely
  than shadow mapping." Three controls: `Rejection Depth` ("controls the thickness of shadows ...
  average thickness of the objects in the view"), `Sample Count`, `Temporal Filter`; limitation:
  directional lights only, hard-edge artifacts in worst cases. That is a precise description of the
  failure our part-to-body contact currently has: a part hovering 1–2 voxels off a panel gets a hard
  lighting step with no darkening underneath.
- XeGTAO README: MIT HLSL implementation of Jimenez et al. 2016 GTAO; uses a radiometrically-correct
  AO equation, integrated spatial denoise filter, optional directional GTAO (bent normals/cones),
  TAA temporal accumulation. ASSAO README (metadata only) is the adaptive alternative.
- SSAO-artifacts post: describes SSAO basics (depth+normal maps → noisy occlusion term → depth-aware
  blur → multiply ambient lighting); criticises over-done SSAO ("helps distinguish shapes but can
  be unrealistic"); says the author preferred "a baked in per-vertex ambient occlusion term which
  provided a better look at almost no cost". Names depth-resolution and hemisphere sampling artifacts.
- Mapping for 2-5 Racer: `CarProjector` already stores `depth[size*size]` at 3× resolution and has
  interpolated normals/normal-per-vertex. Two cheap options:
  1. **Offline bake in the mesh builder** (recommended alongside #3.1): ray-march the voxel occupancy
     / triangle BVH from each vertex toward the sun's `(-.35,-.38,.86)` direction for a hard contact
     term: `occluded = any voxel hit within 3 voxels along L`, multiply the `light` term.
  2. **Screen-space contact darkening inside `Project`**: after z-buffer fill, for each covered sample
     with a concave crease (normal perpendicular-ish to light and a nearby depth discontinuity), sample
     3–5 points along the screen-space light direction; accumulate `ao = 1 - sum(k_i * step(z_i < z - bias))`.
  - Audit criteria: no glowing crease line where a part meets the body; occlusion must stay local
    (falls off within ~1–2 voxels); reject halos on silhouette edges (rejection-depth check) and
    noisy salt-and-pepper darkening; do not darken whole panels (over-done SSAO warning).

### 3.3 Rim / outline / edge shading on flat-shaded parts
Sources: <https://alexanderameye.github.io/notes/rendering-outlines/> (opened: intro, Rim Effects,
Vertex Extrusion); <https://github.com/OmarShehata/webgl-outlines> README (opened);
<https://github.com/JasonMa0012/OutlineNormalSmoother> README (opened);
<https://github.com/AdultLink/Rimlight> README (opened); <https://github.com/cjurjiu/FlatShader> README (opened).
- Alexander Ameye's outline article: rim outline uses `Out = pow((1 - saturate(dot(N, V))), P)` and
  `lerp(1, smoothstep(edge1, edge2, fresnel), step(0, edge1)) * color`; it is an inner line that
  "breaks down for objects like cubes or more complex models that have sharp edges" and produces
  "lots of uneven line widths". Vertex extrusion duplicates a mesh, moves vertices along normals (or
  position) and renders a flat colour behind — needs clean/extrapolated normals at hard edges.
- webgl-outlines README: post-process outlines from depth buffer + surface-normal buffer followed by
  FXAA; compares boundary-only vs full normal/depth edge detection, and links a surface-ID follow-up.
- OutlineNormalSmoother README: "quickly and automatically solves the problem of Toon Outlines
  breaking at hard edges"; computes outline normals stored in vertex colours.
- FlatShader README: computes face normal at fragment level (derivatives) for flat shading without
  duplicated vertices — confirms flat-shaded faceted look is intentional and that per-fragment
  normal tricks are needed if any edge/rim effect is added.
- Mapping: FRESNEL-ONLY rim shading is unsuitable for flat boxy parts (entire face changes brightness
  at grazing angles). Instead: (a) geometric bevel strips on CarKit part edges with a lighter
  `Shade(rgb, 1.08–1.15)` colour or curvature-driven highlight; (b) optional subtle inner-edge
  darkening via normal/depth edge detection to separate kit parts from body; (c) if outlines are used
  at all, only as a thin controlled inner line, never a full cartoon outline (would fight the existing
  gradient-free flat style and the vinyl/paint detail at 33 px).
- Audit criteria: highlight line width constant along the part (no breaks at hard edges); bevel
  highlight on the sun-facing edge only; no bright halo wrapping whole flat faces; part silhouette
  still separable from same-colour body panel.

### 3.4 Decals and planar patterns
Sources: <https://github.com/marcofugaro/three-projected-material> README (opened);
<https://martindevans.me/game-development/2015/02/27/Drawing-Stuff-On-Other-Stuff-With-Deferred-Screenspace-Decals/>
(opened, first ~third); kDecals and AirSticker READMEs (opened).
- Deferred decals article: traditional conforming mesh decals suffer from z-fighting and need
  "fiddly depth biases to prevent flickering"; mesh extraction is complex. Screen-space decals
  modify the GBuffer (depth, normal, colour, shininess) and require a deferred renderer.
- three-projected-material README: camera acts as projector with `textureScale`, `textureOffset`,
  `cover`, and supports instancing/multiple projections — projection is onto 3D geometry, not UVs.
- AirSticker README: mesh-generated decals address limitations of URP decals with low performance
  cost; kDecals: definition/placement/rendering of projection decals with Lit/Unlit and custom
  decal shader library.
- Mapping: current implementation already projects in car-space per-face coordinates at pixel time
  (`CarShade.Livery.cs:109-136`) — no z-fighting risk because it colours the body pixel directly.
  Gaps vs primary sources: no facing clip (`dot(n, decalNormal) > threshold`) beyond selecting
  top/side/end, no projector-box bounds (pattern appears anywhere on that face), no antialiased
  edges (`Pattern`/`DecalHit` return bool with no footprint smoothing), and patterns can run across
  part seams/creases. Borrow: planar projector box bounds + facing term (as in the prior report's
  `inBox`/`facing` formula), foot-print antialias band of ~1 sample width in car-space coordinates,
  and a rule that decals stay on body panels and do not paint across glass/lights/panel gaps.
- Audit criteria: decal edges crisp but not jagged/stair-stepped at 3× resolve; no decal wrap onto
  perpendicular faces or neighbouring parts; no decal covering door seams/lights/wheel arches unless
  intended; position/scale/rotation/mirror controls match on both flanks (left/right consistency).

### 3.5 Finish / glass / tint details from the lists
- SpecularAA (MIT, README opened) exists precisely for specular aliasing from normal maps; on 2-5
  Racer, metallic grain `Hash(x*3.1,y*3.1,z*3.1)` and rare glints at `h > .985` with +45 add
  (`CarShade.cs:97-105`) are sub-pixel sparse events that will alias/flicker on turntable sprites.
  Audit criterion: metallic finish must read as smooth sheen at sprite size; sparkle only at large
  garage/turntable scale, or use coverage-correct expectation rather than per-pixel thresholds.
- Glass/tint: list #1 Transparency entries (LearnOpenGL OIT, Pixar "Compositing digital images",
  order-independent transparency series) and list #3/#4 Transparency sections are the correctness
  references for layered glass; current code tints/adds sky only and writes opaque 255 alpha for every
  sample (`CarProjector.cs:118-124`), glass recoloured in `CarShade.Pixel` by car-space glass mask
  (`CarShade.cs:55-83`). Audit criterion: tinted glass should remain distinguishable from body
  paint—retain a sky/Fresnel highlight scaled by tint darkness, keep lamp zones readable, and check
  glass does not disappear against dark backgrounds.
- Banding/dithering (#1 Dithering; article opened): ordered dither before 8-bit quantize for smooth
  AO falloff, tint gradients and underglow; audit criterion: no visible rings/banding in ambient/
  glow falloff at 2× zoom of a 320-px parts-sheet cell.
- Bloom/underglow (#3 Bloom, #5 bloom, #6 PostProcessing): the earlier `customization-v3` report
  already covers threshold/blur recipes; the new list entries are star-glow/Kawase and KinoBloom,
  neither opened, so keep them as options. Borrowed criterion regardless of implementation:
  additive glow has radial falloff, does not clip neighbouring paint channels to white, and is
  consistent with the car's shadow/occlusion (no glow through the body).

## 4. Suggested image-rubric criteria to borrow (for Jev grading)

Each item is stated so it can be judged from a rendered 320-px cell in `PartsSheet` (stock vs fitted
comparison), and mapped to the source that motivates it.

| ID | Criterion | Fail signs | Source motivation |
| --- | --- | --- | --- |
| R1 | **Grounded junction** | Part meets body with a crisp lighting jump; no darkening in crease; light leak/gap visible | ContactShadows README (fills gaps between objects); SSAO-artifacts article |
| R2 | **Local occlusion restraint** | Whole panels darkened; halo outline around part; noisy speckle | SSAO-artifacts (over-done AO); XeGTAO spatial denoise |
| R3 | **Bevel/edge highlight** | Flat box with no edge read, or rim wraps whole face inconsistently; highlight breaks at hard edges | VertexColorBaker curvature; outline article warning on cubes; Rimlight |
| R4 | **Part–body material continuity** | Additive part uses a different light/shading band than the adjacent body panel of same paint/finish | CarShade/Pixel relighting split (`CarShade.cs:48-53`; parts bypass `CarShade` body path unless painted); flat-shaded builder |
| R5 | **Decal/vinyl conformance** | Stair-stepped edges; wrap across crease; bleeds onto glass/lights/parts; asymmetric left/right | Deferred decals (z-fight/bias); projected material box/facing; `CarShade.Livery.cs` |
| R6 | **Finish stability at size** | Flickering/aliased sparkle on metallic; banding in satin/chrome gradients; matte still has specular hotspot | SpecularAA; Dithering on the GPU; `CarShade.Finished` code |
| R7 | **Glass/tint readability** | Tinted glass reads as opaque paint; lamp zones tinted over; highlight lost on dark scene | Transparency list entries; current glass sky-add path |
| R8 | **Underglow/glow control** | Neon washes out tyre/body paint to white, fails to scale with colour, or lights through body | Bloom list entries; prior `customization-v3/lists-rendering.md` |
| R9 | **Silhouette separation** | Same-colour kit part unreadable against body at 33 px, or outline/edge treatment too heavy | webgl-outlines; Normal Smoother; outline article |
| R10 | **Consistency across views** | Contact shadow/AO/edge terms flicker or pop as turntable angle changes | ContactShadows temporal-filter limitation; XeGTAO TAA note |

## 5. Gaps and unverified items

- **Awesome lists do not cover car cosmetics.** No list had sections for car paint, clearcoat,
  flake, tinted auto glass, underglow, low-poly kit blending, or car-part fitment QA. Even the best
  entries here are engine-specific Unity/Three.js/HLSL demos; adaptation to `CarProjector` is hand
  reasoning from code, not measured rendering.
- **Only READMEs/article intros opened for most repos.** XeGTAO, ASSAO, BNAO, ContactShadows, BNAO,
  VertexColorBaker, SpecularAA, kDecals, AirSticker, FlatShader, Rimlight, OutlineNormalSmoother,
  webgl-outlines: README only; their shader source was not read. Formulae quoted for the outline
  article, SSAO basics and VertexColorBaker parameters come from the opened README/text only.
- **List-entry-only / unverified:** ConeSphereOcclusionLUT, capsule shadows, KinoBloom, StarGlow,
  SE-Natural-Bloom, UnityChanToonShader, MToon, Wind-Waker, Kuwahara, Anisoptera dithering post,
  texture bombing, iq soft shadows, LearnOpenGL OIT, Matcaps. Licences of some of these were not
  checked.
- **Licence caution:** alexanderameye outline article repo reports no licence; ContactShadows is
  Unity example content (README grants free use); XeGTAO/ASSAO/BNAO/VertexColorBaker/SpecularAA/
  kDecals/AirSticker/projected-material are MIT, VertexColorBaker and others MIT, aobaker public
  domain per README, FlatShader Unlicense. The awesome lists themselves: GPM CC0-1.0, shlomif CC0-1.0,
  learn-gamedev CC0-1.0, Marius CC0-1.0, killop Apache-2.0, CoolEngines GPL-3.0 (list text; listing a
  repo does not relicense it), OpenGraphic and awesome-threejs-vfx report no licence.
- **No timing/QA experiments run** (research-only brief). Thresholds such as AO radius 1–2 voxels,
  curvature range, highlight brightness 1.08–1.15 are suggestions derived from source descriptions,
  not tuned values.

## 6. Actionable for 2-5 Racer

Prioritised for the customization-audit polish pass; all are implementable in the existing CPU
pipeline without new dependencies.

1. **Bake per-vertex AO + curvature for every assembled car (body + kit parts).** Follow
   VertexColorBaker's parameter model: hemisphere AO over ~1–2 voxels with ray bias and exponent;
   sphere-ray curvature split into concave (darkens) vs convex (highlight). Feed into `CarKit.Builder`
   vertices / `CarProjector` per-vertex attributes and multiply the existing `light` term by `ao`,
   add `rim * convex` on the sun-facing edge. This is the single biggest fix for "bolted-on box" and
   for making seam junctions read as attached.
2. **Add a local contact-shadow/occlusion term for part-to-body gaps.** Either ray-march voxel
   occupancy toward the sun direction at mesh-build time, or add an SSAO/contact pass inside
   `CarProjector.Project` using the existing depth buffer at 3× resolution (3–5 screen samples along
   light, rejection depth ≈ object thickness, spatial blur). Keep radius local; verify no halo/light
   leak at silhouettes.
3. **Add thin geometric bevel strips (or per-vertex curvature highlights) on exposed kit part edges**
   instead of Fresnel rims, because Fresnel rim shading is explicitly documented to break on cubes and
   sharp-edged models. Render bevel colour ~8–15 % brighter than the adjacent face, only on edges
   facing the sun.
4. **Tighten decal/vinyl pixel shading:** add projector-box bounds, facing-normal clip (skip faces
   turned away / perpendicular creases), and ~1-sample-width antialias coverage in car-space; keep
   decals off glass/lamps/panel gaps and mirror side coordinates consistently. Audit with both
   flanks and front/rear views.
5. **Stabilise finishes at sprite size:** for `Finish == 1` metallic, replace/lower the per-pixel
   `Hash` grain and `h > .985` glint at small sprite scales (use coverage-averaged lift, not sparse
   threshold flashes), or restrict per-pixel flakes to the large turntable/garage preview; add
   ordered dither (±0.5 LSB) on satin/chrome/AO gradients to kill banding.
6. **Make tinted glass/lamp/tint readable:** retain a tinted sky/Fresnel highlight scaled inversely
   with tint darkness and keep lamp-zone exclusion rules; verify against dark and light backgrounds.
7. **Bound underglow:** ensure neon add is a radial falloff in sprite pixels around wheel-well/rocker
   emissive pixels, is occluded by body/wheels (does not paint through the car), does not clip paint
   channels to white, and scales with ride height/colour.
8. **Encode rubric items R1–R10 in the audit protocol** (image grading + contact sheets from
   `--parts`) and extend `PartsSheet` usage with matched stock/fitted pairs and at least front, side
   and rear-quarter angles so contact darkening, bevel highlights, decal fit and glow can be judged
   side by side on random cars across body types.
