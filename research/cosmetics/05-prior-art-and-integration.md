# Cosmetic car parts: prior art and integration design (angle 5 of 5)

Research only. Nothing in the repo was changed except this file. Written 2026-12-18.
Repo facts were read from `main` at `0b440f4`. Web facts are cited with URL and the date Keenable reports it acquired the page. Anything I inferred or could not verify is in the last section.

## 1. Summary and recommendation

**Recommendation: build the parts at runtime in C#, from fit parameters extracted offline from the existing CAR3 files. Do not add part meshes to the `.bin` files.**

1. **Parts are additive overlays, not replacements.** The CAR3 mesh is one unsegmented triangle soup. Only wheels were ever tagged, and only at bake time (`tools/car_surface.py:38-43`). The stock bumper, hood and wing cannot be removed. So "front bumper" means a splitter/lip/bar bolted to the nose, "rear bumper" a valance/diffuser, "skirts" sill extensions, "spoiler" a wing or lip, and "hood" a scoop, vents or a recoloured hood panel. Midnight Club and Forza also replace or add parts on already-modelled cars, but they have segmented source models. We do not.
2. **Fitting data is tiny, geometry is generated.** A per-car `fit` record (about 100-150 bytes: nose and tail x, deck and hood heights, widths, wheel centres, skirt span) goes into one embedded sidecar JSON, roughly 150-300 KB for 1262 cars. Data growth is about 0.1 % of the current 211 MB (`du` says 204M; the files sum to 211.35 MB). Proposed ceiling: **+2 MB total**, and no per-car part meshes.
3. **Attach by building a composite `CarMeshData`.** Copy the base vertices, append part vertices (same 13-float layout, `CarMesh.cs:8-9`), append indices, extend `Cells` for the shadow, enlarge `Sx/Sy/Sz` by a small pad, and share the palette and atlas arrays. Every existing consumer (`CarProjector.Project`, `ProjectShadow`, `Preview`, `Stack.DrawLive`) then works unchanged. Cache composites per (car, paint, loadout).
4. **Per-part colour is baked into the part's vertex colours.** Parts are generated untextured (flags 0). That uses the existing untextured path, `CarProjector.cs:92,108`, and needs no change to the hue-matching recolour at `CarProjector.cs:111-122`. Parts are regenerated when the paint changes (a few hundred microseconds, estimated).
5. **Pixel scale is the real design constraint.** `WorldScale = 7.5/36 = 0.208` game px per voxel (`Catalog.cs:59`). In gameplay the camera shows 304-480 game px of height (`Renderer.cs:33`), so a median 157-voxel car is about 33 px long. A 4-voxel splitter is under 1 px in the world and only readable in the garage. Part dimensions must be exaggerated (6-10 voxels) and tested in both views.
6. **Save, pricing and UI are small.** `SaveData` gets one additive dictionary (`Career.cs:25-36`), no version bump needed. The garage gets a part row beside the paint swatches (`GameUi.Showroom.cs:144-148`). Price each part as a fraction of the car's price. Estimated total: about 1,300-1,700 new lines of C#, one new Python tool of about 250 lines, 0 bytes of change to `data/cars`.

**Biggest risk:** automatic fit quality across 1262 heterogeneous cars (GT, Midnight Club, Ford Racing, bikes, trucks, cars that already have wings). Mitigate with an offline contact-sheet QA pass and a small per-car override file. See section 6.

## 2. Prior art

| Game / project | What I found | How parts are fitted | Source (acquired) |
|---|---|---|---|
| Forza Motorsport 7 / Horizon 3 | Parts are per-car assets. "Most cars have a Forza front bumper and Forza rear wing... Some cars have multiple hood, sideskirt, bumper, and wing options from aftermarket brands." Widebody kits for about 20-25 cars (FH3), "some bespoke in-house". | Authored per car. Bought parts are assigned to the specific car (two of the same car need two purchases); removal and reinstall is free. | support.forza.net/hc/en-us/articles/360005361474 (2026-11-21); /360005372493 (2026-11-22) |
| Forza Horizon 6 | "Forza Aero... is now individually set up per car rather than having the same front and rear aero with no ad hoc adjustments." Bumpers and wing supports can be painted independently, including the tow hook and wing material. 550+ cars. | Shared "Forza Aero" design, now manually tuned per car. Per-part paint is a shipped feature. | forza.net/news/forza-horizon-6-car-culture (2026-11-24) |
| Forza save/format (modding docs) | The `carbin` format lists swappable slots: `CCarParts_RearWing` (9), `FrontBumper` (34), `RearBumper` (35), `Hood` (36), `SideSkirts` (37). "Upgradable parts... have multiple geometry variants, one per upgrade level." | Fixed slot enum; the game picks the variant by installed level. This is the same five slots we want. | github.com/D3FEKT/ForzaTechStudio/blob/Main/docs/carbin-editor.md (2026-11-17). Third-party reverse-engineering doc, not Turn 10. |
| Forza community on scale | Players complain that the generic Forza spoiler or bumper often does not match a car, and that some cars have no aero options. A reply says "scanning and modeling aero is some of the simplest 3d work". | Evidence that a single generic part looks wrong on some cars. Player opinion, not a dev statement. | forums.forza.net/t/.../715986 (2026-05-24); reddit.com/r/ForzaHorizon/comments/1sho897 (2026-11-01) |
| Need for Speed Underground 1 | 15 visual categories. Visual mods are "purely cosmetic". Decals "will fit on any one of the game's cars" (50+ decals, 30 locations). | Decals are universal. NFSU1 "visible tuning parts were only other textures" (per an NFSU2 interview question). | ign.com/articles/2003/09/18/need-for-speed-underground-exclusive (2026-07-17); nintendo-x2.com/editorials/view/2782 (2026-12-11) |
| Need for Speed Underground 2 | "we added upgradeable spoilers as well as special 'body kit' versions of several of the most desired cars"; "a complete set of spoilers for each car". | Spoilers per car, body kits for a few cars. | ign.com/articles/2004/10/29/need-for-speed-underground-2-interview (2026-12-03) |
| NFSU dev interview (video) | "hundreds of different parts... they attach at different points of the car", which is why vertex deformation for damage needed new tech. | Per-car attachment points; parts are separate meshes. | youtube.com/watch?v=QPl3X1Dz-r8 (2026-11-02). Search snippet only; I did not watch the video. |
| Midnight Club 3: DUB Edition | Part counts by class: tuners 20 front bumpers, 20 rear bumpers, 20 side upgrades, 9 hoods, 20 spoilers. "The body parts are the same for every Class D and Class C Tuner, except for the hatchbacks' spoilers." Exotics have none. | **Parts shared per body class** (tuner, muscle, luxury, truck), with exceptions. This is the closest prior art to us: one catalogue per class, a few per-body overrides. | midnightclub.fandom.com/wiki/Body_Shop and /Tuner (2026-12-14). Fan wiki, not Rockstar. |
| Gran Turismo 7 | "over 650 aerodynamic parts"; "each car boasts several dozen types of parts"; a guide says most cars have at least a generic front splitter and generic rear wing; availability depends on the car. | Mostly generic fitted parts plus bespoke parts on selected cars; each part has a downforce class. | theloadout.com/gran-turismo-7/gran-turismo-7-customisation (2026-12-04); truetrophies.com/t424791 (2026-05-29); YouTube GT7 guide (2026-11-06) |
| Rocket League | Roster of car bodies; items such as wheels, toppers, antennas and decals are equipped per body. Some bodies (licensed) cannot take toppers, antennas or decals. | A per-body socket/hitbox contract; restrictions per body. I did not find a talk on how the sockets are authored. | rocketleague.com/news/add-items-to-more-of-your-rocket-league-cars-in-v2.40 (2026-10-28); rocketleague.fandom.com/wiki/Vehicle (2020-08-08) |
| Rigs of Rods 2026.01 | `.addonpart` text format: add or replace meshes, hide unwanted ones, move nodes; a Tuning menu installs parts with one click; `.tuneup` saves a whole configuration. "Most parts... are designed to fit specific vehicles." | Declarative per-vehicle add-on files. Parts are authored per vehicle, with hide/replace of base meshes. Good model for our save-as-loadout idea. | docs.rigsofrods.org/vehicle-creation/fileformat-addonpart (2026-11-25); /gameplay/tuning (2026-12-06) |
| Unity `com.unitycoder.carstudio` | Procedural cars from parameters. Extras include spoiler, side skirts, bull bar, hood scoop, fender flares. "Generation is deterministic: the same definition and seed always give the same vehicle." A `MeshBuilder` with Box/Block/Loft/Lathe primitives. | Parts generated from the same parametric body model, so fitting is by construction. We do not own a parametric body, but the primitives list is a good template for our part builders. | github.com/unitycoder/com.unitycoder.carstudio (2026-12-07). README only; I did not read the source. |
| Blender add-ons `fpagerie/cargen`, "Procedural NPR Car Generator" | Parametric car meshes, with variations for bumpers, hoods and rear wings. | Parametric from dimensions (length, width, height, hood angle, and so on). Confirms that parts keyed to a handful of body dimensions is an established approach. | github.com/fpagerie/cargen (2026-09-16); blenderartists.org/t/.../1645186 (2026-12-15) |
| Stunt Rally, Speed Dreams | Searched; no documentation of per-car cosmetic parts found. | n/a | Not found. Do not rely on them as prior art. |
| CarX Street, Test Drive Unlimited 2 | Searched; no primary source found. | n/a | Not found. |

**Reading of the table.** No source describes a shipped game that fits parts to hundreds of cars by geometry analysis alone. Every shipped example uses authored parts: per car (Forza, NFS, GT, Rigs of Rods) or per body class with per-body exceptions (Midnight Club). The nearest fit to our situation is Midnight Club 3: classes sharing a part catalogue with exceptions. We can imitate that: five slot catalogues keyed by body class (category plus proportions), generated to fit each car, with per-car exceptions in an override file. Universal items (decals, GT's generic splitter and wing) are accepted in the genre. Forza's own community complaints show that a single generic part looks wrong on some cars, so fit parameters must adapt to each car's length, height and width, not just scale one mesh.

## 3. What the repo gives us (facts, with citations)

| Fact | Where |
|---|---|
| Vertices are 13 floats: x y z, u v, r g b, gloss, flags, nx ny nz. One mesh is shared by all paints. | `csharp/src/Racer.Game/Render/CarMesh.cs:8-9,41-48` |
| CAR3 layout: 20-byte header, index lanes, 18 B/vertex attribute lanes, 1 KB palette, 1 MB atlas, shadow cells. Decode demands an exact byte length, so a new section needs a new magic. | `CarMesh.cs:23-28`; `tools/car_surface.py:166-167` |
| Median car: about 9.3k vertices, 10.3k triangles, 26k shadow cells. Max 108k triangles. Median file 135 KB, max 846 KB. Atlas compresses to about 18 KB, so the mesh is most of the file (about 111 KB gz mesh-only on one sample). | measured with a Python script over every 25th file and one detailed sample |
| Catalog: 1262 cars, `sx sy sz` voxels at density 36 per metre, mean 157 × 68 × 50. Categories: tuner 491, exotic 411, sport 221, muscle 91, truck 35, bike 13. Price 2000-18500. `catalog.json` is 281 KB and embedded. | `Racer.Core/Assets/catalog.json`; `Racer.Core.csproj:11` |
| X is the length axis, nose toward +X; Y is width; Z is up. My height-profile check agrees: the F-150 has a tall cab and a low hood toward high x. | `car_surface.py:44`; `CarProjector.cs` comment; measurement in this session |
| Flags byte: bit 7 = paintable, low 7 bits = texture mode (0 untextured, 127 glass, else alpha cutoff + 1). Paintable pixels are recoloured only if their hue is within 0.3 of the factory tint. | `CarProjector.cs:78-80,111-122`; `CarModel.cs:27-33` |
| The renderer re-projects every car every frame. There is no sprite cache. The projector is a CPU triangle rasterizer at 3× supersampling with a 5×5 tent filter. | `Stack.cs:147-163`; `CarProjector.cs:18,69-124,131-154`; `Renderer.Frame.cs:129,133` |
| The garage turntable also re-projects every frame at 432 × 324. | `GameUi.Showroom.cs:169` |
| Shadow: one 2×2 px quad per voxel cell; cells are bytes, so coordinates must stay in [0,255]. | `CarProjector.cs:158-177`; `car_surface.py:211-215` |
| Mesh cache: 40 meshes kept, current car, rivals and garage pinned. | `CarMesh.cs:84,128` |
| Save: `SaveData` with `owned`, `car`, `paint` (carId to index), plus settings. Loader accepts only `V == 1` and tolerates missing dictionaries. | `Career.cs:25-36,63` |
| Buy and sell: `Street.Buy`, `Street.Sell`, `Resale = 0.6 × price`. Sell removes the car's paint entry. | `Street.cs:88-107` |
| Garage UI: paint swatches and drive/sell buttons are in the non-dealer, non-selling branch. Action handler is a string switch (`"paint"`, `"buy"`, `"sell"`, `"switch"`). | `GameUi.Showroom.cs:142-151`; `GameUi.cs:210-222`; `Pane.cs:199-204` |
| `Paint` has `Body` and `Acc` fields, but I found no code that reads `Acc` in `csharp/src`. | `Catalog.cs:8`; grep |
| Repo rule: a tracked text file may not exceed 1,000 lines (test). | commit `f777733`, in the git log |
| The bake depends on sibling checkouts (`FRANKENRACE_ROOT`, `car_sources`, `export_cars_3d`), so a full re-bake may not be possible from this repo alone. | `car_surface.py:358,391-394` |

## 4. Integration design

### 4.1 Where parts are produced: three options

| Option | Data cost | Pros | Cons |
|---|---|---|---|
| A. Bake part meshes into each `.bin` (new CAR4 section or sidecar `.parts` file) | My estimate: 5 slots × 3 styles × about 300-600 triangles, about 5 KB raw per part, about 25-30 KB gz per car, about **+30-40 MB** (+15-20 %) | Zero runtime cost; exact control | Needs a full re-bake with external sources I cannot verify are available; new format version and checksums (`CarMesh.cs:68-69`); can only change by re-baking 1262 cars; scales badly with styles |
| B. Offline analysis tool reads the existing `.bin` files and writes fit parameters; C# builds the geometry at runtime | **+150-300 KB** (estimate) | No re-bake; `data/cars` untouched; fit is reviewable and overridable per car; styles are cheap code, not data; paint colour is free | Runtime generator (about 1,000 lines); automatic fit quality is the risk |
| C. Runtime-only: derive fit from `mesh.Cells` / vertices on first load in C# | 0 | No new data; no extra tool | Heuristics run on every load and are hard to QA or override; a bad fit cannot be fixed without a code change |

**Recommendation: B.** Reasons: (1) it does not depend on the sibling checkouts that the bake needs; (2) the fit results become a reviewable file, so a human can look at a contact sheet of 1262 cars and override bad ones; (3) new styles never touch the data. C is a reasonable fallback for a first spike (it is B without the tool).

**Size ceiling proposal:** total new shipped data **≤ 2 MB** (about 1 % of 204 MB). The fit sidecar should be about 0.2-0.3 MB. Keep a test that fails if `fit.json` exceeds the ceiling, in the spirit of the 1,000-line test.

### 4.2 Fit extraction tool (`tools/car_fit.py`, new, about 250 lines)

Input: `data/cars/*.bin` plus `catalog.json`. It reuses the CAR3 byte layout already encoded in `CarMesh.Decode` (`CarMesh.cs:20-62`), so it needs numpy only and no sibling repos.

Per car it computes, in voxel units:

- Length and width extents of `Cells`, and a **heightfield** `H(x,y)` = max z over cells. From it: hood height and x-range (lowest flat plateau toward the nose), deck height near the tail, roofline, and mid-body width.
- **Nose and tail x**, front and rear overhang, and the footprint width at 5 stations.
- **Wheel centres and radius.** Tyres are probably the dark vertex colours `(28,28,32)` / `(39,39,44)` (`car_surface.py:26-28`, material kinds 2 and 3). I did not confirm that those kinds are the tyres, so treat this as a hypothesis. Cluster the low-z dark vertices into 4 groups (2 for bikes). Fallback if the colours do not match: wheelbase 0.58 L, axles at 0.21 L and 0.79 L. This is an assumption to test.
- Skirt span (between front and rear wheel arches), sill height and side-extreme y at that height.
- An "already has a big wing / splitter" flag from the profile above the deck and below the nose.
- A body class (tuner/exotic/sport/muscle/truck/bike plus a hatch/sedan/coupe guess from the rear profile) for catalogue selection, as Midnight Club does by class.

Output: `csharp/src/Racer.Core/Assets/fit.json`, `{id: {nose, tail, w, hz, hx0, hx1, dz, wheels:[[x,y,z,r]...], ...}}`, embedded next to `catalog.json` (`Racer.Core.csproj:11`). A second file `fit_overrides.json` holds hand corrections, merged at load. The tool also writes a QA contact sheet PNG (parts drawn over the silhouette) for review.

### 4.3 Runtime generation (C#)

New files under `csharp/src/Racer.Game/Render/`, split to stay under the 1,000-line rule:

| File | Content | Est. lines |
|---|---|---|
| `CarParts.cs` | `PartSlot` enum (Front, Skirts, Rear, Hood, Spoiler), `Loadout` struct (style index per slot plus colour index per slot, packed into a `ulong` for cache keys), `Compose(CarMeshData, CarSpec, paint, Loadout)` which builds the composite | 200 |
| `CarParts.Fit.cs` | `CarFit` record, loader for `fit.json`, defaults by category (bike: no slots; truck: no spoiler or a roof deflector) | 120 |
| `CarParts.Builders.cs` | `MeshBuilder` primitives (box, tapered block, wedge, extruded profile) writing the 13-float layout with flat normals; shading values must match the baked range (rgb multiplier 0-255 in floats 5-7, gloss in 8, flags 9, normals in 10-12) | 250 |
| `CarParts.Slots.cs` | One builder per slot and style; about 3 styles per slot | 450 |

Style ideas (all additive and generated from fit numbers): Front = lip splitter, splitter with canards, bar bumper (trucks); Skirts = flat sill extension, stepped sill, side scoop; Rear = valance, diffuser with fins, bumper bar; Hood = scoop, twin vents, carbon hood panel; Spoiler = lip, ducktail, wing on two uprights, GT wing.

**Hood recolour variant.** The composite copies the base vertices, so the generator can change the vertex colour of base vertices whose position lies within about 1.5 voxels of `H` in the hood footprint and whose normal points up. Boundary vertices are shared with neighbouring panels, so the recolour bleeds across one triangle. At the in-game pixel scale that is invisible. This avoids needing a segmented mesh.

**Composite assembly.**
1. Pad all axes by `pad` (suggest 4 voxels, matching the splitter or wing protrusion cap) so that part coordinates stay positive. Shift base vertices and `Cells` by `pad`. This is needed because `Cells` are bytes (`CarMesh.cs:57-59`) and because the projector centres on `Sx/2` (`CarProjector.cs:51`).
2. Append part vertices and indices. Indices are `int`, so no overflow concern.
3. Voxelise each part's triangles at 1-voxel resolution into extra `Cells` entries so the shadow shows the wing (`CarProjector.cs:166-175`). Dedupe cells that already exist.
4. `Palette` and `Atlas` are shared references, not copied. Memory added per composite: about 0.5-0.7 MB for a median car (vertices copy), estimated.
5. Cache in `MeshStore` under key `(id, paint, loadout)` with the same LRU (`CarMesh.cs:80-125`). Build synchronously on first request; I expect under 1-2 ms (unmeasured), but the base mesh is still loaded on the background task.
6. Build the matching `CarModel` with the padded `Sx/Sy/Sz` (`CarModel.cs:30-36`). Key it by `id:paint:loadout` instead of `id:paint` (`CarModel.cs:23`), or construct it directly from the composite.

Note on `Bounds`: `CarProjector.Preview` caches per mesh object (`CarProjector.cs:179-195`), so each composite computes its own bounds. That is the desired behaviour.

### 4.4 Renderer cost

- The projector loop cost is roughly proportional to the sum of triangle bounding-box areas at 3× supersampling (`CarProjector.cs:69-124`). Parts add 1-3k triangles to a median 10k triangle car (+10-30 %), but they are small triangles, so bounding-box area grows less than the count. The 108k-triangle outliers are hardly affected. I did not benchmark; treat these as estimates, and add a micro-benchmark in `RenderTests.cs` (existing test project) before committing to counts.
- Apply loadouts to the player car and the garage preview first. Rivals can stay stock (`Renderer.Frame.cs:133` passes only `CarId` and `Paint`), which keeps the rival cost at zero. A later step could give rivals random loadouts.
- The garage already re-projects every frame (`GameUi.Showroom.cs:169`), so parts add no new class of cost there. A cheap win, separate from this feature, would be to skip re-render when the angle is unchanged.

### 4.5 Shadow

`ProjectShadow` reads only `mesh.Cells` (`CarProjector.cs:166`). Voxelising the parts into `Cells` (step 3 above) is sufficient. A wing on uprights will cast a 2-voxel-resolution shadow; at 0.21 game px per voxel the shadow detail is sub-pixel in-game, so only the footprint matters. Keep part voxelisation coarse and cap protrusions so `Preview` bounds (`CarProjector.cs:185-196`) do not shrink the car in the garage.

### 4.6 Catalog, save, pricing

- **Catalog:** no change to `catalog.json`. New embedded `fit.json` (and optional `fit_overrides.json`). New static `PartCatalog` in `Racer.Core` (`Parts.cs`, about 120 lines): slots, style names, base price multipliers, allowed categories.
- **Save** (`Career.cs:25-36`): add
  `[JsonPropertyName("parts")] public Dictionary<string, Dictionary<string,int>> Parts { get; set; } = [];` (carId → slot → style, 0 = stock) and `[JsonPropertyName("partOwned")]` (carId → list of owned `slot:style` strings), plus `[JsonPropertyName("partCol")]` for colour choice. These are additive; the loader already normalises missing dictionaries (`Career.cs:63`, add the new ones there), and `System.Text.Json` ignores unknown properties, so no `V` bump is needed. Old saves load as all-stock. `Street.Sell` (`Street.cs:98-107`) should also remove the car's parts and add a part resale credit.
- **Ownership model.** Follow Forza: parts are bought per car and stay owned, and removing and reinstalling is free (support.forza.net article above). That makes "try before you buy" the natural flow: preview any style in the turntable, pay once to install.
- **Pricing.** Cars cost 2000-18500 (`catalog.json`). Suggest part price = `round(car.Price × k_slot × style_tier / 50) × 50` with `k` roughly 0.04-0.10 and a floor of 150, so the full set at tier 2 stays at about 25-40 % of the car's price. Resale of parts at 0.6, matching `Street.Resale` (`Street.cs:89`). Pure cosmetics: no stat change (NFS Underground states visual mods are "purely cosmetic"; GT7 and Forza attach downforce, which we should not copy).
- **Kits.** Offer a "Preset" row that applies one style per slot at a discount, as NFS offers performance "kits and packages" (dev interview above) and Forza has Bodykit Presets (support.forza.net article above).

### 4.7 Showroom UI

- `GameUi.Showroom.cs:142-151` (garage branch): after the swatch row, add a **Parts** block. A row of 5 slot buttons (icon plus name), then a row of style chips for the selected slot (Stock, 1, 2, 3, with a lock or price tag), then a colour chip row (Body, Accent, Carbon, White). New state fields: `_slot`, `_pending` (preview loadout not yet bought).
- Actions in the `GameUi.cs:205-225` switch: `"slot"`, `"style"` (preview), `"pcol"`, `"buyPart"`, `"applyKit"`. The turntable (`RenderCar`, `GameUi.Showroom.cs:12-13`) takes a `Loadout` argument and passes it through `CarPreview.Render` (`CarPreview.cs:10`), which fetches the composite mesh.
- Layout: the right column is already measured through a `Flow` (`GameUi.Showroom.cs:107-152`), so the Parts block is a new `Flow` item. Put it in a new partial `GameUi.Parts.cs` so `GameUi.Showroom.cs` stays small.
- Cars with no valid slot (bikes) show a one-line note instead of the block.
- Dealer screen (`dealer == true`): optional, show the car in stock form only. Parts are a garage feature.
- Estimated size: `GameUi.Parts.cs` about 200 lines, small edits to `Pane.cs` for a slot button, and 15 lines in `GameUi.cs`.

### 4.8 Concrete change list

| File | Change | Est. lines |
|---|---|---|
| `tools/car_fit.py` (new) | Offline fit extraction and QA sheet | +250 |
| `csharp/src/Racer.Core/Assets/fit.json`, `fit_overrides.json` (new) | Data | about 0.2-0.3 MB |
| `csharp/src/Racer.Core/Racer.Core.csproj:11` | Embed the new JSON | +2 |
| `csharp/src/Racer.Core/Parts.cs` (new) | Slots, styles, prices, `Loadout` | +120 |
| `csharp/src/Racer.Core/Career.cs:25-36,63` | New save fields and normalisation | +8 |
| `csharp/src/Racer.Core/Street.cs:88-107` | `BuyPart`, part resale, `Sell` cleanup | +40 |
| `csharp/src/Racer.Game/Render/CarParts*.cs` (new, 4 files) | Fit loader, builders, slot generators, composite | +1,020 |
| `csharp/src/Racer.Game/Render/CarMesh.cs:78-125` | `MeshStore.Get(id, paint, loadout)` composite cache | +40 |
| `csharp/src/Racer.Game/Render/CarModel.cs:18-40` | Key and padded dims for composites | +15 |
| `csharp/src/Racer.Game/Render/CarPreview.cs:10-22` | Accept a `Loadout` | +6 |
| `csharp/src/Racer.Game/Render/Renderer.Frame.cs:99-133` | Use the player's saved loadout for the player car and its shadow | +8 |
| `csharp/src/Racer.Game/Ui/GameUi.Parts.cs` (new), `GameUi.Showroom.cs`, `GameUi.cs`, `Pane.cs` | UI, state, actions | +250 |
| `csharp/tests/Racer.Game.Tests/RenderTests.cs`, `csharp/tests/Racer.Tests/CoreTests.cs` | Fit sanity test over every car; save round-trip; part-price tests; composite padding test | +150 |
| `csharp/src/Racer.Game/Platform/Shots.cs` | Screenshot of a fitted car for visual review | +10 |

The projector (`CarProjector.cs`) needs **no change** with the composite approach. That is the main benefit of this design.

## 5. Suggested build order

1. `tools/car_fit.py` plus the contact sheet; run it on all 1262 cars; inspect.
2. Builders and the composite for one slot (spoiler); render in `Shots.cs` for 20 hand-picked cars across categories.
3. Add the other four slots; add the fit sanity test (every part inside padded bounds, symmetric, above ground).
4. Save, pricing, UI.
5. Micro-benchmark `CarProjector.Project` with and without full loadouts on the largest and median meshes; tune triangle counts.

## 6. Risks

- **Automatic fit across 1262 sources.** Meshes come from several games with different conventions (nose axis, centring, wing already modelled, convertibles, open-wheel racers, bikes, trucks with beds). Mitigation: `fit_overrides.json`, an "already has wing" flag that raises the wing or hides the slot, and per-category slot rules (bikes: none).
- **Visibility at game scale.** One voxel is 0.21 game px, so thin parts vanish and the tent filter (`CarProjector.cs:141-148`) softens them. Make parts at least 6-8 voxels in their smallest visible dimension, high-contrast with the body (carbon or accent), and review in both the garage and the world camera. The shot helper in `Shots.cs` can capture both.
- **Parts on parts.** Overlay parts intersect the stock bumper or wing rather than replacing them. At this resolution that is mostly invisible; where it is not, the override file can hide a slot for that car.
- **Padding changes the sprite size.** Padding grows `Sx/Sy/Sz`, which changes `width` in `CarProjector.Project` (`CarProjector.cs:34-35`). That is correct, but the result is sprite-size changes in `CarPreview` and projector targets (`Targets` dictionary), which should be tested with a golden image.
- **Per-frame composites.** If the loadout were changed every frame (for example scrubbing styles), the composite cache would churn. Keep the cache keyed on the loadout and cap its size.
- **Licensing and naming.** The catalog uses real car names from other games (`catalog.json`). Fictional part names avoid more licensing exposure; Forza and Midnight Club use real aftermarket brands under licence, which we cannot assume.
- **Save compatibility.** A save written by the new build and opened by an old one silently loses parts but is otherwise valid.

## 7. Unverified or not done

- **No benchmarks.** All performance and memory numbers are estimates from code reading and file statistics, not measurements. No builds or runs were done, per the brief.
- **Nose direction per car** is inferred from `car_surface.py:44`, the `CarProjector` comment and height profiles for four cars (Golf, Ford GT, F-150, '49 Coupe). I did not test all 1262 cars.
- **Wheel detection by tyre colour** is untested. The colours come from `MATERIAL_COLORS` in the bake, but I did not confirm that vertices in the packed mesh still carry them on every car.
- **Fit data size** (about 100-150 bytes/car) is a design estimate, not measured.
- **Option A's +30-40 MB** is an estimate from a 5 KB/part assumption, not a measurement.
- I did not read: `Renderer.cs` beyond the zoom lines, `GameUi.Input.cs`, the test files' contents, `scenery.bin`, or the sibling repos the bake uses. Whether the bake can be re-run here is therefore unknown.
- **Prior art caveats.** The Forza `carbin` doc is third-party reverse engineering. The Midnight Club figures come from a fan wiki. The NFS developer video (QPl3X1Dz-r8) was seen only as a search snippet. GT7's "650 aero parts" is from press coverage of a Polyphony announcement, not a primary source. I found no primary source for Rocket League's socket authoring, Stunt Rally, Speed Dreams, CarX or Test Drive Unlimited. I did not search awesome-gamedev or awesome-procedural-generation lists in the time available, and the repo already has `research/awesome-lists-research.md`, which I did not read. The jev screening tools were not used.
- Pronouncements on how Forza or GT internally fit parts to bodies are not supported by any source I read. The sources only show that parts are authored per car or per class.
