# Checks and CI: summary and decision

2026-12-21. Two research agents wrote [01-github-actions.md](01-github-actions.md) and [02-dotnet-and-local-checks.md](02-dotnet-and-local-checks.md). Every hash, version and count used here was checked again against its source or this repository.

## What was wrong

- The workflow took 6.5 minutes, 339 seconds of it one `dotnet test` run on a single core. Three tests that walk every car were 97 of the 117 seconds the game tests took on a Mac.
- The Python tests, the 1,000-line limit and the data checks (`car_fit.py --check`, `sanitize_car_names.py --check`) were never run by CI.
- A pull request that touched only docs ran nothing at all.
- Both actions in use were built for Node 20, which GitHub removed on 2026-09-23, and were followed by a movable tag.
- The macOS package was only ever built when a release tag was pushed.
- There was no single local command, and nothing drew the screens except by hand.

## What changed

- `tools/check.sh` is the one command, locally and in CI: `lint`, `test`, `screens`, or everything.
- The three slow tests use every core. The renderer's scratch buffers became per-thread to allow it. The slowest draws each option coarsely first and in full detail only when that does not settle it.
- Scripted runs draw only the frames that are looked at, and the city is no longer drawn behind the garage, dealer and shops.
- `--shots` fails on a blank frame, a control outside the window, or two controls on top of each other. CI draws all 45 screens at four window shapes and keeps the pictures for two weeks.
- The workflow runs on every pull request, with actions pinned by hash, a read-only token, time limits, and a final `ci` job that fails if any other job did.
- The macOS package is built on Linux, on every pull request and every push to `main`. See [Packaging without a Mac](#packaging-without-a-mac).

## Making it faster

A second pass the same day. The first version took between 2:04 and 3:06 on pull requests.

| | Before | After |
| --- | ---: | ---: |
| CI, start to `ci` passing | 2:04 to 3:06 | 1:32 to 1:42 |
| Wait for a Mac after a merge | about 5 minutes | none |
| Everything on an 18-core Mac | 27 s | 13 to 17 s |

- **Four jobs share the work.** `parts`, `looks`, `rest` and `screens` run side by side. `rest` is defined as whatever the other two leave out, so a new test always runs, and a suite that finds no tests now fails.
- **Less garbage.** A set of rims fills almost a megabyte, and each one was built in fresh lists. Part builders now reuse them.
- **Nothing is drawn twice.** Scenery is baked once per process, and scripted runs draw the menus only on frames that are looked at. On a small machine one process draws all five scenes, so the game is compiled once and not five times.
- **PNG files are compressed lightly.** Full effort was almost half of the capture time.
- **400 MB of Windows binaries are no longer downloaded.** SkiaSharp asks for them, and `PrunePackageReference` leaves them out.
- **Each job builds only what it runs.** The code analyzers run once, in `rest`, which builds everything.

Every part, and 2,000 car pictures, came out byte for byte the same before and after. So did the 180 screens, apart from the turntable angle in the dealer.

Tried and dropped: a NuGet cache took 2 to 4 seconds to restore and saved 3 to 5; workstation garbage collection and other compiler settings made no difference; so did skipping pixels outside each triangle.

## Packaging without a Mac

Mac runners have had [long queues](../ci-runner-wait/00-summary-and-decision.md). First the package was built on a Mac after every merge, which left the commit yellow for about five minutes. Then only when the packaging changed, and on one such push GitHub found no Mac in 15 minutes and cancelled the job. Now a Mac is not needed at all:

- .NET builds for `osx-arm64` on Linux.
- `rcodesign`, pinned by version and checksum, signs the app. It cannot seal loose `.dll` files next to the executable: `codesign` rejects the result. Publishing as a single file leaves only the executable and two libraries there.
- Pillow writes the icon.

The script does the same on a Mac, so a local build tests the same steps. Only starting the game needs a Mac. `try-on-mac` does that after a release or on request, and nothing waits for it.

One trap: `codesign` takes a path that starts with a digit, such as `2-5 Racer.app`, for a process number and says "No such process". Write `./2-5 Racer.app`.

## Tools added

| Tool | Why |
| --- | --- |
| `dotnet format whitespace` with `.editorconfig` | One layout for the C#. It keeps the dense one-line style already used here. |
| Ruff, lint only | Found a repeated dictionary key and an unused loop variable. |
| ShellCheck 0.12 | Found three pipelines in the packaging script that could fail at random under `pipefail`. |
| actionlint and zizmor | Catch workflow mistakes and unsafe settings. zizmor found six in the old workflow. |
| Dependabot | Monthly grouped updates for actions, NuGet and `tools/requirements.txt`. |
| `global.json` | Stops a future .NET 11 install from changing the build. |

## Looked at and left out

| Tool | Why not |
| --- | --- |
| xUnit v3 / Microsoft.Testing.Platform | A migration with no gain here; built-in sharding is unreleased. |
| NuGet lock files and caching | The Linux-only Skia package makes one lock file fail on the other system (`NU1004`), and restoring a cache took as long as the download it replaces. |
| Pixel comparison against saved screenshots | Text and edges differ between macOS and Linux, so it would need tuning forever. |
| Coverage | No decision here depends on it. The two unused `coverlet.collector` references were removed. |
| Ruff format, typos, gitleaks | Fifteen files of churn; only false alarms; GitHub push protection is already on. |
| Build attestations | Nobody verifies them for this game yet. |

## Left to the owner

No rule on `main` requires these checks. To turn that on: Settings, Rules, New branch ruleset, target the default branch, require the status check `ci`.
