# Valo City customization audit — shared knowledge map

Entry point for the Valo City follow-up synthesis in the 2-5 Racer customization audit (2026-12-20).
Research-only: Valo City was read at `836b1b9d` under
`/Users/nicolas/Documents/github/games/valo-city`; 2-5 Racer was read under
`/Users/nicolas/Documents/github/2-5-racer/csharp/` (baseline commit `42a0849`). No game code was
edited, built, or run.

## Scout roster

| Scout report | Role | Core questions asked | Targeted answers in [[qa]] |
| --- | --- | --- | --- |
| [[sockets]] (`sockets.md`) | Mount declarations, attachment hierarchy, pose inheritance, fit validation, mount-path audit | Q-S1 → [[dimensions]]; Q-S2 → [[inventory]] | Q-P1 (from [[paint]]), Q-I1 (from [[inventory]]) |
| [[dimensions]] (`dimensions.md`) | Wheel/tyre/rim/brake dimensions, offset/slot math, suspension/stance, fit rules, 2-5 wheel records | Q-D1 → [[paint]]; Q-D2 → [[persistence]] | Q-S1 (from [[sockets]]), Q-I2 (from [[inventory]]), Q-R1 (from [[persistence]]) |
| [[paint]] (`paint.md`) | Paintable surfaces, cursor projection, brushes/decals, per-part paint textures, VCP1 persistence, paint QA | Q-P1 → [[sockets]]; Q-P2 → [[inventory]] | Q-D1 (from [[dimensions]]), Q-R2 (from [[persistence]]) |
| [[inventory]] (`inventory.md`) | Catalog/inventory/tray, fit-check and quote projection, confirmation snapshots, UI gaps, 2-5 comparison | Q-I1 → [[sockets]]; Q-I2 → [[dimensions]] | Q-P2 (from [[paint]]), Q-S2 (from [[sockets]]) |
| [[persistence]] (`persistence.md`) | Save integrity/recovery, incomplete assemblies, tuning persistence, embedded paint records, verification gates | Q-R1 → [[dimensions]]; Q-R2 → [[paint]] | Q-D2 (from [[dimensions]]) |

All ten peer questions are answered with source citations in [[qa]] (`qa.md`), grouped by topic
(mounts/orphans, wheels/dimensions, paint/textures, persistence). Each scout file ends with an
“Answers to peer questions” subsection linking its asked/answered anchors.

## Core findings per scout (3–5 bullets)

### [[sockets]] — mounts and attachment audit

- Parts declare **slots** (local position/orientation + integer id) with `attach`/`compatible` resource-id + slot-id pairs; compatibility is a pair match, not a class check, and removable parts can host children on their own local slots (Duhen door slots 5/6/23). Slot ids are local to the parent prototype.
- Fit is a **two-layer** check: native slot resolution then script `installCheck` (catalog preview/install path only). Installation commits flags/back-links/ownership tree/mass; removal moves the whole subtree and re-roots descendants; pose alignment is `alignPartSlots` with reference frames selected by `slotType`.
- Valo’s own audits enforce **frame alignment** (10 mm / 1°, 5 mm drift), full parent-slot **mount paths** as identity, exact removed subtrees and mass deltas, and fail-closed fit/refusal evidence — not mesh clearance/gap/penetration.
- 2-5 has a static `Workshop.Sockets` parent tree and `CarKit` procedural parts appended into one mesh; `Workshop.Check` only checks immediate parent presence plus wheel constraints, the renderer trusts a `BuildSheet` without `Check`, and existing tests do not measure floating/gap/penetration/symmetry/parent-child coincidence.

### [[dimensions]] — wheels, tyres, brakes, stance

- Wheel/rim/tyre/brake sizes come from car cfg wheel records plus part scripts (`Wheel.SetupWheel`, `Tyre.SetupTyre`, `DiscBrake`), with rim offset as a child-slot translation and slot types selecting live bone/hub/arm reference frames.
- Script fit only gates **tyre-to-rim** (integer-truncated radius, rim-width range); slot compatibility gates rim-to-chassis. **No wheel-arch/fender clearance check exists in Valo’s searched scope** — 2-5’s measured `Gap` is ahead of it.
- Tuning persists six simulation controls (spring/damper/height/final drive/boost/tyre PSI) as thousandths in the ledger with range/duplicate validation; ride height changes suspension rest/clamp only, not arch clearance.
- 2-5 `fit.json` stores 8-field wheel records (`X,Z,R,Rim,Face,Inner,Gap,CenterY`) but `Stance.For` ignores `Gap`; `Workshop.Check` enforces explicit `R*0.91`, width, offset, tyre-diameter/width, and Big brake limits; `Stance.Move` uses a cylinder heuristic and does not test body-vs-tyre intersection.

### [[paint]] — surfaces, decals, textures

- A paintable surface is a per-part snapshot (`{model, matrix, viewport, slot}`) captured during non-wheel/non-lamp draws when a cfg `texture` directive maps a material slot; selection resolves physics pick → `parentOwner` ancestor with `carInstance` → last drawn `paintSurface`.
- Projection is analytic software ray-tracing against the part’s triangles with perspective-correct UV, square brush sampling, RGB-only integer alpha blend, preserved destination alpha, and regenerated mips; no occlusion/coverage/brush-alpha test.
- Paint ownership is a **private dynamic texture clone** per part (`paintOwner`/`paintLayer`, `textureId` switch), persisted inline as VCP1 (`0xffff0007`, dims, size, CRC32, RGBA8); corrupt records fail soft to default texture, not body colour because pre-paint id is not saved.
- Rims/tyres/brakes and lamps are **excluded** from panel paint capture/binding (`!wheel && !lamp`) and shared rim/tyre/brake scripts have no `texture` directive; paint QA is fail-closed with fixed crops, zero-change cancel/adjacent controls, CRC reload checks and six real Painter steps.
- 2-5 applies paint/finish/livery per pixel after rasterization from procedural car-space masks and heuristic body detection, with fixed materials for kit parts and separate wheel/rim/caliper options.

### [[inventory]] — catalog, tray, transactions, UI

- Mounted parts are a graph walk by host slots with nested children inheriting the chassis slot Z; one tray row is one detached root assembly (door with glass/mirror, rim with tyre).
- Bin compatibility is computed **live**: slot resolver then script `installCheck` (`destination()`), with per-row `Fits`/`Blocked`, destination label, condition, and script-computed quote (`Value / Remove / Fit`), plus Fit Only as a live filter.
- Confirmation uses a full `TransferSnapshot` with 8 s expiry and monotonic token; UI rechecks every frame and engine rechecks before commit, verifying post-commit mount/tray/time deltas; stale confirmations reject with specific messages.
- Buying incompatible parts into the bin is permitted and remains a legitimate blocked state; the Remastered overlay “Parts Catalog” hard-codes `compatible=true` and is not the purchasing catalog.
- 2-5 gaps: no per-row live `Fits`/`Blocked` badge or destination/condition, Fit Only hides blockers silently, quote modal lacks parent/slot snapshot fields and closes on rejection; two purchase systems (cosmetic ownership vs workshop bin) and no post-commit `Shop.Valid` check before save.

### [[persistence]] — saves, restoration, gates

- Career slots are written to staging then published by atomic swap; directory CRC in an APFS xattr guards the slot; rolling backups and `VLS1` checksummed envelopes guard companion records, with **coherent multi-record generation recovery** and quarantine of damaged primaries.
- Incomplete assemblies (missing door+children, single tyre, shell, engine-less) are **legal persisted states**; mounted identity is the full parent-slot path + prototype/class/wear/tear; restoration must be byte-identical and readiness is a derived refusal, not repair.
- Only six simulation tuning controls persist per career car slot in `workshop_milli` integer thousandths in the ledger JSON; range/duplicate validation fails deserialization atomically; apply quantizes and drafts/cancel stay separate.
- Painted pixels persist as VCP1 embedded records with per-record fail-soft validation and ownership; corrupt panel drops to default texture and repaired car reloads; sale releases the panel while decal sheets survive.
- 2-5 keeps one JSON save (`street.v1.json`), SHA-256 digest over `Shop` only, one `.bak`, and all-or-nothing `Workshop.Valid` acceptance; digest excludes `Mods`/`Paint`/credits; `Mods.Installed` silently falls back to stock when unowned/non-fitting.

## Question/answer web

Directed edges are questions; all answers with full citations are in [[qa]].

| Asker → Target | ID | Topic | Answer |
| --- | --- | --- | --- |
| [[sockets]] → [[dimensions]] | Q-S1 | Analytic wheel/stance metrics, voxel tolerances, contact tests | [qa.md § Q-S1](qa.md#q-s1) |
| [[sockets]] → [[inventory]] | Q-S2 | Orphan invariants and repair/refusal policy for `Bin`/saved `Cars` | [qa.md § Q-S2](qa.md#q-s2) |
| [[dimensions]] → [[paint]] | Q-D1 | Wheel/brake colour-material continuity; saved paint application to wheels | [qa.md § Q-D1](qa.md#q-d1) |
| [[dimensions]] → [[persistence]] | Q-D2 | Persisted dimensional fields and load behavior on failing `Check`/tune | [qa.md § Q-D2](qa.md#q-d2) |
| [[paint]] → [[sockets]] | Q-P1 | Nested-part hover resolution; `paintSurface`/texture ownership and stale edges | [qa.md § Q-P1](qa.md#q-p1) |
| [[paint]] → [[inventory]] | Q-P2 | Per-part texture storage/validation on swap/remove/refit/sale/repurchase | [qa.md § Q-P2](qa.md#q-p2) |
| [[inventory]] → [[sockets]] | Q-I1 | Which socket families host children; parent-slot path display | [qa.md § Q-I1](qa.md#q-i1) |
| [[inventory]] → [[dimensions]] | Q-I2 | Mismatched rim/tyre grading and “incompatible part not drawn” rubric | [qa.md § Q-I2](qa.md#q-i2) |
| [[persistence]] → [[dimensions]] | Q-R1 | Persist/reload when `Fits` changes; thresholds for still-fit vs repair | [qa.md § Q-R1](qa.md#q-r1) |
| [[persistence]] → [[paint]] | Q-R2 | Parametric fallback contract and QA pass/fail on degraded load | [qa.md § Q-R2](qa.md#q-r2) |

Reciprocal links: sockets answered paint/inventory questions; dimensions answered sockets/inventory/persistence; paint answered dimensions/persistence; inventory answered paint/sockets; persistence answered dimensions. In the scout files, the appended “Answers to peer questions” subsections point back to `qa.md#<id>`.

## Valo-to-2-5 design implications

1. **One shared mount/fit resolver and mount-path identity.** 2-5 already has a static `Parent` tree and `Group`/`Check`/`Fit`, but `CarKit.Build`/`Extras`/`Details`/`Wheels` trust `BuildSheet`/look directly and do not call `Workshop.Check`. Introduce one `MountResolver`/`FitPredicate` returning structured reasons, used by shop preview, confirm, renderer, save validation and audit; enumerate active mount paths (e.g. `front/plate`, `left/lg`, `block/head/intake/fuel`, wheel corners) and hash identity before/after actions and reloads, mirroring Valo’s `_mount_paths`/digest ([sockets.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/valo/sockets.md:36), [[qa]] Q-I1/Q-S2).
2. **Add explicit geometric contact/clearance checks that Valo does not have.** Valo proves frames/state/mass, not mesh gaps or body penetration. In 2-5’s 28 mm voxel units (1 voxel = 28 mm; 10 mm = 0.357 voxel), assert arch margin `Gap - Drop`, no body-vehicle vertex penetration into the tyre sweep, ground contact, outer/inner face bounds vs `Hw+3`, rim/brake depth separation, left/right symmetry, and refusal boundaries as tabulated in [[qa]] Q-S1/Q-I2. This covers `Stance.For` ignoring `Gap` and `Workshop.Check` boundaries; convert Valo’s 10 mm / 1° / 5 mm limits directly to voxel tolerances.
3. **Treat wheels/brakes as their own material system.** Valo excludes wheels/lamps from panel paint and has no texture directives in rim/tyre/brake cfgs; 2-5 wheel builders use their own option swatches, with only explicit “Body colour” rim/lip resolving `BodyRgb` (paint option or showroom/factory) and Workbench brake `Color` overriding `calipers`. Audit wheel/brake continuity on those options, test lamp-tint spill onto wheel pixels, and never expect body finish/vinyl/decal to recolor wheels ([[qa]] Q-D1).
4. **Separate legal blocked/incomplete states from corrupt saves, and validate per record.** Keep 2-5’s subtree-atomic remove/fit and allow loose child `Bin` items as valid blocked states (matching Valo); show per-row `Fits`/`Blocked` + reason + parent path. Split structural checksum from per-car validation and repair/quarantine only the offending car/build after a `fit.json` or catalog change, instead of rejecting the entire save; keep persisted cosmetic option indices/ownership bits and report degraded fallback rather than silently dropping them ([[qa]] Q-S2/Q-R1/Q-R2; [persistence.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/valo/persistence.md:52)).
5. **Parametric persistence needs identity, not just indices.** 2-5 persists option ints/bitmasks; out-of-range or unowned options degrade to stock `0`, but in-range option reordering silently changes the look. Pin/hash option identities or migrate by name, make fallback explicit in audit/UI, and ensure fallback uses showroom/factory body colour/finish (not white) and has no cross-car leakage ([[qa]] Q-D2/Q-R2).
6. **Port Valo’s fail-closed audit discipline as a headless 2-5 log/contact-sheet gate.** Predeclare per-action expected mount paths, visual diffs, blocker/readiness and restored identity; require negative evidence (refused fit produces zero pixel/state change), exact-zero cancel/adjacent controls, reload hash/CRC equality, and fail-closed artifact checks. Use `PartsSheet`/`AuditSheet` as the capture harness and add a structured audit log rather than relying only on PNG sheets ([[qa]] Q-P1/Q-P2, [inventory.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/valo/inventory.md:70), [paint.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/valo/paint.md:176)).

## Sibling research files outside `valo/`

Entry brief and sibling reports under `research/customization-audit/`:

- Brief: [BRIEF.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/BRIEF.md)
- Awesome-list scouts: [lists-games.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/lists-games.md), [lists-geometry.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/lists-geometry.md), [lists-procedural.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/lists-procedural.md), [lists-rendering.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/lists-rendering.md), [lists-ui.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/lists-ui.md)
- Repository deep dives: [repos-games.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/repos-games.md), [repos-geometry.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/repos-geometry.md), [repos-procedural.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/repos-procedural.md), [repos-rendering.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/repos-rendering.md), [repos-ui.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/repos-ui.md)
- arXiv surveys: [arxiv-appearance.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/arxiv-appearance.md), [arxiv-fitting.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/arxiv-fitting.md)
- ISO disc scouts (FM4 D1/D2, MC3, MCLA; geometry + UI): [iso-fm4-d1-geometry.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-fm4-d1-geometry.md), [iso-fm4-d1-ui.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-fm4-d1-ui.md), [iso-fm4-d2-geometry.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-fm4-d2-geometry.md), [iso-fm4-d2-ui.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-fm4-d2-ui.md), [iso-mc3-geometry.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-mc3-geometry.md), [iso-mc3-ui.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-mc3-ui.md), [iso-mcla-geometry.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-mcla-geometry.md), [iso-mcla-ui.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-audit/iso-mcla-ui.md)
- Prior Valo City context (customization-v3): [customization-v3/valo/README.md](/Users/nicolas/Documents/github/2-5-racer/research/customization-v3/valo/README.md)

## Verification status and limits

All answers are source-inspection only; no Valo or 2-5 process, build, or test was run for this Q&A. Valo claims are limited to files cited under `/Users/nicolas/Documents/github/games/valo-city`; rim/tyre/brake texture absence was checked in shared script directories and sample cfgs, not a full binary/content census. 2-5 claims cite the current working-tree files in `/Users/nicolas/Documents/github/2-5-racer/csharp/`; numeric audit thresholds marked “recommended/proposed” in [[qa]] are design proposals anchored to source constants (28 mm/voxel, Valo 10 mm/1°/5 mm limits, fit.json 0.1-voxel rounding), not existing implementation.
