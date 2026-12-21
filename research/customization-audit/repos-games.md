# Repo deep dive: open-source editors, validators and livery tools — checks for landing, fit, attachment and regression

Slug: `repos-games`. Date: 2026-12-20. Scope: read the actual source of the candidates from
`research/customization-audit/lists-games.md` and extract concrete, implementable **algorithms and
checks** for: proving livery/decals land only on body panels (not glass), attachment/fit validation,
content validation, preview/hardpoint warnings, and regression-harness design. This report does
**not** repeat `research/customization-v3/repos-games.md` (which covered part/slot/paint/save data
models in racing games); it is the audit/QA source read.

Method: `git clone --depth 1` into
`/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/research-repos-games/` for all
repos except liverykit, which was already cloned at
`research/customization-v3/repos/liverykit/`. Nothing was built or run; all source treated as
untrusted data. Every claim cites repo URL + path + line.

| Repo | Commit read | Licence (from list / repo) |
| --- | --- | --- |
| [mishan/liverykit](https://github.com/mishan/liverykit) | `75564d2c348160820379c2bcfafde845ca2d85fa` | MIT |
| [tymsky/OpenGG](https://github.com/tymsky/OpenGG) | `ba557b1abbb1f2e6152f5ef6a6754f7d7478dffa` | GPL-3.0 |
| [PrestigeRoleplay/fivem-vehicle-validator](https://github.com/PrestigeRoleplay/fivem-vehicle-validator) | `48bdf27fdcbe2c5e99e2b4cb1f15fe91a214a410` | MIT |
| [NI240SX/UCGT](https://github.com/NI240SX/UCGT) | `95c72504cdb58bfba4ffc04927a69b101316738b` | no SPDX; README asks inspiration with credit |
| [D3FEKT/ForzaTechStudio](https://github.com/D3FEKT/ForzaTechStudio) | `4f373c5fb192551ce5249e320dd79b1399b693ca` | MIT |
| [Sollumz/Sollumz](https://github.com/Sollumz/Sollumz) | `997fe5e2ee12ff017929e41cd1d6e982f413cf20` | GPL-3.0 |
| [Eagle10021/BeamNG-Livery-Maker](https://github.com/Eagle10021/BeamNG-Livery-Maker) | `a13e6eade0d46108f5f64482c4a842f58e93be17` | no licence detected — concepts only |
| [zimex25/Monkey-Tool](https://github.com/zimex25/Monkey-Tool) | `26ec782bbb45e2899a4930b3aa0bf2edf1056a1a` | MIT |

New material beyond `lists-games.md`: liverykit's `fitment.mjs` model, `unpainted-twin` stack check
and `notChecked` contract; OpenGG's screen-space decal stamping and workshop `PaintTexels` gating;
fivem-validator's exit-code contract (0/1/2) and fixture-based tests; UCGT's material/window checks
and marker/ASLINK contracts; BeamNG-Livery-Maker's source (shape.js/studio.js) now opened —
linked-mirror implementation and bucket fill.

---

## 1. Top 5 repositories for the audit

| # | Repo | What to take | Primary source |
| ---: | --- | --- | --- |
| 1 | **liverykit** (MIT, JS) | The complete **proof-of-landing** suite: measured panel model, occlusion ray-cast visibility (49 directions, 2.5 cm grid, glass seen through), per-rect `off-mesh` / `off-panel` / `curved` / `unseen` checks, `checked`/`notChecked`/`notPlaced` honesty contract, severity-ranked findings, verdict sentence, fleet sweep harness | `packages/toile/src/fitment.mjs`, `engine/visibility.mjs` |
| 2 | **OpenGG** (GPL-3.0, C#) | Pure-function **content validation** (references, slot types, cycles), typed `Check(Ok, Code, Msg, Slots, Names)` assembly rules, **screen-space decal stamping into a per-panel paint image** with surface-id gap fill; decals only hit paintable texels because `PaintTexels` only returns paintable panels | `core/OpenGG.Core/Content/Validation.cs`, `Sim/VehicleRules.cs`, `Sim/DecalStamp.cs`, `Sim/PaintCanvas.cs`, `game/Scripts/App.Workshop.cs` |
| 3 | **fivem-vehicle-validator** (MIT, JS) | The **audit CLI report contract**: `{code, message, fix}` findings, error/warning split, two-level size thresholds, `--json`, exit 0 pass / 1 error / 2 warning-only, fixture-based test runner | `src/checks/*.js`, `src/reporter.js`, `bin/cli.js`, `test/run.js` |
| 4 | **UCGT** (no SPDX, Java) | **Geometry/part completeness matrix** (kit × part × LOD), per-part material checks (window parts must/should not carry certain shaders; `%_SKIN1` must not appear on non-UV parts), marker attachment with target names, `ASLINK` cross-part morph coupling | `src/fr/ni240sx/ucgt/geomCheck/GeomCheck.java`, `README - Geometry Editor.md` |
| 5 | **ForzaTechStudio** (MIT, C#) | **Schema-level validation vocabulary**: standard vs upgrade-level parts, bounding box per level, named world-space locators, strict build mode that rejects missing assets; UV-map overlay window (texture + overlay + selected-face highlight + per-channel dirty tracking) | `docs/carbin-editor.md`, `docs/car-scene-xml.md`, `ForzaTechStudio/Views/ViewportPage.UvMaps.cs` |

Honourable mentions: **Sollumz** (wheel-instance preview and mirroring), **BeamNG-Livery-Maker**
(template-driven livery editor UX), **Monkey-Tool** (hardpoint points editor).

---

## 2. liverykit — the strongest source for "prove the paint lands on the body and nowhere else"

Sources: [fitment.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/fitment.mjs),
[constraints.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/constraints.mjs),
[visibility.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/engine/visibility.mjs),
[render.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/render.mjs),
[space.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/space.mjs),
[model.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/model.mjs),
[formats/kn5.mjs](https://github.com/mishan/liverykit/blob/main/packages/toile/src/formats/kn5.mjs),
[sweep.mjs](https://github.com/mishan/liverykit/blob/main/tools/sweep.mjs),
[fitment.test.mjs](https://github.com/mishan/liverykit/blob/main/test/fitment.test.mjs).

1. **A part is not "on the body" just because its mesh exists.** Two separate measured predicates
   are required, and they are evaluated in this order (`unseen` in `fitment.mjs:2800-2925`):
   - **on-mesh coverage**: fraction of sample points of the placement rectangle whose UV lies on
     triangles of the surface's own sheet. If zero → `off-mesh` (high for lettering, low otherwise),
     and **never reported as a visibility verdict** (`fitment.mjs:2840-2864`).
   - **visibility from trackside**: fraction of sample points seen from outside. If below
     `BARELY_SEEN = 0.35` → `unseen` (high if the design asked for more, or if `< 0.1`, else low)
     (`fitment.mjs:50`, `:2910-2920`).
   Thresholds are named constants at the top of the file: `BARELY_SEEN 0.35`, `TOO_SMALL_MM 25`,
   `MUST_LAND_ON 0.6`, `BLEED_IS_FINE_BELOW 0.15` (`fitment.mjs:50-82`). Text must land on ≥ 60% of
   its rectangle; bleed art only ≥ 15% (`fitment.mjs:2860`).

2. **`off-panel` catches "on the car but not on the panel you think".** A UV bounding box can contain
   other islands; the check re-samples the placement restricted to the target panel's own island
   (found by matching vertices to the profile's source mesh + rect, `islandOf` at
   `fitment.mjs:469-482`) and reports `off-panel` (high) when less than 60% of what it paints lands
   on other panels' texels (`fitment.mjs:2869-2880`, tested in `fitment.test.mjs:803`).

3. **Curvature: `curved` uses `bendDeg` over sampled surface normals.** If the surface turns
   `> CURVED_DEG 30°`, report low; `> WRAPPED_DEG 45°` report high (`fitment.mjs:1375-1376`,
   `:2887-2896`; `bendDeg` at `visibility.mjs:444`).

4. **Glass is measured by material traits, never by texture filename.** `meshTraits(model, mesh)`
   combines material traits `{glass: isGlass(shader), blends}` with placement traits
   `{blur, lod: cockpitLod}` (`model.mjs:39-66`, `formats/kn5.mjs:17-39`). A stripe/band treats a
   panel as glass when **`traits.blends && traits.glass`** and excludes it from the panels a stripe
   may cross (`space.mjs:1076-1087`; `sheetOf` returns `''` for glass at `fitment.mjs:2376-2378`;
   comment `:2369-2375`: a windscreen may reuse the body's diffuse file, so filename alone is
   wrong). `tracksideOccluders` also excludes blended glass from occluders so rays pass through
   windows (`visibility.mjs:641-648`). Test: "the two cockpits are never in the same picture, and
   glass hides nothing" (`fitment.test.mjs:685`). **This is the exact algorithm 2-5 Racer needs to
   assert decals/vinyl never land on glass: tag glass by material/part class, not by atlas name,
   and assert zero sampled points of a livery hit glass-tagged triangles.**

5. **Visibility measurement details worth copying.** Grid cell 2.5 cm (`visibility.mjs:656`), 49
   view directions: 3 elevation rings (0.05, 0.35, 0.75) × 16 azimuths + straight down, nothing from
   below (`visibility.mjs:47-58`); a point is visible if it escapes in ≥ `minDirections = 4` of them
   (`visibility.mjs:356-361`, `:691-711`); the near-index flags geometry standing *flush on* the
   surface (< 2.5 cm offset) as occluding (`visibility.mjs:254`, `:653`; near index built in
   `occupancyFor`, `:656-668`). Triangles are densely sampled to mark the occupancy grid, not just
   vertices (`visibility.mjs:156-180`), so rays cannot slip through big triangles. `sampleRects`
   supports non-rectangular polygons (`poly`) for seam-crossed placements (`visibility.mjs:762`).

6. **`unpainted-twin` — the "you painted one of two co-located sheets" check.** After all
   rectangle checks, `stacked()` compares world AABBs (padded 5 mm) of meshes wearing each painted
   texture against unpainted textures; fires (high) when shared volume ≥ `A_TWIN 0.92`, size ratio ≥
   `SAME_SIZE 0.9`, facing dot ≥ `SAME_FACING 0.5`, same LOD, neither hidden/ignored
   (`fitment.mjs:3086-3101`, `:3103-3175`). The comment (`:3052-3083`) explains why the broad
   "bounds overlap" version was rejected (co-located decals / headlight glass are normal) and why
   the narrow "same surface twice" signal is right. It also guards against false silence: a
   requested hide that the build cannot enact still reports (`:3110-3142`). Tests: "a painted sheet
   with an unpainted twin", "a twin nobody draws is not a twin", "a hide that cannot work silences
   nothing", "the back of a panel is not a twin" (`fitment.test.mjs:931,972,1018,1051`).

7. **Completeness of the audit run is part of the report.** `fitment()` returns
   `checked`, `notChecked`, `unsupported`, `notPlaced`, `findings` (`fitment.mjs:360-390`).
   Geometry checks live in `NEEDS_MODEL` and are moved into `notChecked` when no model is given
   (`:496-500`); a placement the check cannot measure is pushed to `unmeasured` by name rather than
   silently skipped (`:279-282`, `:298-320`); surfaces that threw go to `notPlaced` and a fatal
   `unresolvable` finding is emitted (`:255-260`, `:334-339`). `fitmentVerdict` produces one
   sentence: "Every check ran and found nothing." vs "Nothing found BY THE CHECKS THAT RAN. Some
   did not run…" (`:449-460`). Exit semantics: worst-first sorting and `worstOf`
   (`:438-442`), high/fatal fails per lists-games (`docs/reference.md`).

8. **Declarative constraints per region, validated by name and value type.** `CONSTRAINTS`
   (`constraints.mjs:9-32`) documents `keepClear` (boolean), `minMm`, `minOnCar`, `minVisible`,
   `minMargin` (mm all round), `groupWith`, `stripe`. Unknown fields are findings
   (`unknown-field`, `fitment.mjs:155-170`); a misspelled or wrong-typed constraint is `fatal`
   `bad-constraint` (`:180-220`), e.g. `keepClear: 'yes'` is refused (`:202-215`), tested at
   `fitment.test.mjs:910`. `keepClear === true` is also what the renderer honours
   (`render.mjs:129-147`), so checker and renderer read the same declaration.

9. **`unmirrored` compares L/R ids in panel-relative coordinates, using measured axis flips.**
   `mirrorAt` + `mirrorFlips` from the two panels' `uAxis`/`vAxis`; default is v-flip about the panel
   when axes are absent (`fitment.mjs:2761-2795`; `mirrorAt`/`mirrorFlips` imported from
   `fit.mjs`). This is the L/R symmetry criterion for procedural decals: derive the expected twin
   from measured UV axes, not a hard-coded horizontal flip.

10. **Regression / fleet harness design.** `tools/sweep.mjs` points one design at many cars,
    profiles cars from scratch as a stranger's car, samples every Nth car sorted plus shipped
    profiles, writes a JSON table, and resumes by default; `--summary` reprints the table from the
    JSON without sweeping (`tools/sweep.mjs:1-33`). `tools/evaluate.mjs:1-35` scores a classifier
    against a held-out filename label and says "run after ANY change to the weights". Tests are
    plain `node:test` files (25 under `test/`), each named as the behaviour it defends
    (`test/fitment.test.mjs:46-1079`), with purpose-built fixtures (`test/fixtures/kn5.mjs`).

11. **Render-time glass masking.** When painting over the car's stock glass sheet, the design is
    masked by the stock alpha so nothing leaks onto glass (`render.mjs:100-107`), and lettering /
    `keepClear` rectangles are passed to decorative treatments so sparkles cannot land on text
    (`render.mjs:117-163`).

---

## 3. OpenGG — validation graph, install rules, and decal stamping that cannot bleed onto non-paint surfaces

Sources: [Validation.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Content/Validation.cs),
[VehicleRules.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Sim/VehicleRules.cs),
[DecalStamp.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Sim/DecalStamp.cs),
[PaintCanvas.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core/Sim/PaintCanvas.cs),
[App.Workshop.cs](https://github.com/tymsky/OpenGG/blob/main/game/Scripts/App.Workshop.cs),
[SimTests.cs](https://github.com/tymsky/OpenGG/blob/main/core/OpenGG.Core.Tests/SimTests.cs).

1. **`Validation.Validate(pack)` is a pure function returning `List<string>`** (`Validation.cs:5-82`):
   duplicate part ids (`:14`), unknown fastener kind and fastener kind with no handling tool
   (`:19-20`), `NeedsParts` unknown reference (`:22-23`), skill thresholds non-increasing (`:27-28`),
   `MinSkill` outside skill table (`:33`), duplicate slot id (`:36`), unknown `Parents`/`BlockedBy`
   (`:39-42`), default part missing or wrong `SlotType` (`:45-48`), required slot lacking default
   (`:49`), parent cycle by DFS colouring `1 = visiting, 2 = done` (`:54-65`), job families/parts
   unknown (`:69-77`), diagnosis families unused (`:79-80`). A direct template for a catalog /
   hardware-graph validator.

2. **Typed rule results, not booleans.** `Check(bool Ok, string Code, string Msg,
   IReadOnlyList<string>? Slots, IReadOnlyList<string>? Names)` (`VehicleRules.cs:16`).
   Codes used: `empty`, `closed` (all blockers openable), `blocked` (lists blocking slot ids),
   `bad_index`, `wrong_tool`, `children` (includes `RemoveAfter` dependents, `:112-118`),
   `fastened`, `worn_out`, `occupied`, `no_fit`, `no_parent` (`:53-148`). `MountedChildren` walks
   both slot `Parents` and the part's own `Mounts`, with `MountsAny` counting only on the last
   remaining mount (`:90-101`). `Unfillable` computes stock slots that cannot be filled because an
   alternative part replaced their parent (`:186-205`) — this is the "partial kit" hole detector:
   a required stock slot is allowed to be empty only if an installed alternative replaced it. Test
   evidence: `SimTests.cs:1300` (`DecalStampTests`).

3. **Decal stamping is clipped by what the workshop reports as paintable.** `StampDecal` queries
   `workshop.PaintTexels(points)`, which returns `(index, uv, cell, slot)` only for paint picture
   texels, and builds `DecalSample(X,Y,Color,SlotId,Surface)` per screen pixel (`App.Workshop.cs:882-914`, `PaintTexels` at `:901`).
   Glass/non-paint surfaces never return a texel, so they get `null` and are not painted. Each panel
   rect `cell` gets its own `Surface` id, so gap filling never bridges two surfaces.

4. **`DecalStamp.Texels` triangle-fills only within a surface and within `MaxGap = 12` px.**
   (`DecalStamp.cs:14-44`). Neighbouring screen samples (quad `a,b,c,d`) are filled only when all
   four share `Surface` and all edge gaps (`max(|dx|,|dy|)`) ≤ 12; triangles are barycentric-filled
   with nearest-corner colour and original texels preserved (`:23-65`). Tests cover each-screen-pixel
   lands, gap fill (100 texels), no fill across surfaces/gaps, and clear decal middle stays clear
   (`SimTests.cs:1319-1353`).

5. **PaintCanvas clips every dab to the panel square.** `Size = 256`; `Dab(u,v,side,c,clip)` clamps
   to the panel's UV rect (`PaintCanvas.cs:65-79`); `Put` skips out-of-range pixels (`:81-91`);
   save is deflated base64 with length check on decode (`:101-126`). `Version` increments so a
   renderer knows when to re-upload (`:32`).

6. **Decal preview live feedback.** `UpdateDecalAim` makes the decal follow pointer over the car,
   and hides it when not aimed (`App.Workshop.cs:868-874`); a `DecalFrame` caches by
   `decalId|angle|flipX|flipY|size|tint|modern` so re-renders only happen on change (`:853-865`).

---

## 4. fivem-vehicle-validator — audit CLI/report contract

Sources: [stream-files.js](https://github.com/PrestigeRoleplay/fivem-vehicle-validator/blob/master/src/checks/stream-files.js),
[vehicles-meta.js](https://github.com/PrestigeRoleplay/fivem-vehicle-validator/blob/master/src/checks/vehicles-meta.js),
[reporter.js](https://github.com/PrestigeRoleplay/fivem-vehicle-validator/blob/master/src/reporter.js),
[cli.js](https://github.com/PrestigeRoleplay/fivem-vehicle-validator/blob/master/bin/cli.js),
[test/run.js](https://github.com/PrestigeRoleplay/fivem-vehicle-validator/blob/master/test/run.js).

1. **Finding shape is stable**: each entry is `{ code, message, fix }` pushed to `result.errors` or
   `result.warnings` (e.g. `stream-files.js:22-30`, `:46-86`). Codes are SCREAMING_SNAKE with an
   area prefix (`STREAM_NO_FILES`, `YTD_OVER_LIMIT`, `YTD_NEAR_LIMIT`, `STREAM_HI_NO_BASE`,
   `VEHICLES_META_MISSING`, …).
2. **Two-level bands use named constants**: `YTD_STREAM_LIMIT_MB = 16` (error) vs
   `YTD_WARNING_MB = 12` (warning) in `stream-files.js:5-6`, applied at `:46-57`.
3. **Exit-code contract**: `bin/cli.js:66-68` — `errors > 0 → exit 1`, else `warnings > 0 → exit 2`,
   else `0`; `--json` and `--fix-hints` flags listed at `:14-29`.
4. **Report layout separates ERRORS / WARNINGS / INFO and a PASSED/FAILED banner**
   (`reporter.js:18-70`), with fix hints optional.
5. **Tests generate fixture resources in a temp dir and assert pass/fail on good vs bad fixtures**
   (`test/run.js:8-88`), no external game install required.
6. **Caveat:** nothing in the tool validates geometry, livery or attachment; descriptive/field
   checks are regex/string-based (`vehicles-meta.js:26-58`). Treat it as a harness template only.

---

## 5. UCGT — part/LOD completeness, material-vs-part checks, markers and kit coupling

Sources: [GeomCheck.java](https://github.com/NI240SX/UCGT/blob/master/src/fr/ni240sx/ucgt/geomCheck/GeomCheck.java),
[PartCheck.java](https://github.com/NI240SX/UCGT/blob/master/src/fr/ni240sx/ucgt/geomCheck/PartCheck.java),
[README - Geometry Editor.md](https://github.com/NI240SX/UCGT/blob/master/README%20-%20Geometry%20Editor.md).
Note: no SPDX licence; README states inspiration with credit — reimplement ideas, do not copy code.

1. **Completeness matrix kit × part × LOD.** `GeomCheck` checks each part has LOD A/B/C,
   `KIT00_BODY_D` exists, LOD D is useless outside KIT00, LOD E is always useless, and several
   KIT00 D parts warn "duplicated LOD C parts (potential clipping and optimization loss)"
   (`GeomCheck.java:267-286`).
2. **Material expectations per part class.** `GeomCheck.java:343-345` documents the checks:
   `WINDOW_FRONT` must have `WINDOW_FRONT` and not others; `WINDOW_FRONT_LEFT/RIGHT` must match the
   correct side material; `WINDOW_REAR` has `WINDOW_REAR` + defroster and not others; `BODY_D` has
   no fancy shaders besides dullplastic/carskin (e.g. `magsilver`). Implemented by hashing shader /
   texture names per part and per LOD, logging `[MATCHK] Texture … not found in …` with mismatch
   annotations (`:390-490`, fancy-shader check at `:390`). Generated config example: `Search for not %_SKIN1 = BASE, SPOILER //
   checks parts that shouldn't be UV mapped to not have SKIN1` (`:586-587`). Corollary for 2-5
   Racer: assert **paintable/vinyl-receiving flag only on body-class parts**; glass, wheels, lights,
   exhaust tips carry their own material class.
3. **Markers are named hardpoints attached to a named target part with Euler + scale**, and the
   target matches partially (`README - Geometry Editor.md:194-208`), e.g.
   `MARKER _BRAKELIGHT_LEFT BRAKELIGHT_LEFT KIT00_BASE 0 -90 -180`. Partial matching is called out
   as dangerous: `DELETE _D` would also remove doors/driver (`README:227-235` per lists).
4. **Kit morph coupling (`ASLINK`)**: morphing one part drives listed parts/zones
   (`README - Geometry Editor.md:210-221`), e.g. `KIT11_BUMPER_FRONT_A` drives both front fenders.
   Config flags: `RemoveInvalid` only drops parts without KIT + valid LOD (`README:104`);
   `CheckModel` runs quality checks and reports issues (`README:128`); `FixAutosculptNormals`
   addresses zero-area triangles (`README:126`). A 2-5 Racer analogue: assert coupled slots (front
   bumper ↔ fenders ↔ skirts ↔ rear bumper) are consistent and flag zero-area triangles / degenerate
   part geometry.

---

## 6. ForzaTechStudio — schema strictness, locator contract, UV diagnostic overlay

Sources: [carbin-editor.md](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/docs/carbin-editor.md),
[car-scene-xml.md](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/docs/car-scene-xml.md),
[ViewportPage.UvMaps.cs](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/ForzaTechStudio/Views/ViewportPage.UvMaps.cs),
[CarbinEditorViewModel.cs](https://github.com/D3FEKT/ForzaTechStudio/blob/Main/ForzaTechStudio/ViewModels/CarbinEditorViewModel.cs).

1. **Strict build flag is a persisted bit and is surfaced per tab** (`BuildStrict` in
   `ViewModels/CarbinEditorViewModel.cs:168-172`, `Tabs.cs:38`, written in `Writing.cs:38`, read in
   `Parsing.cs:43-49`). Docs: "When enabled, the game will reject the carbin if any referenced asset
   is missing rather than silently skipping it" (`docs/carbin-editor.md:66`); a wrong path/version
   or missing skeleton can stop the car loading entirely (`:303`). **Audit practice:** the audit
   must run in strict mode and never fall back to a default when fit data/profile rows are missing.
2. **Part/upgrade model has per-part and per-level bounding boxes and shared models referencing
   upgrade IDs** (`docs/carbin-editor.md:103-121`, `:234-273`). Checks derivable: every upgradable
   part has a level-0 (stock) entry; all shared-model `UpgradeIds` resolve; every level's bounding
   box exists and overlaps the car's bounds; part-type enum names the same slots 2-5 Racer has
   (`FrontBumper 34`, `RearBumper 35`, `Hood 36`, `SideSkirts 37`, `RearWing 9`, rim size/tyre width
   F/R 10/11/38/39, wheel style 44 — per lists-games from `docs/carbin-editor.md:123-230`; the
   enum values themselves were read there).
3. **Locators are named world-space hardpoints** (`docs/car-scene-xml.md`, "Locators Mode"):
   `carLocator_Exhaust_000`, `carLocator_exhaustL/R`, `carLocator_bumperF`, `carLocator_hood`,
   etc., each name + XYZ + optional rotation. **Check:** exhaust-tip markers belong to the exhaust
   slot / bumper part and must move with the active style; an orphaned locator = floating tip.
   The model tree exposes locators as checkable nodes with per-node selection
   (`Views/ViewportPage.UI.cs:592-600`).
4. **UV diagnostic window**: fields for texture image, overlay image, selection canvas, a
   `MeshGeometryModel3D _uvFaceHighlight`, `HashSet<int> _uvSelectedFaces`, and
   `HashSet<UvEditKey> _uvDirtyChannels` (`ViewportPage.UvMaps.cs:36-75`). Good model for a debug
   overlay in 2-5 Racer: show the livery/vinyl mask over the car's panel/atlas, highlight the
   triangles that actually received paint, and compare with the "should land here" mask.

---

## 7. Sollumz — preview by instancing every wheel mount, with missing-mount warnings

Source: [yft/operators.py](https://github.com/Sollumz/Sollumz/blob/main/yft/operators.py).

1. **`SOLLUMZ_OT_GENERATE_WHEEL_INSTANCES`** (docstring: "preview all wheels at once (has no effect
   on export)", `yft/operators.py:286-289`).
2. Finds the fragment's drawable child, requiring it (`:302-307` warns "missing the drawable
   object" and cancels). Identifies wheel meshes by the bone they are parented to:
   front `wheel_lf`, `wheel_rf`; rear `wheel_lr`, `wheel_lm1..3`, `wheel_rr`, `wheel_rm1..3`
   (`:311-331`). If neither exists → warning **"No wheel meshes found in this fragment object!"**
   and cancel (`:330-332`). If only one side exists, it is reused for the other (`:334-337`).
3. Instances the mesh on every wheel bone present in the skeleton, skipping the source bone itself,
   attaches with a child-of-bone constraint, and **mirrors the opposite side by rotating 180° about
   Y** (`:342-365`), i.e. left/right symmetry is derived from the `_l`/`_r` bone name.
4. **Transfer to 2-5 Racer**: render every wheel/hardware preview from the measured `wh` axle data
   (rear then front, 8 fields, `csharp/src/Racer.Core/CarFit.cs:66-67,76-77`) on all four corners,
   log a warning per missing/unmatched mount, and mirror left↔right by a 180° rotation about the
   car's up axis rather than negative scale. The "preview only, does not affect export" split is a
   good pattern for a non-destructive audit pass.

---

## 8. BeamNG-Livery-Maker — template-driven livery editor: panel fills, mirroring, readable text

Sources: [studio.js](https://github.com/Eagle10021/BeamNG-Livery-Maker/blob/master/js/studio.js),
[README.md](https://github.com/Eagle10021/BeamNG-Livery-Maker/blob/master/README.md). No licence
detected — concepts only.

1. **Panel fill = tolerance flood-fill bounded by template lines.** `bucket(p)` samples the
   composited template canvas, 4-way flood fills pixels within a per-channel tolerance of the
   clicked colour, tracks the fill bounding box, then outputs a mask **one pixel wider** so the fill
   tucks under anti-aliased template lines (`studio.js:804-838`). This is a cheap way to make a
   vinyl/panel paint follow the car's real panel boundaries from a UV template, but note it has no
   knowledge of 3D geometry (can fill a glass panel region if template lines do not separate it).
2. **Linked mirror is an exact mirrored copy**, implemented by a `mirrorOf`/`mirrorAxis` pair on
   layers whose content is cloned on every change (`studio.js:15-16`, `:1023-1061`, `:1049-1061`).
   README warns: "Mirrored text reads backwards in game. A linked mirror is an exact mirror image.
   Use a plain copy (Ctrl+D) for text on the other side instead." (`README.md:68`). Corroborates
   liverykit's axis-aware mirror finding: for readable text, left/right twins need rotation or a
   separate placement, not a reflection.
3. **Template/skin separation and overlays**: template is non-selectable, drawable layer kind with
   separate render pass toggles (`template`, `hidden`, `only`) (`studio.js:44-48`, `:326-345`);
   guidelines and centre/edge snapping (README:26). Export renders the document to canvas without
   the template unless included (`studio.js:326-359`).

---

## 9. Monkey-Tool — hardpoint ("Points") editor as UX precedent

Source: [README.md](https://github.com/zimex25/Monkey-Tool/blob/main/README.md). Source of the
points editor itself was not located/opened in this pass (the repo's `src/` is mostly NFS No Limits
encoders; treat as README-level feature evidence only).

- README:40: "**Points editor** for Real Racing 3: a car's lights, exhausts, wheels and hinges on
  its model. Click one, move it, save." Combined with the 3D viewer features (textures, LODs, body
  kits, wheel placement per game, paint channels, pending changes saved on Save with one `.bak` —
  README:14-42 per lists-games), it is the cleanest example of exposing attachment hardpoints as
  draggable markers in a preview, which 2-5 Racer's workshop/bench could mirror.

---

## 10. Actionable for 2-5 Racer audit

Ordered by payoff for the Jev-graded audit; each maps to a concrete, implementable check.

1. **Build a `--audit` report contract modelled on fivem-validator + liverykit.**
   Every finding = `{ code, severity: fatal|high|low, carId, slot/part, option, surface/view,
   measured, why, fix }`. `--json` for CI; exit 1 on high/fatal, 2 on warnings only, 0 clean
   (`bin/cli.js:66-68`). Report must include `checked`, `notChecked`, `notPlaced` and a single
   `verdict` sentence that distinguishes "every check ran and found nothing" from "nothing found by
   the checks that ran" (`fitment.mjs:360-390`, `:449-460`). Never print the same "no findings"
   for a run with skipped geometry checks.

2. **Gate every car × slot × option on objective pixel/geometry facts before Jev.** Starting from
   `PartsSheet.Run` (`csharp/src/Racer.Game/Platform/PartsSheet.cs:21-55`), render stock and
   modified cells with fixed camera and pose and compute:
   - **no-op detector** (`unmatched`/zero diff): changed-pixel count and changed-mesh triangle count
     between stock and modified must exceed a named threshold, otherwise error (liverykit's
     headline failure: "painted nothing" must be reported).
   - **attachment / gap check from mesh geometry**: part vertices within a contact band (e.g. 1–2
     voxel units) of the measured body profile (`fit.json` `tg`/`ng`/`rg`/`sgw`, `CarFit.cs:56-62`)
     must be ≥ a coverage fraction of the part's base; report `floating` (no contact band),
     `penetrates` (vertices inside the body volume by > threshold), `gap-mm` (distance band) and
     `z-fight` (coplanar overlap area) — using the same measured-not-guessed rule as liverykit.
   - **visibility**: a part wholly occluded from the standard audit views is `unseen`/`swallowed`
     (diff mask zero in every view while mesh changed).
   - **L/R symmetry**: compare left/right changed-pixel masks and part bounds across the
     centreline; derive expectation from the car's symmetry axis, report `asymmetric` with the
     mismatched fraction (liverykit `unmirrored`, `fitment.mjs:2761-2795`).
   - **per-cell labels** (car id, slot, option, camera) and deterministic seeded car sampling
     (sweep-style, `tools/sweep.mjs:1-33`) plus baseline thresholds so reruns are comparable.

3. **Prove vinyl/decals land only on body panels, not glass — by material class, not by colour.**
   Tag every car mesh/part with a `PartClass` (`Body`, `Glass`, `Wheel`, `Light`, `Hardware`,
   `Interior`) derived from catalog/part data (like `meshTraits` `glass/blends` in liverykit
   `model.mjs:39-66`, `formats/kn5.mjs:17-39`). Then:
   - sample the vinyl projector (`CarProjector.cs` / `CarShade.Livery.cs`) output over the car's
     body mesh; assert **zero** painted texels/vertices on `Glass` (or any non-`Body` class) except
     where a documented decal surface (e.g. rear-window banner) is explicitly permitted by a
     constraint; report `on-glass` / `off-panel` with the fraction, modelled on liverykit's
     `off-mesh` / `off-panel` (`fitment.mjs:2840-2880`).
   - fraction of the vinyl's mask that lands on real body triangles (`minOnCar` 0.6 for graphics,
     lower for bleeding stripes — `fitment.mjs:67-82`), fraction visible from trackside views
     (`unseen` if < 0.35), and wrap angle (`curved` > 30°, high > 45°).
   - for workshop/decals: if adding freehand decals, copy OpenGG's per-panel clip + `Surface` id
     gap-fill so paint cannot bleed between panels or onto glass (`DecalStamp.cs:14-44`,
     `PaintCanvas.cs:65-79`) and only stamp where the surface is paintable
     (`App.Workshop.cs:882-914`).

4. **Content-validation pass over catalog, mods and workshop hardware (pure function, CI-failing).**
   Port OpenGG's `Validation.Validate` checklist (`Validation.cs:5-82`) to 2-5 Racer's
   `Mods*.cs` / catalog / workshop graph: duplicate ids, options referencing unknown ids, missing
   stock/default option per slot, slot/part type mismatch, parent/mount/blocked-by cycles and
   dangling references, required slots without defaults, every upgradable slot having level 0 +
   all five styles, every style producing bounds that overlap the car's body bounds (ForzaTech
   schema checks). Run in strict mode: missing `fit.json` rows/profiles or unresolved lookup keys
   are errors, never silent fallbacks (ForzaTech `BuildStrict`, `docs/carbin-editor.md:66`).

5. **Per-part material/paintability assertions.** Encode UCGT's pattern: body kit parts are the
   only ones flagged vinyl/paint-receiving; rims/tyres/brakes/exhaust tips/glass/lights must not
   carry the body-paint/vinyl flag unless a per-part paint channel is intentional (`GeomCheck.java:
   343-345,390,586-587`). Add degenerate-triangle (zero-area) checks per generated part, and assert
   coupled kits are complete: if a wide-body/fender push or a bumper style is selected, the
   coupled slots (skirts, fenders, bumper) agree (UCGT `ASLINK`, `README - Geometry Editor.md:210-221`).

6. **Hardpoint/locator validation across all five styles.** Represent exhaust tips, plates,
   grilles, mirrors, canards and lights as named hardpoints owned by a slot/style (ForzaTech
   locators, `docs/car-scene-xml.md`). For every car × slot × style, assert each hardpoint resolves
   to a host part that exists and that the tip/detail lies on the active style's surface (not the
   stock bumper's old location); emit `dangling-hardpoint` / `floating-hardware` findings. Render a
   preview that instances every measured wheel/hardware mount on all four corners from `wh` data,
   reusing the Sollumz pattern: warn on unmatched mounts, mirror the opposite side by 180° about up
   (`yft/operators.py:286-365`).

7. **Fitment bands as named constants with two severities.** Wheel/arch/stance checks from `wh`
   (tyre radius, outer/inner face, arch gap): e.g. `archGapMm < errorMm` → error, `< warnMm` → warn
   (fivem-validator's 16 MB / 12 MB pattern, `stream-files.js:5-6,46-57`); rim/tyre sidewall and
   offset/camber/width rules per body type; ground clearance ≥ minimum. Put thresholds in a
   data file so a waived check has an explicit reason and shows in `notChecked`.

8. **Add a diagnostic overlay to contact sheets / bench previews.** Per selected part/livery: show
   the part-only mesh over the body silhouette, a contact/penetration heatmap, and the
   selected vehicle's UV/panel faces with mask (ForzaTechStudio `ViewportPage.UvMaps.cs:36-75`).
   Give sheet cells captions (car id, option, view) and render the standard view set
   (`left`, `three-quarter`, `front`, `rear`, plus a top-down pass for hood/roof/spoiler) so a
   missing or swallowed part is visible.

9. **Make the audit a regression suite, not a one-off.** Build fixtures for a small set of cars
   covering body types (kei, sedan, pickup, van, supercar, off-roader) with known-good and
   deliberately broken parts; a seeded random car sampler; JSON baseline of findings/pixel-diff
   counts per car × option; and named tests per check (liverykit's 25 test files and fivem's
   fixture runner). Any change to part generators, fit data or shading that moves the baseline
   count must be justified or update it intentionally.

10. **Seed the Jev rubric with the objective failure labels** produced above: `floating` /
    `penetrates` / `gap` / `z-fight`, `bolted-on box` (attached but no blending: contact band
    present while colour/shade discontinuity at seam exceeds threshold), `swallowed`
    (fully occluded / no visible change), `asymmetric`, `wheel-clash` / `arch-clearance`,
    `on-glass` / `off-panel` / `unseen` for liveries, `no-op` (option unchanged). Binary checks
    decide pass/fail; Jev grades the residual aesthetic dimensions (proportion, plausibility,
    blend quality) with the structural labels as evidence.
