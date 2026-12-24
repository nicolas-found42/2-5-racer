#!/usr/bin/env bash
# Fetch a checksum-pinned .NET editor for this checkout. Print only the executable path to stdout.
set -euo pipefail
cd "$(dirname "$0")/.."
cache="$PWD/artifacts/tools/godot-4.8"
mkdir -p "$cache"
fetch() {
  local file="$cache/$1"
  if [ ! -f "$file" ]; then
    curl -fsSL --retry 3 -o "$file.part" "https://github.com/godotengine/godot-builds/releases/download/4.8-stable/$1"
    mv "$file.part" "$file"
  fi
  echo "$2  $file" | shasum -a 512 -c - >&2
}
case "$(uname -sm)" in
  'Darwin arm64') os=macos.arm64
    engine="$cache/Godot_mono.app/Contents/MacOS/Godot" ;;
  'Linux x86_64') os=linux_x86_64
    engine="$cache/Godot_v4.8-stable_mono_$os/Godot_v4.8-stable_mono_linux.x86_64" ;;
  'Linux aarch64') os=linux_arm64
    engine="$cache/Godot_v4.8-stable_mono_$os/Godot_v4.8-stable_mono_linux.arm64" ;;
  *) echo "Unsupported editor host: $(uname -sm)" >&2; exit 1 ;;
esac
if [ ! -x "$engine" ]; then
  case "$os" in
    macos.arm64) hash=bc0f45b37ae5ba971d2d679f6094801ed7dce044e8fe83d09079fc2d4ab5b0263a22b642e5a55c57ba5922b18028d0e52f60c13b9355bbcd8de11cf65961ef11 ;;
    linux_arm64) hash=2f1af318aaaceefc5e2e374bb506c2edc73488b89632a5f05875d1b5c071536be4ad5c5ed8881b4b557f972587ac27a606bef48167b074fb19be6690be93fd6d ;;
    linux_x86_64) hash=1f1c74707951bb597000bdeaabf5b2ce3df30db558abb5c6a8acd626893bd2cce17b53bca544e1f5ef7431e24670195220e77c236cf4c6eb84e07b0dd337ca6c ;;
  esac
  archive="Godot_v4.8-stable_mono_$os.zip"
  fetch "$archive" "$hash"
  unzip -oq "$cache/$archive" -d "$cache"
fi
if [ "${1:-}" = template ] && [ ! -s "$cache/macos.zip" ]; then
  file=Godot_v4.8-stable_mono_export_templates.tpz
  fetch "$file" 50110c0834c8a5bd183aba85842d6836798084f22f25874d8289f2a4605e2192b732aba35d9298deb46314765f36f8461526fa655f0660fc58495535b130992c
  unzip -p "$cache/$file" templates/macos.zip > "$cache/macos.zip.part"
  mv "$cache/macos.zip.part" "$cache/macos.zip"
fi
echo "$engine"
