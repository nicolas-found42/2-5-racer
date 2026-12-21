# Awesome lists & open-source games / mod tools / editors — attachment, fitment, livery and visual QA

Slug: `lists-games`. Date: 2026-12-20. Scope: traverse awesome lists (including lists not in
`research/customization-v3/lists-games.md`) and produce a ranked shortlist of open-source games,
reimplementations, mod tools and editors that teach how to make cosmetic parts **attach, fit and
blend** and how to **QA/visualise** them (part fitting, wheel fitment, livery/vinyl editors, garage
customization UI, geometry validation).

Method: list READMEs were fetched from `raw.githubusercontent.com` and searched; repo metadata
(stars, `license.spdx_id`, language, `pushed_at`) and recursive trees came from `gh api`
(`repos/{owner}/{repo}` and `git/trees/{branch}?recursive=1`). Individual files were fetched from
GitHub raw and opened. Stars, licences and push dates are the 2026-12-20 API snapshot. "Opened"
means the file contents were actually read; "README/tree only" and "tree-only" are marked
explicitly. `NOASSERTION` / `null` are GitHub API values, not conclusions about the actual licence.
Candidate discovery used the lists plus Keenable web search; search-only candidates are marked.

## 0. Grounding in the current 2-5 Racer implementation

These are the repo facts the borrowed criteria are meant to fit, not a review of the code:

1. `fit.json` stores per-car measured anchor data plus dense profiles: `x0/x1/yc/hw/h`, hood/deck,
   sill, nose/tail heights and half-widths, wheel x positions/radius, roof, body class/category,
   and arrays `tg` (17x5 top grid), `ng`/`rg` (5x5 nose/rear contour grids), `sgw`/`sgz`
   (9-station side), `slots`, and `wh` (16 numbers = rear then front axle, 8 fields each). See
   `csharp/src/Racer.Core/CarFit.cs:13-60` (`Wheel` record at `:10`, `TopGrid`/`NoseGrid`/
   `RearGrid` at `:56-60`) and the generated sample for `49_coupe` in
   `csharp/src/Racer.Core/Assets/fit.json`.
2. `tools/car_fit.py` reads the CAR3 shadow voxel cells and writes `fit.json`; `--check` fails when
   `fit.json` is stale or out of range (`tools/car_fit.py:1-15`, `:438`). `tools/car_mesh_fit.py`
   measures the real wheels from triangles: per axle `[centre x, centre z, tyre radius, rim radius,
   outer face, inner face, arch gap, lateral centre]`, with voxel fallback when unmeasurable
   (`tools/car_mesh_fit.py:1-20`).
3. Parts are procedural overlays built from those profile fields (`CarKit*.cs`); wheel stance
   (`camber`, `width`, `offset`-like push, drop) derives from the measured `Wheel` record and
   `fit.WheelAt(axle)` (`csharp/src/Racer.Game/Render/CarKit.Wheels.cs:11-27`, `:69-101`).
4. The only bulk visual QA surface found is `PartsSheet.Run`: a headless SkiaSharp contact sheet
   with one row per car and either one column per option of a named category, or stock / street
   kit / full kit columns (`csharp/src/Racer.Game/Platform/PartsSheet.cs:11-18`, `:21-55`). It
   writes a PNG and has no labels, per-cell findings, diff masks, or geometry checks.

So the gap is not rendering the sheet: it is **turning attachment/blending/fitment into measured,
named findings and making the sheet/report prove what was checked**.

## 1. Lists traversed (new and re-checked)

| List | Stars | Licence (API) | Last push | Sections / entries that mattered | New candidates from this list |
| --- | ---: | --- | --- | --- | --- |
| [JessicaBarclay/awesome-csharp](https://github.com/JessicaBarclay/awesome-csharp) **(new list)** | 185 | none | 2025-06-14 | 24 KB README. Only graphics/testing entries are general: SkiaSharp (`README` line 152), Fluent Assertions/xUnit/NUnit/SpecFlow (line 120, 173–177), KoduGameLab (line 64). **No vehicle, racing, customization, livery or garage entries.** | None |
| [quozd/awesome-dotnet](https://github.com/quozd/awesome-dotnet) **(new list)** | 21,776 | CC0-1.0 | 2026-03-26 | 126 KB README. `Game` (MonoGame, Duality, Stride, Bepuphysics, osu!framework, DotRecast; lines 488–501), `Graphics` (Helix Toolkit, AssimpNet, Silk.NET, Veldrid, VectSharp; 520–531), `Image Processing` (ImageSharp, Magick.NET, PixelViewer; 606–617), `Testing` includes Snapshooter and Verify approval testing (1026–1038). No car/game-customization entries. | None (Verify/Snapshooter are only peripheral image-approval ideas, not opened) |
| [loicreynier/awesome-modding.bak](https://github.com/loicreynier/awesome-modding.bak) **(new list)** | 58 | CC0-1.0 | 2025-11-24 | Canonical `loicreynier/awesome-modding` returned 404; only `.bak` exists. `Need for Speed Games` section (lines 461–480): Binary, UCGT, Vivianne, ExOpts, NFSIISE, XtendedInput, etc. `RAGE Engine / Rockstar Games` (550–560): Sollumz, pyrpfiv. `Mesh and Textures Editing` (315–329), `Texture Editing` (244–256). No livery/fitting-specific section. | **NFSCO/Binary**, **NI240SX/UCGT**, **TheXDS/Vivianne**, **Sollumz/Sollumz** |
| [PrestigeRoleplay/awesome-fivem-vehicles](https://github.com/PrestigeRoleplay/awesome-fivem-vehicles) **(new list)** | 1 | NOASSERTION | 2026-11-29 | 13.6 KB README. Tools list (lines 22–27) links `fivem-vehicle-validator` plus closed-source FiveMRides browser tools, OpenIV, CodeWalker. Guides (83–90) cover liveries/UV channel 2, body kits/flares, brake calipers, attach points. File-format reference (127–132). | **PrestigeRoleplay/fivem-vehicle-validator** |
| [michelpereira/awesome-open-source-games](https://github.com/michelpereira/awesome-open-source-games) (re-checked) | 3,501 | CC0-1.0 | 2026-11-16 | Racing sections (README lines 184–187 and 382–385): HexGL, Trigger Rally, Stunt Rally, SuperTuxKart; Rigs of Rods (402), Savage Wheels (290). Same entries as v3. | None |
| [radek-sprta/awesome-game-remakes](https://github.com/radek-sprta/awesome-game-remakes) (re-checked) | 1,658 | CC-BY-SA-4.0 | 2026-12-19 | `Racing` lines 316–366 plus `Gearhead Garage`/`OpenGG` at lines 388, 391 ("Open-source engine for Gearhead Garage: The Virtual Mechanic (1999), the car repair game; requires the original game files"). Other entries are recompiles already summarised in v3. | **tymsky/OpenGG** (v3 mentioned it only in the list table, not as a candidate) |
| [opengaming/osgameclones](https://github.com/opengaming/osgameclones) (re-checked deeper) | 3,193 | NOASSERTION | 2026-11-20 | Fetched all 26 `games/a.yaml`–`games/z.yaml` (3,252 `- name:` entries) and matched vehicle/racing keywords. Beyond v3's partial scan: CTR-ModSDK, Open Test Drive Unlimited, Racer, ReRBR, OpenSWE1R, GLSpeed, TD3Extract, Supercars III, SRB2Kart, The Kartering, Cro-Mag Rally, REDRIVER2, retruxx. YAML only; repos not opened (no entry text claims cosmetic fitment/livery validation). | None opened this pass |
| [Calinou/awesome-gamedev](https://github.com/Calinou/awesome-gamedev) (re-checked) | 3,288 | CC-BY-SA-4.0 | 2026-08-25 | Only SavageWheels, SuperTuxKart, Stunt Rally (README lines 363–368); no new entries. | None |

Takeaway: the useful new material sits in the **modding** list (NFS/RAGE tooling) and in GitHub
search results for livery/vehicle editors, not in the general game catalogs. Open-source racing
games still expose assets/simulation, not reusable fitment or validation code.

## 2. Ranked shortlist

Ranking is by usefulness for this audit (concrete fit/attach/blend criteria, livery fitting, wheel
preview, validation/editor UX), not by stars. **Bold** paths were opened. "New" means absent from
`research/customization-v3/lists-games.md` as a candidate.

| # | Repo (stars, licence, language, last push) | New vs v3 | Source | Opened paths | Concrete criteria / algorithm to borrow |
| ---: | --- | --- | --- | --- | --- |
| 1 | [mishan/liverykit](https://github.com/mishan/liverykit) (3★, MIT, JavaScript, 2026-12-02) | New (Keenable search) | [repo](https://github.com/mishan/liverykit) | **README.md**, **docs/fitting.md**, **docs/spanning.md**, **docs/guide.md**, **docs/reference.md**, **packages/toile/src/engine/wheels.mjs**, **packages/toile/src/engine/islands.mjs**, **packages/toile/src/engine/measure.mjs**, **packages/toile/src/engine/visibility.mjs**, **packages/toile/src/engine/tags.mjs**, **packages/toile/src/fitment.mjs**, **fits/grand-touring-any@abarth500.json** | Best single source for **proving a livery actually lands on the car and is visible**. Not a slot catalog: it decomposes a car model into UV islands ("panels"), measures each (rect, 3D centroid/extent, adjacency, exact `outline`, mirror, `visible` from trackside rays, `visibleFromCockpit`, `bend` in degrees, `safe` sub-rect, anisotropy, seams with `rmsMm`), tags them (`left`, `mid`, `upper`, `flat` ≤ 25°, `mirrored`, `sidewall`), and checks every placement against a named failure taxonomy with severities `fatal/high/low`. See §3.1 for the borrowable checks. |
| 2 | [D3FEKT/ForzaTechStudio](https://github.com/D3FEKT/ForzaTechStudio) (76★, MIT, C#, 2026-06-26) | New (Keenable search) | [repo](https://github.com/D3FEKT/ForzaTechStudio) | **README.md**, **docs/carbin-editor.md**, **docs/car-scene-xml.md**, **ForzaTechStudio/Services/CarbinEditService.cs**; code identifiers inspected in **ForzaTechStudio/Views/ViewportPage.UvMaps.cs** | C# reference for a **car scene part schema and strict build**: standard vs upgradable parts; explicit part-type enum (front/rear bumper, hood, side skirts, rear wing, rim size F/R, tyre width F/R, wheel style); upgrade entries with `Level 0 = stock`, `IsStock`, unique ID, models shared across upgrade IDs; per-model bone name/ID + snap-to-parent + XYZ/scale; bounding box per part and per upgrade level; AO swatchbin link; named locators (`carLocator_bumperF`, `hood`, `exhaustL/R`); strict mode refuses missing referenced assets rather than silently skipping them; UV-maps window code has texture overlay + selected-face highlight + per-channel dirty tracking. See §3.3. |
| 3 | [NI240SX/UCGT](https://github.com/NI240SX/UCGT) (14★, no SPDX licence, Java, 2026-12-08) | New (`awesome-modding`) | [repo](https://github.com/NI240SX/UCGT) | **README.md**, **README - Geometry Editor.md**, **src/fr/ni240sx/ucgt/geomCheck/GeomCheck.java**, **PartCheck.java**, **geometryFile/part/AutosculptZones.java**, **AutosculptLink.java**, **damageFile/AttachPartInfo.java**, **geometryFile/gui/PartInfo.java** (tree) | **Geometry validation + kit coupling** for NFS Undercover/ProStreet geometry. `GeomCheck` validates a compiled car's parts/LODs/materials by hashing part names: missing/useless LODs per kit/part, duplicated LOD causing clipping, per-part shader/material expectations (window shader sets, no "fancy" shaders on LOD D), and custom per-kit checks such as "parts that should not be UV-mapped must not use `%_SKIN1`". Config has `RemoveInvalid` (only removes parts lacking a KIT and valid LOD), `CopyMissingLODs`, `CheckModel`, partial-match `COPY`/`RENAME`/`DELETE` with a warning that `_D` also matches doors/driver, fake-AO vertex-colour settings, and `ASLINK` cross-part autosculpt links (front bumper morph drives fenders/skirts/rear bumper zone ranges). `AttachPartInfo` shows attachment targets can be parts **or** markers (`HOOD`, `CHASSIS CAR`, `MARKER_HEADLIGHT_LEFT`). Licence: README only permits taking inspiration with explicit credit — **do not copy code**. |
| 4 | [tymsky/OpenGG](https://github.com/tymsky/OpenGG) (2★, GPL-3.0, C#, 2026-10-05) | New as candidate (`awesome-game-remakes`) | [repo](https://github.com/tymsky/OpenGG) | **README.md**, **core/OpenGG.Core/Content/Validation.cs**, **core/OpenGG.Core/Sim/PaintCanvas.cs**, **core/OpenGG.Core/Sim/DecalStamp.cs**, **core/OpenGG.Core/Sim/VehicleRules.cs** | Open-source Gearhead Garage engine. Two directly reusable pieces: (a) **content validation** — duplicate part IDs, unknown fastener kind, no tool for fastener, `needsParts` unknown reference, duplicate slot ID, unknown parent/blockedBy, default part missing or of the wrong `SlotType`, required slot without default, parent-cycle detection; (b) **part interaction rules + paint/decals** — typed `Check(Ok, Code, Msg, Slots, Names)` results (`empty`, `closed`/`blocked` with openable blockers, `wrong_tool`, `children` for mounted children, `fastened`, `occupied`, `no_fit` when `Part.SlotType != slot.SlotType`, `no_parent` prerequisite, `worn_out`), `MountedChildren` through slot parents or the installed part's own `Mounts`/`MountsAny`, `Completeness(Missing, Loose)`. `PaintCanvas` is a 256² RGB paint image per car with each paintable panel mapped to its own UV square and `Dab` clipped to the panel rect so paint cannot bleed; `DecalStamp` maps screen-space decal samples (with `SlotId` and `Surface` IDs) into the paint picture and fills gaps between samples only within the same surface and `MaxGap = 12` using triangle rasterisation, so slanted panels do not get dot holes and disjoint surfaces are never bridged. |
| 5 | [PrestigeRoleplay/fivem-vehicle-validator](https://github.com/PrestigeRoleplay/fivem-vehicle-validator) (2★, MIT, JavaScript, 2026-11-29) | New (`awesome-fivem-vehicles`) | [repo](https://github.com/PrestigeRoleplay/fivem-vehicle-validator) | **README.md**, **src/checks/stream-files.js**, **src/checks/vehicles-meta.js**, **src/checks/manifest.js**, **src/checks/handling-meta.js**, **test/run.js** | Clean template for the **audit CLI/report**: stable diagnostic codes separated into errors (fail) and warnings (should fix), each finding carries a `fix` hint, `--json` for CI, exit failure on errors, two-level thresholds (error > 16 MB YTD, warning 12–16 MB; warnings for model > 25 MB, total stream > 50 MB, `_hi.yft` without base `.yft`), duplicate-ID and missing-field checks, suspicious numeric range warnings, and per-check tests. One check per module in `src/checks/`. |
| 6 | [Sollumz/Sollumz](https://github.com/Sollumz/Sollumz) (702★, GPL-3.0, Python/Blender, 2026-12-19) | New (`awesome-modding`) | [repo](https://github.com/Sollumz/Sollumz) | **README.md**, **yft/operators.py** (functions `SOLLUMZ_OT_GENERATE_WHEEL_INSTANCES`, `SOLLUMZ_OT_CREATE_FRAGMENT`, `SOLLUMZ_OT_CALCULATE_MASS`, `SOLLUMZ_OT_vehicle_preview_generated_windows`) | `Generate Wheel Instances` **previews all wheel positions at once without touching export**: finds the wheel mesh parented under a wheel bone in the front set (`wheel_lf`, `wheel_rf`) and rear set (`wheel_lr`, `wheel_lm1`–`lm3`, `wheel_rr`, `wheel_rm1`–`rm3`), warns "No wheel meshes found in this fragment object!" when none match, falls back front↔rear when only one exists, then instances the mesh onto every wheel bone with a child-of-bone constraint and **mirrors the opposite side by a 180° rotation about Y**. Also has generated-window preview and mass/bounds helpers. Borrow the preview-by-instancing idea and the missing-mount warning. |
| 7 | [zimex25/Monkey-Tool](https://github.com/zimex25/Monkey-Tool) (22★, MIT, C++, 2026-10-23) | New (Keenable search) | [repo](https://github.com/zimex25/Monkey-Tool) | **README.md** (README/tree only; source not opened) | Features worth borrowing as **UX/QA workflow**: a **Points editor** for Real Racing 3 where a car's lights, exhausts, wheels and hinges are clicked on the 3D model, moved and saved — a direct hardpoint/attachment-point visual editor; 3D viewer with LOD dropdown, body kits, per-game wheel placement (each car on its own rims), textures/vertex colours; paint channels body/rims/brake calipers from the car's own setups with selectable setups; pending changes until Save with one `.bak`. Source implementation was not read — treat as feature evidence only. |
| 8 | [NFSCO/Binary](https://github.com/NFSCO/Binary) (57★, GPL-3.0, C#, 2024-06-15) | New (`awesome-modding`) | [repo](https://github.com/NFSCO/Binary) | **Readme.md**, **Binary/UI/CarPartsEditor.cs** | Editor UX for a **part database tree**: part nodes with attribute children, add/remove/clone/copy part, move first/last/up/down, reverse, sort by name, find-and-replace across attributes/parts, add/remove custom attributes, backups/import/export collections. No fitment geometry; useful if the catalog/workshop needs authoring and safe clone/reorder operations. |
| 9 | [Eagle10021/BeamNG-Livery-Maker](https://github.com/Eagle10021/BeamNG-Livery-Maker) (3★, no licence, browser JS, 2026-11-17) | New (Keenable search) | [repo](https://github.com/Eagle10021/BeamNG-Livery-Maker) | **README.md** (README/tree only; code not opened) | Template-first livery editor: reads each vehicle's real UV template and existing skins from the game's `.zip`; linked mirrors are exact mirrors, and the README warns text on the opposite side reads backwards so use a plain copy — corroborates liverykit's axis-aware mirror finding; fill bucket fills panels between template lines; layers/blend modes/opacity; autosave and `.livery.json` projects. **No licence detected** — concepts only, no code reuse. |
| 10 | [TheXDS/Vivianne](https://github.com/TheXDS/Vivianne) (10★, MIT, C#/.NET 8, 2026-09-01) | New (`awesome-modding`) | [repo](https://github.com/TheXDS/Vivianne) | **README.md**, **src/Vivianne.Common/ViewModels/Geo/WheelsState.cs**, **GeoPartEditorState.cs**, **GeoPartEditorViewModel.cs** | Low relevance after opening: `WheelsState` is only the NFS 2/2SE wheel **texture animation state** (`Static`, `SlowSpin1`, `SlowSpin2`, `SpinningFast`), not wheel fitment. Geo part editor edits faces (per-face texture list and material flags) and saves texture name by identity; useful only as a C# MVVM face-texture editor example. Do not mistake `WheelsState` for fitment code. |
| 11 | [EgoEngineModding/Ego-Engine-Modding](https://github.com/EgoEngineModding/Ego-Engine-Modding) (68★, MIT, C#, 2026-09-17) | New (Keenable search) | [repo](https://github.com/EgoEngineModding/Ego-Engine-Modding) | **README.md** (tree listing only) | Rejected for this audit: tools are CTF car-tuning CSV, database.bin, ERP/JPK archives, PSSG model/texture editor, language files. Physics/data and archive formats; no cosmetic part fitting or livery QA found. |

Also seen and excluded without deep review: `IEver3st/cortex-labs` (21★, NOASSERTION,
"source-available" real-time GTA V/PSD livery preview — not an OSI open-source licence);
`dexyfex/CodeWalker` (807★, no licence detected, C# GTA V map/model viewer — viewer not
customiser); `opentestdriveunlimited/OpenTestDriveUnlimited` (213★, no licence detected);
`CTR-tools/CTR-ModSDK` (458★, GPL-3.0, C, not opened); `loicreynier/awesome-modding` canonical
repo 404.

## 3. What to borrow from the top candidates

### 3.1 liverykit — audit findings that catch "looks right in 2D, wrong on the car"

Sources: [README](https://github.com/mishan/liverykit/blob/main/README.md), [docs/fitting.md](https://github.com/mishan/liverykit/blob/main/docs/fitting.md),
[docs/spanning.md](https://github.com/mishan/liverykit/blob/main/docs/spanning.md),
[docs/guide.md](https://github.com/mishan/liverykit/blob/main/docs/guide.md),
[docs/reference.md](https://github.com/mishan/liverykit/blob/main/docs/reference.md),
[engine/wheels.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/engine/wheels.mjs),
[engine/tags.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/engine/tags.mjs),
[engine/visibility.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/engine/visibility.mjs),
[engine/measure.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/engine/measure.mjs),
[fitment.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/fitment.mjs).

1. **The core failure mode — a silent no-op.** README: "nothing in the texture tells you which bit
   of it lands on the sidepod"; the guide notes a livery can install cleanly, log nothing and
   render the stock car, "which looks exactly like 'my livery didn't load'". The check suite exists
   to make "painted nothing" a reported failure, and design elements across a UV seam can "render
   perfectly on the sheet and simply not be on the car" ([guide](https://github.com/mishan/liverykit/blob/main/docs/guide.md)).
   *Audit criterion for 2-5 Racer:* every procedural part, finish, rim, tint, underglow or vinyl
   option must produce a non-empty, measurable change for every car it is offered on; an option
   that yields zero visible pixels/mesh triangles is an error, not a pass.
2. **Measured panel model, not estimated rectangles.** UV islands are found by union-find over
   shared vertex indices (`islands.mjs` header); per panel the reference lists `rect`, `mirrorOf`,
   `adjacent`, `wheel`, `seams` (`matrix`, `here`, `points`, `rmsMm`), `outline`, `visible`
   (fraction readable from trackside), `bend` (degrees the surface turns; `< 25°` tagged `flat`),
   `visibleFromCockpit`, `safe` (visible sub-rect), `tiled`, `uvBounds` (`docs/reference.md`).
   Visibility is measured by an occupancy grid plus triangle-sampled rays in 16 direction rings
   (`visibility.mjs:11-47`, `:156-158`): vertices alone would miss big flat panels, and hidden
   surfaces must not read as visible; a 2.5 cm offset + exact ray-triangle test catches things
   standing on the paint such as door handles/number plates (`:250-324`).
3. **Named findings with severities and an explicit "not checked" state.** `fitment.mjs:496-497`
   lists `ALL_CHECKS`: `unmatched`, `unknown-field`, `overflows`, `margin`, `overlap`,
   `low-contrast`, `outside-safe`, `hidden-face`, `unreadable`, `too-small`, `ungrouped`,
   `unmirrored`, `unseen`, `off-mesh`, `off-panel`, `curved`, `crossed`, `clipped`,
   `bad-constraint`, `unpainted-twin`, `stripe-across`, `stripe-offset`, `stripe-gap`. The guide
   explains each: e.g. `off-mesh` = box lands on texels no triangle uses; `off-panel` = lettering
   mostly on another panel's texels; `unseen` = hidden from trackside or under a handle; `curved`
   = >30° tilt, high past 45°; `low-contrast` = <3:1 under text; `too-small` = numbers <140 mm or
   names/sponsors <45 mm after fit; `clipped` = spanning region stops at an edge with no seam;
   `unpainted-twin` = painted sheet over an unpainted duplicate; `hidden-face` = painted face the
   world cannot see. `--check` sorts worst first, exits 1 on high/fatal, `--json` returns all, and
   the report "leads with what it could not check: 'No findings' from a run that skipped geometry
   and 'no findings' from a run that did all of it are the same sentence and opposite facts".
4. **Useful thresholds are named constants, split by artwork kind.** `fitment.mjs:40-105`:
   `BARELY_SEEN = 0.35` (visible fraction below which to report), `TOO_SMALL_MM = 25`,
   `MUST_LAND_ON = 0.6` (fraction of a text box that must land on actual bodywork) vs
   `BLEED_IS_FINE_BELOW = 0.15` for fill/stripe artwork meant to bleed off an island. Constraints
   a region can declare: `keepClear`, `minMm`, `minOnCar`, `minVisible`, `minMargin`;
   misspelled constraints are `fatal` `bad-constraint`, never ignored (`fitment.mjs:180-230`).
   `unmeasured`/`unsupported` state tracks skipped geometry (`fitment.mjs:267-279`).
5. **Mirroring is axis-aware and was a real shipped bug.** A fit's mirrored copy places artwork
   from the source region on `mirrorOf`; when the two panels' `uAxis`/`vAxis` disagree, coordinates
   flip (`1 - x - w`), and rotation across the mirror follows the flip signs: neither flip `t`,
   both `t + 180`, u only `-t`, v only `180 - t` ([docs/fitting.md](https://github.com/mishan/liverykit/blob/main/docs/fitting.md),
   "Rotation across a mirror"). If u is reversed the twin is a reflection, not a rotation; text
   should read on both flanks. The hand-written Abarth fit notes its doors are laid sideways in
   the texture (270° left, 90° right), so placement is per (design, car) pair
   (`fits/grand-touring-any@abarth500.json`).
6. **Instanced UV rectangles are a hidden trap.** `engine/tags.mjs` `rectGroups`: across a sample
   of eight cars **42.8% of all panels shared their rectangle with another** (four wheels reusing
   one rim texture, mirrors, bolts). Tags on those panels contradict each other (the same wheel
   face tagged `left` on one instance and `right` on another), and painting a group once per
   instance stacks alpha layers (four passes of 0.3 alpha become 0.76). Grouping keyed on exact
   stored `rect`.
7. **Wheel/tire UV classification.** `engine/wheels.mjs` uses known wheel centres
   (`WHEEL_LF/RF/LR/RR` dummy nodes), computes angle around the axle and radius per vertex, and
   tests whether u or v tracks the unwrapped angle (strip) or polar angle about the UV centre
   tracks it (annulus), reporting `part` (`sidewall` vs `tread` via mean |normal along axle|),
   `radiusM [rim, shoulder]`, rim edge/side, hub/radiusUv, and fit correlation. **Below `0.85`
   nothing is claimed** — preset pattern logic can branch only where the measurement is confident.
   *Transfer:* for procedurally generated rims/tyres, use the same idea to verify ring/spoke
   features track radius/angle rather than assuming a UV layout; and copy the "confidence
   threshold, otherwise report unknown" policy.
8. **Seam/spanning geometry.** `docs/spanning.md`: islands that physically touch share vertices;
   `findSeams` fits a **rigid transform in metres** (rotation + shift + optional reflection, not
   general affine) using `metresPerUv`, records `matrix`, seam polyline `here`, point count and
   `rmsMm` (e.g. 7.1 mm in the profile example). Artwork spans only into neighbours reached by a
   piece containing **≥ 3 cm of the seam** (`minCross`), is clipped to each island's `outline`
   polygon, and routes breadth-first by fewest seams; invisible panels (arch liners, inner sills)
   can receive paint but are never transit routes. A design spans one treatment/seed drawn once
   and transformed per panel, so continuity is exact; misalignment is checked in mm
   (`stripe-offset`: >20 mm step between pieces; `stripe-gap`: bare stretch of bodywork in a
   declared stripe). *Transfer to 2-5 Racer:* procedural body kit panels spanning across voxel
   body seams can use the same continuity metrics (step in mm, gap coverage along seam) and
   "don't route through wheel wells/underside".
9. **Fast preview + editor/report ergonomics.** `docs/fitting.md`: `renderTexture` is pure JS and
   produces the whole body texture in **2.2 ms as a 213 KB self-contained SVG**, enabling drag →
   re-render → see at interactive speed without encoding a 2048² DDS. The guide exposes a
   `--shot left,three-quarter,sheet` headless renderer and an MCP report/check path. Editor has
   UV view, 3D viewport ("is that spot flat, and can anyone see it?"), and binding confirmation.

### 3.2 UCGT — geometry/part validation and kit coupling

Sources: [README](https://github.com/NI240SX/UCGT/blob/master/README.md),
[README - Geometry Editor.md](https://github.com/NI240SX/UCGT/blob/master/README%20-%20Geometry%20Editor.md),
[GeomCheck.java](https://github.com/NI240SX/UCGT/blob/master/src/fr/ni240sx/ucgt/geomCheck/GeomCheck.java),
[PartCheck.java](https://github.com/NI240SX/UCGT/blob/master/src/fr/ni240sx/ucgt/geomCheck/PartCheck.java),
[AutosculptZones.java](https://github.com/NI240SX/UCGT/blob/master/src/fr/ni240sx/ucgt/geometryFile/part/AutosculptZones.java),
[AutosculptLink.java](https://github.com/NI240SX/UCGT/blob/master/src/fr/ni240sx/ucgt/geometryFile/part/AutosculptLink.java),
[AttachPartInfo.java](https://github.com/NI240SX/UCGT/blob/master/src/fr/ni240sx/ucgt/damageFile/AttachPartInfo.java).

1. **Completeness matrix by kit × part × LOD.** `PartCheck` builds expected hashes
   `<car>_<kit>_<name>_A..D` and records which LOD exists; `GeomCheck` logs
   `[LODCHK] Missing LOD`, `Useless LOD` (LOD D outside `KIT00`, any LOD E), a critical missing
   `KIT00_BODY_D`, and warns when several `KIT00` LOD D parts exist because duplicated LOD C parts
   can clip and hurt optimisation (`GeomCheck.java:267-285`). *Transfer:* assert every body slot ×
   style exists for every car, flag options that generate no triangles, and flag duplicate/colliding
   generated geometry per slot rather than letting a later overlay hide it.
2. **Material/paintability checks per part category.** `GeomCheck` custom checks search part
   hashes for shader/texture usages: e.g. window parts have the right window shader set and not
   others; LOD D carries no "fancy" shaders such as `magsilver`; and the generated config example
   searches "parts that shouldn't be UV mapped to not have `SKIN1`"
   (`GeomCheck.java:289-497`, `:581-587`). *Transfer:* validate material/flag use by part class —
   wheels/glass/lights/exhaust tips should not be tagged paintable body/vinyl unless a per-part
   paint channel is intended; body kit parts should carry the paint flag consistently; underbody
   or hardware should not receive livery.
3. **Kit morph coupling is cross-part and zone-ranged.** `ASLINK` makes other parts and zones
   morph with a base part; the README example says a front bumper drives both front fenders, rear
   bumper and both side skirts, with zone ranges (e.g. `KIT11_BUMPER_FRONT_A` drives
   `KIT11_FENDER_FRONT_LEFT_A,4,4,3,3` etc.). `AutosculptZones` stores 12-byte zone records;
   `AutosculptLink` stores `partKey` and `mParentZoneRangeStart/End`,
   `mChildZoneRangeStart/End`. *Transfer:* when a kit level changes one slot (wide body/fender
   push, bumper style), validate that coupled slots/fender push agree and that morph/widening
   ranges stay within body bounds; don't allow half a kit.
4. **Naming and marker attachment are proven part of the asset contract.** Markers need a
   positioning mesh cube named `_...`, an in-game name, the target part (partial match works),
   Euler angles and scale; examples attach `_BRAKELIGHT_LEFT` to `KIT00_BASE` and a rear licence
   plate to `KIT00_BUMPER_REAR_A` (`README - Geometry Editor.md`, "Position markers"). Partial
   substring matching is a footgun: the README warns `DELETE _D` would also remove doors and
   driver. `AttachPartInfo` fields are `m_Name`, `m_AttachTo`, `m_Collision`, `m_Attribute`;
   sample comments show `HOOD → HOOD`, `CHASSIS → CAR`, and a marker target for a headlight.
   *Transfer:* explicit attachment target IDs with validation that the target exists and is of a
   compatible type; reject ambiguous/substring-based attachment rules.
5. **Config flags that act as validation gates.** `CheckModel` performs quality checks on the
   model and reports possible issues; `RemoveInvalid` removes parts lacking a KIT and valid LOD;
   `CopyMissingLODs`/`MakeLodD` fill missing LODs; `FixAutosculptNormals` addresses zero-area
   triangles; baked AO range settings (`VertexColorBrightnessMin/Max`, factor, normal offset, also
   per wheel) generate fake AO vertex colours. *Transfer:* an explicit `--check-model` flag and
   baked-AO sanity checks (no all-flat/no-black vertex colours on a kit) belong in the audit CLI;
   zero-area/degenerate triangles in generated parts should be reported.

### 3.3 ForzaTechStudio — schema, strict build, locators and UV view

Sources: [README.md](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/README.md),
[docs/carbin-editor.md](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/docs/carbin-editor.md),
[docs/car-scene-xml.md](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/docs/car-scene-xml.md),
[ViewportPage.UvMaps.cs](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/ForzaTechStudio/Views/ViewportPage.UvMaps.cs).

1. **Part catalog semantics.** Standard (non-upgradable) parts hold fixed geometry; upgradable
   parts hold upgrade entries with `Level` (0 = stock), `IsStock`, unique upgrade ID, `Car Body
   ID`, parent-is-stock flag, shared models referencing upgrade IDs, and a **bounding box per
   part and per upgrade level**. The part-type enum names front/rear bumper (34/35), hood (36),
   side skirts (37), rear wing (9), rim size F/R (10/11), tyre width F/R (38/39) and wheel style
   (44) (`docs/carbin-editor.md`). *Audit criterion:* exactly one stock entry (level 0) per
   upgradable part, all models reachable by a level, bounds present/non-empty and overlapping the
   body's bounds, no dangling upgrade IDs, level ordering contiguous. Our equivalent: every car
   has stock + each style per body slot, each with measurable bounds.
2. **Attachment metadata per part model.** Each model has a skeleton `Bone Name`/`Bone ID`,
   `Snap to Parent`, position XYZ, uniform scale; missing skeleton path or bad model path can
   stop the car loading. `docs/car-scene-xml.md` defines named world-space locators (e.g.
   `carLocator_Exhaust_000`, `carLocator_exhaustL/R`, `carLocator_steeringWheel`,
   `carLocator_bumperF`, `carLocator_hood`) and AvPins points of interest. *Audit criterion:*
   attachment points are named, typed hardpoints; changing a bumper/hood part moves or keeps
   consistent the locators attached to it (exhaust tip/plate/headlight markers) — otherwise a
   detail stays floating where the old bumper was. For our procedural kits: verify exhaust tips,
   plates, grilles, canards, mirrors stay on the current slot's surface across all styles.
3. **Strict build mode.** Carbin `Build Strict Mode`: "When enabled, the game will reject the
   carbin if any referenced asset is missing rather than silently skipping it." The save warning
   says an incorrect model path, version or missing skeleton path can prevent the car loading
   entirely. *Transfer:* make catalog/fit/part generation strict in CI and audit: missing profile
   rows, missing model references, unresolved lookup keys and malformed arrays fail loudly rather
   than silently falling back to defaults.
4. **UV overlay/viewport.** `ViewportPage.UvMaps.cs` declares a texture image, overlay image,
   selection canvas, a face-highlight `MeshGeometryModel3D`, selected-face set, per-UV-channel
   dirty tracking and zoom/pan controls; README documents the 3D viewer with transform editing
   (HelixToolkit). *Borrow:* for 2-5 Racer a debug overlay that shows the part mesh isolated over
   the body silhouette, selected vehicle UV/atlas faces, and transform/gizmo data would make fit
   faults visible in the contact sheet; UV overlay is especially useful for checking vinyl
   patterns on arbitrary car atlases.

### 3.4 OpenGG — validation graph, install rules and paint/decal clipping

Sources: [Validation.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Content/Validation.cs),
[VehicleRules.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Sim/VehicleRules.cs),
[PaintCanvas.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Sim/PaintCanvas.cs),
[DecalStamp.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Sim/DecalStamp.cs),
[README.md](https://github.com/tymsky/OpenGG/blob/main/README.md).

1. **Content-pack consistency is a pure function returning a list of errors.**
   `Validation.Validate(ContentPack)` checks: duplicate part IDs; unknown fastener kind; no tool
   handles a fastener kind; `needsParts` referencing unknown part; duplicate slot IDs per car;
   unknown `Parents`/`BlockedBy`; default part missing; default part's `SlotType` differs from
   the slot's `SlotType`; required slot lacking default; parent/mounting cycle detection via
   DFS (`1 = visiting, 2 = done`); job/diagnosis references to unknown families/parts.
   *Transfer:* run the same referential-integrity validator over the 2-5 Racer catalog/mods and
   workshop hardware graph (slots, parent mounts, blockers, required stock defaults) and fail CI.
2. **Typed rule results drive UI feedback.** `VehicleRules` returns
   `Check(bool Ok, string Code, string Msg, Slots, Names)`: e.g. `empty`, `occupied` (slot already
   filled), `no_fit` (`part.SlotType != slot.SlotType`), `no_parent` (`needsParts` prerequisites
   not installed), `closed`/`blocked` for `BlockedBy` blockers (openable ones can be opened),
   `wrong_tool`, `children` when mounted children/remove-after parts remain, `fastened` (bolts
   still tight), `worn_out`. `MountedChildren` walks both slot parents and the installed part's
   own `Mounts` with `MountsAny` (a part mounted on any one of several mounts only blocks removal
   when it is the last remaining mount). `Completeness(Missing, Loose)` reports unfinished cars.
   *Transfer:* workshop and customisation state changes should return concrete typed codes and
   names for UI messages/tests instead of bools; wheel/tyre/brake/seats/steering installs should
   validate slot type and parent chain.
3. **Paint canvas isolates panels; decal stamp fills within surfaces only.** Each paintable panel
   has its own square of the 256×256 paint image; `FillUv` and `Dab` clip to that panel square so
   paint cannot bleed onto neighbouring panels. `DecalStamp.Texels(width, height, grid)` takes
   screen-space decal samples with `(X, Y, Color, SlotId, Surface)`, rasterises triangles between
   neighbouring samples only when all four corners share the same `Surface` and screen gap is
   `≤ MaxGap (12)` pixels, assigning each covered texel the nearest corner's colour and `SlotId`.
   This is explicitly a fix for dot gaps when painting a slanted/small panel, without bridging
   surfaces laid apart in the texture. *Transfer:* for freehand decals/vinyl masks, sample onto a
   per-panel mask with surface identity and clip to panel bounds; check coverage of the decal box
   and absence of bleed into adjacent panels/glass.

## 4. Rejected or low-yield findings

- **No new vehicle/customisation entries in general C#/.NET lists.** `awesome-csharp` and
  `awesome-dotnet` yielded only SkiaSharp (already used), test/approval libraries (Verify,
  Snapshooter, xUnit), and general 3D/image libraries (Helix Toolkit, AssimpNet, ImageSharp,
  Magick.NET). They confirm the C# ecosystem for a contact-sheet/regression harness but do not
  teach cosmetic fitting.
- **Open-source racing games remain asset/simulation references in these lists.** Re-checking
  awesome-open-source-games, awesome-gamedev and all osgameclones YAML produced no new repo that
  claims part/livery validation; OpenGG is the one new open-source engine with reusable content
  validation and paint/decal logic.
- **Licences to watch:** UCGT has no SPDX licence and only grants inspiration with credit;
  `awesome-fivem-vehicles` and osgameclones return NOASSERTION; BeamNG-Livery-Maker has no
  licence detected; cortex-labs is source-available/NOASSERTION. Verifier/validator/fivem code
  (MIT) is safe to read and reimplement; GPL-3.0 repos (Binary, Sollumz, OpenGG, Ego) are fine to
  study for algorithms but copy only if GPL-compatible or reimplement independently.
- **README/tree-only items:** Monkey-Tool, BeamNG-Livery-Maker, Ego-Engine-Modding, and all
  osgameclones entries beyond OpenGG. Their claims come from README/tree/list metadata, not source
  code. ForzaTechStudio's behavioural details come from its in-repo docs plus a small source
  inspection; its actual parsing/rendering implementation was not audited.
- **Not verified visually:** no game screenshots/video or generated renders were inspected in
  this pass; UI claims come from docs/source fields.

## 5. Actionable for 2-5 Racer

1. **Add an `--audit` (or `--check-parts`) mode next to `--parts` with a stable finding
   vocabulary, severities and fix hints.** Model it on liverykit's `ALL_CHECKS` / `fatal, high,
   low` and fivem-vehicle-validator's error/warning + `fix`, `--json`, exit-1-on-error contract.
   Suggested findings tied to existing fit data: `attached`/`floating` (gap from part underside to
   measured `tg`/`ng`/`rg`/`sgw` profile), `penetrates` (part vertices inside body), `z-fight`
   (coplanar overlap), `seam-gap`/`step-mm`, `invisible` (occluded/zero visible pixels),
   `unmatched-style` (option produced no triangles/changed no pixels), `asymmetric-lr`,
   `wheel-clash`/`arch-clearance`/`ground-clearance`, `fender-covered` (tyre outer face vs
   flare), `wrong-material-flag` (paintable/livery flag on wheels/glass/hardware), `fit-stale`.
   Never let "checks skipped" print the same thing as "no findings".
2. **Keep thresholds as named constants and use two-level bands.** Borrow liverykit's named bar
   style (`BARELY_SEEN`, `MUST_LAND_ON`, `minCross`, flatness 25°, text curve 30/45°, mm minimums)
   and the validator's error/warning bands (e.g. wheel-arch gap below X mm = error, below 2X = warn).
   Put per-slot/per-part-class rules in data, not hidden conditions, so a check that must be
   ignored can be disabled explicitly with a reason.
3. **Gate every car × slot × option with geometry and pixel-diff checks before Jev.** Current
   `PartsSheet.Run` renders rows of cars against options; add a per-cell "stock vs modified" diff
   mask and report changed-pixel count, part bounding box overlap with body, contact band area,
   symmetry, and whether the part is wholly occluded. Follow liverykit `--shot` and its report of
   skipped geometry: render standard views (`left`, `three-quarter`, `front`, `rear`, `sheet`) and
   carry a manifest of exactly which checks ran; use it to seed the Jev rubric with objective
   failure labels (floating, bolted-on box, swallowed part, mismatched paint, gap, penetration).
4. **Validate the part/attachment graph like OpenGG + ForzaTechStudio.** For workshop hardware
   and catalog entries, check duplicate IDs, unknown parent/blocked-by/mount targets, missing
   stock/default parts, `SlotType` compatibility, parent cycles, required slots without defaults,
   and strict mode failing on missing referenced model/fit assets. For kits, model the coupled
   slots (front bumper ↔ fenders/skirts/rear bumper/hood, wheel offset ↔ fender push) and reject
   partial kit states (UCGT `ASLINK` + Forza upgrade levels). Treat attachment targets as named
   typed hardpoints (locators) and verify exhaust tips/plates/grilles/mirrors stay attached to the
   active slot's surface across all five styles and 1,241 cars.
5. **Validate per-part material/paint/vinyl flags.** Add a check analogous to UCGT's `%_SKIN1`
   and window-shader checks: paintable/livery-receiving vertices only on body panels; wheels,
   rims, tyres, brakes, glass, lights and hardware use their own paint channels or fixed
   materials; kit parts keep consistent body-paint treatment; no part has degenerate/zero-area
   triangles or zero-range fake-AO vertex colours.
6. **Make vinyl/livery fitting measurable and axis-aware.** Give each vinyl pattern/projection a
   panel-aware report: fraction of mask landing on body geometry vs empty atlas (`off-mesh`),
   fraction visible from trackside (`visible`/`safe`), curvature `bend`, contrast against the
   paint under it (3:1), minimum feature/text size in mm, no-op/wrong-panel detection, clipping
   across panel boundaries, and overlap warnings. Handle mirror transforms with the u/v axis sign
   rules from liverykit (avoid reversed/upside-down liveries on opposite flanks); deduplicate
   instanced/shared UV rectangles so a pattern is painted once per rect group, not stacked per
   instance; use OpenGG's per-panel clip + same-surface rasterised decal fill as a model for
   avoiding bleed and dot holes.
7. **Upgrade the contact sheet and turnaround preview with debug overlays.** Follow Sollumz's
   wheel-instance preview: render every wheel/hardware position from the measured mounts on all
   four arches (mirroring left/right correctly) and warn when a mount cannot be matched; add
   optional overlays for part-only isolation, contact/penetration heatmap, and selected UV/atlas
   faces (ForzaTechStudio UV-maps view) plus cell labels/car ID/option name. Add a deterministic
   random sampling protocol (seeded) and regression baseline hashes/thresholds for the sheet so
   random-car audits are reproducible.
8. **Polish workshop interactions with typed checks and safe editing.** Use OpenGG's
   `Check(Code, Msg, Slots, Names)` pattern for install/remove/blocker/prerequisite feedback,
   surface `MountedChildren`/`MountsAny` in the workshop UI, and follow Binary/Monkey-Tool
   patterns for part-tree authoring (clone/move/sort/find-replace) and click-to-move 3D hardpoints
   with pending changes committed once on Save (plus a single backup). This fits the existing
   `GameUi.Custom/Workshop/Bench` screens without changing the catalog model.
