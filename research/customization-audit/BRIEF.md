# Customization audit research brief (2026-12-20)

## Mission

2-5 Racer is a C#/SkiaSharp voxel-car street racer with 1,262 catalog cars (1,241 non-bike cars) and a
procedural cosmetic customization system: five body slots (front bumper, side skirts, rear bumper, hood,
spoiler) with five aftermarket styles each, plus fenders, roof, canards, exhaust, kit finish, 16 wheel rim
families, tyres, rim size, offset, ride height, camber, width, paint colours and finishes, 17 vinyl patterns,
window/headlight/taillight tint, underglow, tyre smoke, plus a workshop for mounted hardware (doors, glass,
mirrors, wheels, tyres, brakes, seats, steering, engine parts).

The next task is a **deep quality audit and polish pass**. We must check every customizable part on random
cars, confirm parts are actually attached (not floating), blend into the body, fit the car they are on, and
look plausible. We grade rendered cars with Jev (TypeSafe's decision model) on an image-based rubric.

The research flow mirrors the earlier `research/customization-v3` programme:

- 5 awesome-list scouts (games/customization, geometry/fitting, procedural, rendering, UI)
- 5 repository deep dives (one per theme)
- 2 arXiv scouts (geometry/fitting; appearance/rendering/QA)
- 8 disc-image scouts (2 per ISO: asset/geometry focus and UI/content/QA focus)
- 5 Valo City scouts sharing a web of knowledge about car customization

You are a **research-only** agent. Do not edit tracked code, do not build, do not run tests, do not commit,
and do not run state-changing git commands. Write only under `research/customization-audit/`.

## Repo facts

- Repo root: `/Users/nicolas/Documents/github/2-5-racer`
- Existing research to build on (read selectively, do not repeat wholesale):
  - `research/customization-v3/BRIEF.md` and its reports (lists, repos, arXiv, ISO, Valo City, reference games)
  - `research/cosmetics-v2/00-summary-and-decision.md` (prior part-v2 iteration and residual limits)
  - `research/customization-v3/valo/README.md` (Valo City customization knowledge map)
- Current implementation:
  - Fit measurements: `csharp/src/Racer.Core/Assets/fit.json`, `tools/car_fit.py`, `tools/car_mesh_fit.py`,
    `csharp/src/Racer.Core/CarFit.cs`
  - Part generators: `csharp/src/Racer.Game/Render/CarKit*.cs`, shading `CarShade*.cs`, projector
    `CarProjector.cs`
  - Catalog/registry: `csharp/src/Racer.Core/Mods*.cs`
  - UI: `csharp/src/Racer.Game/Ui/GameUi.Custom.cs`, `GameUi.Workshop.cs`, `GameUi.Bench*.cs`, `GameUi.Turntable.cs`
  - Headless contact sheet: `csharp/src/Racer.Game/Platform/PartsSheet.cs` (`--parts`)
  - Tests: `csharp/tests/Racer.Game.Tests/*.cs`

## What we need from research

Focus on **audit quality criteria and concrete, implementable fixes** for a procedural voxel-car part system,
not on adding more catalog categories. Highest value findings:

1. How to tell whether a cosmetic part is attached vs floating, penetrates/z-fights, or leaves gaps, from
   mesh geometry and from rendered images.
2. How to judge and improve blending at seams: colour/material continuity, panel gaps, bevels, occlusion,
   shadows, normals/lighting, avoiding the "bolted-on box" look and avoiding parts that vanish into the body.
3. Car-specific fit: clearances to wheels/arches/ground, proportions by body type (kei, sedan, pickup, van,
   supercar, off-roader), wheel/rim/tyre/stance fit rules (offset, camber, tyre sidewall, brake clearance),
   symmetry, left/right/axle consistency.
4. Visual QA methods: automated render checks, diff masks, contact sheets, rubric design for image grading,
   random sampling protocols, failure taxonomy, regression thresholds.
5. Polish opportunities specific to the existing customization screen and workshop UI (layout, hierarchy,
   readability, feedback, previews, state handling).

Write concise Markdown with numbered claims, source URLs (primary sources: source code paths, docs, papers),
and a short "actionable for 2-5 Racer" section. Mark unverified items. Do not claim what you did not open.
Budget: finish within 30 minutes wall clock. Write a first draft by minute 12 and keep it updated.

Images (if you collect any) go under `research/customization-audit/images/<slug>/` with a `manifest.json`
(filename, image URL, source page URL, subject, game/real/paper, width, height); raw images are gitignored.
Video frames go under `research/customization-audit/frames/<slug>/` and are also gitignored.
