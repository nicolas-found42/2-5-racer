# Research 05 — Linux (`ubuntu-latest`) toolchain, runtime packages, NuGet/native assets

Date: 2026-12-19. Scope: dependency/toolchain ground truth for building/testing `csharp/Racer.sln` headlessly on GitHub's `ubuntu-latest`. Repo files inspected read-only; no repo files modified except this report. Temp work in `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-5`.

## Bottom line

1. **One repo change is mandatory for Linux runtime**: add `SkiaSharp.NativeAssets.Linux` `4.159.0` to `csharp/src/Racer.Game/Racer.Game.csproj` (keep the macOS package). `SkiaSharp` 4.159.0 only auto-pulls `SkiaSharp.NativeAssets.macOS` and `.Win32` for `net10.0`; without the Linux native package there is no `libSkiaSharp.so`, so every render test fails with `DllNotFoundException: libSkiaSharp`.
2. **Apt step needed for determinism**: the `SkiaSharp.NativeAssets.Linux` `libSkiaSharp.so` dynamically links `libfontconfig.so.1`; `Text.cs` also uses `SKFontManager.Default.MatchCharacter` for system-font glyph fallback (arrows in `RenderTests`), so `libfontconfig1` and a font with arrows (`fonts-dejavu-core`) should be installed explicitly: `sudo apt-get update && sudo apt-get install -y libfontconfig1 fonts-dejavu-core`. GitHub's Ubuntu image almost certainly has `libfontconfig1` via Chrome/Firefox, but it is not in the explicit apt toolset list; base `ubuntu:26.04` has neither (verified in Docker).
3. **Workflow**: `test` job can move to `ubuntu-latest`; keep the existing `SDL_VIDEO_DRIVER=dummy`, `SDL_AUDIO_DRIVER=dummy`, `RACER_MUTE=1` env (already set globally in `.github/workflows/csharp.yml:14-19`). Keep `release` job on `macos-latest` (`tools/package_macos.sh` is macOS-only).
4. **No macOS-only test blockers**. No test source uses macOS paths/APIs. `Career.cs` already branches to `LocalApplicationData` on non-macOS and reads `RACER_SAVE_DIR` first; all tests use temp dirs or the save path they construct.

## Repository facts (verified)

- `.github/workflows/csharp.yml`:
  - Lines 14-19 env: `SDL_VIDEO_DRIVER: dummy`, `SDL_AUDIO_DRIVER: dummy`, `RACER_MUTE: '1'`, `DOTNET_NOLOGO: '1'`, `DOTNET_CLI_TELEMETRY_OPTOUT: '1'`.
  - `test` job line 23 `runs-on: macos-latest`; steps: checkout@v4, setup-dotnet@v4 with `dotnet-version: '10.0.x'` (lines 26-28), `dotnet build csharp/Racer.sln -c Release` (line 30), `dotnet test csharp/Racer.sln -c Release --no-build` (line 32).
  - `release` job lines 34-52: `runs-on: macos-latest`, runs `tools/package_macos.sh` and `gh release create ... macos-arm64.zip`.
  - Trigger paths line 5 include `csharp/**`, `tools/**`, `tests/**`, `data/**`, workflow file.
- `tools/package_macos.sh` is macOS-only: line 16 `[ "$(uname -s)" = Darwin ] || ... exit 1`; uses `dotnet publish -r osx-arm64 --self-contained true`, `sips`, `iconutil`, `codesign`, `lipo`, `ditto`, `shasum`; also prepends `$HOME/Library/Application Support/dotnetup/dotnet` to PATH. Do not move release off macOS.
- Solution/projects (`csharp/Racer.sln`): `Racer.Core`, `Racer.Audio`, `Racer.Game` (exe `Racer`), tests `Racer.Audio.Tests`, `Racer.Game.Tests`, `Racer.Tests`. All target `net10.0`.
- `csharp/Directory.Build.props`: only `Version` 1.0.0, `Company` found42, `Product` 2-5 Racer. **No root `Directory.Build.props`, no `global.json`, no `NuGet.config`** (verified by find).
- `csharp/src/Racer.Game/Racer.Game.csproj`: `AllowUnsafeBlocks=true`, `InvariantGlobalization=true`; PackageReferences: `ppy.SDL3-CS` 2026.1217.0, `SkiaSharp` 4.159.0, `SkiaSharp.NativeAssets.macOS` 4.159.0; ProjectReferences Core + Audio; embedded fonts `Assets/fonts/*.ttf` → `fonts/<name>.ttf` (8 TTFs + OFL files present in `csharp/src/Racer.Game/Assets/fonts/`).
- `Racer.Core` embeds `Assets/catalog.json`, `fit.json`, `scenery.bin`. `Racer.Audio` has no package references.
- Test projects:
  - `Racer.Tests`: `Microsoft.NET.Test.Sdk` 17.14.1, `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4, `coverlet.collector` 6.0.4; `Golden/*.json` (`sim.json`, `world.json` verified present under `csharp/tests/Racer.Tests/Golden/`) copied to output.
  - `Racer.Audio.Tests`: same test package versions (incl. coverlet).
  - `Racer.Game.Tests`: same test packages minus coverlet, `AllowUnsafeBlocks=true`, ProjectReference `Racer.Game`; `AssemblyInfo.cs` disables test parallelization.
- README (`csharp/README.md`) documents headless test command `SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy dotnet test csharp/Racer.sln` and says tests run without window/sound.

## Test/physics assumptions relevant to Linux (verified)

- `RenderTests.cs` (SkiaSharp):
  - Creates `SKBitmap`/`SKCanvas`/`SKPaint` via `Scripted`/`Host`/`GameUi`/`CarKit`; uses `bmp.GetPixel` etc.
  - `TextMeasuresWithLetterSpacingAndFallback` calls `Text.Measure("↑↓←→", Face.Pix, 12)` and asserts `> 20`, comment: "arrows come from a system face". `Text.cs:47-54` calls `SKFontManager.Default.MatchCharacter(cp)` and falls back to the bundled face if null. On Linux, `SKFontManager` system fonts require fontconfig (`SkiaSharp.NativeAssets.Linux`, not `.NoDependencies`) plus at least one installed font with arrows.
  - MenuFlowTests type `"a\U0001F600"` and draw; fallback for emoji via `MatchCharacter`; `fonts-noto-color-emoji` is explicitly in runner-images toolset provision list. No assertion on emoji width; just must not throw.
- No test file contains `OperatingSystem.IsMacOS`, `RuntimeInformation`, `DllImport`, `LibraryImport`, `~/Library`, `/System`, `/Library`, or macOS-only APIs. Only source platform branch found in C# is `csharp/src/Racer.Core/Career.cs:53-60`: `RACER_SAVE_DIR` env override, else macOS `~/Library/Application Support/2-5 Racer`, else (Linux/Windows) `Environment.SpecialFolder.LocalApplicationData` + `2-5-racer`. Safe on Linux.
- Temp paths used by tests/scripts: `Path.GetTempPath()` (`Scripted.cs`, `CoreTests.cs`, `ScenarioWavTests.cs` via `RACER_AUDIO_OUT` or temp; `Shots.cs`); `ScenarioWavTests` writes `racer-audio-scenario.wav` to temp/`RACER_AUDIO_OUT` — needs a writable temp dir (normal on runner). No macOS temp assumptions.
- `Racer.Game.Tests` `Scripted` constructs `Host`/`GameApp` directly and never touches `Window.Init` or `AudioOut.Open`, so SDL is not initialized by tests. `Racer.Audio.Tests` only tests `Synth`/filters/WAV writer; no SDL audio device. `Paths.DataDir()` walks up from `AppContext.BaseDirectory` to find `data/cars`; in CI build output under repo `csharp/tests/.../bin/Release/net10.0`, parent repo root has `data/cars` (verified `data/cars/*.bin` present). Optional `RACER_DATA` env can override.
- App headless paths (`--icon`, `--shots`, `--parts`, `--frames --capture`) use SDL only for `--frames` via `Window.Run`; env already sets dummy video/audio + mute. No X11/Wayland/audio libraries needed for tests.

## GitHub-hosted runner facts (primary sources)

- **`ubuntu-latest` mapping = Ubuntu 26.04 x64** (not 24.04): `actions/runner-images` main README table (`https://raw.githubusercontent.com/actions/runner-images/main/README.md`, fetched 2026-12-19): `Ubuntu 26.04 | x64 | ubuntu-latest or ubuntu-26.04`; `Ubuntu 24.04 | x64 | ubuntu-24.04`; `Ubuntu 22.04 | x64 | ubuntu-22.04`. Issue #14748 ("`ubuntu-latest` label will use Ubuntu 26.04 in November 2026", roll-out Oct 19–Nov 19, 2026) confirms migration. If pinning for stability, use `ubuntu-24.04` or `ubuntu-26.04`.
- `Ubuntu2604-Readme.md` (raw main, fetched 2026-12-19): OS 26.04.1 LTS, Image Version `20261214.36.1`; `.NET Tools` line 152 lists SDKs `8.0.134, 8.0.206, 8.0.319, 8.0.428, 9.0.124, 9.0.205, 9.0.321, 10.0.116, 10.0.204, 10.0.303, 10.0.405, 11.0.101`. `Ubuntu2404-Readme.md`: OS 24.04.5, image `20261129.29.1`, SDKs include `10.0.115, 10.0.204, 10.0.303, 10.0.404`. So .NET 10 SDK is preinstalled on both current images.
- Explicit apt packages in toolset (`images/ubuntu/toolsets/toolset-2604.json`, fetched raw): includes `fonts-noto-color-emoji`, `xvfb`, `libicu-dev`, `libssl-dev`, `libsqlite3-dev`, `g++`, `gcc`, `make`, `curl`, `unzip`, `zip`, `jq`, etc. Does **not** explicitly list `libfontconfig1`, `fontconfig`, `fonts-dejavu-core`, or `libasound2`/`libx11`. `Ubuntu2604-Readme.md` "Installed apt packages" table likewise lists `fonts-noto-color-emoji` only among font packages and no fontconfig entry. Chrome/Firefox are installed (browser install scripts under `images/ubuntu/scripts/build/install-google-chrome.sh` / `install-firefox.sh`), which in Ubuntu typically pull `libfontconfig1`/`fonts-liberation` transitively, but that is **inferred**, not a documented guarantee. Explicit apt install in workflow removes doubt.
- Base `ubuntu:26.04` Docker image (pulled/checked 2026-12-19): `dpkg -l` showed no `fontconfig`/`fonts-*` packages and no `fc-list` — relevant for container builds (other agent); do not assume fontconfig in a bare container.
- `actions/setup-dotnet`:
  - v4 latest tag `v4.3.1` (2025-03-17), `action.yml` runs `using: node20`. `v4/src/installer.ts` reads `https://builds.dotnet.microsoft.com/dotnet/release-metadata/releases-index.json` (not removed legacy feeds) to resolve `10.0.x` → latest 10.0 SDK and installs it. It should install 10.0.x on Linux, but v4 predates .NET 10 GA and uses Node 20.
  - Latest releases: `v6.1.0` (2026-11-03), `v6.0.0` (2026-07-16), `v5.4.0` (2026-06-26), `v5.0.0` (2025-09-03; breaking change: Node 24, updated installers, removed support for older .NET). v5 README examples include `dotnet-version: '10.0.x'`. Recommendation: bump to `actions/setup-dotnet@v5` (or v6) when touching workflow; or drop it since image already has 10.0.4xx, though setup-dotnet pins the latest 10.0.x reliably across image updates. Keep `actions/checkout@v4` or bump separately (out of scope).

## NuGet/native-asset ground truth (verified from `~/.nuget/packages` and nuget.org flatcontainer)

- `ppy.SDL3-CS` 2026.1217.0 (`~/.nuget/packages/ppy.sdl3-cs/2026.1217.0`):
  - `.nuspec`: no dependencies; targets `net8.0`, `net8.0-android34.0`.
  - Ships `runtimes/linux-x64/native/libSDL3.so` (also linux-arm, linux-arm64, linux-x86, linux-musl? listing showed linux-arm/arm64/x64/x86, android, ios, osx-arm64, osx-x64, win-*; specifically `runtimes/linux-x64/native/libSDL3.so` confirmed present, extracted from nupkg).
  - ELF DT_NEEDED of that `libSDL3.so`: only `libm.so.6`, `libc.so.6` (verified by parsing ELF program headers). It dlopens X11/Wayland/ALSA at runtime, so dummy video/audio drivers require no extra SDL deps.
  - Managed `lib/net8.0/SDL3-CS.dll` strings show native library base name `SDL3`; .NET resolves `libSDL3.so` from copied `runtimes/linux-x64/native` via `.deps.json` runtimeTargets (verified in temp build, see below).
- `SkiaSharp` 4.159.0 (`~/.nuget/packages/skiasharp/4.159.0`):
  - `.nuspec` `net10.0` dependency group: `SkiaSharp.NativeAssets.macOS` 4.159.0 and `SkiaSharp.NativeAssets.Win32` 4.159.0 only. **No Linux dependency, no native `.so` in package** (`lib/net10.0` has only managed `SkiaSharp.dll`/pdb/xml).
  - `lib/net10.0` is the matching TFM for our projects.
- `SkiaSharp.NativeAssets.macOS` 4.159.0: `runtimes/osx/native/libSkiaSharp.dylib` only; no Linux asset.
- `SkiaSharp.NativeAssets.Linux` **4.159.0** (verified available on nuget.org):
  - `https://api.nuget.org/v3-flatcontainer/skiasharp.nativeassets.linux/index.json` lists `4.159.0`; package URL `https://api.nuget.org/v3-flatcontainer/skiasharp.nativeassets.linux/4.159.0/skiasharp.nativeassets.linux.4.159.0.nupkg` (HTTP 200, 58,167,643 bytes; page `https://www.nuget.org/packages/SkiaSharp.NativeAssets.Linux/4.159.0`).
  - `.nuspec`: no dependencies; `lib/net10.0/_._`; `buildTransitive` targets only for `net462`/`net48` (no net10.0 MSBuild targets needed); native assets under `runtimes/linux-x64/native/libSkiaSharp.so` (12,490,392 bytes) plus arm/arm64/musl/bionic/etc. This is the `net10.0`-compatible framework asset that .NET resolves by host RID via `runtimeTargets` in `.deps.json`.
  - ELF DT_NEEDED of `runtimes/linux-x64/native/libSkiaSharp.so`: `libstdc++.so.6`, `libpthread.so.0`, **`libfontconfig.so.1`**, `libdl.so.2`, `libm.so.6`, `libc.so.6`, `ld-linux-x86-64.so.2`, `librt.so.1`. So the standard Linux package requires fontconfig on the OS (no NuGet dependency supplies it).
- `SkiaSharp.NativeAssets.Linux.NoDependencies` **4.159.0** also exists on nuget.org (`https://api.nuget.org/v3-flatcontainer/skiasharp.nativeassets.linux.nodependencies/index.json`, nupkg 58,007,471 bytes). `libSkiaSharp.so` DT_NEEDED: `libstdc++.so.6`, `libpthread.so.0`, `libdl.so.2`, `libm.so.6`, `libc.so.6`, `ld-linux-x86-64.so.2`, `librt.so.1` — no fontconfig. Its README: "The excluded dependencies are: Fontconfig", "Fonts must be loaded explicitly". Not suitable for this repo's `SKFontManager.Default.MatchCharacter` fallback path (arrows/system font), so prefer `SkiaSharp.NativeAssets.Linux` + `libfontconfig1` + fonts (or switch only if willing to lose system-font fallback).
- SkiaSharp primary docs (`https://raw.githubusercontent.com/mono/SkiaSharp/main/documentation/dev/packages.md`, fetched 2026-12-19):
  - Table lines 93-96: `SkiaSharp.NativeAssets.Linux` "Must add manually. Requires fontconfig (`libfontconfig.so.1`) for system font enumeration."; `SkiaSharp.NativeAssets.Linux.NoDependencies` "SkiaSharp only. Must add manually. No fontconfig, no third-party deps — only requires libc/libm/libpthread/libdl. Designed for minimal containers. Fonts must be loaded explicitly."
  - Linux Package Selection Guide: standard Linux server/desktop → `SkiaSharp.NativeAssets.Linux` (full fontconfig integration); Docker Debian/Ubuntu → `.NoDependencies` unless system font enumeration is needed; "App needs system font enumeration | `SkiaSharp.NativeAssets.Linux` | Fontconfig required for `SKFontManager` system fonts".
  - Troubleshooting: `libfontconfig.so.1: cannot open shared object file` → install libfontconfig or switch to NoDependencies; native assets package must be referenced directly in the executable/application project.
- Temp-copy verification (under `/private/var/.../ci-research-5/repocopy`, `csharp/`+`data/` copied without obj/bin; added only `<PackageReference Include="SkiaSharp.NativeAssets.Linux" Version="4.159.0" />` to `Racer.Game.csproj`):
  - `dotnet restore csharp/Racer.sln -v q` exit 0; `dotnet build csharp/Racer.sln -c Release --no-restore -v q` → "Build succeeded. 0 Warning(s) 0 Error(s)" (local SDK 10.0.404).
  - `Racer.Game.Tests.deps.json` contains runtimeTargets `SkiaSharp.NativeAssets.Linux/4.159.0` → `runtimes/linux-x64/native/libSkiaSharp.so` and `ppy.SDL3-CS/2026.1217.0` → `runtimes/linux-x64/native/libSDL3.so`; `SkiaSharp.NativeAssets.macOS/4.159.0` → `runtimes/osx/native/libSkiaSharp.dylib`.
  - Build output copies all RID native folders under `bin/Release/net10.0/runtimes/...` (including `runtimes/linux-x64/native/...`); the .NET host picks `linux-x64` via `.deps.json` on Linux. This is expected NuGet behavior; actual Linux execution not run here (end-to-end container build handled by another agent).
- Note: `SkiaSharp` 4.159.0 has a `release/4.159.0` branch/commit `ba5e49b756852a9038d9cec881b4f02f90a954f9` per `.nuspec`. `mono/SkiaSharp` repo may now redirect to `dotnet/SkiaSharp` (docs fetched from `mono/SkiaSharp` main worked).

## Required changes (recommendation)

1. `csharp/src/Racer.Game/Racer.Game.csproj`: add
   ```xml
   <PackageReference Include="SkiaSharp.NativeAssets.Linux" Version="4.159.0" />
   ```
   next to `SkiaSharp.NativeAssets.macOS` 4.159.0. No OS condition required (both are RID-scoped assets; harmless on macOS). Keeping macOS package preserves release publish. Alternatively condition on `$([MSBuild]::IsOSPlatform('Linux'))`, but unconditional is simpler and matches how macOS package is already listed explicitly.
2. `.github/workflows/csharp.yml` test job:
   - `runs-on: ubuntu-latest` (or pin `ubuntu-24.04`; note `ubuntu-latest` currently = Ubuntu 26.04).
   - Add apt step before build/test: `sudo apt-get update && sudo apt-get install -y libfontconfig1 fonts-dejavu-core` (fonts-dejavu-core for arrow glyph fallback; `fonts-noto-color-emoji` already on GitHub image, but adding it in minimal containers may help emoji fallback).
   - Keep env vars as-is (already global): `SDL_VIDEO_DRIVER=dummy`, `SDL_AUDIO_DRIVER=dummy`, `RACER_MUTE=1`.
   - Optionally bump `actions/setup-dotnet@v4` → `@v5` (Node 24, current; v4's Node 20 predates .NET 10 but its releases-index flow still resolves `10.0.x`). Runner image already includes .NET SDK 10.0.4xx.
   - Keep `release` job on `macos-latest` and `needs: test`.
3. No changes needed in test sources for Linux: no macOS-only test assumptions found. `Career.cs` already handles Linux save dir; tests avoid default save path anyway.

## Non-csharp tests/scripts NOT run by the workflow (informational, out of scope)

- Workflow triggers on `tests/**`/`tools/**` but only builds/tests `csharp/Racer.sln`.
- Not executed in CI: `python3 -m unittest discover -s tests` (`tests/test_car_fit.py`, `tests/test_sanitize_car_names.py`), `python3 tests/line_limit_check.py` (tracked text file ≤1000 lines; uses `git ls-files`), and `tools/car_fit.py --check` / `tools/sanitize_car_names.py --check`. `tests/__pycache__/` exists locally. Do not expand scope unless asked.

## Unresolved / inferred

- **Inferred**: GitHub Ubuntu 26.04 runner image very likely already has `libfontconfig1` and some arrow-capable fonts transitively via installed Chrome/Firefox (not explicitly listed in `Ubuntu2604-Readme.md` or toolset apt list). Explicit apt step makes this deterministic and covers containers.
- **Not verified here**: actual Linux execution of `dotnet test` on Ubuntu 26.04/24.04 (delegated to end-to-end container agent); `fonts-dejavu-core` arrow glyph coverage for `↑↓←→` assumed (DejaVu Sans normally contains U+2190–2193); `SKFontManager.Default.MatchCharacter` behavior under fontconfig with installed fonts assumed to return a fallback face as on macOS.
- **Not verified**: exact reason Node20-based `setup-dotnet@v4` might be deprecated on future runners; v4.3.1 action runs `node20` and resolves `releases-index.json`, but bumping to v5 is advised.

## Manifest

- Path: `/Users/nicolas/Documents/github/2-5-racer/research/ci-runner-wait/05-linux-toolchain-dependencies.md`
- Changed: yes (created this report only; no repository source/workflow files modified; no branches/commits; main repo obj/bin untouched; temp copies under `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-5`).
- Claims and evidence:
  - `SkiaSharp` 4.159.0 lacks Linux native asset / macOS package only: `~/.nuget/packages/skiasharp/4.159.0/skiasharp.nuspec`, `~/.nuget/packages/skiasharp.nativeassets.macos/4.159.0/skiasharp.nativeassets.macos.nuspec` + `runtimes/osx/native/libSkiaSharp.dylib`.
  - `SkiaSharp.NativeAssets.Linux` 4.159.0 exists, has `runtimes/linux-x64/native/libSkiaSharp.so`, DT_NEEDED includes `libfontconfig.so.1`: nuget flatcontainer index/nupkg + ELF parse (temp dir).
  - `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.159.0 exists, no fontconfig: flatcontainer nupkg + README + ELF parse; docs `documentation/dev/packages.md` lines 93-96/144-148.
  - `ppy.SDL3-CS` 2026.1217.0 ships linux-x64 `libSDL3.so`, DT_NEEDED libm/libc only: local package nuspec + nupkg/ELF parse.
  - Temp-copy build with added Linux package succeeds and deps.json includes linux-x64 runtimeTargets for both natives: `/private/.../ci-research-5/repocopy` build output (dotnet 10.0.404).
  - `ubuntu-latest` = Ubuntu 26.04 per runner-images README/issue #14748; preinstalled .NET 10 SDKs per `Ubuntu2604-Readme.md:152` / `Ubuntu2404-Readme.md:165`; apt toolset `toolset-2604.json` lists `fonts-noto-color-emoji` but no fontconfig/dejavu.
  - `actions/setup-dotnet` v4.3.1 node20 / releases-index; v5.0.0 Node24, v6.1.0 latest: GitHub release/action.yml/README fetches.
  - Tests have no macOS-only APIs; only `Career.cs:53-60` OS branch: grep of `csharp/src` and `csharp/tests`, full reads of RenderTests/MenuFlowTests/Scripted/Text and targeted grep of remaining tests.
  - `tools/package_macos.sh` macOS-only: Darwin guard line 16, codesign/sips/iconutil/ditto/lipo.
- Unresolved: direct verification of runner image's installed `dpkg -l` for `libfontconfig1`/fonts; actual Linux test execution (other agent); arrow glyph coverage of chosen font.
