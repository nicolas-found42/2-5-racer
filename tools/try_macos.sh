#!/usr/bin/env bash
# Verify the signed release after unpacking, without a developer SDK, repository data, window or audio device.
set -euo pipefail
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
ditto -x -k "${1:?expected a macOS zip}" "$work"
app="$work/2-5 Racer.app"
codesign --verify --deep --strict --verbose=1 "$app"
cd "$work"
unset RACER_DATA DOTNET_ROOT
export SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy RACER_MUTE=1 RACER_SAVE_DIR="$work/save"
out="$("$app/Contents/MacOS/2-5 Racer" --headless --audio-driver Dummy --quit-after 600 -- --smoke)"
echo "$out"
[[ "$out" == *"display=headless audio=Dummy muted=True"* && "$out" == *"Drive OK: 180 frames"* ]]
