# arXiv appearance, realism and VLM-judge QA for car customization renders

Date: 2026-12-20. Agent slug: `arxiv-appearance`. Scope: **evaluation methodology** for grading 2-5 Racer
customization renders — visual realism/plausibility assessment of generated 3D content, image-based
part/assembly inspection, semantic/visual quality evaluation, computational aesthetics, paint/BRDF and
procedural decal/texture synthesis, and VLM/decision-model grading methodology. This report deliberately
complements (and does not repeat) `research/customization-v3/arxiv-appearance.md`, which covered paint
shading recipes, decal projection maths, glow and HUD/menu HCI.

All 15 core papers below were opened in this session (arXiv abstract page and/or HTML full text; saved
under scratch `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-arxiv-appearance/`).
All repo claims cite files I read.

---

## 1. Grounding in the current implementation

Facts that shape the rubric and the automated checks:

1. **A customized car is a single flat-shaded triangle soup.** `CarKit.Build` generates parts from `CarFit`
   measurements (`csharp/src/Racer.Game/Render/CarKit.cs:83-108`), `Builder.EmitTri` writes 13-float vertices
   with a per-triangle normal and no part/slot identifier (`csharp/src/Racer.Game/Render/CarKit.Mesh.cs:94-108`),
   and `Compose` concatenates body + parts + wheels into one mesh (`CarKit.cs:110-128`). There is no per-part
   label after composition, so a part-level diagnostic must either come from the requested `CarLook`/category
   or from an added ID buffer.
2. **Parts are clamped into a padded voxel envelope and contribute shadow cells.** `Constrain` clamps every
   part vertex to the padded bounds and a minimum z (`CarKit.Mesh.cs:308-331`); `Compose` rasterises the
   builder's `Boxes` into the byte shadow-cell grid (`CarKit.cs:130-149`). A part pushed past the clamp can
   flatten against the body or pad edge; a part with no box cells may cast no shadow — both are visible-fit
   defects.
3. **Rendering is an orthographic, 3× supersampled software depth-buffered rasteriser.** Visibility is
   resolved at 3× with a depth buffer (`csharp/src/Racer.Game/Render/CarProjector.cs:13,35-56,104-112`);
   normals/light are per-vertex (`CarProjector.cs:64-73`). Z-fighting or coplanar decals/parts may fail only
   at some angles/resolutions, so a single oblique view is insufficient evidence of fit.
4. **Appearance is per-pixel, with heuristics and procedural functions.** `CarShade.Pixel` recolours "body"
   pixels, glass/tint/lamp zones by brightness and car-space zone tests (`CarShade.cs:42-90`). Finishes are
   analytic rules: metallic grain+sparse glints (`CarShade.cs:98-105`), pearl hue shift (`107-109`), matte
   (`111`), satin (`112`), chrome (`113-119`), candy (`121-124`), colour shift (`125-127`). Vinyl patterns are
   functions of car-space `(u,s,t)` classified into `top`/`end`/`sideFace` by pixel normal
   (`CarShade.cs:134-176`). The rubric must check both swatch fidelity and these specific transitions
   (normal-class boundaries, grain scale, tint/lamp zone bleed).
5. **Current contact sheet is single-angle and unlabelled.** `PartsSheet.Run` lays out rows=cars and
   cols=options (or stock/street/full kit) at one supplied angle (default 2.62 rad via
   `Program.cs:18`), cell size default 320, dark background, no per-cell captions or reference stock
   counterpart (`csharp/src/Racer.Game/Platform/PartsSheet.cs:11-50`). It is a good sampling substrate but
   not yet a multi-view or counterfactual grader.

---

## 2. Ranked summary table

Rank = usefulness for designing/calibrating a Jev-based car-customization image rubric.

| # | arXiv | Year | Short title | What we take | Adopt |
| ---: | --- | ---: | --- | --- | --- |
| 1 | [2607.10826](https://arxiv.org/abs/2607.10826) | 2026 | 3D-DefectBench | Binary defect taxonomy, 6-view RGB grid, rubric-guided checklist, severity flags, macro MCC | **high** |
| 2 | [2606.18451](https://arxiv.org/abs/2606.18451) | 2026 | Cross-Model VLM-Judge Protocol | Fixed render rig, two judge families, swap-order consistency correction, κ; cheap proxies fail | **high** |
| 3 | [2508.05609](https://arxiv.org/abs/2508.05609) | 2025 | Hi3DEval | Object/part/material hierarchy; floating parts, seams, shading artifacts, material plausibility | **high** |
| 4 | [2609.13146](https://arxiv.org/abs/2609.13146) | 2026 | SNAP3D | Part contact/penetration metrics IVR/IPR + gravity stability thresholds | **high** |
| 5 | [2611.12524](https://arxiv.org/abs/2611.12524) | 2026 | EditJudge-Bench | Synthetic factual/counterfactual audit of VLM judges; prompt-format sensitivity, spatial blind spots | **high** |
| 6 | [2610.00994](https://arxiv.org/abs/2610.00994) | 2026 | VIEScore2 | 16×16 grid defect localization + score in one pass; grid IoU/Dice | **high** |
| 7 | [2504.18509](https://arxiv.org/abs/2504.18509) | 2025 | Eval3D | Probe-consistency evaluation; pixel-wise normal vs. rendered-normal geometric consistency (23° threshold) | **high** |
| 8 | [2509.23841](https://arxiv.org/abs/2509.23841) | 2025/2026 | T23D-CompBench / Rank2Score | Sub-dimensions: geometry loss/redundancy/roughness; floating fragments; 3D authenticity | **high** |
| 9 | [2504.00938](https://arxiv.org/abs/2504.00938) | 2025 | AI Judges in Design | Statistical protocol for expert-equivalence of VLM design judges (ICC, TOST, Bland–Altman, Jaccard) | **high** |
| 10 | [2604.07413](https://arxiv.org/abs/2604.07413) | 2026 | FORGE | Assembly/workpiece verification with MLLMs; fine-grained "wrong model number" errors; give reference spec | medium-high |
| 11 | [2512.18953](https://arxiv.org/abs/2512.18953) | 2025/2026 | Symmetry Matters | Normalized Chamfer symmetry score NSCD; symmetry-aware audit catches defects standard metrics miss | medium-high |
| 12 | [1912.01067](https://arxiv.org/abs/1912.01067) | 2019/2020 | Bayesian Procedural Material Estimation | 3-lobe metallic paint recipe; plausible parameter sets by rendering match | medium |
| 13 | [2501.18623](https://arxiv.org/abs/2501.18623) | 2025 | VLMaterial | Procedural materials as programs; style loss, SWD, CLIP cosine evaluation | medium |
| 14 | [2504.06620](https://arxiv.org/abs/2504.06620) | 2025 | InstantSticker | RVW warp metric; decal needs albedo + local shadow + reflection decomposition | medium |
| 15 | [2401.05593](https://arxiv.org/abs/2401.05593) | 2024 | Reverse Projection | Local-space projective decals/painting on 3D assets; personalization pipeline context | medium |

**Briefly noted (opened, not full entries):** DB-3DME ([2606.10142](https://arxiv.org/abs/2606.10142)):
2,619 meshes rated on Geometry and Prompt Adherence; visual encoding is a key factor for VLM alignment;
report Exact-Match, Within-One, Pearson. Cyc3D ([2608.28080](https://arxiv.org/abs/2608.28080)):
cross-view identity coherence plus mesh/UV usability; failures hidden by one perceptual score. AnomalyGPT
([2308.15366](https://arxiv.org/abs/2308.15366)): LVLM anomaly detection with simulated anomalies; 94.1
image-level / 95.3 pixel-level AUC on MVTec-AD with one normal shot. RubricRL
([2511.20651](https://arxiv.org/abs/2511.20651)): decompose into per-criterion rubric checks with adaptive
weights. State-Conditional Invariance ([2611.13596](https://arxiv.org/abs/2611.13596)): report
presentation stability and causal sensitivity, not one accuracy number. UltraTex
([2611.24941](https://arxiv.org/abs/2611.24941)): PBR texture metrics FID/CLIP-FID/LPIPS/CMMD/CLIP-I plus
user study. 3D Arena ([2506.18787](https://arxiv.org/abs/2506.18787)): 123,243 human votes; textured
assets beat untextured by 144.1 ELO — texture/appearance drives preference. NIMA
([1709.05424](https://arxiv.org/abs/1709.05424)): predicts a distribution of human opinion scores, not just
a mean, for no-reference photo quality.

---

## 3. Per-paper notes

### A. 3D evaluation frameworks and defect taxonomies

#### 1. arXiv:2607.10826 — 3D-DefectBench: A Controlled Factorial Study of VLM Evaluation Pipelines for Fine-Grained 3D Generation Defects
Zhenyu Zhao, Nanshan Jia, Jihyeon Je, Yifu Tang, Alvin Chan, Michael Spedden, Michael V. Palleschi, Sui Huang, Jingshen Wang, Zeyu Zheng. 2026 (v2 Oct 2026).
URL: https://arxiv.org/abs/2607.10826 · full text: https://arxiv.org/html/2607.10826

**Method.** Humans label a prompt + textured GLB mesh with a **nine-dimensional binary defect vector**:
5 geometry defects — form/surface quality, fused or incomplete parts, pose/placement mismatch, missing
parts, extra geometry — and 4 texture defects — noise/blur/grain, misplaced/overlapping texture, baked
lighting/shadow artifacts, visual-textual mismatch. Each defect also gets an optional **Major (Severe)**
toggle (except noise/blur/grain). The study crosses VLM (8 models), camera protocol (6-view oblique vs
14-view equatorial vs 14-view multi-ring), visual input (RGB, geometry-only, depth, normal) and prompt schema
(compact binary → definition-guided → rubric-guided binary → rubric-guided checklist: 3,324 → 8,176 chars)
into 84 inference designs. Views are 512×512 each, packed into one grid image (6-view → 3×2, 1536×1024).
Primary metric is macro MCC over defects (plus macro F1, bootstrap CIs clustered by asset). Results: model
choice dominates, but pipeline factors matter; **RGB is essential and the cheapest 6-view oblique RGB design
is near-optimal** (14-view or extra depth/normal channels do not help on both aspects; normal-only collapses
on texture, MCC 0.012); rubric-guided prompts help the hardest geometry defects slightly. Even the best of
12 VLMs trails trained human labelers, and **top macro MCC is only 0.150 geometry / 0.082 texture** for the
best design (c004: 6 oblique RGB + rubric-guided checklist). Binary judges recover most defects labeled
Major by humans.

**Relevance to grading car customization renders with Jev.** This is the strongest template for our rubric:
(a) one multi-view grid image per car rather than many calls; (b) per-defect binary questions with explicit
"what to count" examples instead of a single 1–10 plausibility score; (c) track severity separately; (d) treat
judge output as one component of a *pipeline* (views, prompt, model) whose calibration must be measured.
The low absolute MCC warns that uncalibrated VLM/decision judgments cannot be trusted to rank subtle defects
like "blending" without controlled tests.

**Adoptable metric/rubric.** A car-customization defect vector with binary flags + Major toggle:
`floating_or_detached`, `penetration_or_flush_failure`, `gap_or_missing_contact`, `silhouette_misalignment`,
`missing_selected_part`, `extra_or_junk_geometry`, `surface_faceting_or_noise`, `vinyl_pattern_misaligned`,
`paint_or_shadow_artifact`, `option_mismatch_vs_requested_look`. Render 6 views (4 oblique + front/rear low +
top) into a 3×2 grid, use a rubric-guided checklist prompt, and score macro MCC/F1 per defect against a
small human-labeled reference set.

#### 2. arXiv:2606.18451 — A Cross-Model VLM-Judge Protocol for Single-Image 3D Mesh Quality (and Why Cheap Proxies Fall Short)
Ali Asaria, Tony Salomone, Deep Gandhi. 2026.
URL: https://arxiv.org/abs/2606.18451

**Method.** Fixed **24-view headless render rig**; pairwise quality judgment by two independent open VLM
families (oracle Qwen2.5-VL-7B-Instruct, validation InternVL3-8B) on meshes normalized to a unit bounding box.
**Position-bias correction:** query both orders `(A,B)` and `(B,A)` and keep only order-consistent verdicts;
~26% of raw verdicts flip with presentation order (uncorrected agreement 0.333 → 0.714 after correction).
Judge families agree at 0.83 raw / **Cohen's κ = 0.66** (chance floor 0.51). Cheap proxies are weak:
geometry-validity features score 0.62 (95% CI 0.55–0.69), render-CLIP is at chance 0.48; a learned
Bradley–Terry head collapses onto a manifoldness statistic. Proxies are above chance only when geometric
defects are visibly salient, at chance on ambiguous quality calls. Recommendation: use the validated
VLM-judge protocol and do not optimize geometry/CLIP proxies.

**Relevance.** Direct evidence that (i) our Jev rubric must control presentation order whenever comparing
options (stock vs. styled, kit A vs. kit B); (ii) cross-model agreement is the reliability check; (iii)
cheap automatic checks (e.g., watertightness, bounding boxes) should be used as defect *localizers*, not as
a substitute for the visual judge.

**Adoptable metric/rubric.** Swap-and-keep-consistent pairwise check for "which of these two renders is
better attached/better blended?"; report consistency rate (fraction kept) and Cohen's κ between two judge
families or between Jev and a second VLM/human set. Use render-proxy metrics (normal-vs-RGB consistency, mesh
validity) only as flags to route a cell to human review.

#### 3. arXiv:2508.05609 — Hi3DEval: Advancing 3D Generation Evaluation with Hierarchical Validity
Yuhan Zhang, Long Zhuo, Ziyang Chu, Tong Wu, Zhibing Li, Liang Pan, Dahua Lin, Ziwei Liu. 2025.
URL: https://arxiv.org/abs/2508.05609

**Method.** Hierarchical evaluation at three levels:
- Object-level: Geometry Plausibility (GP; structural integrity and physical feasibility, **absence of
  distortions or floating parts**), Geometry Details (GD; fine-scale structure vs. noise), Texture Quality
  (TQ), Geometry-Texture Coherency (GTC; textures naturally follow shape contours and reflect geometry), and
  Prompt Alignment (PA).
- Part-level: GP and GD **per segmented part** (uses PartField segmentation), to localize collapses,
  distortions, or multi-faces hidden in holistic scoring.
- Material-subject: Details and Complexity (DC), Colorfulness and Saturation (CS), **Consistency and Artifacts
  (CA; visible seams and shading artifacts under varying lighting)**, and **Material Plausibility (MP; diffuse
  and specular effects realistically reflect the material properties)**. Uses reflectance cues/multi-lighting
  setups and a multi-agent multimodal annotation pipeline.

**Relevance.** Maps almost one-to-one to our audit needs: object-level GP (floating parts/penetration), GTC
(decal/vinyl following body contours), part-level GP/GD (per part slot: bumper, skirt, spoiler, rim), and
material CA/MP (paint finish coherence, seams where kit meets body).

**Adoptable rubric.** Grade each selected part slot separately on GP and GD, then the whole car on GTC
(vinyl/paint follows contours), CA (no seam/shading breaks at kit-body joins), MP (each finish looks like its
material: matte ≠ metallic, chrome reflects environment). Under relighting/multiple view angles, artifacts
should persist/behave consistently.

#### 4. arXiv:2504.18509 — Eval3D: Interpretable and Fine-grained Evaluation for 3D Generation
Shivam Duggal, Yushi Hu, Oscar Michel, Aniruddha Kembhavi, William T. Freeman, Noah A. Smith, Ranjay Krishna, Antonio Torralba, Ali Farhadi, Wei-Chiu Ma. 2025.
URL: https://arxiv.org/abs/2504.18509

**Method.** Evaluates generated 3D assets by measuring **inconsistency among heterogeneous foundation-model
and tool probes** across four criteria: structural consistency, text-3D alignment, semantic consistency, and
geometric inconsistency (misaligned geometry and texture). For geometric consistency it compares
analytically rendered surface normals `n_anal` with normals predicted from the RGB image `n_pred` per pixel:
`consistency = (1/N_p) Σ_p 1[arccos(n_anal · n_pred) < δ_norm]` with **δ_norm = 23°** chosen on a validation
set; errors are pixel-wise and can be back-projected to 3D to localize artifacts. Human annotations use
rankings for appearance/texture alignment and yes/no for semantic/structural consistency.

**Relevance.** Carries a directly implementable "does the painted appearance agree with the geometry?"
probe: our rasteriser already has true per-vertex normals (and could emit a normal map) and a rendered RGB
image. A decal or painted highlight that fakes curvature on a flat panel, or a door-gap shadow painted on the
wrong surface, will disagree with surface normals. Pixel-wise results also give localization masks for
human review instead of a single scalar.

**Adoptable metric.** For each custom render, render a normal buffer with the same camera; estimate or
derive an image-based normal map (or compare local shading gradient orientation) and compute the fraction of
car pixels with angular disagreement above ~20–25°; report per-part or per-region disagreement and flag
clusters >1% of car pixels. Use as a pre-check that routes suspicious cells to Jev/human review rather than
as the final aesthetic grade.

#### 5. arXiv:2509.23841 — Towards Fine-Grained Text-to-3D Quality Assessment: A Benchmark and A Two-Stage Rank-Learning Metric
Bingyang Cui, Yujie Zhang, Qi Yang, Zhu Li, Yiling Xu. 2025 (v3 Aug 2026).
URL: https://arxiv.org/abs/2509.23841 · project: https://cbysjtu.github.io/Rank2Score/

**Method.** T23D-CompBench: 3,600 textured meshes from 10 generators, 129,600 human ratings, five prompt
components / twelve sub-components. Relevant rating dimensions:
- 3D Visual Quality: Texture Clarity (TC), Texture Aesthetics (TA), **Geometry Loss (GL: holes, flattened
  regions, missing components)**, **Geometry Redundancy (GR: noisy geometry, floating fragments, boundary
  artifacts)**, Geometry Roughness (GRS: surface smoothness along edges/contours), Overall Visual Quality.
- **3D Authentic (3DA)**: realism/plausibility, **penalizing artifacts caused by symmetry or duplication
  (e.g., extra limbs) not justified by the prompt**.
- Textual-3D Alignment: object, attribute, interaction, overall alignment.
Rank2Score trains pairwise comparison with contrastive regression/curriculum learning, then fine-tunes to
mean opinion scores.

**Relevance.** Gives vocabulary for car-specific failure modes our current system can produce: floating or
duplicated parts (GR/3DA), flattened or missing parts swallowed into the body (GL), rough silhouettes from
flat-shaded boxes (GRS), and option mismatch against the requested look (attribute alignment). The
symmetry/duplication penalty is directly applicable to asymmetric doubles (e.g., a spoiler strut or exhaust
duplicated on the wrong side, mismatched left/right skirts).

**Adoptable rubric.** Add sub-scores for Geometry Loss (part clipping into body/missing sections), Geometry
Redundancy (floating fragments, stray geometry from box unions, duplicated hardware), Geometry Roughness
(faceted silhouette at 320 px and in garage), and 3D Authenticity (implausible asymmetry/duplication not
requested by the mod). Pair with attribute alignment against the requested option name/description.

#### 6. arXiv:2512.18953 — Symmetry Matters: Auditing and Symmetrizing 3D Generative Models
Nicolas Caytuiro, Ivan Sipiran. 2025 (v3 Jul 2026).
URL: https://arxiv.org/abs/2512.18953

**Method.** Audits reflection symmetry of generated 3D point clouds/shapes. Defines a **Normalized Symmetry
score based on Chamfer Distance (NSCD)**: `NSCD(P) = CD(P, R(P)) / diag(P)^2`, where `R(P)` is the
mirrored point cloud about the canonical symmetry plane `x = 0` and `diag(P)` is the object's diagonal. Shows
that models competitive under standard metrics still have a persistent symmetry gap when a symmetry-aware
protocol is applied; training on half-objects and mirroring at sampling improves geometric consistency and
visual plausibility.

**Relevance.** Car bodies and almost all bolt-on body parts (front/rear bumpers, skirts, canards, mirrored
fenders, wheels, exhaust pairs, spoilers) are expected to be bilaterally symmetric about the car's centreline.
A symmetry score catches one-sided parts, mis-sized mirror copies, asymmetric offset/camber/poke, and
duplicated-on-one-side artifacts that the eye might normalize away.

**Adoptable metric.** Compute NSCD on the union of generated part vertices after mirroring across the body
centreline `y = Yc/2` (the fitted `CarFit.Hw`/`Yc` plane): sample vertices or voxel surface of the part to
a point set, mirror, compute mean nearest-neighbour Chamfer distance normalized by the car diagonal. Report
as a percentage; also compute a left/right difference image (mirror the rendered car side-on and subtract,
masked to painted body). Flag parts whose asymmetry is not intended (e.g., single offset stripe or side
exhaust must be excluded by option metadata).

#### 7. arXiv:2609.13146 — SNAP3D: Physically Grounded 3D Parts for Assembly from a Single Image
Yu-Rou Tuan, Hao-Tang Tsui, Nicolas Ugrinovic, Kris Kitani, Xiaoxuan Ma. 2026.
URL: https://arxiv.org/abs/2609.13146

**Method.** Part-aware 3D generation with physical compatibility: removes inter-part penetration, recovers
a contact graph between neighbouring parts, introduces parameterized connectors at contact surfaces, and
optimizes connector placement/orientation/dimensions with physics-in-the-loop. Evaluation protocol:
- **IVR** (interpenetration volume ratio): total volume shared by intersecting pairs divided by total volume
  of the parts, averaged over all assemblies.
- **IPR** (interpenetrating pair ratio): fraction of part pairs that intersect at all (exact triangle
  intersection).
- **Physics stability**: drop under gravity on a ground plane (incremental potential contact kept
  intersection-free); an assembly is **stable only if intersection-free and its worst free part moves
  < 6% of object size and rotates < 10°**; **fallen if moves > 10% or rotates > 25°**. Report mean worst-part
  displacement (`Shift`). A zero-gravity check exposes residual interpenetration that causes spurious contact.
Baselines XPart/OmniPart/PartCrafter: 0–2% stable, IVR 2.98–6.40%, IPR 24.9–31.8%; SNAP3D 95% stable, IVR
<0.01%, IPR 0.5%.

**Relevance.** This gives concrete, cheap-to-compute proxies for the brief's #1 question (attached vs
floating, penetration). A cosmetic part that barely intersects the body (IPR-like pair intersection) or
hovers with no contact is exactly the failure our audit is trying to catch. We cannot run physics on every
sheet cell, but we can run the geometric contact/penetration tests and a simple "detached component"
support check.

**Adoptable metric/rubric.** For every generated part, compute in car space:
(a) **contact**: does any part triangle/box touch or penetrate the body surface (fitted TopAt/NoseX/RearX
samples) within ε (e.g., ≤0.5 voxel)? If not, mark `floating`; (b) **penetration volume ratio**: overlap
of part boxes/mesh with body cells or overlapping-part volume / part volume, flag > threshold (e.g., >5% or
parts deeper than intended); (c) **attachment support**: ray/contact check that the part has a connected
contact patch, not just one vertex; (d) for spoilers/canards/roof pieces, count support struts/mounts
touching body. For a visual tip, apply the "no visible air gap at the contact line" rule and a low-angle
view so floating is visible against the shadow.

#### 8. arXiv:2604.07413 — FORGE: Fine-grained Multimodal Evaluation for Manufacturing Scenarios
Xiangru Jian et al. 2026.
URL: https://arxiv.org/abs/2604.07413

**Method.** Manufacturing MLLM benchmark with 2D images and 3D point clouds annotated with fine-grained
domain semantics (e.g., exact model numbers). Three tasks: **Workpiece Verification (WorkVeri)**,
**Structural Surface Inspection (SurfInsp)**, and **Assembly Verification (AssyVeri)**. Error scenarios split
into coarse **Different workpiece** (wrong type, missing components) and fine **Different Model Number**
(subtle variations within the same line, e.g., screw length/thread pitch). Evaluates 18 MLLMs. Bottleneck
analysis: **visual grounding is not the main bottleneck; insufficient domain-specific knowledge is** — given
an explicit assembly specification, top models identify missing parts at 74.9–90.7% on images vs 23.3%
random. Error cases include misjudging which part has the wrong specification and **hallucinating material
properties from visual texture** (calling a metal washer "plastic/nylon").

**Relevance.** Two lessons: (1) give the judge the **expected parts specification** for the requested look
(e.g., "Front bumper style 5 = full kit with front splitter + canards; exhaust = quad round; rims = 9, size
+2, offset aggressive; finish = metallic; vinyl = flames"), rather than asking it to guess what is "right"
from the image alone; (2) fine-grained spec mismatches (rim size ±, wrong rear bumper style, single vs. dual
exhaust) and material-identity mistakes (chrome vs. steel vs. matte plastic) are the likely failure modes.

**Adoptable rubric.** Add a **specification verification** checklist: does each selected option appear as
described (count/placement/shape), and does the material appearance match its label (alloy, chrome, carbon,
matte black)? Always pass the reference list + stock side-by-side; score `spec_mismatch` separately from
`aesthetic/bad_fit`.

#### 9. arXiv:2611.12524 — EditJudge-Bench: Auditing VLM Image-Edit Judges with Synthetic Ground Truth
Jens Parslov, Marco Schouten, Dim P. Papadopoulos. 2026 (NeurIPS 2026 Evaluations & Datasets Track).
URL: https://arxiv.org/abs/2611.12524 · project: https://jenspars.github.io/EditJudge-Bench/

**Method.** 1,382 synthetic before/after image pairs rendered in Blender with parameterised edits across
**nine edit types** (removal/addition, material, lighting, camera, movement, scale, shape, articulation,
rotation), plus **factual vs. counterfactual** instruction pairs (a factual pair contains the requested
change; counterfactual changes an irrelevant property) to isolate judge perception from editor quality.
Evaluates VLM judges as binary verifiers of instruction execution. Findings: widely used VIEScore template
only **69.0% AUROC with GPT-4o**; fine-tuned judges 51.7–66.3%; **prompt formatting choices such as
image-text ordering shift performance by up to 14.1 points**; systematic blind spots on spatial edits
(rotation/shape) and subtle low-salience changes; judge rankings on synthetic benchmarks correlate strongly
with real human-preference benchmarks (ρ = 0.95 and 0.71).

**Relevance.** The cleanest template for calibrating Jev: we control our renderer completely, so we can
generate **paired ground-truth corruptions** of real customized cars (move spoiler 2 voxels off the deck;
nest bumper 2 voxels into body; hide left skirt; mirror one side; swap rim size +2; change vinyl from
present to absent; change finish from metallic to matte; shift paint to wrong colour) and measure whether
Jev/rubric distinguishes clean from corrupted, including under irrelevant changes (background colour, car
colour, camera azimuth, prompt ordering). This directly measures causal sensitivity and salience bias
without needing human labels for every image.

**Adoptable metric/rubric.** Build a small **controlled car-audit suite** (e.g., 20 assets × 8 corruptions,
factual + counterfactual) with binary ground truth; report AUROC or per-defect recall/F1; run prompt-format
ablations (image first vs text first, checklist vs scalar, labeled grid vs unlabeled) and keep the format
with the best validated AUROC. Record flip rate under semantics-preserving changes (background, view order,
tiny brightness changes).

#### 10. arXiv:2610.00994 — VIEScore2: Unified Image Evaluation with Spatially Grounded Explanations
Xianda Du, Max Ku, Weiming Ren, Zhi Rui Tam, Chunlin Ren, Ping Nie, Min-Hung Chen, Wenhu Chen. 2026.
URL: https://arxiv.org/abs/2610.00994 · project: https://tiger-ai-lab.github.io/VIEScore2

**Method.** Represents an image as an **N×N grid** (N=16 default); jointly predicts quality scores and
defect locations as sparse text cell coordinates in a single pass, with separate cell sets for visual
artifacts and semantic misalignments. Trained on 38K examples with SFT + GRPO rewards combining cell-level
Dice overlap, score accuracy, and format validity. Outputs converted by a parser into readable explanations.
On the primary suite, overall-score SRCC 0.601 vs. 0.491 for Gemini-3-Flash under matched inputs; for defect
localization it outperforms general VLMs and specialized spatial evaluators on 3 of 6 benchmarks in
per-image grid IoU and ranks top-3 on 5.

**Relevance.** If Jev receives a contact sheet or multi-view grid, asking it not only "is there a defect?"
but **"which cells of the 16×16 grid contain the defect?"** produces localization evidence we can cross-check
against expected part masks/diff masks, avoids a single opaque score, and makes review faster. Note the
paper's modest absolute SRCC (~0.6) reinforces using Jev for coarse triage/flagging plus human review on
borderline cells.

**Adoptable metric/rubric.** For each defect flag, require a sparse cell set from a 16×16 grid over the
contact sheet/view grid. Verify localization against a cheap programmatic mask (render a stock-vs-modded
difference image or part-slot bounding box); compute grid IoU/Dice and flag hallucinated defect locations
(claimed defect cells with no changed pixels) or missed locations (changed pixels with no claimed cells).

#### 11. arXiv:2504.00938 — AI Judges in Design: Statistical Perspectives on Achieving Human Expert Equivalence With Vision-Language Models
Kristen M. Edwards, Farnaz Tehranchi, Scarlett R. Miller, Faez Ahmed. 2025.
URL: https://arxiv.org/abs/2504.00938

**Method.** A statistical framework for testing whether VLM "judges" achieve **human-expert equivalence** on
subjective design ratings (here uniqueness, creativity, usefulness, drawing quality of sketches; 1–6 Likert).
Metrics/analyses used: inter-rater reliability (**Cohen's κ/weighted κ**, ICC), error metrics (**MAE/RMSE**),
**Bland–Altman** bias/consistency analysis, hypothesis tests, **Spearman's ρ**, **TOST equivalence testing**,
and **top-set overlap (Jaccard similarity at variable cutoffs)**. Decision criteria compare AI judges to
trained novices; top AI judge used text+image ICL with reasoning and met/exceeded majority novice agreement
in most metrics (6/6 runs uniqueness & creativity; 5/6 drawing quality & usefulness). Authors note that
Likert-scale correlation alone is not enough—systematic bias matters.

**Relevance.** Gives us a defensible answer to "is Jev a good grader?" for the customization audit. Instead
of only reporting average scores, calibrate Jev against a small set of human spot-checks: measure absolute
error, bias (does Jev systematically over-penalize flat shading? over-reward chrome?), rank correlation
across cars/options, and (most importantly for our audit) whether the *set* of worst cars/parts identified
by Jev overlaps the human worst set (top-set Jaccard).

**Adoptable protocol.** On a stratified sample of N≈60–100 cells with human ratings: report weighted κ/ICC
for ordinal 1–5 rubric scores, MAE and Bland–Altman bias vs. mean, Spearman ρ, top-k Jaccard overlap of
"fail" sets at thresholds (k = 10, 20, 40), and TOST equivalence with a pre-registered practical margin
(e.g., ±0.5 points on a 5-point scale). Also report Jev-vs-second-judge agreement as a cheaper proxy.

### B. Paint/BRDF, material and decal synthesis evaluation

#### 12. arXiv:1912.01067 — A Bayesian Inference Framework for Procedural Material Parameter Estimation
Yu Guo, Miloš Hašan, Lingqi Yan, Shuang Zhao. 2019/2020 (PG 2020).
URL: https://arxiv.org/abs/1912.01067

**Method.** Inverse rendering of procedural material parameters from photographs using a Bayesian
framework: differentiable procedural node graph + neural summary/image statistics, point estimates plus
MCMC posterior samples over plausible parameters (discrete and continuous). Demonstrates layered metallic
paints (plus plaster, leather, wood, brushed metal), returning a collection of plausible matches rather than
one point solution. Background detail from the prior audit report (`research/customization-v3/arxiv-appearance.md:91-108`):
three-lobe metallic model — clear coat, flakes (sparkle), and a flat "glow" lobe for internal scattering.

**Relevance.** Our eight finishes in `CarShade.cs:96-128` are hand-tuned analytic approximations of such
materials. The paper's evaluation principle applies: a material is plausible if its rendering under varied
lighting/view directions is consistent with the material class and parameter settings, not if one highlight
looks right. For Jev, test each finish across at least two camera/light directions and judge the material
class (matte, satin, glossy, metallic, chrome, pearl, candy, colour-shift).

**Adoptable rubric.** Per-finish checklist: (a) Metallic — fine scale grain + sparse glints only on lit
panels, body chroma preserved (not flat grey); (b) Pearl/Colour-shift — hue shifts smoothly with view angle,
consistent across contiguous panels, not a rainbow banding artifact; (c) Matte/Satin — highlight suppressed
appropriately, not pixelated noise; (d) Chrome — strong contrasty reflected sky/ground, still reads as
body-shaped; (e) Candy — deep saturated shadow, bright core, no washed-out edges. Reject any finish where
grain/noise looks like compression artifacts at 320 px/3× supersampling.

#### 13. arXiv:2501.18623 — VLMaterial: Procedural Material Generation with Large Vision-Language Models
Beichen Li, Rundi Wu, Armando Solar-Lezama, Changxi Zheng, Liang Shi, Bernd Bickel, Wojciech Matusik. 2025.
URL: https://arxiv.org/abs/2501.18623

**Method.** Converts procedural materials into standard Python programs and fine-tunes a VLM to generate
programs from an input image; contributes an open procedural-material dataset and LLM-based program
augmentation. **Evaluation metrics** for perceptual similarity between the rendered generated program and
the input image: **style loss** (L1 difference of VGG Gram matrices + 0.1 × L1 difference of 16×16
downsampled images), **sliced Wasserstein distance (SWD)**, and **CLIP cosine similarity**; the paper also
reports program correctness alongside these perceptual metrics (its Blender test-set table lists 0.911 for
the proposed method).

**Relevance.** Our vinyls (17 procedural functions, `CarShade.cs:134-176`) and paint finishes are procedural
textures; these are concrete, reference-based metrics if we create target look images or compare a
generated/edited preset with a reference render, and the "program correctness/executability" idea maps to
"does the pattern function produce the expected class of pattern on every car body style?" For single
images without references, use the relative taste: check `VLMaterial`-style texture statistics (Gram style
similarity between regions/views of the same car) for pattern consistency.

**Adoptable metric/rubric.** For each vinyl/preset, compare renders across two cars/views using style loss
and SWD on masked body pixels to measure whether the pattern reads consistently (not stretching or
breaking); use CLIP cosine to check the render matches the option name/description; visually verify
seamless continuity across panel-normal transitions. Thresholds must be calibrated on our own reference
set—do not import their absolute numbers.

#### 14. arXiv:2504.06620 — InstantSticker: Realistic Decal Blending via Disentangled Object Reconstruction
Yi Zhang, Xiaoyang Huang, Yishun Dou, Yue Shi, Rui Shi, Ye Chen, Bingbing Ni, Wenjun Zhang. 2025 (AAAI).
URL: https://arxiv.org/abs/2504.06620

**Method.** Decal blending via disentangled reconstruction with IBL: decomposes a stickered object into
geometry, albedo, local reflection and **shadow factor** so decals shade with the surface; uses ARAP
unfolding + local UV mapping; Disney BRDF with diffuse albedo for instant recolouring. Introduces the
**Ratio Variance Warping (RVW) metric**: variance in scaling ratios between texture-space Euclidean
distances and mesh-surface geodesic distances, to measure local geometric warping of a decal area.

**Relevance.** Our vinyls are projected as functions of car-space position (`CarShade.cs:134-176`), not
mesh geodesic UVs, so on curved or sloping panels the pattern can stretch/compress (especially on long hoods
or around wheel arches). RVW gives a principled stretch measure; instant editing also suggests the decal
must inherit body lighting/shadow (`CarShade.Pixel` already overrides paint colour while keeping/recomputing
lighting via `lt` at `CarShade.cs:50-54`). We can render a checker/dot calibration vinyl on problem cars and
visually check for stretch, skew, and mirror seams.

**Adoptable metric/rubric.** Add a test-only calibration pattern (checker stripes across hood/roof/doors)
and compute a texture-stretch ratio map (ratio of on-screen pattern spacing in two directions, or
texture-space distance vs. 3D arc-length); flag variance/RVW above a calibrated threshold. Visual rubric:
vinyl edge follows body shade (no flat sticker glow), no broken/mirrored text or stripes at panel
orientation changes, no stretched checker near bumpers/arches, pattern stays inside intended body region.

#### 15. arXiv:2401.05593 — Reverse Projection: Real-Time Local Space Texture Mapping
Adrian Xuan Wei Lim, Lynnette Hui Xian Ng, Conor Griffin, Nicholas Kyger, Faraz Baghernezhad. 2024.
URL: https://arxiv.org/abs/2401.05593

**Method.** Per the abstract and prior report notes (`research/customization-v3/arxiv-appearance.md:322-341`,
which read the full paper): a real-time projective texture mapping technique that paints decals directly
onto the texture of a 3D object using local-space maps — rasterise the model in local space to a positional
map and 3-axis normal map; a decal stamp is a transform applied in that local space, with back-face culling
and dot-product keeps; avoids per-pixel ray casting; targets low-end mobile through desktop. The paper's
context is user personalization/painting of 3D assets.

**Relevance.** Our approach is the dual (car-space analytic `Pattern()`), but the local-space formulation
explains why per-car domain masks (hood/roof/side/rear) matter and gives a clean implementation path if we
later want part-aware decals or decals that don't bleed across panel-normal changes. For evaluation, use its
normal-map/local-position probe idea to make a **part and panel mask buffer** at render time: classify each
pixel by body panel normal (top/side/end) and by nearest part slot; then verify each vinyl/pattern pixel
stays on the intended panel/part and crosses boundaries only where expected.

**Adoptable rubric/check.** Render auxiliary local-position/normal/part-ID buffers with the same camera as
the RGB car; validate that vinyl masking matches the intended panel/part domain, no decal/texture bleeds
onto glass, tires, wheels, or kit when it should be body-only, and pattern orientation is consistent across
left/right and top/side surfaces. (This is also the instrumentation needed for objective cell localization
above.)

---

## 4. Concrete Jev grading design for 2-5 Racer

### 4.1 What to feed the judge

1. **One composite grid image per car (or per car+look)** containing 6 views: front 3/4, rear 3/4, side
   (left), side (right), top-down, low front/rear (ground clearance/wheel arch fit). Cite 3D-DefectBench
   finding that 6-view oblique RGB matches denser 14-view grids and extra channels add no consistent value
   (arXiv:2607.10826 §5.4), while Eval3D and 3D Arena emphasize multi-view consistency; cars are wide/flat,
   so a side and top view add information that oblique views alone hide.
2. **A stock reference column** rendered at the same camera/lighting and the **requested look spec** (list of
   category → option name + description) in the prompt. This operationalizes FORGE's finding that domain
   knowledge/expected part specification is the bottleneck (arXiv:2604.07413) and gives attribute alignment
   (T23D-CompBench, arXiv:2509.23841).
3. **A labeled grid overlay** (row/column or 16×16 cell indices) so Jev can report defect cell coordinates
   (VIEScore2, arXiv:2610.00994). Keep the overlay consistent across all cells and record the exact prompt
   template/order (EditJudge-Bench found up to 14.1 point AUROC shift from prompt formatting/image-text
   order, arXiv:2611.12524).

### 4.2 Per-defect rubric (binary + Major, per cell)

Adapt the 3D-DefectBench taxonomy (arXiv:2607.10826) and Hi3DEval/T23D sub-dimensions
(arXiv:2508.05609, arXiv:2509.23841):

- **Geometry / fit**
  - `floating_or_detached`: visible air gap between selected part and body, hover without support/contact.
  - `penetration_or_flush_error`: part swallows into body, pokes through adjacent panels, z-fights/flattens
    against clamp bounds or body (check `Constrain` edge case, `CarKit.Mesh.cs:308-331`).
  - `missing_or_misplaced`: selected option not visible, stock part retained, wrong side/axle, asymmetric
    single part where pair expected (symmetry check, arXiv:2512.18953).
  - `silhouette_or_proportion`: part looks bolted-on, oversized/undersized for body type, bad clearance to
    wheels/arches/ground, jagged or flat-shaded silhouette where bevel expected (Geometry Loss/Roughness,
    arXiv:2509.23841).
  - `extra_junk_geometry`: stray fragments, duplicate/wrong geometry, non-option artifacts.
- **Appearance / paint / texture**
  - `paint_finish_mismatch`: finish visually disagrees with swatch/label (matte showing hard highlight,
    metallic no sparkle or grainy speckle, chrome flat grey, pearl/candy hue shift absent; rules in
    `CarShade.cs:96-128`).
  - `vinyl_pattern_defect`: pattern misplaced, stretched, broken at panel boundaries, off-centre/mirrored,
    aliased or clashing with kit; verify with RVW-style stretch and local-space mask idea
    (arXiv:2504.06620, arXiv:2401.05593; `CarShade.cs:134-176`).
  - `seam_or_shading_break`: visible seam/step/shading discontinuity where kit meets body, tint/lamp recolour
    bleeding onto trim/body, mismatched shadowing between part and body (Hi3DEval CA/MP, arXiv:2508.05609;
    tint/lamp zones in `CarShade.cs:56-90`).
  - `baked_or_fake_shading`: texture/paint shading disagrees with geometry normals (Eval3D geometric
    consistency, arXiv:2504.18509) or decal lacks appropriate local shadow.
  - `option_mismatch`: visual result doesn't match requested option name/spec (FORGE, arXiv:2604.07413;
    T23D attribute alignment, arXiv:2509.23841).
- **Holistic (optional 1–5, mainly for triage)**: overall plausibility / would this look right in a garage
  or on the street; design coherence of the build (paint + kit + wheels + stance).

Each defect gets an optional **Major** flag (3D-DefectBench) and a 16×16 cell set (VIEScore2). Do not average
all defects into one scalar for audit decisions: track per-defect rates and macro MCC/F1, since 3D-DefectBench
showed low per-defect MCC even for top models (0.150 geo/0.082 tex for its best design).

### 4.3 Calibration and reliability protocol

1. **Controlled corruption suite (synthetic ground truth)** following EditJudge-Bench (arXiv:2611.12524):
   start from clean customized renders; apply known corruptions (float spoiler +2 voxels, sink bumper −2,
   remove one skirt, mirror a part to wrong side, swap rim size, change finish, hide vinyl, shift paint
   colour); plus counterfactuals (change background/angle only). Ground-truth labels are exact. Measure Jev
   binary verifier AUROC/F1 per defect and per corruption magnitude; check sensitivity to small (1–2 voxel)
   defects and salience bias.
2. **Swap-order / presentation invariance**: for pairwise preference (stock vs. look, option A vs. B), query
   both orders and keep only order-consistent verdicts or average probabilities; report consistency rate
   and Cohen's κ vs. a second judge family, as in arXiv:2606.18451 (26% raw flips, κ 0.66 between families).
   Also probe semantics-preserving changes: background colour, slight camera azimuth, grid ordering,
   prompt wording (State-Conditional Invariance, arXiv:2611.13596; EditJudge prompt-format sensitivity).
3. **Human calibration on a stratified sample**: sample cars across body types (kei, sedan, pickup, van,
   supercar, off-roader), categories (body kits, rims/stance, paint/finish/vinyl, hardware) and option
   levels. Human-rate a subset (e.g., 60–100 cells) on the same rubric; report weighted κ/ICC, MAE,
   Bland–Altman bias/limits, Spearman ρ, top-k Jaccard overlap of failure sets, and TOST equivalence
   (arXiv:2504.00938). Include a small panel of trained raters with inter-rater ICC; report judge-vs-human
   agreement relative to human-human agreement.
4. **Programmatic cross-checks first (not substitutes)**: compute cheap masks/metrics to route attention:
   stock-vs-look pixel/depth diff mask; part-slot bounding boxes/ID buffer; symmetry NSCD
   (arXiv:2512.18953); part-body contact/penetration (IVR/IPR idea from arXiv:2609.13146); normal-vs-RGB
   geometric consistency (Eval3D, 23°); pattern stretch map (RVW, arXiv:2504.06620). Use them to verify
   claimed defect cell locations (grid IoU/Dice) and to catch Jev misses/hallucinations; remember
   arXiv:2606.18451 shows geometry-validity proxies are only weakly aligned with perceived quality and
   render-CLIP is at chance, so never use them as an optimization target in place of image judgment.
5. **Sampling protocol**: generate contact sheets from `PartsSheet` at ≥2 angles per look (front 3/4 and
   rear 3/4, plus side/top views for the 6-view grid), fixed seeds, matched stock baseline, and at least
   2 resolutions (320 px cell like current sheet and 640–1024 px garage-like). Randomly sample N cars per
   stratum; keep the sampled IDs and look keys in a manifest so runs are reproducible; record Jev model,
   prompt version, grid layout, and image hashes. Do not cherry-pick cars for the headline pass rate.

### 4.4 Suggested acceptance thresholds (to calibrate, not assume)

- **No defect category** may have Major-defect rate > 5% in the sampled audit set; overall pass rate
  target > 90% after fixes.
- **Jev consistency**: swap-order consistency ≥ 85% on pairwise judgments; judge-vs-second-judge κ ≥ 0.6
  on defect flags; judge-vs-human weighted κ ≥ 0.6 and MAE ≤ 0.5 on the 1–5 holistic score (treat as
  starting targets to validate with the first human calibration batch; 3D-DefectBench's low MCC suggests
  these may need to be lower for subtle defects).
- **Localization**: claimed defect cells overlap programmatic change mask with grid IoU ≥ 0.3 or recall
  of changed region ≥ 50% (VIEScore2 reports modest localization performance; use as triage, not truth).
- **Symmetry**: NSCD for mirrored-symmetric parts below a calibrated small threshold (e.g., < 0.5% of car
  diagonal), excluding intentionally asymmetric options.
- **Controlled corruptions**: AUROC ≥ 0.80 for large corruptions (≥2 voxels / obvious missing part) and
  report separately for subtle (1 voxel) corruptions; if a defect class is near chance, rely on programmatic
  checks + human review rather than Jev alone.

---

## 5. Gaps / unverified notes

- I did not run Jev or any VLM, and did not render images in this session; all recommendations are from
  literature and code reading. Threshold values in §4.4 are proposals requiring calibration on real renders
  and human ratings.
- Specific numbers quoted from papers are from the abstracts/full text opened this session; for
  `VLMaterial` and `InstantSticker` some table/snippet details came from their arXiv HTML/PDF snippets;
  exact table numbers should be re-checked on the original pages before citation in a formal write-up.
- I did not exhaustively search every arXiv query (arXiv API rate-limited after first batch; Keenable
  searches used for follow-ups). Papers such as DB-3DME, Cyc3D, AnomalyGPT, RubricRL, UltraTex, NIMA, 3D
  Arena, Reverse Projection were opened briefly and are listed as supplementary, not full entries.
- I did not evaluate whether Jev accepts multi-image or single composite grid inputs; design assumes one
  composite grid image per call, which is what 3D-DefectBench found cost-effective for VLMs
  (arXiv:2607.10826 §5.4).

---

## 6. Actionable for 2-5 Racer

1. **Adopt a binary defect vector + severity rubric instead of a single plausibility score** for Jev:
   8–10 named defects (`floating`, `penetration`, `missing/misplaced`, `silhouette/fit`, `extra geometry`,
   `paint finish`, `vinyl pattern`, `seam/shading`, `option mismatch`) with a Major toggle, following
   3D-DefectBench (arXiv:2607.10826), Hi3DEval (arXiv:2508.05609), T23D-CompBench (arXiv:2509.23841).
2. **Feed 6-view RGB grids + stock reference + requested look spec** rather than a single 3/4 render: extend
   `PartsSheet` (`csharp/src/Racer.Game/Platform/PartsSheet.cs:11-50`) to output multi-view grids with a
   matched stock column and cell labels; include front/rear 3/4, both sides, top, low front/rear so floating
   parts, ground clearance and symmetry are visible.
3. **Add position-bias and presentation controls**: swap A/B order and keep only consistent verdicts (or
   average), run twice with background/view-order/prompt-wording changes, report consistency rate and
   second-judge κ (arXiv:2606.18451, arXiv:2611.13596, arXiv:2611.12524).
4. **Ask for 16×16 grid defect cell locations per flagged defect** and cross-check them against stock-vs-look
   diff masks/part-slot masks (VIEScore2, arXiv:2610.00994; Reverse Projection local-space masks,
   arXiv:2401.05593). No part IDs exist in `Builder.EmitTri` (`CarKit.Mesh.cs:94-108`), so add a lightweight
   per-vertex part-slot or triangle-source tag in `CarKit.Build`/`Compose` for mask generation and human
   review.
5. **Build a controlled corruption audit suite** with exact ground truth to calibrate Jev before trusting
   audit numbers: for each sampled car/look, generate corrupted variants (float spoiler, sink bumper, remove
   one side skirt, mirror part, hide vinyl, wrong rim size, wrong paint/finish) plus innocuous changes
   (background/angle); measure per-defect AUROC/recall/F1 and flip rate (EditJudge-Bench method,
   arXiv:2611.12524).
6. **Add programmatic fit checks as triage flags**: part-body contact gap and penetration volume ratio
   (SNAP3D IVR/IPR ideas, arXiv:2609.13146); left/right symmetry NSCD mirror-Chamfer score
   (arXiv:2512.18953); render-normal vs. image-normal consistency at ~23° (Eval3D, arXiv:2504.18509); and
   checker-pattern stretch map (InstantSticker RVW, arXiv:2504.06620). Route flagged cells to Jev/human, do
   not optimize those proxies directly (arXiv:2606.18451).
7. **Calibrate against humans with a small stratified study**: weighted κ/ICC, MAE, Bland–Altman, Spearman,
   top-k Jaccard, TOST equivalence (arXiv:2504.00938); report Jev–human agreement relative to human–human
   agreement. Publish the sampled manifest and prompt/model versions with the audit.
8. **Finish-specific and pattern-specific subchecks**: test all 8 finishes in `CarShade.Finished`
   (`CarShade.cs:96-128`) for material-class plausibility across ≥2 view angles; test all 17 vinyl patterns
   (`CarShade.Pattern`, `CarShade.cs:134-176`) on long/short/tall cars for stretch, normal-class seams,
   centring and clear coverage; test tint/lamp heuristics (`CarShade.cs:56-90`) for bleed onto trim/body/kit.
   Use `VLMaterial`-style style-loss/SWD consistency across views and swatch/label matching (CLIP/style)
   after calibrating thresholds on our own reference set (arXiv:2501.18623; arXiv:1912.01067).
9. **Fix or explicitly test clamp edge cases**: `Builder.Constrain` clamps part vertices to the padded
   envelope and min z (`CarKit.Mesh.cs:308-331`); add an audit case for parts near pad/ground limits (wide
   fenders, low lips, tall roof racks, slammed stance) to see whether parts flatten silently instead of
   erroring.
10. **Keep stock vs. look comparisons paired**: for each modified render also render the stock car at the
    identical camera and include both in the judge input; this isolates "did the part improve the car / is
    it attached and blended" from baseline car weirdness, and enables diff-mask localization.
