#!/usr/bin/env bash
# Unpacks a packaged zip on a Mac, checks its signature and runs the game for three seconds with no window and no sound.
#   tools/try_macos.sh dist/2-5-Racer-1.0.0-macos-arm64.zip
set -euo pipefail

[ $# = 1 ] || { sed -n '2,3p' "$0"; exit 2; }
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
ditto -x -k "$1" "$work"
app="$work/2-5 Racer.app"

echo "== signature"
codesign --verify --deep --strict --verbose=1 "$app"

echo "== run (no window, no sound)"
out="$(SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy RACER_SAVE_DIR="$work/save" \
  "$app/Contents/MacOS/Racer" --mute --frames 180 --capture "$work/smoke.png")"
echo "$out"
[[ "$out" == *"180 frames"* ]] || { echo "The game did not run"; exit 1; }
[ -s "$work/smoke.png" ] || { echo "The game drew nothing"; exit 1; }
echo "The packaged app works"
