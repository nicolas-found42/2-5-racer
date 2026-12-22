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
- The macOS package is built on every push to `main`, never on pull requests: Mac runners have had [long queues](../ci-runner-wait/00-summary-and-decision.md).

Measured on the pull request: 3 minutes 6 seconds from start to finish (tests 2:45, screens 1:13, lint 0:31). Everything takes 23 seconds on an 18-core Mac. The car tests take the longest, 2:01. Moving them to a job of their own would save under a minute, and a list of suites in the workflow could quietly miss a new one.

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
| NuGet lock files and caching | The Linux-only Skia package makes one lock file fail on the other system (`NU1004`), and restore is a small part of a 26-second build. |
| Pixel comparison against saved screenshots | Text and edges differ between macOS and Linux, so it would need tuning forever. |
| Coverage | No decision here depends on it. The two unused `coverlet.collector` references were removed. |
| Ruff format, typos, gitleaks | Fifteen files of churn; only false alarms; GitHub push protection is already on. |
| Build attestations | Nobody verifies them for this game yet. |

## Left to the owner

No rule on `main` requires these checks. To turn that on: Settings, Rules, New branch ruleset, target the default branch, require the status check `ci`.
