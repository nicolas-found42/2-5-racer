#!/usr/bin/env bash
# Builds "2-5 Racer.app" for Apple silicon, signs it ad hoc, and zips it for a GitHub release. Works the same on Linux and macOS.
#   tools/package_macos.sh [version]        (default: the version in csharp/Directory.Build.props)
# Output: dist/2-5 Racer.app and dist/2-5-Racer-<version>-macos-arm64.zip (+ .sha256)
# On a Mac it then runs tools/try_macos.sh on the zip. Nothing opens a window or plays sound.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"
export PATH="$HOME/Library/Application Support/dotnetup/dotnet:$PATH" DOTNET_NOLOGO=1
version="${1:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' csharp/Directory.Build.props)}"
app="dist/2-5 Racer.app"
zip="2-5-Racer-$version-macos-arm64.zip"
rm -rf dist && mkdir -p dist

# rcodesign signs Mac apps on any system.
signer=0.29.0
case "$(uname -sm)" in
  "Linux x86_64") host=x86_64-unknown-linux-musl sum=dbe85cedd8ee4217b64e9a0e4c2aef92ab8bcaaa41f20bde99781ff02e600002 ;;
  "Linux aarch64") host=aarch64-unknown-linux-musl sum=4af92c87ddf52f5f2d1258a3b4e56c7dcb8f1b2468df744976c5f139e031961f ;;
  "Darwin arm64") host=aarch64-apple-darwin sum=d1a532150adaf90048260d76359261aa716abafc45c53c5dc18845029184334a ;;
  *) echo "No signing tool is set up for $(uname -sm)"; exit 1 ;;
esac
tool="artifacts/tools/apple-codesign-$signer-$host"
if [ ! -x "$tool/rcodesign" ]; then
  echo "== fetch rcodesign $signer"
  mkdir -p artifacts/tools
  curl -fsSL --retry 3 -o "$tool.tar.gz" "https://github.com/indygreg/apple-platform-rs/releases/download/apple-codesign%2F$signer/${tool##*/}.tar.gz"
  echo "$sum  $tool.tar.gz" | shasum -a 256 -c - >/dev/null || { rm "$tool.tar.gz"; echo "The rcodesign download does not match its checksum"; exit 1; }
  tar xzf "$tool.tar.gz" -C artifacts/tools
fi

echo "== publish (osx-arm64, self-contained)"
# One file for all managed code: rcodesign cannot seal loose .dll files next to the executable, and macOS rejects the result.
dotnet publish csharp/src/Racer.Game -c Release -r osx-arm64 --self-contained true \
  -p:PublishSingleFile=true -p:DebugType=none -p:Version="$version" -o dist/publish >dist/publish.log || { cat dist/publish.log; exit 1; }

echo "== icon"
dotnet run --project csharp/src/Racer.Game -c Release -- --icon "$root/dist/icon.png" >/dev/null
uv run --quiet --no-project --with-requirements tools/requirements.txt python -c \
  'from PIL import Image; Image.open("dist/icon.png").convert("RGBA").save("dist/Racer.icns")'

echo "== bundle"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources/data" "$app/Contents/Resources/licenses"
cp -R dist/publish/. "$app/Contents/MacOS/"
cp dist/Racer.icns "$app/Contents/Resources/Racer.icns"
cp -R data/cars "$app/Contents/Resources/data/cars"
cp -R data/world "$app/Contents/Resources/data/world"
cp ATTRIBUTION.md "$app/Contents/Resources/licenses/ATTRIBUTION.md"
cp csharp/src/Racer.Game/Assets/fonts/LiberationMono-OFL.txt "$app/Contents/Resources/licenses/LiberationMono-OFL.txt"
cp csharp/src/Racer.Game/Assets/textures/LICENSE_BLUE_NOISE.txt "$app/Contents/Resources/licenses/LICENSE_BLUE_NOISE.txt"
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

chmod -R a+rX "$app" # the libraries come readable by their owner only, and a Mac can have several users

echo "== check and sign (ad hoc)"
for binary in "$app"/Contents/MacOS/*; do
  kind="$(file -b "$binary")"
  [[ "$kind" == *Mach-O*arm64* ]] || { echo "$binary is not an arm64 Mac binary: $kind"; exit 1; }
done
"$tool/rcodesign" sign "$app" >dist/sign.log 2>&1 || { cat dist/sign.log; exit 1; }

echo "== zip"
( cd dist && zip -qry -n .bin "$zip" "2-5 Racer.app" && shasum -a 256 "$zip" >"$zip.sha256" )
ls -lh "dist/$zip"; cat "dist/$zip.sha256"

if [ "$(uname -s)" = Darwin ]; then tools/try_macos.sh "dist/$zip"; else echo "Not started: that takes a Mac. Run tools/try_macos.sh on one."; fi
