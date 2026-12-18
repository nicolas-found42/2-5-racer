#!/usr/bin/env bash
# Builds "2-5 Racer.app" for Apple silicon, signs it ad hoc, checks it, and zips it for a GitHub release.
#   tools/package_macos.sh [version]        (default: the version in csharp/Directory.Build.props)
# Output: dist/2-5 Racer.app and dist/2-5-Racer-<version>-macos-arm64.zip (+ .sha256)
# Everything runs headless and silent: the smoke test uses SDL's dummy video and audio drivers.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
export PATH="$HOME/Library/Application Support/dotnetup/dotnet:$PATH"
version="${1:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' csharp/Directory.Build.props)}"
app="dist/2-5 Racer.app"
zip="dist/2-5-Racer-$version-macos-arm64.zip"

[ "$(uname -s)" = Darwin ] || { echo "macOS only (needs codesign, iconutil, ditto)"; exit 1; }
rm -rf dist && mkdir -p dist

echo "== publish (osx-arm64, self-contained)"
dotnet publish csharp/src/Racer.Game -c Release -r osx-arm64 --self-contained true \
  -p:DebugType=none -p:Version="$version" -o dist/publish >/dev/null

echo "== icon"
dist/publish/Racer --icon dist/icon.png >/dev/null
iconset="dist/Racer.iconset"; mkdir -p "$iconset"
for size in 16 32 128 256 512; do
  sips -z $size $size dist/icon.png --out "$iconset/icon_${size}x${size}.png" >/dev/null
  sips -z $((size * 2)) $((size * 2)) dist/icon.png --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$iconset" -o dist/Racer.icns

echo "== bundle"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
cp -R dist/publish/. "$app/Contents/MacOS/"
cp dist/Racer.icns "$app/Contents/Resources/Racer.icns"
mkdir -p "$app/Contents/Resources/data"
cp -R data/cars "$app/Contents/Resources/data/cars"
cat > "$app/Contents/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleName</key><string>2-5 Racer</string>
  <key>CFBundleDisplayName</key><string>2-5 Racer</string>
  <key>CFBundleIdentifier</key><string>io.github.nicolas-found42.racer25</string>
  <key>CFBundleExecutable</key><string>Racer</string>
  <key>CFBundleIconFile</key><string>Racer</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>LSMinimumSystemVersion</key><string>13.0</string>
  <key>LSApplicationCategoryType</key><string>public.app-category.racing-games</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>NSPrincipalClass</key><string>NSApplication</string>
</dict></plist>
PLIST

echo "== sign (ad hoc) and verify"
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict --verbose=2 "$app"
file "$app/Contents/MacOS/Racer" | grep -q arm64 || { echo "executable is not arm64"; exit 1; }
for lib in "$app"/Contents/MacOS/*.dylib; do
  lipo -archs "$lib" | grep -q arm64 || { echo "$lib has no arm64 slice"; exit 1; }
done

echo "== smoke test (no window, no sound)"
out="$(SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy RACER_SAVE_DIR="$root/dist/smoke-save" \
  "$app/Contents/MacOS/Racer" --mute --frames 180 --capture dist/smoke.png)"
echo "$out"
echo "$out" | grep -q "180 frames" || { echo "smoke test failed"; exit 1; }
rm -rf dist/smoke-save

echo "== zip"
ditto -c -k --sequesterRsrc --keepParent "$app" "$zip"
( cd dist && shasum -a 256 "$(basename "$zip")" > "$(basename "$zip").sha256" )
ls -lh "$zip"; cat "$zip.sha256"
