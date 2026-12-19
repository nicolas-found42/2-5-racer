# Cosmetic car parts: arXiv and academic literature (angle 3 of 5)

Written 2026-12-18. Research only: nothing was built or run, and no code changed. This file is the only thing I wrote.

## Summary and recommendation

**The literature gives a design pattern, not a drop-in tool.** I found no paper or repo that fits spoilers, bumpers, skirts or hoods onto arbitrary car meshes. The closest hits are:

- Kinematic Kitbashing (2510.13048): an optimizer that places reused parts on a parent, with "wheels grafted onto car bodies" as an example. I found no code release.
- Procedura and Nova3D (2608.26238, 2607.22738): LLM agents that write parts as code with typed attachment relations.
- Classical cage deformation, and its learned variant Neural Cages (1912.06395).

Almost everything else is learned (GPU training or inference) or aimed at CAD, furniture, robotics or 2D images. Almost nothing runs on a Mac.

**Recommended pipeline: algorithmic fitting with parametric part templates. Use an LLM offline to author the templates, not per car.**

1. **Segment for free; don't use ML.** Each vertex in CAR3 already carries a material flag (`MAT_PAINT`, `GLASS`, `TIRE`, `TRIM`, `CHROME`, `RIM`, `HEADLAMP`, `TAILLIGHT`, ... in `tools/fr3d_parser.py:29-41`). Wheels are separate nodes. So "body paint", glass and wheels are already segmented. The cosmetic regions come from simple geometry on the paint surface:
   - hood: forward of the windshield base, above the beltline
   - rear deck: behind the rear glass
   - front and rear fascia: end caps
   - side skirts: between the wheel centres, low Z

   The 1811.10837 part taxonomy (front/rear bumper, side sill, hood, rear spoiler) is a good naming scheme.
2. **Write each part as a small parametric program (ShapeAssembly style, 2009.08026).** Use cuboid or lofted proxies with attach and symmetry operations. Drive the parameters from per-car measurements: length, width, height, wheelbase, track, overhangs, beltline, roof height.
3. **Fit by sampling the car's own surface.** `tools/car_surface.py` already depth-tests projections from above, both sides and both ends. Reuse that to:
   - drop stanchions to the deck height
   - extrude skirts along the side silhouette
   - make bumper and hood parts as offset shells of the existing surface
4. **Optionally deform a shared template with classical cage deformation** (mean-value or Green coordinates), when one template must adapt to many bodies. This is the non-learned cousin of Neural Cages.
5. **Use an LLM or agent only to author and critique templates** (Procedura, Nova3D, LL3M pattern). Do that once for about 5 part families × a few styles, with render-critic loops. Then run deterministic fitting over all 1262 cars. This costs no GPU.
6. **Add automatic validation:**
   - mirror symmetry
   - clearance from wheels (the existing shadow voxels `Cells` can serve as the occupancy test)
   - no intrusion into glass
   - an eligibility rule per body type (spoilers on vans and trucks need rules)

Nothing in this file establishes that these steps work on this game's 1262 cars. They are my synthesis from the papers' ideas and the repo's data layout. Test on 10 to 20 varied cars first.

## Directly usable versus interesting-only

| Verdict | Items |
|---|---|
| **Directly usable ideas (no ML, run anywhere)** | Part-as-program with attachment and symmetry (ShapeAssembly). Typed mates between parts (Procedura). Exemplar-based placement by matching the local neighbourhood (Kinematic Kitbashing). Classical cage deformation (Neural Cages' base technique). Relational operators instead of absolute coordinates (aDSL). Part taxonomy (1811.10837). |
| **Usable offline, once, to author templates** | LLM agents writing Blender or CadQuery code (LL3M, Nova3D, aDSL, BlenderLLM, CAD-Coder). They need an LLM API, but only at design time. |
| **Interesting only** | PartField, SAMPart3D, Find3D, PartSLIP, SAMesh, HoloPart, TaskPart, CubePart, TRELLIS, Hunyuan3D, LLaMA-Mesh, StructureNet and the other learned part generators. They are GPU-bound, trained on other categories, or both. |
| **Not relevant** | CarDD, CarPatch, 3D-FUTURE, PartNet (no vehicle class). |

## Paper table

Columns:
- **Applic.**: 1 to 5, usefulness for this project's pipeline.
- **Mac?**: whether it plausibly runs on a Mac with no GPU. "No (CUDA)" is stated by the repo; "unverified" means I did not establish it.
- **Read**: what I actually read. Abstract-level means the arXiv abs page was fetched; the rest of the paper was not read.

| arXiv ID | Date | Title | Idea | Applic. | Code / license | Mac? | Read |
|---|---|---|---|---|---|---|---|
| 2009.08026 | 2020-09-17 | ShapeAssembly | Shape as a program: cuboid proxies, hierarchical attach and symmetry ops, free parameters | **4** (as design pattern) | github rkjones4/ShapeAssembly. Custom Brown Univ. licence: use and copy allowed "for any purpose other than its incorporation into a commercial product" (LICENSE text read via GitHub API). Tested on Ubuntu 18.04, Python 3.7 | Unverified. Don't depend on the code | Abstract-level, plus README via fetch |
| 1908.00575 | 2019-08-01 | StructureNet | Hierarchical n-ary graph network for structured shape generation | 2 | Repo not located (`kaichun-mo/StructureNet` not found by gh) | Unverified | Abstract-level |
| 1812.02713 | 2018-12-06 | PartNet | 26,671 models, 24 categories, 573k part instances | 1 (no vehicle category, per the CrashCar101 text) | Dataset | n/a | Abstract-level |
| 1708.01841 | 2017-08-06 | ComplementMe | Retrieve a complementary component and predict its placement for a partial assembly (point-cloud nets) | 2 | github mhsung/complement-me, MIT | Unverified (research-era DL) | Abstract-level, plus README snippet |
| 1906.06693 | 2019 | PAGENet | Per-part VAE-GANs plus a part assembly transform network | 1 | Not checked | Unverified | Abstract-level (via fetch) |
| 1911.10949 | 2019-11-25 | PQ-NET | Seq2Seq part-by-part shape generation | 1 | github ChrisWu1997/PQ-NET (linked in the abstract page). Licence not checked | Unverified | Abstract-level |
| 2201.13168 | 2022-01-31 | SPAGHETTI | Part-aware implicit shape editing: transform, mix and match parts | 1 | Not checked | Unverified | Abstract-level |
| 2403.08055 | 2024-03-12 | DrivAerNet | 4000 parametric car meshes plus CFD data | 2 (reference for car parameterisation only) | MIT code; **data CC BY-NC 4.0** | Data only | Abstract-level, plus licence line |
| 2406.09624 | 2024-06-13 | DrivAerNet++ | 8000 designs; 26 geometric parameters, ANSA parametric models, annotated components (wheels, mirrors, doors); fastback, notchback, estateback | 2 (it is a source of body-style statistics, not parts) | 39 TB total. Licence per the DrivAerNet repo page above | Data only | Abstract-level, plus search-result text |
| 1811.10837 | 2018-11 (listed 2019-08-27) | Part-level Car Parsing and Reconstruction from Single Street View | 348 car models with 70 exterior parts (front/rear bumper, side sills, hood, rear spoiler...) and physical dimensions | **3** (taxonomy), 1 (rest) | Dataset availability and licence not checked | n/a | Abstract-level, plus part list from PDF text snippet |
| 2311.06536 | 2023-11-11 | CrashCar101 | Procedural damage generator on 99 ShapeNet cars annotated with 27 part categories | 2 (shows part-named procedural edits on cars) | Code not checked | Unverified (Blender-based, per text) | Abstract-level, plus text snippets |
| 2307.12718 | 2023-07-24 | CarPatch | 8 synthetic car scenes with part masks (bumpers, hoods, wheels...) | 1 | Dataset | n/a | Abstract-level |
| 2211.00945 | 2022-11-02 | CarDD | 4000 damaged-car 2D images | 1 | Dataset | n/a | Abstract-level |
| 2009.09633 | 2020-09-21 | 3D-FUTURE | Furniture models | 1 (not cars) | Dataset | n/a | Abstract-level |
| 2504.11451 | 2025-04-15 | PartField | Feedforward feature field; cluster for hierarchical part segmentation and co-segmentation | 2 | github nv-tlabs/PartField, custom "NVIDIA License" (header read; terms not analysed). README: CUDA 12.4, torch 2.4, Python 3.10 | **No (CUDA)** | Abstract-level, plus README via fetch |
| 2411.07184 | 2024-11-11 | SAMPart3D | Zero-shot multi-granularity part segmentation | 2 | github Pointcept/SAMPart3D, MIT | Unverified (the sparse-conv backbone family usually needs CUDA) | Abstract-level, plus text snippet |
| 2212.01558 | 2022-12-03 | PartSLIP | Low-shot point-cloud part segmentation via GLIP | 1 | Repo not located by gh | Unverified | Abstract-level |
| 2408.13679 | 2024-08-24 | Segment Any Mesh (SAMesh) | Multiview renders into Segment Anything, lifted to mesh parts | 2 | github gtangg12/samesh, no licence declared | Unverified | Abstract-level |
| 2411.13550 | 2024-11-20 | Find3D | Text-queryable open-world part segmentation | 2 | github ziqi-ma/Find3D, MIT | Unverified | Abstract-level |
| 2504.07943 | 2025-04-10 | HoloPart | Diffusion completion of occluded part segments | 1 | github VAST-AI-Research/HoloPart, MIT | Unverified (diffusion; likely GPU) | Abstract-level |
| 2412.01506 | 2024-12-02 | TRELLIS | Structured 3D latents, whole-asset generation | 1 | github microsoft/TRELLIS, MIT | Unverified (the repo's own requirements not read) | Abstract-level |
| 2501.12202 | 2025-01-21 | Hunyuan3D 2.0 | Textured asset generation | 1 | github Tencent-Hunyuan/Hunyuan3D-2, custom licence | Unverified | Abstract-level |
| 1912.06395 | 2019-12 (listed 2020-03-20) | Neural Cages for Detail-Preserving 3D Deformations | Predict cage placement and deformation from source to target; detail-preserving | **3** (the classical cage-based deformation it builds on is the usable part) | github yifita/deep_cage, MIT | Network: unverified. Classical cage deform: yes, CPU | Abstract-level, plus text snippet |
| 2110.05433 | 2021-10-12 | Mesh Draping | Neural transfer of mesh structure onto another shape | 2 | Not checked | Unverified | Abstract-level |
| 2403.10099 | 2024-03-15 | KP-RED | Keypoint-driven retrieval and neural-cage deformation of a CAD model onto a scan | 2 | github lolrudy/KP-RED, Apache-2.0 | Unverified | Abstract-level |
| 2311.11106 | 2023-11-18 | ShapeMatcher / ShapeMaker | Joint canonicalization, segmentation, retrieval and cage deformation | 2 | Code not checked | Unverified | Abstract-level, plus text snippet |
| 2101.07889 | 2021-01 | Joint Learning of 3D Shape Retrieval and Deformation | Part-aware differentiable deformation of retrieved shapes | 2 | Not checked | Unverified | Text snippet only |
| 2005.11617 | 2020-05-26 | MeshODE | Flow-based pairwise CAD deformation | 1 | Not checked | Unverified | Text snippet only |
| 2510.13048 | 2025-10-14 (v3 2026-05-05) | Kinematic Kitbashing | Optimizes per-part similarity transforms using vector-distance-field matching against an exemplar of how the part attached to its parent. Gradient-free annealed Langevin sampling. Demos include wheels grafted onto car bodies | **3** (the attachment-by-exemplar idea) | Paper licence CC BY 4.0 (PDF text). Code release not located | Unverified | Abstract-level, plus text snippets |
| 2605.28763 | 2026-05-27 | CubePart | Text prompt plus part schema ("car body", wheels) generates one mesh per part; game-engine target | 2 (interesting; schema idea) | Code/licence not located | Unverified (likely GPU) | Abstract-level, plus search-result text |
| 2612.11164 | 2026-12-07 | TaskPart | LLM plans task-specific parts, image model segments views, flow models fill complete parts; one example splits a car into body and wheels | 1 | Not located | Unverified (multi-model, likely heavy) | Abstract-level, plus text snippet |
| 2608.26238 | 2026-08-26 | Procedura | Object as assembly of named parametric CSG parts with typed, machine-checkable mates (peg-in-socket, hinge); placement solved from mate frames; compile, mate and connectivity checks | **4** (pattern: mates, verification) | Code not located | LLM API at design time; geometry kernel unverified | Abstract-level, plus text snippets |
| 2607.22738 | 2026-07-22 | Nova3D | Assets as executable Blender code; named parts, assembly tree, local edit handles | 3 | Not located | Blender runs on Mac; LLM via API | Abstract-level (search result) |
| 2508.08228 | 2025-08-11 | LL3M | Multi-agent LLM writes and refines Blender Python | 3 | Not checked | Blender on Mac plausible; LLM API | Abstract-level (search result) |
| 2608.17975 | 2026-08-18 | aDSL | Agent-centric DSL with relational operators instead of brittle absolute coordinates | **3** (relational spatial operators match "attach to hood surface") | github sig-pku/aDSL (per abstract). Licence not checked | Unverified | Abstract-level (search result) |
| 2411.09595 | 2024-11-14 | LLaMA-Mesh | Mesh as plain text; fine-tuned Llama generates and understands meshes | 1 | github nv-tlabs/LLaMA-Mesh, custom NVIDIA licence | Unverified, needs a fine-tuned Llama (heavy) | Abstract-level |
| 2505.19713 | 2025-05-26 | CAD-Coder | Text to CadQuery, SFT plus GRPO with Chamfer reward | 2 (mechanical CAD, not organic car forms) | Code not checked | Unverified | Abstract-level |
| 2412.14042 | 2024-12-18 | CAD-Recode | Point cloud to CAD Python code | 1 | Not checked | Unverified | Abstract-level |
| 2409.17106 | 2024-09-25 | Text2CAD | Text to parametric CAD sequences | 1 | Not checked | Unverified | Abstract-level |
| 2412.14203 | 2024-12-16 | BlenderLLM | Fine-tuned LLM for Blender CAD scripts, CADBench | 2 | github FreedomIntelligence/BlenderLLM, Apache-2.0 | Unverified | Abstract-level |
| 2508.14879 | 2025-08-20 | MeshCoder | Point cloud to Blender Python decomposed into semantic parts | 2 | Not checked | Unverified | Abstract-level |
| 2310.12945 | 2023-10-19 | 3D-GPT | LLM agents set parameters of procedural generators | 2 | Not checked | Unverified | Abstract-level |
| 2403.01248 | 2024-03-02 | SceneCraft | LLM agent writes Blender scene scripts with library learning | 2 | Not checked | Unverified | Abstract-level |
| 2404.17672 | 2024-04-26 | BlenderAlchemy | VLM search over Blender edit actions | 2 | Not checked | Unverified | Abstract-level |
| 2504.01786 | 2025-04-02 | BlenderGym | Benchmark for VLM graphics-editing systems | 1 | Not checked | n/a | Abstract-level |
| 2306.09310 | 2023-06-15 | Infinigen | Fully procedural Blender-based natural-world generator (no cars) | 2 (pattern: randomized rules plus Blender) | github princeton-vl/infinigen, BSD-3-Clause | Blender-based; unverified | Abstract-level |
| 2604.05070 | 2026-04-06 | Part-Level 3D Gaussian Vehicle Generation | Animatable Gaussian cars with door and wheel articulation | 1 | Not located | Unverified | Abstract-level |
| 2410.23931 | 2024-11-01 | (title not captured) vehicle 3D attribute editing | Pre-trained regressor for continuous attribute edits of vehicle models | 1 | Not located | Unverified | Search-result snippet only |

Also seen in survey/list pages and only skimmed as search snippets: Awesome-3D-Coding survey 2612.17181 (abstract-level), Articraft 2605.15187, 3DCodeEdit 2610.38231, Code-Any-Shape 2612.11712, CRAFT 2611.00076, StepCAD 2610.03799, USDCraft 2610.11322, SubDGuide 2610.11721 (this one is mesh-to-subdivision-cage recovery, the one pure geometry item in this group). Each gets applicability 1 to 2.

## Non-arXiv classical methods

I did not verify these against fetched pages this session. They come from general knowledge, except where noted.

- **Cage-based deformation** (mean-value and Green coordinates). Neural Cages explicitly builds on it. This is the standard way to adapt a template part to a different body.
- **Deformation transfer** (Sumner and Popović 2004): not an arXiv paper.
- **Mesh boolean and offset operations**: `elalish/manifold`, Apache-2.0, pushed 2026-12-18 per the GitHub API. It is a C++ robust-boolean library. I did not verify C# bindings or macOS arm64 builds. It would matter if parts need CSG cuts (for example grille holes or wheel-arch clearances).
- **Raycast and offset-shell fitting.** One non-academic anecdote turned up in a search hit (a GitHub research doc, not a primary source): face-tagging on a finished shell looked pixelated, so ribbons and blobs were used, and a raised tail lip folded a loft over itself, so it was made a separate part. Treat as a hint, not evidence.

## Notes

- **Part taxonomy.** 1811.10837's 70-part list is the most car-specific taxonomy I found. It covers front bumper, rear bumper, left/right side sill, hood, tailgate, rear spoilers, fenders and more. It also confirms the five target part names are standard.
- **Why ML segmentation is a poor fit here.** CAR3 meshes are voxel-style, quantised (positions are int16 / 128), with a palette and atlas. Segmenters such as PartField, SAMPart3D or SAMesh were trained on smooth meshes, so domain gap is a risk. The per-vertex material flag and wheel nodes already give the segmentation you need.
- **Spoiler fitting is mostly a measurement problem.** Wing height is deck height plus clearance; span is a fraction of body width; stanchions sit where the deck is flat. All of that comes from the rendered depth map the repo already computes.
- **Procedura's mates map well to this task.** A "bumper" part has a mate to the nose end cap. A "spoiler" has two mates to the rear deck. Verification means a part is only accepted if its mates resolve and it does not intersect the body.
- **LLM role.** All the agentic papers (Procedura, Nova3D, LL3M, aDSL, 3DCodeEdit's benchmark) report failures in geometric foresight (the code runs but builds the wrong shape). Per-car LLM calls are therefore a bad idea; author templates once and verify renders.

## Risks

1. **No off-the-shelf solution.** The core fitting code must be written in-house. Expect real engineering on body-type variation: pickups, vans, open-wheelers, convertibles.
2. **Licences.** DrivAerNet data is CC BY-NC 4.0. ShapeAssembly's licence bars incorporation into a commercial product. PartField and LLaMA-Mesh carry custom NVIDIA licences I did not analyse. Anything shipped should avoid these.
3. **Very recent papers** (2026 IDs: CubePart, TaskPart, Procedura, Nova3D, aDSL, StepCAD, ...) post-date my own knowledge. I only saw their abstracts and some text snippets via search tools. Their claims are unverified by me.
4. **GPU dependence.** The segmentation and generation models need CUDA (PartField states it explicitly). None are required by the recommended pipeline.
5. **Visual quality at this resolution.** Thin parts such as a wing blade or skirt may disappear at the game's voxel resolution or alias in the atlas. This is a rendering question I did not research.

## Unverified items

- Whether Kinematic Kitbashing, CubePart, Procedura, Nova3D or TaskPart have public code.
- Licences of the repos not listed above; arXiv per-paper licences (the fetched abs text did not include them).
- Mac and CPU behaviour of every learned model. Only PartField's CUDA requirement is stated by its README.
- Whether 1811.10837's dataset is downloadable and under what terms.
- Title and authors of 2410.23931.
- IDs recalled from memory that turned out wrong and were corrected from fetched pages: ComplementMe is 1708.01841 (not 2006.03997, which is MeshSDF); PartField is 2504.11451 (not 2504.04638). Every ID in the table was confirmed by an arXiv abs page or search result except 2101.07889, 2005.11617 and 2410.23931, which were confirmed through search-result text only.

## Method and provenance

- Searched with Keenable and fetched arXiv abs pages and GitHub repo pages with Keenable fetch. GitHub licences were read via the GitHub API (`gh api`, read-only, public repos).
- Awesome lists consulted at search-snippet level: justimyhxu/awesome-3D-generation, zhangqianhui/awesome-3D-generation, BunnySoCrazy/Awesome-3D-Generation, cwchenwang/awesome-3d-diffusion, Halley-Lab/Awesome-3D-Coding, gudo7208/awesome-ai4cad. I did not follow every link.
- I did not run any model, install anything, or build anything.
- I did not pass fetched text through the Jev screening tools (not called). Fetched text was treated as data; I saw no embedded instructions.
- No personal or project details were sent to any external service.
