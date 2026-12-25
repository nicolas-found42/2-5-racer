# 2-5 Racer development

The game is written in C# and packaged as an Apple Silicon macOS app.

## Run

From the repository root on Apple Silicon (macOS 14+) with .NET 10 installed, run `tools/run.sh`. The script fetches and verifies the Godot 4.8 .NET editor in `artifacts/tools`, builds the C# project and starts the game. Use `tools/run.sh --mute` for silent play. The release zip includes its runtime.

## Drive Lab

Run `tools/run.sh --dev` to launch a disposable driving session. It starts in Free Roam with the developer panel open. Use `tools/run.sh --dev --race` for the first starting grid. These modes use a new temporary career. Purchases and race results disappear on exit. Run `tools/run.sh` normally to return to your career.

- **F3** shows or hides the panel while driving. Use **Tab** for the next page, **↑ ↓** to select, **← →** to change a value and **Enter** to apply it. You can also click a tab, a row or its arrows. Use WASD to drive while the panel is open.
- **Drive** lets you type **/** and search by name or catalog ID. Press Enter to switch cars where you stand. Pick a location to jump to a shop, spawn point, race or gate. Switching cars or jumping returns to stock Free Roam. Select a race to start it with your current car. Adjust time scale for half, quarter or tenth speed.
- **Scene** changes hour, weather, exposure and graphics quality. **F4** toggles free flight, even with the panel hidden. Use WASD, Q/E for height, Shift for speed and right drag to look around. The simulation keeps running.
- **Telemetry** opens the live dashboard. The left side shows your pedal requests → filtered controls, steering input → wheel angle, RPM, gear, yaw rate and body slip. The right side shows tyre slip and load by corner, surface and acceleration. A message above the road explains interventions. Taller windows add a one-second acceleration trail and run details. **V** toggles velocity and acceleration vectors. **B** toggles collision circles and nearby footprints.

### Find a driving problem

1. Press **F8** the moment something feels wrong, even with the panel hidden. Keep driving. The next physics step gets a **Marker**.
2. Press **F6** to pause. Click **Prev / Next** or press **Page Up / Page Down** to jump between marks, shifts, ABS, slides, impacts, surface changes and other events. Drag a graph or tap **← →** to move one step. Hold Shift for quarter seconds. **Home / End** select the oldest and newest steps in the last 30 simulation seconds.
3. Read both graphs at the white cursor. The top compares throttle and brake requests. Below it steering and lateral acceleration share a centre line, with full scale at full lock input and ±1.5 g respectively. **↑ ↓** or the page names switch between Live, Motion, Power, Tyres, Forces, Run and Frame at that same step. **Live** is the dashboard layout. **HOLD** means the game is paused. The car and rivals follow the cursor in 3D. **C** cycles chase, side, overhead and front views. **Space** plays at quarter speed. Traffic, effects and gate graphics are hidden during review. **F2** lets you enter a note and press Enter to save it with the selected step.
4. Press **F7** to pause and save the selected step plus the whole available window. Click **Open folder** and share the folder with the developer. **F6** resumes from the latest state. Hiding or leaving telemetry also resumes.

In Drive Lab Free Roam press **F5** for a temporary setup trial. Use arrows to change B, Enter to swap between stock A and experimental B, Backspace to end and restore stock. Every adjustment forks a mint ghost from your current physics state. The ghost takes identical inputs with the other setup. Compare separation and your speed minus ghost speed. Both reset on a new drive. The experiment is isolated from normal play and never edits a career build.

Press **F10** in Drive Lab to preview the Street, Apex, Drift and Steady chase profiles. Use the arrows for height, distance, stiffness, rotation, vertical field of view and speed response. Backspace restores Street. Enter saves the current settings to `camera.json` next to your normal save. This explicit camera save is the one setting that leaves the sandbox. Closing the editor keeps an unsaved preview for the session.

The Forces page shows wheel travel in millimetres. A positive value means compression. Each wheel in the log also records the kerb step in millimetres. The model uses four sprung masses and road samples. It does not simulate tyre deformation or a fully airborne chassis. Rival collisions use the car body circles. Contact model IDs −2 and −3 identify the two rivals.

### Challenge series

From a career drive open **M → Challenge series**. Win the two-gate sprint, finish the three-gate time trial in 1:17 or less and score 300 points in Marina Drift. A slide scores between 10° and 65° with forward speed above 6 m/s. The multiplier grows to 2× over three seconds and resets on loss of angle, low speed, impact or recovery. Each first victory opens a new paint in the garage for every car. Failed solo attempts save your best time or score and pay nothing. These records are separate from the original three races. The race HUD compares gates to the splits from your fastest complete run.

Run `python3 tools/godot_play.py challenge --race 3 --physics --telemetry` for a scripted drift run. Use 1 for the sprint and 2 for the time trial. These use isolated saves and ordinary driving inputs. Check `place`, `points` and `splits` in the result. A completed run can miss its goal.

### Local recordings

Drive Lab automatically records even with F3 hidden. Click **REC** to open the storage folder. In a checkout it is `artifacts/telemetry`, in an exported game it is Godot's `user://telemetry`. Under `sessions/<launch>/run-###` each drive has a separate compressed recording. Changing car, jumping or starting a race starts a new drive. The recorder flushes at events and every simulated second. It finishes the summary on race finish, switching runs or a normal exit. It stops with a warning on a write error, a full 2,048-step queue or roughly 512 MiB of recorded data per launch. It never deletes older sessions. F7 creates separate uncompressed folders outside this budget. Normal career play does not enable recording.

Each folder contains `session.json` with a shared run ID, car, physics model, rate and starting setup, `events.jsonl` with one row per eventful step, `telemetry.jsonl.gz` or `telemetry.jsonl` with the full samples and `summary.json` with distance, peaks, ABS and traction cut durations. F7 adds `snapshot.json`. An absent summary can mean an active or interrupted recording. Check `interrupted` before treating a closed log as complete. A hard exit can leave the last compressed data incomplete.

```sh
python3 tools/godot_play.py crash --physics --telemetry --out artifacts/impact
python3 tools/telemetry.py artifacts/impact
python3 tools/telemetry.py artifacts/impact --events
python3 tools/telemetry.py artifacts/impact --event Impact --around 2
python3 tools/telemetry.py artifacts/impact --frame 119
```

Use a fresh output path. Add `--telemetry` to a script or replay to opt in each time. This costs CPU and disk space. The reader accepts either format. Select one step by `--tick 237`, `--seconds 1.975` (first step ending at or after this time), `--frame 119` (last step in the frame), `--event Marker --occurrence 2` or `--snapshot` (F7). Add `--around 12` for up to 12 compact samples either side, with a maximum of 120 each way. The result includes the full selected sample. Multiple events can share a tick.

**Reading the measurements**

- The 120 Hz simulation counts ticks from 1. `seconds` includes the countdown and `runSeconds` excludes it. A frame can contain multiple or zero ticks. Script frames match `drive.csv` by number. Its displayed pose can be interpolated. Samples use the actual position after each physics tick. Ignore solver fields while `solved` is false. `lab` holds the host frame interval, simulation time, scene settings and last available renderer counters. It is absent from scripted drives. Capture overhead affects timings.
- East and south are metres. Heading starts east and increases towards south. Body axes are forward and right. FL, FR, RL and RR mean front left through rear right from the driver's seat. Wheel speeds and forces use the steered wheel's axes. The tyre solver records road and tread speeds entering the last substep and wheel RPM after integration. Positive longitudinal slip means the tread runs faster than the road in forward travel. Negative slip indicates slower tread.
- The white tick on a tyre bar is 1× the model's combined slip reference. Gold means above that reference. Coral indicates ABS. The percentage is signed longitudinal slip. The bar also includes lateral slip and saturates at 2×. Neither is a measure of remaining grip. Forces use N, torque uses Nm, angles use degrees unless marked Rad, and ABS displays milliseconds left in the pulse.
- Compare `input` with `power` for filtering, shifts, reverse and assist cuts. Under forward power, multiply requested Nm by shift engagement, rev scale, one minus traction cut, governor, slide and recovery scales, torque scale and gear ratio for axle Nm. Clutch coupling governs reflected inertia. `chassis` contains net forces, yaw moment, load transfer and the surface grip factor used by the solver. `surface` describes the final position. `contact` is present for a counted impact and includes the point in metres, unit normal, normal speed in m/s and collision shape indices. Minor contacts during cooldown do not add a hit.

Run `tools/check.sh godot` for a muted verification. Inspect the captures in `artifacts/godot/lab`. The tour exercises the panel, steps through a handbrake event, saves it, marks a hidden session, runs past the history limit and switches car.

## Edit the city

1. From the repository root run `tools/run.sh --edit-city`. Give Godot a few seconds to build the daylight preview. Open the **3D** view, select **Cursor** in the scene tree, then hover over the viewport and press **F** to focus on it. Scroll out to see the surrounding blocks.
2. Use the move tool (**W**) and slide **Cursor** near an intersection or a building. Use the red and blue arrows for east/west and north/south.
3. Select **City**. In the Inspector click **Edit nearest road node** or **Edit nearest building**. Godot selects a marker under **Edits**. Move that marker with the same arrows. The marker moves first, and the street or building moves when you rebuild.
4. Select **City** again, click **Rebuild city preview**, and check the result. Keep road nodes inside the map and at least one metre from their neighbours. To undo a change, delete its marker and rebuild. For additional lighting add an **OmniLight3D** or **SpotLight3D** under **Lights**.
5. Save the scene with **Cmd+S** on Mac. Press **F5** to drive the edited city with the game's night lighting. Export again to include the changes in a packaged app.

Keep `godot/city.tscn` and its script IDs under version control. The large preview in `godot/.godot/city-preview.scn` is rebuilt when you open the scene. Edits use source indices and horizontal positions in metres. Ground height follows the terrain. Moving a junction updates the roads, route distances and tyre surfaces. Moving a building updates its collision box. Race gates, shop locations and existing street furniture stay in place, so check clearance before saving. Keep the **Edits** group at its original position.

### Place gameplay objects

Select **City** in the scene tree. The following Inspector controls make persistent changes when you save. The preview shows geometry in daylight. Press F5 to see the active lighting, traffic and camera.

| Control | What to do |
| --- | --- |
| Show races, gates and shops | Expand **Locations**, select a named start, numbered gate, garage or dealer, and press F over the viewport. Move it onto the road with X/Z. Gates keep their order and the grid faces the first leg. Turn a shop around Y to change the approach. Keep its side bay clear. |
| Edit nearest streetlight | Move the **Cursor** near a lamp, press the button and drag the resulting marker. Rebuild to see the pole. If road edits remove the original lamp, delete its marker and select a new one. |
| Add vehicle spawn | Move **Cursor** to a road, press the button, then rotate the new marker around Y. Red +X points forward. The first spawn replaces the garage as the default starting point. |
| Add roadside camera | Place **Cursor** above the pavement, then add a camera. The nearest marker inside **Camera Range** tracks the car. Set range to zero to disable them. |
| Add traffic path | Select the new Path3D under **Traffic** and drag its curve points along the road. Without authored paths, Boulevard Cars controls traffic around the first circuit. Adding paths replaces that fleet with one driver per path. Open paths shuttle and closed paths loop. Ambient drivers slow down and yield to the player. They have no collision bodies. |
| Lighting and weather | Choose an hour, exposure and clear, hazy or foggy air. These affect the rendered world and leave tyre grip unchanged. |

Keep group transforms unchanged. Edit markers and path points directly. Delete a marker to restore its default, and save again. **Show races, gates and shops** recreates missing markers. Check route and streetlight placement after a road edit. An out-of-bounds marker must be moved back before the scene will load.

## Diagnostics

Build `dotnet build csharp/Racer.sln -c Release`, then pass these options to `dotnet csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll`. These offline tools use the software reference renderer. For the live renderer use the Godot checks below.

| Option | Effect |
| --- | --- |
| `--shots <dir> [--size WxH] [--dpr N]` | render every screen to PNG without opening a window. `--scene menus\|garage\|bench\|dealer\|race\|freeroam` limits it to one group so groups can run side by side, and `--pad` shows controller prompts |
| `--world <dir> [--at downtown;hill;1360,1433,0] [--car ID] [--seed N] [--size WxH] [--frames N]` | pictures of the city from fixed places, or from a position in metres and a heading in degrees. It drives a car from a random source game and prints the seed that repeats it |
| `--parts out.png --cars ford_gt,f150 --mod rims --option 5 --look paint=8,finish=1 --angle .25` | compare an option against a base look on the same vehicles |
| `--car3d out.png --car mc3_vp_350z_04 [--look rims=3,spoiler=2] [--steer 0.42] [--spin 0] [--angle 0.62] [--dist 1.0] [--size 960x540]` | headless 3D road-renderer perspective capture of one car with steered/spun wheels |
| `--playtest <dir> --car ID [--assist full\|light\|off] [--no-media] [--no-video]` | drive one car by script and write its telemetry, picture sheets and videos. [`tools/playtest.py`](#playtesting) runs this for you |
| `--icon out.png` | write the 1024 px app icon |

Set `RACER_DATA` to override the data folder, or `RACER_SAVE_DIR` to isolate saves. The default Mac path remains `~/Library/Application Support/2-5 Racer/street.v1.json`.

## Layout

| Project | Role |
| --- | --- |
| `src/Racer.Core` | Forza 4 360 Hz vehicle physics (`ForzaPhysics.cs`, `Sim.cs`), San Diego road-graph world (`SanDiegoMap.cs`), street career, navigation, catalog, Craft search/spring utilities, and save data. No graphics or audio dependency. |
| `src/Racer.Audio` | procedural synth + DSP (`PinkNoise`, `Saturator`, `LoudnessMeter`) that fills float buffers. See the [audio guide](src/Racer.Audio/README.md) |
| `src/Racer.Game` | Session, menus, car kits, city mesh generation, diagnostics and the software reference renderer |
| `godot/RacerGodot.csproj` | Godot host, 3D graphics, camera, light selection, input and audio delivery |
| `tests/` | xUnit suites for the game, simulation and audio |

Godot drives the existing 120 Hz loop. The simulation advances in fixed steps and keeps its own collision and handling rules. Skia draws menus and instruments on a transparent texture, refreshed when dirty. A film shader runs before that texture so the HUD keeps its colors.

The interface has one set of colors, sizes and spacing in `Ui/Theme.cs`, one set of drawn icons and keycaps in `Ui/Glyph.cs`, and one set of controls in `Ui/Pane.cs`. A key, a controller button and the prompt that names them come from the same `Cue`, so a prompt on screen always does what it says. Add a control by adding its cue to the screen that draws it. The research behind the design is in [`research/ui-overhaul`](../research/ui-overhaul/00-summary-and-decision.md).

## The city

`CityPlan` turns the road graph into streets, kerbs and markings. `CityMesh` and `CityLights` supply the chunks and lights for `godot/City.cs`. Godot draws these with Forward+, including shadows, fog and reflections. `CarSkin` bakes the chosen paint and parts. The vertex shader uses the five transforms from `CarPose` to move the body and each wheel. The ground is `CityPlan.RoadZ` in metres, with east along +X, up along +Y and south along +Z. Diagnostic software captures use `SanDiegoMap.RoadSurfaceZ` for their elevated intersections.

`tools/world_textures.py` rebuilds `data/world/materials` from [Poly Haven](https://polyhaven.com) and records the source of each one.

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
tools/check.sh           # everything, including Godot
tools/check.sh lint      # formatting, line limit, data files, Python, scripts and workflow: seconds, no build
tools/check.sh test      # build and run every test (`parts`, `looks` and `rest` each run a third)
tools/check.sh godot     # driving, audio submission, race results, save reload and a real Godot frame
tools/check.sh screens   # build and draw all 45 screens at four window shapes into artifacts/screens
```

The checks run muted and without a visible window. For Godot on Linux install `xvfb xauth mesa-vulkan-drivers`. On macOS captures use the pinned editor’s embedded mode. A standard headless run uses a dummy renderer, so the picture check is separate. For the menu tour run the following from the repository root after `tools/check.sh godot`.

```sh
export DOTNET_ROOT="$(dirname "$(command -v dotnet)")"
python3 tools/godot_capture.py "$(tools/godot.sh)" -- --tour "$PWD/artifacts/godot/menus"
```

Logs go to `artifacts/checks`. You need the .NET 10 SDK and [uv](https://docs.astral.sh/uv), which fetches the versions in `tools/requirements.txt`. On Linux, Skia also needs `sudo apt-get install -y libfontconfig1 fonts-dejavu-core`.

Run one test with `dotnet test csharp/tests/Racer.Game.Tests --filter "FullyQualifiedName~Settings"`. Fix formatting with `dotnet format whitespace csharp --folder`. To run the quick checks before every commit, turn on the hook once with `git config core.hooksPath .githooks`.

`screens` fails if a frame is blank, a control falls outside the window, or two controls overlap. It does not compare pictures, so look at them after a visual change.

CI runs the same script on every pull request and keeps the pictures for two weeks. Require the `ci` check to cover all of it. The [checks research](../research/ci-checks/00-summary-and-decision.md) explains what was chosen and what was left out.

## Package

```sh
tools/package_macos.sh            # version from csharp/Directory.Build.props
```

The first export downloads the verified .NET templates (about 1.2 GB). Godot packages the arm64 executable, .NET runtime, icon, licenses and loose car and city files before ad-hoc signing. The script creates `dist/2-5 Racer.app`, a zip and its SHA-256 checksum. The build runs on Linux or macOS.

```sh
tools/try_macos.sh dist/2-5-Racer-1.0.0-macos-arm64.zip
```

This checks the signature of a packaged zip and runs the game from it, with no window and no sound. It needs a Mac, where `package_macos.sh` runs it for you.

CI packages the game on every pull request and every push to `main`. Pushing a tag such as `v1.0.0` attaches the zip to a GitHub release. After that, or when you start the workflow by hand, CI also runs `try_macos.sh` on a Mac. That job can wait a long time for a runner and nothing depends on it, so if it does not finish, run the script on your own Mac.

The app is ad-hoc signed, not notarised. See the README for how to open it.

## Automated Godot drives

From the repository root, use a fresh output directory for each drive. All runs use scratch saves, muted audio and a private rendering context. Omit `--out` for a new directory in `artifacts/drives`.

```sh
python3 tools/godot_play.py race --race 1 --physics --out artifacts/lap
python3 tools/godot_play.py --replay artifacts/lap --out artifacts/replay
python3 tools/godot_play.py --compare artifacts/lap artifacts/replay
python3 tools/godot_play.py drive --car ford_gt --at 1236 1587 90 --hour 12 --weather clear
python3 tools/godot_play.py route --point 1236 1587 --point 1236 1660 --physics
python3 tools/godot_play.py drift --views chase front side top --video --size 800x520
python3 tools/godot_play.py crash --weather fog
```

Positions are east and south in metres, heading in degrees clockwise from east. Use a catalog ID for `--car`. The default Cobra aims at a nearby building in crash mode. Supply `--at` to reproduce a particular straight impact. Drift applies steering and handbrake at fixed times. Route follows the given polyline in order or the selected race line. Race drives the actual event with two rivals. Neither uses teleports. The run fails if the driver cannot meet the objective within `--frames` (60 per simulated second). Use reachable waypoints. Steering performance varies by car and layout.

A run keeps its inputs in `script.json`, per-frame telemetry in `drive.csv` and results in `result.json`. Rendered runs save a PNG at the end of each camera interval. Views divide the frame budget equally. The last view in use is captured on early completion. Optional video uses ffmpeg and records every other frame. Use short clips for video because intermediate PNGs need disk space.

Compare identical scripts on the same machine. Frame rate measures wall time between presented steps including capture work, after up to ten warmup frames. In physics mode it measures processing throughput only. Simulation time covers GameApp.StepGame including its effects. Memory is resident process memory sampled every 30 frames. Compare single-view runs without video for timing. Inspect the images separately for lighting and camera regressions.

## Working on separate scenes

Open `godot/drive.tscn` for the whole game. Its controller owns the session, input and audio. Make changes in the smallest relevant scene, then run the main project with F5. Each independent scene has a specific job.

| Scene | Responsibility |
| --- | --- |
| `world.tscn` | Owns the city, runtime blocks and nearby lighting. Geometry is generated from a shared city plan. |
| `city.tscn` | Stores hand edits to roads, buildings, lighting, locations, traffic and cameras. Open this scene directly to edit the map. |
| `environment.tscn` | Sun, sky, fog and post-processing settings from Atmosphere. |
| `vehicles.tscn` | Fleet draws the player, rivals and traffic into separate groups. |
| `gameplay.tscn` | RaceView controls the camera, gate markers and particles. C# owns the actual race rules. |
| `interface.tscn` | Film pass followed by the Skia texture for menus, garage, dealership, workbench and instruments. |

Keep node names used by GetNode stable. Coordinate overlapping edits to the same scene. Never commit the editor cache. The same drive scene runs the automated race, menu tour and packaged game.

### Steering benchmark

Build with `dotnet build csharp/src/Racer.Game -c Release`, then run `dotnet csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll --handling > before.jsonl`. Repeat after a change and match by car ID, assistance, nominal mph and steer. Optional `--cars id,id` overrides the Golf, Cobra, Impreza and Soarer. Each JSON line measures a fresh 120 Hz flat-road trial. The full left and right inputs mimic keys and the half input represents a stick. Speeds above 85% of the car's maximum are capped. Check the actual entry and exit speeds.

After 3.5 seconds of turning the driver centres the steering. Swingback is peak opposite rotation as a percentage of the average absolute rotation in the last second of the bend. Settle time measures how long rotation stays above 10% of that reference. Inspect trials with more than 25% swingback, 35% overshoot or 0.8 seconds to settle. These flags identify cases to drive and inspect. Keep the wider playtest suite for stopping, slalom, grip, sound and city routes.
