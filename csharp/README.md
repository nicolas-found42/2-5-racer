# 2-5 Racer development

The game is written in C# and packaged as an Apple Silicon macOS app.

## Run

Needs the .NET 10 SDK on an Apple Silicon Mac.

```sh
dotnet run --project csharp/src/Racer.Game -c Release
```

The game looks for `data/cars` in the repository when run this way. Useful options:

| Option | Effect |
| --- | --- |
| `--mute` or `RACER_MUTE=1` | never open an audio device |
| `--render-dpr N` | force the world render density (in software, the adaptive default drops to 1 when frames run slow on a Retina display) |
| `--frames N --capture file.png` | run N frames, save the last one and exit |
| `--shots <dir> [--size WxH] [--dpr N]` | render every screen to PNG without opening a window. `--scene menus\|garage\|bench\|dealer\|race\|freeroam` limits it to one group so groups can run side by side, and `--pad` shows controller prompts |
| `--world <dir> [--at downtown;hill;1360,1433,0] [--car ID] [--seed N] [--size WxH] [--frames N]` | pictures of the city from fixed places, or from a position in metres and a heading in degrees. It drives a car from a random source game and prints the seed that repeats it |
| `--parts out.png --cars ford_gt,f150 --mod rims --option 5 --look paint=8,finish=1 --angle .25` | compare an option against a base look on the same vehicles |
| `--car3d out.png --car mc3_vp_350z_04 [--look rims=3,spoiler=2] [--steer 0.42] [--spin 0] [--angle 0.62] [--dist 1.0] [--size 960x540]` | headless 3D road-renderer perspective capture of one car with steered/spun wheels |
| `--playtest <dir> --car ID [--assist full\|light\|off] [--no-media] [--no-video]` | drive one car by script and write its telemetry, picture sheets and videos. [`tools/playtest.py`](#playtesting) runs this for you |
| `--icon out.png` | write the 1024 px app icon |

Environment: `RACER_DATA` (car data folder), `RACER_SAVE_DIR` (save folder; default `~/Library/Application Support/2-5 Racer`), `RACER_MUTE`, `RACER_GPU=0` (draw the road with the software renderer), `RACER_GPU_DEBUG=1` (Metal validation).

## Layout

| Project | Role |
| --- | --- |
| `src/Racer.Core` | Forza 4 360 Hz vehicle physics (`ForzaPhysics.cs`, `Sim.cs`), San Diego road-graph world (`SanDiegoMap.cs`), street career, navigation, catalog, Craft search/spring utilities, and save data. No graphics or audio dependency. |
| `src/Racer.Audio` | procedural synth + DSP (`PinkNoise`, `Saturator`, `LoudnessMeter`) that fills float buffers. See the [audio guide](src/Racer.Audio/README.md) |
| `src/Racer.Game` | builds `Racer.dll` (`InvariantGlobalization=true`): SDL3 window, input, world renderer on the graphics card (`Render/Gpu/`) with a software fallback (`Render/World3D/`) + garage projector (`Render/`), immediate-mode menus/HUD/Free Roam telemetry (`Ui/`), and platform CLI runners (`Platform/`) |
| `tests/` | xUnit projects for each of the above |

Rendering has two layers. The road is drawn by the [city renderer](#the-city) on a Mac's graphics card. Where there is none, as on CI, `Render/World3D/` draws it in software (`ChaseCam3D`, `WorldMesh3D`, multi-threaded Z-buffered `Raster3D`, `CarRaster3D` with 3D animated wheels, `LightCraftFilm` grading, and `Overlay3D` post-FX), scaled to window pixels; garage and Showroom previews use `CarProjector`. Menus and HUD are drawn in points into a transparent native-resolution bitmap. Static screens redraw only after input or a state change.

The interface has one set of colors, sizes and spacing in `Ui/Theme.cs`, one set of drawn icons and keycaps in `Ui/Glyph.cs`, and one set of controls in `Ui/Pane.cs`. A key, a controller button and the prompt that names them come from the same `Cue`, so a prompt on screen always does what it says. Add a control by adding its cue to the screen that draws it. The research behind the design is in [`research/ui-overhaul`](../research/ui-overhaul/00-summary-and-decision.md).

## The city

`Racer.Core/CityPlan.cs` turns San Diego's road graph into a street plan in metres: smooth centre lines, one merged carriageway with rounded kerbs, sidewalks, water, parks and painted lines. `Render/Gpu/` builds the city from that plan once, the first time the road is shown, and every view shares it.

| File | Role |
| --- | --- |
| `GpuDevice` | SDL's GPU API: textures, buffers, shaders and pipelines. It draws into textures and reads the result back, so it works without a window |
| `CityMesh`, `BuildingMesh`, `CityLights`, `Layer`, `Materials` | the ground, streets and buildings, the street lamps and lit windows, and the materials they are made of |
| `CarSkin`, `CarPose` | a car painted into textures by the garage's own `CarShade`, and where it stands this frame and the last |
| `GpuCity`, `GpuView` | what every view shares, and one view's own pictures and history. A view draws surfaces, contact shade, wet reflections, light and haze, then steadies the picture over time and adds bloom and the film curve |

Cars, shadows and effects stand on `CityPlan.RoadZ`, the height the road is drawn at. The software renderer raises its junctions, so there they use `SanDiegoMap.RoadSurfaceZ`. In the game window a slow graphics card gets fewer pixels; captures and tests always draw the full size.

After changing a shader in `Shaders/`, run `tools/shaders.py` (needs `brew install shaderc spirv-cross`) and commit the Metal code it writes to `Shaders/metal`. `tools/world_textures.py` rebuilds `data/world/materials` from [Poly Haven](https://polyhaven.com) and records the source of each one.

## Steering assist

Settings has three levels, for keys and controllers alike. Every level narrows the steering as the car speeds up.

| Level | What it does |
| --- | --- |
| Light (default) | The front wheels always point the way you steer, at the angle with the most grip. In a slide it eases the power and nudges the car straight. The handbrake turns that help off, so you can still slide on purpose |
| Full | Forza 4's Normal Steering. It countersteers slides by turning the front wheels, even against you. The Forza benchmark tests drive with this level |
| Off | No help in a slide and none when you let go |

The code is in `Sim.StepCar`, and the level travels with each step's `Input`.

## Playtesting

`tools/playtest.py run` drives five cars from each source game, silently and without a window, in about three minutes. It needs [uv](https://docs.astral.sh/uv/), and ffmpeg for the videos. Each car does a set of handling tests on flat ground, then the same city road three times: with a careful driver on keys, a slow-reacting novice on keys, and a controller with a stick and triggers.

| Command | Use |
| --- | --- |
| `tools/playtest.py run [--cars a,b] [--pick fresh] [--assist full\|light\|off] [--no-media]` | test, then print what is wrong with the whole game and with each car. `fresh` picks the cars tested least so far. Without `--assist`, the cars use the default steering assist, Light |
| `tools/playtest.py strip CAR street 8 12 --fps 5` | redraw any part of a drive from the player's view and eight outside angles |
| `tools/playtest.py note CAR 2 "why"` | save a player's verdict, 1 to 5, with the run. Use `game` for the whole game |
| `tools/playtest.py report [--run N]`, `compare A B` | read a run again, or see what changed between two |
| `tools/playtest.py done` | delete every picture and video, keeping only `artifacts/playtest/playtest.sqlite` |

Drives repeat exactly, so a difference between two runs comes from the game. A car that slides a lot can still crash more or less after a tiny change, so judge the city drive by the "by driven wheels" table and the handling tests rather than one car's crash count. Tyre gaps are measured against the road as the software renderer draws it, so clipping shows up even where the physics thinks the car is level. The checks also cover what a person notices without a number: whether slides can be heard, whether the front wheels follow the held key, whether the car stands out from the road.

Everything lives in `artifacts/playtest`, which git ignores. A run stops if that folder passes 20 GB, each run deletes the pictures of the one before, and above 2 GB the database drops the oldest raw samples but keeps their results. Query the `telemetry` view for samples in real units.

## Game data

- `src/Racer.Core/Assets/catalog.json` holds vehicle stats, dimensions, and mesh versions. `data/cars/` holds the matching CAR3 meshes.
- `src/Racer.Core/Assets/fit.json` records where cosmetic parts bolt onto each car: nose and tail contours, hood and deck heights, wheel contact patches, the sill width/bottom line along the body side, a top-surface height grid, tailgate-top and bed-rail heights, the roof trailing edge and a body-style class (`trunk`, `hatch`, `pickup`, or `bike` for excluded non-cars). `Render/CarKit*.cs` builds five aftermarket styles for each of the five slots from those profiles and appends them to a copy of the car mesh, so no part is modelled per car.
- `src/Racer.Core/Assets/forza4_physics.bin` holds per-vehicle Forza Motorsport 4 physics profiles, tire compounds, and benchmark targets; `sandiego.bin` holds the San Diego road graph, districts, buildings, elevation, and circuit splines.
- `src/Racer.Core/Assets/scenery.bin` contains the voxel models used by the legacy city builder.
- `tests/Racer.Tests/Golden/` holds fixed reference traces for city placement, free roam, and the three races.

Run `python3 tools/car_surface.py` to rebuild the meshes and catalog from the sibling `frankenrace` and `carmodels` checkouts with the source assets available. The importer uses NumPy, Numba, and Pillow. Run `python3 tools/car_fit.py` after changing any file in `data/cars/` to refresh `fit.json` (NumPy only, about three seconds), and `python3 tools/car_fit.py --check` to validate it. Run `racer --parts sheet.png --cars id1,id2 [--slot N] [--style S] [--angle A] [--cell PX]` for a headless contact sheet of the generated parts when changing a part shape (omit `--style` to see stock and all five styles side by side). Run `python3 tools/sanitize_car_names.py --check` to validate the catalog's display names and categories.

## Workshop data

`Mods` migrates the original five body slots to category IDs and tracks cosmetic ownership per car. `Workshop` keeps the active assemblies, tune values in thousandths, the shared storage, decal count and labor in the same career file. Snapshots and confirmation deadlines live only in memory. `Workshop.Check` validates mount dependencies, wheel dimensions and brake clearance during preview, confirmation and reload. The save includes a workshop checksum and keeps one previous career in `.bak`. An invalid file triggers recovery and a save warning. Back up the career before running an earlier binary, which can discard the new fields on write.

The projector resolves panel picks on visible paint samples. Panel-local marks move with their component. Mesh files remain unchanged. In the native renderer the workbench approximates doors and glass with surface masks, wheel removal with triangle envelopes and internal parts with a schematic cabin. Dynamics scale the Forza 4 360 Hz vehicle physics (`ForzaPhysics.cs` / `Sim.cs`). Workshop time is recorded in seconds without a real-time wait.

## Test

```sh
tools/check.sh           # everything, about 15 seconds after the first build
tools/check.sh lint      # formatting, line limit, data files, Python, scripts and workflow: seconds, no build
tools/check.sh test      # build and run every test (`parts`, `looks` and `rest` each run a third)
tools/check.sh screens   # build and draw all 45 screens at four window shapes into artifacts/screens
```

Nothing opens a window or plays sound. Logs go to `artifacts/checks`. You need the .NET 10 SDK and [uv](https://docs.astral.sh/uv), which fetches the versions in `tools/requirements.txt`. On Linux, Skia also needs `sudo apt-get install -y libfontconfig1 fonts-dejavu-core`.

Run one test with `dotnet test csharp/tests/Racer.Game.Tests --filter "FullyQualifiedName~Settings"`. Fix formatting with `dotnet format whitespace csharp --folder`. To run the quick checks before every commit, turn on the hook once with `git config core.hooksPath .githooks`.

`screens` fails if a frame is blank, a control falls outside the window, or two controls overlap. It does not compare pictures, so look at them after a visual change.

CI runs the same script on every pull request and keeps the pictures for two weeks. Require the `ci` check to cover all of it. The [checks research](../research/ci-checks/00-summary-and-decision.md) explains what was chosen and what was left out.

## Package

```sh
tools/package_macos.sh            # version from csharp/Directory.Build.props
```

This publishes a self-contained `osx-arm64` build, assembles `dist/2-5 Racer.app` with its icon and the car and city data in `Contents/Resources/data`, signs it ad hoc with [rcodesign](https://github.com/indygreg/apple-platform-rs) and writes `dist/2-5-Racer-<version>-macos-arm64.zip` with its SHA-256. It needs the .NET SDK and uv, and works the same on Linux and macOS, so CI never waits for a Mac.

```sh
tools/try_macos.sh dist/2-5-Racer-1.0.0-macos-arm64.zip
```

This checks the signature of a packaged zip and runs the game from it, with no window and no sound. It needs a Mac, where `package_macos.sh` runs it for you.

CI packages the game on every pull request and every push to `main`. Pushing a tag such as `v1.0.0` attaches the zip to a GitHub release. After that, or when you start the workflow by hand, CI also runs `try_macos.sh` on a Mac. That job can wait a long time for a runner and nothing depends on it, so if it does not finish, run the script on your own Mac.

The app is ad-hoc signed, not notarised. See the README for how to open it.
