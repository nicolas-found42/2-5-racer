# Research 02 — Linux (Ubuntu) feasibility for the C# build + test CI job

> **Parent reconciliation (2026-12-19):** the final change uses the verified **Fix A** alternative instead (`SkiaSharp.NativeAssets.Linux` 4.159.0, conditional on Linux, plus an explicit apt step installing `libfontconfig1` and `fonts-dejavu-core`) so Linux keeps real system-font fallback (`SKFontManager.Default.MatchCharacter`). Both Fix A and Fix B passed 16/38/24 in Docker; see `00-summary-and-decision.md`.

Agent 2 of 5 — empirical + static investigation for moving the `test` job in `.github/workflows/csharp.yml` from `macos-latest` to `ubuntu-latest`.

## Verdict

**Feasible.** On Ubuntu 24.04 with the .NET 10 SDK, `dotnet build csharp/Racer.sln -c Release` succeeds with **no source or project changes**, but the test suite fails without a Linux SkiaSharp native asset. Adding **one NuGet reference** to `csharp/src/Racer.Game/Racer.Game.csproj`:

```xml
<PackageReference Include="SkiaSharp.NativeAssets.Linux.NoDependencies" Version="4.159.0" />
```

makes all three test projects pass on a pristine SDK container with **no apt packages**, headless env vars, and no workflow changes beyond `runs-on: ubuntu-latest`. (Alternative: `SkiaSharp.NativeAssets.Linux` 4.159.0 + `libfontconfig1` apt package — also verified passing.)

| Test project | Unmodified Linux | + `NativeAssets.Linux.NoDependencies` | + `NativeAssets.Linux` + `libfontconfig1` | macOS baseline |
|---|---|---|---|---|
| `Racer.Tests` | 16/16 pass | 16/16 pass | 16/16 pass | 16/16 pass |
| `Racer.Audio.Tests` | 38/38 pass | 38/38 pass | 38/38 pass | 38/38 pass |
| `Racer.Game.Tests` | **18 failed / 6 passed** | 24/24 pass | 24/24 pass | 24/24 pass |

## Static analysis of dependencies

- CI workflow `.github/workflows/csharp.yml`:
  - `env` (lines 12–17) already sets `SDL_VIDEO_DRIVER: dummy`, `SDL_AUDIO_DRIVER: dummy`, `RACER_MUTE: '1'`, `DOTNET_NOLOGO`, `DOTNET_CLI_TELEMETRY_OPTOUT`.
  - `test` job (lines 20–31) runs on `macos-latest`, installs `dotnet-version: '10.0.x'` via `actions/setup-dotnet@v4`, then `dotnet build csharp/Racer.sln -c Release` and `dotnet test csharp/Racer.sln -c Release --no-build`.
  - `release` job (lines 33–50) is macOS-only packaging (`tools/package_macos.sh`); it only does `needs: test` on tag refs. Moving `test` to Ubuntu does not affect macOS release packaging as long as the restore/build still works cross-platform (verified).
- Project graph (`csharp/Racer.sln`): `Racer.Core`, `Racer.Audio`, `Racer.Game`, and tests `Racer.Tests` (→Core), `Racer.Audio.Tests` (→Audio), `Racer.Game.Tests` (→Game). All `net10.0`.
- `csharp/src/Racer.Game/Racer.Game.csproj` lines 17–19:
  - `ppy.SDL3-CS` 2026.1217.0
  - `SkiaSharp` 4.159.0
  - `SkiaSharp.NativeAssets.macOS` 4.159.0 — **only macOS native Skia binaries**. This is the sole source of the Linux failure.
- Other projects (`Racer.Core`, `Racer.Audio`, `Racer.Tests`, `Racer.Audio.Tests`) declare no native or third-party runtime packages (only xunit/Test SDK/coverlet); `Racer.Game.Tests.csproj` has no package reference to SkiaSharp but references `Racer.Game`, so it inherits the native asset transitively.
- Where Skia is needed: only `Racer.Game.Tests`. `csharp/tests/Racer.Game.Tests/RenderTests.cs:5` has `using SkiaSharp;` and tests construct `Scripted` game hosts (`RenderTests.cs:31`, `MenuFlowTests`, `Scripted.cs:19`) which instantiate `Racer.Game.Platform.Host` / `GameApp` / `Renderer` and create `SKCanvas`/`SKBitmap`/`SKTypeface` (e.g. `csharp/src/Racer.Game/Platform/Host.cs:17,37,69`; `csharp/src/Racer.Game/Ui/Text.cs:16,32`). `Racer.Tests` and `Racer.Audio.Tests` do not touch Skia or SDL.
- SDL3 native availability: NuGet cache `~/.nuget/packages/ppy.sdl3-cs/2026.1217.0/runtimes/` contains `linux-x64/native/libSDL3.so` (4,546,864 bytes), `linux-arm64/native/libSDL3.so`, `osx-arm64/native/libSDL3.dylib`, and others. Because `ppy.SDL3-CS` ships Linux runtimes, no extra SDL package is needed. In practice `Window.cs` (the only SDL caller, `csharp/src/Racer.Game/Platform/Window.cs:36-41`) is not exercised by these tests (headless `Scripted` host + Skia bitmaps), and no SDL load errors appeared in the passing runs. Build output nevertheless copies `runtimes/linux-x64/native/{libSDL3.so, libSkiaSharp.so}` and `runtimes/linux-arm64/native/{libSDL3.so, libSkiaSharp.so}` into `bin/Release/net10.0/runtimes/...`.
- Data dependency: tests use `data/` from the checkout (`Racer.Tests.csproj` copies `Golden/*.json`; `Racer.Game.Tests` loads `Path.Get... DataDir` pointing at repo `data/`). Running `dotnet test csharp/Racer.sln` from the repo root (the workflow default) worked in every experiment; a full checkout (including `data/`, `csharp/` embedded assets) is required (actions/checkout provides it).
- Why Linux fails without a new ref: `SkiaSharp.NativeAssets.macOS` only puts `libSkiaSharp.dylib` in osx RIDs. On Linux, `SkiaSharp.SkiaApi` static constructor throws `System.DllNotFoundException: Unable to load shared library 'libSkiaSharp'` (observed).

## Empirical setup

- Host: macOS (Apple Silicon), repo `/Users/nicolas/Documents/github/2-5-racer`, host .NET SDK `10.0.404`.
- Docker: `~/.docker/bin/docker info` → Server `29.8.2 linux aarch64` (Docker Desktop, Apple Silicon). Podman/colima/lima not installed.
- Working copies under `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-2/` (repo copied with `rsync -a --exclude 'csharp/**/bin' --exclude 'csharp/**/obj' --exclude '.git'`; main working tree untouched).
- Linux container image: **`mcr.microsoft.com/dotnet/sdk:10.0-noble`** (Ubuntu 24.04.5 LTS, SDK 10.0.405; native `aarch64`; also run with `--platform linux/amd64` to verify x86_64, reporting `x86_64` / SDK 10.0.405).

## Experiment logs and results

Logs are saved beside the copies in the temp dir (`ci-research-2/*.log`).

### 1. macOS baseline (copied checkout, clean bin/obj)

Commands (cwd `$TMPDIR/opencode/ci-research-2/macrepo`, env `SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy RACER_MUTE=1`):

```
dotnet build csharp/Racer.sln -c Release          # real 2.68s, BUILD_EXIT=0, 0 warnings/errors
dotnet test  csharp/Racer.sln -c Release --no-build  # real 12.26s, TEST_EXIT=0
```

Output (`mac-baseline.log`):
- `Passed! - Failed: 0, Passed: 16, Total: 16, Duration: 107 ms - Racer.Tests.dll`
- `Passed! - Failed: 0, Passed: 38, Total: 38, Duration: 857 ms - Racer.Audio.Tests.dll`
- `Passed! - Failed: 0, Passed: 24, Total: 24, Duration: 10 s - Racer.Game.Tests.dll`

### 2. Ubuntu 24.04 baseline, **unmodified repo**

Single container command (one `docker run`, clean copy mounted at `/work`, env set as in workflow):

```
~/.docker/bin/docker run --rm -v "$BASE/repo":/work -w /work \
  -e SDL_VIDEO_DRIVER=dummy -e SDL_AUDIO_DRIVER=dummy -e RACER_MUTE=1 \
  -e DOTNET_NOLOGO=1 -e DOTNET_CLI_TELEMETRY_OPTOUT=1 \
  mcr.microsoft.com/dotnet/sdk:10.0-noble bash -c \
  'cat /etc/os-release | head -2; dotnet --version;
   time dotnet build csharp/Racer.sln -c Release 2>&1 | tail -25; echo BUILD_EXIT=${PIPESTATUS[0]};
   time dotnet test csharp/Racer.sln -c Release --no-build 2>&1 | tail -80; echo TEST_EXIT=${PIPESTATUS[0]}'
```

Observed (`linux-baseline.log`):
- `PRETTY_NAME="Ubuntu 24.04.5 LTS"`, `10.0.405`
- Restore succeeded for all 6 projects (network available for NuGet).
- **Build succeeded**, 0 warnings, 0 errors, `Time Elapsed 00:00:08.37`, `BUILD_EXIT=0`.
- `TEST_EXIT=1`:
  - `Passed! - Failed: 0, Passed: 16, Total: 16, Duration: 132 ms - Racer.Tests.dll`
  - `Passed! - Failed: 0, Passed: 38, Total: 38, Duration: 970 ms - Racer.Audio.Tests.dll`
  - `Failed! - Failed: 18, Passed: 6, Skipped: 0, Total: 24, Duration: 489 ms - Racer.Game.Tests.dll`
- Failure cause shown in stack trace: `System.TypeInitializationException: The type initializer for 'SkiaSharp.SkiaApi' threw an exception. ---> System.DllNotFoundException: Unable to load shared library 'libSkiaSharp'` with lookup paths `.../net10.0/runtimes/linux-arm64/native/libSkiaSharp.so: cannot open shared object file` etc. (Example stack: `SkiaSharp.SKTypeface.get_Default` → `Racer.Game.Ui.Text..cctor() in /work/csharp/src/Racer.Game/Ui/Text.cs:line 16`; `Racer.Game.Platform.Host..ctor` → `Racer.Game.Tests.Scripted..ctor`.)

### 3. Fix A: `SkiaSharp.NativeAssets.Linux` 4.159.0 (bare container first, then + `libfontconfig1`)

Only change in temp copy `repo-linux`: added under Racer.Game.csproj line 20:
`<PackageReference Include="SkiaSharp.NativeAssets.Linux" Version="4.159.0" />`

Single-container sequence (clean copy `repo-linux-single`, build once, test, then apt install, then test again):
```
dotnet build csharp/Racer.sln -c Release          # BUILD_EXIT=0 (~14.2s incl. restore; linux-nativeassets-linux.log)
dotnet test  csharp/Racer.sln -c Release --no-build   # TEST_BEFORE_APT_EXIT=1
apt-get update -qq && apt-get install -y -qq libfontconfig1   # APT_EXIT=0
dotnet test  csharp/Racer.sln -c Release --no-build   # TEST_AFTER_APT_EXIT=0
```

Observed:
- After build, `runtimes/linux-arm64/native/libSkiaSharp.so` (12,372,840 bytes) and `libSDL3.so` (4,430,552 bytes) exist in test output.
- Before apt (`linux-nativeassets-linux.log`): `Racer.Tests` 16 pass, `Racer.Audio.Tests` 38 pass, **`Racer.Game.Tests` 18 failed / 6 passed**; error message includes `libfontconfig.so.1: cannot open shared object file: No such file or directory` inside the `DllNotFoundException` diagnostic (the native Skia build links against system fontconfig).
- After `apt-get install libfontconfig1`: `Passed! 16/16 Racer.Tests`, `Passed! 38/38 Racer.Audio.Tests`, `Passed! 24/24 Racer.Game.Tests` (10 s), `TEST_AFTER_APT_EXIT=0`.
- Note: an earlier fresh-container re-run of `--no-build` without build/restore was invalid (silently exited 0 because NuGet packages were not present in the new container); only the single-container build→test→apt→test sequence above is cited as evidence.

### 4. Fix B (recommended): `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.159.0

Only change in temp copy `repo-nodeps`: added under Racer.Game.csproj line 20:
`<PackageReference Include="SkiaSharp.NativeAssets.Linux.NoDependencies" Version="4.159.0" />`

Single container, pristine image, **no apt packages**:
- **linux-arm64** (`linux-nodeps.log`):
  - `dotnet build csharp/Racer.sln -c Release` → 0 warnings, 0 errors, 14.18s wall (`BUILD_EXIT=0`)
  - `SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy RACER_MUTE=1 dotnet test csharp/Racer.sln -c Release --no-build` → `TEST_EXIT=0`, wall 13.3s:
    - `Passed! - Failed: 0, Passed: 16, Total: 16, Duration: 126 ms - Racer.Tests.dll`
    - `Passed! - Failed: 0, Passed: 38, Total: 38, Duration: 1 s - Racer.Audio.Tests.dll`
    - `Passed! - Failed: 0, Passed: 24, Total: 24, Duration: 12 s - Racer.Game.Tests.dll`
  - Output contains `runtimes/linux-x64/native/{libSDL3.so,libSkiaSharp.so}` and `runtimes/linux-arm64/native/{libSDL3.so,libSkiaSharp.so}`. `project.assets.json` lists `SkiaSharp.NativeAssets.Linux.NoDependencies/4.159.0` with build targets.
- **linux/amd64** (`--platform linux/amd64`, uname `x86_64`, SDK 10.0.405; `linux-nodeps-amd64.log`):
  - `dotnet build csharp/Racer.sln -c Release` → Build succeeded, 0 warnings/errors, `Time Elapsed 00:00:42.19`, `BUILD_EXIT=0` (emulated on Apple Silicon; slower build).
  - `dotnet test csharp/Racer.sln -c Release --no-build` → `TEST_EXIT=0`:
    - `Passed! - Failed: 0, Passed: 16, Total: 16, Duration: 482 ms - Racer.Tests.dll`
    - `Passed! - Failed: 0, Passed: 38, Total: 38, Duration: 1 s - Racer.Audio.Tests.dll`
    - `Passed! - Failed: 0, Passed: 24, Total: 24, Duration: 25 s - Racer.Game.Tests.dll`
- Why this is preferable for CI: no workflow `apt-get` step needed, works in the stock SDK image, and both x64 (GitHub `ubuntu-latest`) and arm64 runtimes pass. The tests include text/font measurement (`RenderTests.TextMeasuresWithLetterSpacingAndFallback`) and all pass under the custom/no-config font manager; the macOS package remains needed for macOS app/packaging builds, and can coexist with the Linux package (NuGet selects runtimes by RID; macOS package produce only osx native assets, verified by coexist build in this experiment).

## Required changes to move `test` to `ubuntu-latest`

1. `csharp/src/Racer.Game/Racer.Game.csproj`: add
   ```xml
   <PackageReference Include="SkiaSharp.NativeAssets.Linux.NoDependencies" Version="4.159.0" />
   ```
   (keep existing `ppy.SDL3-CS`, `SkiaSharp`, and `SkiaSharp.NativeAssets.macOS` references; the macOS asset package is inert on Linux and still needed for macOS release builds).
2. `.github/workflows/csharp.yml`: change `test` job `runs-on: macos-latest` → `ubuntu-latest` (the existing `env` block already supplies the headless `SDL_*` and `RACER_MUTE` variables; `actions/setup-dotnet@v4` with `10.0.x` and `dotnet build`/`dotnet test` commands work unchanged as verified).
3. No `apt-get` step is needed with `NoDependencies`. If maintainers prefer `SkiaSharp.NativeAssets.Linux` instead, the workflow must add `sudo apt-get update && sudo apt-get install -y libfontconfig1`.
4. Leave the `release` job on `macos-latest` (it packages macOS artifacts only).

## Manifest

- **Path:** `/Users/nicolas/Documents/github/2-5-racer/research/ci-runner-wait/02-linux-feasibility.md`
- **Changed:** yes (new research output file only). Main repo working tree source/build files were **not** modified; all builds/tests ran in copied checkouts under `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-2/`.
- **Claims and evidence:**
  - Unmodified solution builds on Ubuntu 24.04 SDK 10.0.405: verified, `linux-baseline.log` (`BUILD_EXIT=0`, 0 errors/warnings, 8.37s).
  - Unmodified tests on Ubuntu: `Racer.Tests` 16/16, `Racer.Audio.Tests` 38/38 pass; `Racer.Game.Tests` 18 fail / 6 pass with `DllNotFoundException` `libSkiaSharp`: verified, `linux-baseline.log`.
  - `ppy.SDL3-CS` 2026.1217.0 ships Linux x64/arm64 `libSDL3.so`: verified by local NuGet cache inspection and Linux build output `runtimes/linux-x64/native/libSDL3.so`; no SDL error occurred in Linux test runs.
  - Only Skia-dependent tests are `Racer.Game.Tests` (via transitive reference from `Racer.Game`): verified by project files and `Racer.Tests`/`Racer.Audio.Tests` passing without Skia on Linux + stack traces.
  - `SkiaSharp.NativeAssets.Linux` 4.159.0 requires `libfontconfig1` at runtime; bare Ubuntu SDK container fails 18 tests with `libfontconfig.so.1: cannot open shared object file`, then all pass after `apt-get install -y libfontconfig1`: verified, `linux-nativeassets-linux.log` + single-container apt run.
  - `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.159.0 passes all 16/38/24 tests with no apt packages on Ubuntu 24.04 arm64 and amd64, and build succeeds: verified, `linux-nodeps.log`, `linux-nodeps-amd64.log`.
  - macOS baseline: build 2.68s, tests 12.26s, 16/38/24 pass: verified, `mac-baseline.log`, SDK 10.0.404.
  - CI workflow currently runs `test` on `macos-latest`: verified from `.github/workflows/csharp.yml` lines 20–31.
  - Workflow edits, package changes, and commit were **not** applied to the repository (per task constraints).
- **Unresolved / caveats:**
  - Tests ran in `mcr.microsoft.com/dotnet/sdk:10.0-noble` Docker containers on Apple Silicon (linux/arm64 native and linux/amd64 via emulation), not on an actual GitHub-hosted `ubuntu-latest` runner; GitHub's runner image may preinstall libfontconfig1 and fonts, but with `NoDependencies` the tests passed without relying on any of that. `ubuntu-latest` is expected to be ubuntu-24.04 x64, matching the verified `--platform linux/amd64` run.
  - Only the headless xUnit test suite was verified. Launching the interactive `Racer` GUI (SDL window/audio) under Linux was not tested and is not part of the `test` job; the `release` job remains macOS-only.
  - Behavior of `SkiaSharp.NativeAssets.Linux.NoDependencies` font fallback for non-embedded text on machines with system fonts was not compared visually against macOS; the suite's text measurement/layout assertions passed on both architectures.
  - Local container temp copies/logs remain under `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-2/` (not part of repo).
