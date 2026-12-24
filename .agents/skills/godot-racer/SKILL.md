---
name: godot-racer
description: Develop and verify 2-5 Racer in this repository. Use for Godot scenes, city edits, car behavior, race automation, screenshots, Drive Lab, performance and Mac packaging.
---

# Godot Racer

Work from the repository root. Read [the project guide](../../../AGENTS.md) and [coding standards](../../../CODING_STANDARDS.md). Use the [development guide](../../../csharp/README.md) for controls, scene ownership, commands and data paths.

## Run safely

Use these settings for all probes, including ad hoc tests. Keep captures and saves outside the source tree.

```sh
export RACER_MUTE=1 SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy
export DOTNET_ROOT="$(dirname "$(python3 -c 'import os,shutil; print(os.path.realpath(shutil.which("dotnet")))')")"
mkdir -p artifacts
work="$(mktemp -d "$PWD/artifacts/racer.XXXXXXXX")"
export RACER_SAVE_DIR="$work/save"
```

Use `tools/godot.sh` for the pinned .NET editor. Build the Godot project separately with `dotnet build csharp/godot`. Building `csharp/Racer.sln` alone skips the live host. The ordinary headless driver draws no pixels. Use `tools/godot_capture.py` for real Metal or Linux Vulkan captures. The wrapper isolates the save and forces Dummy audio. Confirm the display and audio lines in the log.

## Choose the relevant proof

- **Graphics or UI** — Run `tools/check.sh godot`. Inspect the race PNG and each affected panel in `artifacts/godot/lab`. For menus run `python3 tools/godot_capture.py "$(tools/godot.sh)" -- --tour "$work/menus"`. For a matched race baseline run `python3 tools/godot_capture.py "$(tools/godot.sh)" -- --race --capture "$work/grid.png"`. Add `--dev` after the separator for the developer panel. Put `--resolution 800x520` before the separator to check minimum size. Inspect pixels, HUD clipping, camera and motion. The offline Racer.dll renderer is useful for diagnostics but cannot establish Godot visual parity.
- **Race or handling** — Run the saved-script workflow below. A successful race must bank a result through driving. The separate smoke check jumps through gates to test payouts. For handling, clipping, wheels or audio also follow AGENTS.md and the playtest guide, comparing the same cars and assist before and after. Inspect the sheets, record a verdict for each car and finish with `done` before replacing the media.
- **City** — Open `city.tscn` directly with `tools/run.sh --edit-city` under the dummy settings for a bounded editor check. Look for the preview success line. Run the Godot checks to verify edits survive save, load and regeneration. For a route change also drive the affected race. Inspect any nearby shops, gate approaches and lamps.
- **Mac export** — `tools/package_macos.sh` creates the zip and checksum and, on a Mac, unpacks and verifies it. Distinguish a local signature and silent drive from fresh-download or real hardware acceptance.

## Reproduce and compare

```sh
python3 tools/godot_play.py race --physics --race 1 --out "$work/before"
# Repeat after the change, using the same input file.
python3 tools/godot_play.py --replay "$work/before" --out "$work/after"
python3 tools/godot_play.py --compare "$work/before" "$work/after"
```

For visual investigations replace the first run with a rendered scenario such as `python3 tools/godot_play.py drift --car cobra --views chase side top --out "$work/before"`. Keep script, revision, viewport, engine and hardware with the evidence. Compare drive.csv, PNGs and result.json. A failed run can leave useful telemetry. A replay repeats the inputs and driver policy, so a changed map or simulation can change the trajectory.

For individual incidents add `--telemetry` to the scripted drive or replay. Use `python3 tools/telemetry.py "$work/after" --events` then `--event Impact --around 6`, `--tick N`, `--seconds T` or `--frame N` (last tick). The same reader accepts an F7 export with `--snapshot` and automatic Drive Lab recordings under `artifacts/telemetry/sessions/<launch>/run-###` with `--event Marker` for F8. Preserve the run ID, tick, frame and original folder. Check for incomplete logs. Read the [recording guide](../../../csharp/README.md#local-recordings) for units, solver timing and limits. Compare driver input, applied controls, wheel loads, signed slip, torque and contact before inferring a cause.

For timing, run matched workloads in isolation. Separate physics throughput, wall frame time, simulation time and sampled resident memory. Use a single view and omit video for timing. Readback and encoding affect the cost. A silent diagnostic never establishes listening quality or controller feel.

## Change the owning layer

- `csharp/godot/drive.tscn` composes world, vehicles, gameplay and interface. Follow the scene table in the development guide. Coordinate shared scene edits, preserve script IDs, and keep generated previews in the ignored .godot directory.
- The Godot map plane uses east X and south Z in metres. Core coordinates use east X and south Y in units of 7.5 per metre. Use City.Ground and CityPlan.RoadZ for the rendered road. Apply layout changes before boot so the route cache, tyre surfaces, shop markers and collision positions agree.
- Keep collision dimensions and wheel loads sourced from Sim. Preserve the 120 Hz loop, fixed vehicle substeps and stock Free Roam save isolation. Keep edits to live Skia menus in Racer.Game/Ui.
- Run focused checks while iterating and `tools/check.sh` for broad verification. Logs in artifacts/checks are replaced by the pre-commit hook. Preserve any needed logs before committing.
