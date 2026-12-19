# 00 — Summary and decision: CI runner waits

Date: 2026-12-19. Repo: `nicolas-found42/2-5-racer` (public). Team: five research agents (01, 03, 04, 05 and the Linux container test in 02) plus one `diagnosing-bugs` agent (06).

## Verdict

- The reported "always waiting several minutes for a runner" is **not** a general pattern in the available history: 8 of 9 runner-assigned `csharp` `test` jobs started in **2–3 s** (7 of 7 successful jobs; Pages Ubuntu jobs median 6 s, max 23 s). Typical CI run time of ~1–1.5 min is build/test execution, not queueing.
- There **was** a real ~28-minute episode on 2026-12-18 (PR #21, run `50373110520`): attempt 1 sat **900 s with no runner** until GitHub cancelled it automatically, and attempt 2 waited **603 s** for a runner before being cancelled 18 s in.
- **Root cause (high confidence): GitHub-hosted macOS arm64 runner capacity shortage** (`macos-latest` = macOS 26 arm64). GitHub's own job annotations state *"Due to capacity constraints, jobs targeting macOS arm64 runners may experience longer queue times"* and *"The job was not acquired by Runner of type hosted even after multiple attempts"*; GitHub staff confirm the 15-minute auto-cancel and the capacity crunch in `actions/runner-images#15291` and community discussion `#211885`.
- A separate earlier failure (`macos-14` retired 2026-11-02) was already fixed by commit `47e8498`.

## Fix implemented

1. **`.github/workflows/csharp.yml`**
   - `test` job: `runs-on: macos-latest` → **`ubuntu-latest`**. Standard Ubuntu runners are 4 vCPU/16 GB and not subject to the documented macOS arm64 capacity constraint; standard public-repo runners are free/unlimited.
   - Added an explicit Linux rendering dependency step: `sudo apt-get update && sudo apt-get install -y libfontconfig1 fonts-dejavu-core` (needed by `libSkiaSharp.so` and the system-font fallback path in `Text.cs`).
   - Added PR-only concurrency:
     ```yaml
     concurrency:
       group: ${{ github.workflow }}-${{ github.event.pull_request.number || github.run_id }}
       cancel-in-progress: ${{ github.event_name == 'pull_request' }}
     ```
     This cancels superseded PR runs (including stale queued ones) without touching `main` pushes, tags/releases, or manual runs.
   - `release` job stays on `macos-latest` (the packaging script requires macOS tools and `osx-arm64`; it only runs on `v*` tags, never on PR/main runs). Tag release jobs can still hit the macOS pool; that is inherent to packaging a macOS app.
   - Existing headless env vars (`SDL_VIDEO_DRIVER=dummy`, `SDL_AUDIO_DRIVER=dummy`, `RACER_MUTE=1`) are unchanged.
2. **`csharp/src/Racer.Game/Racer.Game.csproj`**
   - Added Linux-only package reference:
     ```xml
     <PackageReference Include="SkiaSharp.NativeAssets.Linux" Version="4.159.0" Condition="$([MSBuild]::IsOSPlatform('Linux'))" />
     ```
     `SkiaSharp` 4.159.0 only pulls macOS/Win32 native assets, so Linux tests previously failed with `DllNotFoundException: libSkiaSharp`. The condition leaves macOS builds/releases untouched. `ppy.SDL3-CS` already ships `libSDL3.so` for linux-x64/arm64; tests do not initialize SDL.
   - Agent 2 also verified `SkiaSharp.NativeAssets.Linux.NoDependencies` 4.159.0 passes all 78 tests with no apt packages; we chose the regular Linux package plus the two apt packages to preserve real fontconfig/system-font fallback behavior (`Text.Measure("↑↓←→", ...)`, emoji fallback) rather than degrading `SKFontManager.Default.MatchCharacter`.
3. **`csharp/README.md`**
   - Documented the Linux CI and the two apt packages.

### Research reports and reconciliation

- `01-macos-runner-queue-research.md`: primary-source docs/annotations/community evidence for macOS arm64 capacity queueing.
- `02-linux-feasibility.md`: Docker experiments on Ubuntu 24.04 (arm64 and amd64); verified both Linux Skia package options pass 16/16, 38/38, 24/24. Final implementation uses Fix A (`NativeAssets.Linux` + apt) rather than the report's preferred Fix B; noted in the file.
- `03-run-history-evidence.md`: API-derived per-run/per-job timings across all 10 `csharp` runs and 27 Pages runs; contradicted the literal "always" claim while documenting the 900 s + 603 s outlier episode.
- `04-workflow-optimization-research.md`: runner/image mappings, concurrency semantics, action versions, and alternatives. Report says `ubuntu-latest` currently maps to Ubuntu 26.04 x64 (docs fetched 2026-12-19); our local container verification used Ubuntu 24.04 x64, and the PR's GitHub-hosted run will validate the actual current image. Action bumps (`checkout@v7`, `setup-dotnet@v6`) were deliberately left out of this minimal fix.
- `05-linux-toolchain-dependencies.md`: NuGet/ELF analysis showing `SkiaSharp.NativeAssets.Linux` needs `libfontconfig.so.1`, SDL Linux natives need only libc/libm, and no tests use macOS-only APIs.
- `06-diagnosis.md`: diagnosing-bugs loop, annotations, hypotheses/falsifiers, and ranked fixes; its "Linux split feasibility untested" limitation was resolved by agent 2 and parent verification.

## Verification performed

- Linux x64 container (`mcr.microsoft.com/dotnet/sdk:10.0-noble`, Ubuntu 24.04.5, SDK 10.0.405, `--platform linux/amd64`) on a clean copy of the final tree: `apt-get install -y libfontconfig1 fonts-dejavu-core`, `dotnet build csharp/Racer.sln -c Release` (0 warnings/errors), `dotnet test csharp/Racer.sln -c Release --no-build` → 16/16 `Racer.Tests`, 38/38 `Racer.Audio.Tests`, 24/24 `Racer.Game.Tests`.
- Local macOS build + tests with the conditional package (Linux package excluded): 16/16, 38/38, 24/24.
- `actionlint .github/workflows/csharp.yml` → pass.
- `python3 -m unittest discover -s tests` → 9 tests OK; `python3 tests/line_limit_check.py` → pass.
- CI dry-run on the PR will be the first actual GitHub-hosted `ubuntu-latest` run.

## Residual risks

- `ubuntu-latest` is a moving image (currently Ubuntu 26.04 per report 04; container test was 24.04). If the hosted run shows a discrepancy, pin `ubuntu-24.04` or adjust the apt packages.
- Ubuntu standard runners can still queue under account-wide concurrency or a platform incident, but they are not exposed to the documented macOS arm64 capacity shortage.
- Tag-triggered `release` jobs still need a macOS runner; if capacity stalls a tag run, re-run it once capacity is available (could be automated later with a bounded retry workflow).
- Paid larger runners are unavailable to this user-owned repo, and self-hosted runners are not recommended for public repos.
