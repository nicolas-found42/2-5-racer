#!/usr/bin/env bash
# Use the released engine for a deterministic drive, a career round trip and a real GPU frame.
set -euo pipefail
cd "$(dirname "$0")/.."
export RACER_MUTE=1 SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy
export DOTNET_ROOT="${DOTNET_ROOT:-$(dirname "$(command -v dotnet)")}"
engine="$(tools/godot.sh)"
dotnet build csharp/godot/RacerGodot.csproj -v q
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
export RACER_SAVE_DIR="$work/save"
smoke() {
  "$engine" --headless --audio-driver Dummy --path csharp/godot --quit-after 1000 -- --smoke "$@" 2>&1 | tee "$work/log"
  grep -q 'Drive OK:' "$work/log"
  if grep -Eq 'ERROR:|Exception:' "$work/log"; then exit 1; fi
}
RACER_SAVE_DIR="$work/layout" "$engine" --headless --audio-driver Dummy --path csharp/godot \
  --quit-after 600 -- --check-layout 2>&1 | tee "$work/layout.log"
grep -q 'City edits survived' "$work/layout.log"
if grep -Eq 'ERROR:|Exception:' "$work/layout.log"; then exit 1; fi
# Unlike the gate banking smoke below, this car must actually drive the entire course.
python3 tools/godot_play.py race --physics --out "$work/lap"
python3 tools/godot_play.py --replay "$work/lap" --telemetry --out "$work/replay"
cmp "$work/lap/drive.csv" "$work/replay/drive.csv"
smoke --race
grep -q 'Results OK:' "$work/log"
save="$RACER_SAVE_DIR/street.v1.json"
cp "$save" "$work/after-race"
smoke --verify-save
cmp "$save" "$work/after-race"
test ! -f "$save.bak"
out="$PWD/artifacts/godot"
mkdir -p "$out"
rm -f "$out/race.png"
python3 tools/godot_capture.py "$engine" --resolution 800x520 -- --race --capture "$out/race.png" 2>&1 | tee "$work/render"
test -s "$out/race.png"
if grep -Eq 'ERROR:|Exception:' "$work/render"; then exit 1; fi
RACER_CAPTURE_TIMEOUT=300 python3 tools/godot_capture.py "$engine" --resolution 800x520 -- \
  --dev-tour "$out/lab" 2>&1 | tee "$work/lab.log"
grep -q 'Lab OK: hidden' "$work/lab.log"
if grep -Eq 'ERROR:|Exception:' "$work/lab.log"; then exit 1; fi
python3 tools/godot_play.py crash --physics --telemetry --out "$work/crash"
python3 tools/godot_play.py drift --physics --telemetry --out "$work/drift"
python3 tests/check_telemetry.py "$out/lab" "$work/crash" "$work/drift" "$work/replay"
