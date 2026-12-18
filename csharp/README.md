# 2-5 Racer, native macOS port

A C# desktop recreation of the browser game, packaged as an Apple Silicon `.app`. The browser game in the repository root stays the reference; this port reproduces its simulation, world, rendering, menus and sound.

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
| `--icon out.png` | write the 1024 px app icon |

Environment: `RACER_DATA` (car data folder), `RACER_SAVE_DIR` (save folder; default `~/Library/Application Support/2-5 Racer`), `RACER_MUTE`.

## Layout

| Project | Role |
| --- | --- |
| `src/Racer.Core` | simulation, street career, navigation, world builder, catalog and save data. No graphics or audio dependency. Ports `js/sim.js`, `street.js`, `career.js`, `world.js`, `navigation.js`, `car_catalog.js` |
| `src/Racer.Audio` | procedural synth that fills float buffers. Ports `js/audio.js`; see its [README](src/Racer.Audio/README.md) for sound differences |
| `src/Racer.Game` | SDL3 window, input, SkiaSharp renderer (`Render/`), the menus and HUD drawn in immediate mode (`Ui/`), and the platform layer (`Platform/`) |
| `tests/` | xUnit projects for each of the above |

Rendering has two layers. The world is drawn by `Renderer` into a low-resolution canvas at the render density and scaled with nearest-neighbour sampling. Menus and HUD are drawn in points into a transparent native-resolution bitmap, and the darkening veil is a 1x256 strip that SDL stretches. Static screens redraw only after input or a state change.

## Parity with the browser game

- `tools/export_csharp_data.mjs` runs the JavaScript in Node and writes the car catalog (1,262 cars), the scenery models and 1,402 placed objects, plus golden simulation and world traces into `csharp/`. Run `node tools/export_csharp_data.mjs` again after changing game data.
- The tests compare the C# simulation with those traces (free roam and the three races, within 1e-6), the world placement exactly, and the seeded random generator and hash functions value for value.
- The menu and HUD screens were compared against headless Chrome captures of the web game.

## Deliberate differences

- Desktop only: no touch controls. The vibration setting drives controller rumble.
- Copy that said "browser" says "this Mac".
- The world adapts its render density to the frame rate.
- Car sprites use the CPU projection path. The browser's WebGL path has no pixel-exact equivalent.
- World signs use Menlo Bold where the browser used its fallback font.
- Dealer search accepts typing and backspace but has no caret movement.
- Sound is a per-sample DSP port of the WebAudio graph and is not sample-identical.
- Saves are a JSON file in Application Support rather than local storage, with the same shape as the `2-5-racer.street.v1` document.

## Test

```sh
SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy dotnet test csharp/Racer.sln
```

No window opens and no sound plays. The same command runs in CI (`.github/workflows/csharp.yml`).

## Package

```sh
tools/package_macos.sh            # version from csharp/Directory.Build.props
```

This publishes a self-contained `osx-arm64` build, builds the icon, assembles `dist/2-5 Racer.app` with the car data in `Contents/Resources/data`, ad-hoc signs it, runs a headless smoke test and writes `dist/2-5-Racer-<version>-macos-arm64.zip` with its SHA-256. Pushing a tag such as `v1.0.0` makes CI build the same zip and attach it to a GitHub release.

The app is ad-hoc signed, not notarised. See the README for how to open it.
