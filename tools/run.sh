#!/usr/bin/env bash
# Build and launch from the checkout. --mute selects Dummy before the engine opens a device.
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/Library/Application Support/dotnetup/dotnet:$PATH"
export DOTNET_ROOT="${DOTNET_ROOT:-$(dirname "$(python3 -c 'import os,shutil; print(os.path.realpath(shutil.which("dotnet")))')")}"
engine="$(tools/godot.sh)"
dotnet build csharp/godot/RacerGodot.csproj -v q
flags=(--path csharp/godot)
if [[ "${RACER_MUTE:-}" = 1 || " $* " = *" --mute "* ]]; then flags+=(--audio-driver Dummy); fi
if [[ "${SDL_VIDEO_DRIVER:-}" = dummy ]]; then flags+=(--headless); fi
if [[ "${1:-}" = --edit-city ]]; then
  if [[ "${SDL_VIDEO_DRIVER:-}" = dummy ]]; then flags+=(--quit-after 70); fi
  exec "$engine" "${flags[@]}" --editor res://city.tscn
fi
exec "$engine" "${flags[@]}" -- "$@"
