#!/usr/bin/env bash
# Export a self-contained Apple Silicon game on Linux or macOS and verify the archive on a Mac.
set -euo pipefail
cd "$(dirname "$0")/.."
export PATH="$HOME/Library/Application Support/dotnetup/dotnet:$PATH"
export RACER_MUTE=1 SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy
version="${1:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' csharp/Directory.Build.props)}"
tools/export_godot.sh "$version"
archive="2-5-Racer-$version-macos-arm64.zip"
(
  cd dist
  rm -f "$archive"
  zip -qry -n .bin "$archive" "2-5 Racer.app"
  shasum -a 256 "$archive" >"$archive.sha256"
  cat "$archive.sha256"
)
if [ "$(uname -s)" = Darwin ]; then tools/try_macos.sh "dist/$archive"; fi
