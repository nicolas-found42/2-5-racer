# Cosmetics v2 research brief (2026-12-19)

## Mission

The player-visible cosmetic parts in 2-5 Racer currently look like bolted-on boxes: oversized slab spoilers,
rectangular sill boxes, three-block hood "vents", and bumper blocks that stick straight out. We are replacing
them with surface-conforming, realistic-looking parts. Every non-bike car in `catalog.json` (1,249 cars) must
end up with **five distinct aftermarket styles in each of the five categories** (front bumper, side skirts,
rear bumper, hood, spoiler), all generated from the car's own measured surface, not hand-authored per car.

Your job is **research only** in your assigned category. Do not edit game code. Do not commit. Write only in
your own two directories listed in your task prompt.

## Repo facts you can rely on

- Game: C# / SkiaSharp, 36 voxels per metre, flat-shaded triangles, no normal maps, no per-part textures.
- Current generator: `csharp/src/Racer.Game/Render/CarKit.cs` (box/ramp builder, 273 lines).
- Current fit data: `tools/car_fit.py` -> `csharp/src/Racer.Core/Assets/fit.json`.
  Per car it stores x0/x1, yc, half width hw, height h, hood x/z, deck x/z, sill z/half-width, skirt x span,
  nose z/half-width, tail z/half-width, wheel zones, and allowed slots. It does **not** yet store full
  surface contours, wheel-arch edges, beltline curves, roof/glass landmarks, body-style class, or per-column
  top/side profiles.
- Current catalog classes: tuner 491, exotic 411, sport 221, muscle 91, truck 35, bike 13.
- 13 bikes have no slots. Everything else must support all five categories.
- Projector: CPU rasterizer, 3x supersampling, 5x5 tent filter; world scale about 0.208 game px per voxel.
  In the garage the car is large enough to see 2-3 voxel features; in the world it is ~33 px long, so
  silhouettes and colour blocking matter most. Shadow cells are bytes and coordinates stay in [0, 255];
  parts are composited into a padded copy of the mesh (pad 10 voxels currently).
- Existing baseline contact sheets: `research/cosmetics-v2/scout/scout-kits.png` and `scout-slot0.png` ...
  `scout-slot4.png`. Read these first so you can name specific defects.
- Vanilla meshes are multi-shell non-manifold triangle soups; the fitter must probe them, not rely on
  watertight booleans.
- Older cosmetics research lives in `research/cosmetics/` (read only if useful; do not repeat its mistakes).

## Required workflow

### 1. Scout (first 10 minutes)
- Read `CarKit.cs`, `Parts.cs`, `tools/car_fit.py`, and look at `scout/*.png`.
- State in your notes the 3-5 specific visual problems in your category (e.g. floating, wrong anchor,
  wrong proportions, wrong body-type fit, missing curvature, toy colours).

### 2. Web research with ALL available search capabilities (must use each at least once)
Use the MCP tools through Code Mode `execute` under `tools[...]`:
- Firecrawl: `tools.firecrawl.firecrawl_search` (web, `sources:["images"]`, `categories:["developer"]` for
  GitHub/code search), optional `firecrawl_scrape`.
- Keenable: `tools.keenable.search_web_pages` and `fetch_page_content`.
- TinyFish: `tools.tinyfish.search` and `fetch_content` (check exact signatures with `search`).
- Built-in `websearch` / `webfetch` at least once.
- GitHub: `gh api` (or `curl https://api.github.com/...`) for READMEs, repo trees, source files and licences.
- Every agent must traverse at least **3 awesome lists** and inspect at least **5 GitHub repositories linked
  from them** (or found via developer search) that are relevant to your category. Record list URL, repo URL,
  what you read, licence (if checked), and concrete geometry/parameter/detail ideas extracted. Good starting
  lists (find more): awesome-automotive, awesome-car, awesome-blender, awesome-3d-generation, awesome-game-dev,
  awesome-procedural-generation, awesome-geometry-processing, awesome-computer-graphics, awesome-low-poly,
  awesome-vehicle, awesome-racing-games, awesome-asset-pipeline. Do not simply name-drop: read README/source.

### 3. Picture corpus and visual inspection
- Download **at least 35 valid, distinct images** for category agents into your assigned
  `research/cosmetics-v2/images/<your-slug>/` folder. At least 20 real-world (OEM, aftermarket, motorsport,
  close-up product/install photos) and at least 12 video-game/3D-asset references. Prefer clean side/3-4,
  close-up and on-car photos; include trucks/hatchbacks/sedans where relevant. Min 400 px on the long side;
  validate each file with PIL and reject HTML/placeholders. Keep a fallback loop for broken URLs.
- For each downloaded image record: filename, original image URL, source page URL, title/subject,
  real/game/paper, query used, width, height in `manifest.json` inside your image folder.
- Build labeled contact sheets with PIL (e.g. 4 columns x 3 rows, 320 px tiles, filename + short label)
  and **actually view them with the `read` tool**. Do not claim visual facts about images you did not view.
- The parent will independently validate your file count and manifest.

### 4. Analysis and deliverable
Write `research/cosmetics-v2/<your-slug>.md` with:
1. **Scout diagnosis** of the current generator (with file/line references).
2. **Evidence table**: best 20-30 references with URL, real/game, what it shows, and the geometry lesson.
3. **Corpus summary**: counts (real/game/other), image folder, contact sheet filenames, limitations.
4. **What real/game parts actually look like**: shapes, section profiles, mount points, proportions, gaps,
   materials/finishes, colour blocking, body-type adaptation, common cheap/ricey/ugly mistakes to avoid.
5. **Awesome lists + GitHub repos**: table of what you traversed and concrete reusable ideas (geometry
   construction, parameter ratios, style taxonomies, staging/pipeline tricks). Mark licences only if checked.
6. **Five concrete style recipes for our game** (5 distinct aftermarket styles; stock stays untouched).
   For each: name, exemplar references, construction recipe (sections/lofts/bevels/insets/clearance),
   proportions as fractions of car dimensions (L, W, H, wheel radius, wheelbase, overhang) plus voxel
   minimums, palette (body / dark trim / carbon / accent), body-type variants (sedan, hatch, coupe, muscle,
   exotic, truck/pickup), and how it attaches to surface contours without floating or intersecting wheels/glass.
   These recipes must be implementable from per-car surface profiles with flat-shaded triangles and no textures.
7. **Fitting algorithm requirements**: what extra per-car measurements `fit.json` / C# needs (e.g. top
   height field, side silhouette, nose/tail contour, wheel-arch cut-outs, roof/deck landmarks, body style),
   and validation rules for all 1,249 cars.
8. **Prioritized top 10 fixes** for the parent to implement, and **do not do** list.
9. **Sources and access date** (2026-12-19), plus honest unverified items.

## Constraints
- Research only. Never edit tracked code or other agents' files. Never run `dotnet build` or tests (parent
  owns builds) and never run git commands that change state.
- If web tools rate-limit, wait/retry or switch to another tool; keep going. Save partial images early.
- Budget: aim to finish images+manifest by minute 12, report by minute 25. Prefer 35 strong images and a
  focused report over 100 sloppy ones.
- Do not reproduce copyrighted images in tracked deliverables beyond the research corpus folder; keep source
  URLs for attribution. Do not paste secrets or personal data.
