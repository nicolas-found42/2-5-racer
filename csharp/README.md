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
| `--render-dpr N` | force the world render density (the adaptive default drops to 1 when frames run slow on a Retina display) |
| `--frames N --capture file.png` | run N frames, save the last one and exit |
| `--shots <dir> [--size WxH] [--dpr N]` | render every screen to PNG without opening a window |
| `--parts out.png --cars ford_gt,f150 --mod rims --option 5 --look paint=8,finish=1 --angle .25` | compare an option against a base look on the same vehicles |
| `--icon out.png` | write the 1024 px app icon |

Environment: `RACER_DATA` (car data folder), `RACER_SAVE_DIR` (save folder; default `~/Library/Application Support/2-5 Racer`), `RACER_MUTE`.

## Layout

| Project | Role |
| --- | --- |
| `src/Racer.Core` | simulation, street career, navigation, world builder, catalog and save data. No graphics or audio dependency. |
| `src/Racer.Audio` | procedural synth that fills float buffers. See the [audio guide](src/Racer.Audio/README.md) |
| `src/Racer.Game` | SDL3 window, input, SkiaSharp renderer (`Render/`), the menus and HUD drawn in immediate mode (`Ui/`), and the platform layer (`Platform/`) |
| `tests/` | xUnit projects for each of the above |

Rendering has two layers. The world is drawn by `Renderer` into a low-resolution canvas at the render density and scaled with nearest-neighbour sampling. Menus and HUD are drawn in points into a transparent native-resolution bitmap, and the darkening veil is a 1x256 strip that SDL stretches. Static screens redraw only after input or a state change.

## Game data

- `src/Racer.Core/Assets/catalog.json` holds vehicle stats, dimensions, and mesh versions. `data/cars/` holds the matching CAR3 meshes.
- `src/Racer.Core/Assets/fit.json` records where cosmetic parts bolt onto each car: nose and tail contours, hood and deck heights, wheel contact patches, the sill width/bottom line along the body side, a top-surface height grid, tailgate-top and bed-rail heights, the roof trailing edge and a body-style class (`trunk`, `hatch`, `pickup`, or `bike` for excluded non-cars). `Render/CarKit*.cs` builds five aftermarket styles for each of the five slots from those profiles and appends them to a copy of the car mesh, so no part is modelled per car.
- `src/Racer.Core/Assets/scenery.bin` contains the voxel models used by the city builder.
- `tests/Racer.Tests/Golden/` holds fixed reference traces for city placement, free roam, and the three races.

Run `python3 tools/car_surface.py` to rebuild the meshes and catalog from the sibling `frankenrace` and `carmodels` checkouts with the source assets available. The importer uses NumPy, Numba, and Pillow. Run `python3 tools/car_fit.py` after changing any file in `data/cars/` to refresh `fit.json` (NumPy only, about three seconds), and `python3 tools/car_fit.py --check` to validate it. Run `racer --parts sheet.png --cars id1,id2 [--slot N] [--style S] [--angle A] [--cell PX]` for a headless contact sheet of the generated parts when changing a part shape (omit `--style` to see stock and all five styles side by side). Run `python3 tools/sanitize_car_names.py --check` to validate the catalog's display names and categories.

## Workshop data

`Mods` migrates the original five body slots to category IDs and tracks cosmetic ownership per car. `Workshop` keeps the active assemblies, tune values in thousandths, the shared bin, decal count and labour in the same career file. Snapshots and confirmation deadlines live only in memory. `Workshop.Check` validates mount dependencies, wheel dimensions and brake clearance during preview, confirmation and reload. The save includes a workshop checksum and keeps one previous career in `.bak`. An invalid file triggers recovery and a save warning. Back up the career before running an earlier binary, which can discard the new fields on write.

The projector resolves panel picks on visible paint samples. Panel-local marks move with their component. Mesh files remain unchanged. In the native renderer the workbench approximates doors and glass with surface masks, wheel removal with triangle envelopes and internal parts with a schematic cabin. Dynamics use the existing arcade handling model. Workshop time is recorded in seconds without a real-time wait.

## Test

```sh
SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy dotnet test csharp/Racer.sln
```

The tests run without a window or sound. The same suite runs in CI on Ubuntu; install `libfontconfig1` and `fonts-dejavu-core` there for system-font fallback (`sudo apt-get install -y libfontconfig1 fonts-dejavu-core`).

Run `python3 -m unittest discover -s tests` for the catalog tools and `python3 tests/line_limit_check.py` for the 1,000-line limit on tracked text files.

## Package

```sh
tools/package_macos.sh            # version from csharp/Directory.Build.props
```

This publishes a self-contained `osx-arm64` build, builds the icon, assembles `dist/2-5 Racer.app` with the car data in `Contents/Resources/data`, ad-hoc signs it, runs a headless smoke test and writes `dist/2-5-Racer-<version>-macos-arm64.zip` with its SHA-256. Pushing a tag such as `v1.0.0` makes CI build the same zip and attach it to a GitHub release.

The app is ad-hoc signed, not notarised. See the README for how to open it.
