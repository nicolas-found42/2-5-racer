#!/usr/bin/env bash
# Stage a clean project and add the loose game data to the template before Godot signs the bundle.
set -euo pipefail
cd "$(dirname "$0")/.."
export RACER_MUTE=1 SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy
export DOTNET_ROOT="${DOTNET_ROOT:-$(dirname "$(command -v dotnet)")}"
version="${1:-1.0.0}"
[[ "$version" =~ ^[0-9]+(\.[0-9]+){1,3}$ ]] || { echo "Expected a numeric app version"; exit 1; }
engine="$(tools/godot.sh template)"
work="$(mktemp -d "$PWD/artifacts/export.XXXXXXXX")"
trap 'rm -rf "$work"' EXIT
project="$work/csharp/godot"
mkdir -p "$project" dist
cp csharp/Directory.Build.props "$work/csharp/"
# Keep the export independent of editor caches and working copies of generated previews.
tar -C csharp --exclude=bin --exclude=obj --exclude=.godot -cf - godot src | tar -C "$work/csharp" -xf -
resources="$work/macos_template.app/Contents/Resources"
mkdir -p "$resources/licenses"
cp -R data "$resources/"
cp ATTRIBUTION.md csharp/src/Racer.Game/Assets/fonts/LiberationMono-OFL.txt \
  csharp/src/Racer.Game/Assets/textures/LICENSE_BLUE_NOISE.txt "$resources/licenses/"
cp artifacts/tools/godot-4.8/macos.zip "$work/template.zip"
( cd "$work" && zip -qr0 template.zip macos_template.app )
dotnet run --project csharp/src/Racer.Game -c Release -- --icon "$project/icon.png"
cat >> "$project/export_presets.cfg" <<PRESET
custom_template/release="$work/template.zip"
custom_template/debug="$work/template.zip"
application/icon="res://icon.png"
application/version="$version"
application/short_version="$version"
PRESET
dotnet build "$project/RacerGodot.csproj" -v q
"$engine" --headless --audio-driver Dummy --path "$project" --import
"$engine" --headless --audio-driver Dummy --path "$project" --export-release macOS "$work/2-5 Racer.app"
test -s "$work/2-5 Racer.app/Contents/Resources/data/cars/cobra.bin"
test -s "$work/2-5 Racer.app/Contents/Resources/data_RacerGodot_macos_arm64/RacerGodot.dll"
rm -rf "dist/2-5 Racer.app"
mv "$work/2-5 Racer.app" dist/
