# Cosmetic car parts v2 — research summary and decisions

Date: 2026-12-19. Branch: `improve-car-cosmetics`. Scope: replace the box-like generated cosmetic parts
with realistic, surface-fitting parts; five aftermarket styles for each of five slots on every car.

## 1. Research programme

Fourteen background research agents ran in parallel against primary and reference sources. Twelve were
category agents (real-world + video-game/3D-asset + GitHub/awesome-list angles) and two were arXiv-first
agents. Every agent was required to use Firecrawl (web search, image search and developer search),
Keenable search/fetch, TinyFish search/fetch, built-in websearch/webfetch, the GitHub API/`gh`, and to
traverse at least three awesome lists and inspect at least five GitHub repositories from them. Reports and
per-image manifests record what was actually read and viewed.

| Agent / slug | Category | Report | Images in manifest | Images on disk |
| --- | --- | --- | ---: | ---: |
| spoiler-real | Spoilers, real-world | `spoiler-real.md` | 74 | 81 |
| spoiler-game | Spoilers, games/3D assets | `spoiler-game.md` | 76 | 83 |
| skirts-real | Side skirts, real-world | `skirts-real.md` | 70 | 76 |
| skirts-game | Side skirts, games/3D assets + repo code | `skirts-game.md` | 92 | 72 |
| hood-real | Hoods, real-world | `hood-real.md` | 60 | 65 |
| hood-game | Hoods, games/3D assets | `hood-game.md` | 84 | 91 |
| front-real | Front bumpers, real-world | `front-real.md` | 58 | 58 |
| front-game | Front bumpers, games/3D assets | `front-game.md` | 81 | 81 |
| rear-real | Rear bumpers, real-world | `rear-real.md` | 66 | 72 |
| rear-game | Rear bumpers, games/3D assets | `rear-game.md` | 75 | 82 |
| aero-github | Spoilers/aero, awesome lists + GitHub source | `aero-github.md` | 73 | 73 |
| bodykit-github | Hoods/skirts/bumpers, awesome lists + GitHub source | `bodykit-github.md` | 62 | 68 |
| arxiv-aero | arXiv: vehicle aero geometry, wings, diffusers, hoods | `arxiv-aero.md` | 54 | 59 |
| arxiv-geometry | arXiv: parametric/conforming geometry, parts, mesh fitting | `arxiv-geometry.md` | 98 | 107 |
| **Total** | | 14 reports | **1,023** | **1,068** |

**Corpus validation (parent, independent of agents):** every manifest-listed file in
`research/cosmetics-v2/images/<slug>/` was opened with PIL; 1,023/1,023 verified, 0 missing or invalid.
On disk there are 1,068 valid non-contact-sheet images at least 300 px on a long side, 1,058 distinct
SHA-256 hashes (9 duplicate groups across agents), 564.6 MB total. Every manifest entry carries a source
URL. Raw images and contact sheets stay in the untracked local research corpus (`.gitignore`) because they
are third-party reference material with mixed licences and about 600 MB; reports, manifests' source tables
and decisions are tracked.

The agents' full reports are the evidence base. Headline findings that changed the implementation:

- **No off-the-shelf fitter exists.** Game parts are authored per car (Forza, NFS, GT) or shared per class
  (Midnight Club); procedural-car repos (CarStudio `BodyShape`, CarGen, BadChopShop, blender-vehicles,
  Wing-O-Mesher, NACA generators) give useful profile/loft recipes, not a drop-in auto-fitter. Learned
  segmentation/deformation is GPU-heavy and trained on watertight meshes unlike our multi-shell soup.
- **Probe the car; never boolean the soup.** Parts are additive overlays built from per-car surface
  profiles (top height grid, nose/tail contours, side sill profile, wheel contact patches). Embed bases
  1-2 voxels so nothing floats; keep dark recess floors above the stock surface so they do not z-fight.
- **Dark trim first, then colour blocking.** Real lips, splitters, diffusers, grilles and vents are
  satin/carbon/dark with at most a thin body-colour/accent strip or panel; whole body-colour slabs looked
  like the old boxes. Palette lifted for the `#282c38` backdrop (Carbon `#3a3f4b`, Dark `#242832`, Deeper
  `#15171d`, Steel `#59606c`, CarbonHi `#565d6b`); `Parts.Colors["Carbon"]` is graphite `#4a5160` so
  choosing Carbon does not erase skin/structure contrast.
- **Scale discipline.** 1 voxel = 1/36 m ≈ 27.8 mm. Visible features need ≥2 voxels, deep recesses
  4×9×2 voxels or larger, flat-shaded bevels/chamfers to read at garage scale, dark bands + one bright
  accent to read at ~33 px world scale. Roadster/kei-size cars need scaled spoilers rather than full-size
  fixed-voxel wings.
- **Body type changes the anchor.** Trunks take deck lips/ducktails/pedestal wings; hatches take
  roof-edge visors/ducktails/roof wings; pickups take tailgate caps and bed-rail wings, never cab-roof
  wings or floating bed-floor caps. Carriages and motorcycles mis-filed under car categories are excluded.

## 2. Style catalogue (stock + five aftermarket styles per slot)

| Slot | Styles 1..5 | Body-type handling |
| --- | --- | --- |
| Front bumper | Contour lip, GT splitter, Corner kit (dive planes on cars; corner guards/lamp pods on utilities), Vented fascia, Bull bar | Utilities get valance/skid/grille-band/truck bull-bar variants; bull bar becomes low nudge bar + lamp pods on cars. |
| Side skirts | Aero blade, Stepped splitter, Vented skirt, Winglet rail, Widebody pods | Utilities get flat running board, drop-step bars, wide step board, hoop step rail, rock-slider rail. |
| Rear bumper | Spat lip, Shark-fin diffuser, GT3 diffuser, Vented surround, Rear bar | Utilities get valance/corner guards, corner-fin clusters, skid plate + fins, bezel panels, heavy steel rear beam. Cars get guard bar. |
| Hood | Rally scoop, Twin vents, Power dome, Carbon hood, Gill louvers | Body-coloured scoop/dome, flush-color twin louver panels, carbon overlay with vents, gill array or truck/muscle wide gill panel. |
| Spoiler | Deck lip, Ducktail, Sport wing, GT swan-neck, Active blade | Trunk/hatch/pickup anchors; hatch roof visors/wings; pickup tailgate caps/bed wings; short-car scaling. |

All 1,241 dressed vehicles (1,262 catalog entries minus 13 category bikes and 8 extra motorcycles/carriages
detected by missing wheel contact patches and length ≤105 voxels) support all five slots and all five
aftermarket styles. The 21 non-car entries have no cosmetic slots.

## 3. Data and implementation

- `tools/car_fit.py` now measures wheel contact patches (robust to low sills), sill span from arch
  clearance, a 17×5 top height grid (`tg`), 5×5 nose and tail contours (`ng`, `rg`), 9-station side
  width/bottom (`sgw`, `sgz`), roof trailing edge (`roof`), body class (`trunk`/`hatch`/`pickup`/`bike`),
  tailgate top (`tt`) and bed-rail height (`rz`). `fit.json` is **1,379 KB** (1,412,538 bytes) for 1,262 entries (budget
  2 MB); `python3 tools/car_fit.py --check` passes.
- `csharp/src/Racer.Core/Parts.cs` exposes the grids and interpolation helpers (`TopAt`, `NoseX`,
  `RearX`, `SideAt`) and six style entries per slot. The legacy scalar fields remain for compatibility.
- `csharp/src/Racer.Game/Render/CarKit.cs` keeps the composite/cache path and delegates geometry to split
  files under 1,000 lines each: `CarKit.Mesh.cs` (`V3`, `Builder` with quads/polys/slabs/lofts/tubes,
  per-piece shadow boxes, pad clamping), `CarKit.Shape.cs` (surface/contour helpers, `FrontPatch`/
  `RearPatch`), `CarKit.Front.cs`, `CarKit.Skirts.cs`, `CarKit.Rear.cs`, `CarKit.Hood.cs`,
  `CarKit.Spoiler.cs`.
- `CarPreview.Render` now frames from the stock body and draws the composite at the same centre/scale, so
  choosing or buying a tall part no longer zooms the car out in the garage.
- `Platform/PartsSheet.cs` gained `--style` and `--cell` options for single-style zoom contact sheets; the
  CLI accepts arbitrary `--angle` values (front 3/4 `0.62`, side `0.12`, hood `2.45`, rear 3/4 `-2.45`).

## 4. Iteration history

**Iteration 1** replaced primitive ramps with contour-following lofts, surface mounds, louver vents,
canards, diffusers, wing assemblies and side profiles for all slots, and introduced the enriched fit.
Review: `iterations/iter1-review.md` (a fresh research agent measured changed-pixel fractions, inspected
crops, and verified GT-wing dimensions against Voltex/APR/GT48 listings). Its main findings and the
iteration-2 fixes:

1. Pickup spoilers buried on the bed floor → added `tt`/`rz` measured tailgate/rail heights; pickup caps/
   wings now anchor to those; rail-based bed wings lift clear of the rails.
2. Front parts barely readable, utilities' "Dive planes" mismatched → enlarged lip/splitter/canards/vented
   fascia/bull bar; lifted palette; renamed front style 3 to "Corner kit".
3. Dark/carbon palette merged into the backdrop → lifted palette constants and Carbon skin.
4. Many hatchbacks fell through to trunk anchors → hatch dispatch now routes every hatch body except
   extreme tail-roof edge cases (roofX ≤ X0+3.5) to the roof-visor/wing path, with clamped chords.
5. Sport wing vs Active blade near-duplicates → Active blade redesigned as a low carbon two-piece blade
   with body-colour endplates, central mechanism pod, smaller gap/chord/AoA; style-tier price adjusted.
6. Hoods read as bolted blocks → flared mound bases, rounded crown relief, lower flush louver frames,
   body-colour twin-vent bezels, larger power dome with twin extractors, wider carbon panel and truck
   gill panel.
7. Utility step rails and car winglets weak → thicker steel tread rails/pads, winglets integrated with
   dark caps, intermittent accent removed.
8. Rear QA camera was wrong → true rear camera used; palette lift and highlights improve rear legibility.
9. Carbon colour ambiguity → separate graphite Carbon chip vs fixed carbon structure colours.
10. Preview rescaling → stock-body framing in `CarPreview`.
11. Fitter invariants → added `tt`/`rz` validation and pickup rail checks.
12. Test/QA gaps → added rendered pixel-diff test on representative cars (front, side, rear, hood, spoiler;
    min 0.2% of pixels changed at 200×150 for every style), plus all-car distinctness/bounds tests.

**Iteration 2** implemented those fixes and added `iterations/iter2/*` contact sheets and edge-case sheets
(Explorer pickup, Fiat 500, Focus RS, Golf IV, Cobra, H2, R8 prototype, Yaris) plus fresh garage shots.
Review: `iterations/iter2-review.md` (fresh research agent viewing the true rear/front/side sheets). It
confirmed 21 excluded non-cars, 18 pickup routing, palette lift, stable preview framing, skirt/rail fixes,
rear/non-pickup spoilers and hood vents/carbon/gills, and ranked six residual blockers.

**Iteration 3 (final polish)** applied those six blockers plus the label/doc notes:

- Pickup caps now carry contrasting dark trailing bands (lip and swept ducktail kick), and the bed-rail sport
  wing's pylons sit outboard on the measured rail height (`tt`/`rz`), so styles 1, 2, 3 and 5 read as
  different parts instead of blending into the tailgate or hiding in the bed.
- Front Corner kit: non-utility canard flicks are short dark carbon tips inside the body edge (no
  free-standing body-colour "ears"); utility lamp lenses shrink inside steel bezels and dark guards.
- Front Bull bar (cars): raised hoop height, larger tube radii and relocated lamp pods so low-nose cars
  show a readable hoop instead of a low handle.
- Hood Power dome: rounder crown (`ShapeY` 2.2 exponent), larger amplitude/width, longer dark extractor
  vents with body-colour bezels; Rally scoop: lower, wider, longer, with a smaller recessed mouth behind a
  carbon brow instead of a protruding crate.
- Utility rear GT3 diffuser (truck branch): compact carbon tray under the tailgate with a narrow steel skid
  strip and dark outer fins, no grey flap hanging off small trucks.
- All 256 hatch-class vehicles now route to the roof-edge spoiler path (including five tail-roof edge
  cases), with clamped roof-edge coordinates and short-car scaling. Labels/docs aligned: front style 3 is
  "Corner kit", skirt style 4 is "Winglet rail", README explains unsupported non-cars and csharp/README
  documents `bike` + tailgate/rail fit fields.
- Final sheets: `iterations/final/*`; final garage/UI shots in the session temp `shots-final/*`.

**Final review status:** both post-iteration research reviews are in `iterations/iter1-review.md` and
`iterations/iter2-review.md`; all six iteration-3 changes were verified by the full test suite and final
contact sheets. No known blocker remains.

## 5. Verification

- `python3 tools/car_fit.py --check` → 1,262 cars fitted, 1,379 KB, 0 problems.
- `python3 -m unittest discover -s tests` → 9 tests pass (including reproducible fit on 3 cars and slots
  contract for all entries).
- `SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy dotnet test csharp/Racer.sln` → **80 tests pass**:
  - every non-bike car (1,241) × 5 slots × 5 styles builds non-empty, finite, bounded geometry with
    ≤260 shadow boxes and distinct signatures (31,025 builds);
  - rendered pixel-diff test across 7 representative vehicles (49 Coupe, F-150, 350Z, Golf GTI, Ford GT,
    Daihatsu Midget II, Fiat 500) at fixed front/side/rear/hood cameras;
  - composite cache, save/purchase/resale round-trip, garage UI screens, all screens at 1×/2×.
- `python3 tests/line_limit_check.py` → every tracked text file is at most 1,000 lines.
- Headless `--shots` run produced 13 real screens; `garage.png`, `garage-try.png` and `garage-parts.png`
  show five paid chips + stock per slot wrapping properly, stock-consistent framing, and the live car with
  parts on the turntable.
- Contact sheets: `iterations/iter1/*`, `iterations/iter2/*` and `iterations/final/*` (front, skirts, rear,
  hood, spoiler, full kits, and edge-case cars). The raw research corpus lives in `research/cosmetics-v2/images/` (1,068 valid
  images, ignored by git due size/licensing).

## 6. Honest limits and unverified items

- Reference-image licences vary (many Wikimedia Commons CC BY/BY-SA, retailer/asset-site images, fan
  wikis); raw images are kept local and not redistributed in the repository. Source URLs are in each
  agent's `manifest.json`.
- Some agent dimensions come from product photos/spec snippets rather than CAD, and game part counts from
  fan wikis/press. These are marked unverified in the respective reports.
- Parts are additive overlays: stock parts cannot be removed from the baked CAR3 soup. Cars that already
  have factory wings (e.g. SVT Cobra, race prototypes) can end up visually stacking a purchased wing on
  the stock one; the parts remain anchored and bounded but cannot delete the factory wing.
- The 36-voxel/m flat-shaded style has no textures/normal maps/carbon weave; realism comes from
  silhouettes, surface conformance, panel gaps, bevels, gloss modes and colour blocking.
- No frame-time benchmark of live gameplay with all 25 style variants was run; test-suite build time for
  31,025 style builds is roughly 10 seconds, and composite caching bounds resident copies to 4 per car.
