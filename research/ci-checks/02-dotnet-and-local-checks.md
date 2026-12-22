# .NET test and local-check tooling

> **Corrected after checking against the repository (2026-12-21).** Read [00-summary-and-decision.md](00-summary-and-decision.md) for what was adopted. The proposed script and workflow below were not used as written: running the game tests in four shards does not help while three tests take 97 of 117 seconds.

**Researched 2026-12-21.** Scope: this repository's C#/.NET 10 test setup (`xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4, `Microsoft.NET.Test.Sdk` 17.14.1, SDK 10.0.404), the C# screenshot runner, and local/CI checks for the Python tools.

**Method.** The repository was read-only during this research; I did not build, test, or format it. Claims marked **[sample]** or **[copy]** were run in a throwaway directory under the approved temp folder. Claims marked **[read]** come only from the linked primary source. Every URL below was fetched on **2026-12-21**. Measured facts from the parent brief (90 Game tests = 104 s locally, 28 Core tests < 1 s, 38 Audio tests = 1 s, 339 s on the 4-vCPU CI runner; class-filtered Game test processes work) are taken as given and were not re-measured.

---

## Recommendation

1. **Keep xUnit 2.9.3 on VSTest for now; do not migrate to xUnit v3 / Microsoft.Testing.Platform yet.** The immediate goal is a faster, bounded run. That is achieved with class-filtered test processes under VSTest, which already has built-in hang dumps and TRX. The current stable MTP line (2.5.3) has no built-in sharding; `--shard-count` is listed only under unreleased MTP 3.0.0, and `xunit.v3` 4.0.4 depends on MTP 2.5.3 (not 3.0). Migration would also change package names, make test projects executables, change the parallelization attribute, and opt out of MTP telemetry, while buying little for this repo. Revisit when MTP 3.0 and xUnit's sharding support ship (or when VSTest is actually removed).
2. **One command: a plain `tools/check.sh` with a fast mode and a full/`--ci` mode.** CI calls the same script with `--ci`. The full mode builds once, verifies whitespace formatting, then launches six headless test processes: Core, Audio, and four class-filtered shards of `Racer.Game.Tests`. Every existing test runs on every run. The fast mode is for `pre-commit`: whitespace check, 1,000-line limit, Python unittests, Ruff (`E9`/`F` only, pinned), and ShellCheck.
3. **Hooks: `git config core.hooksPath .githooks` with two tiny tracked hook scripts.** Pre-commit runs `tools/check.sh --fast`; pre-push runs the full `tools/check.sh`. No `just`, Lefthook, prek, or pre-commit dependency is needed for one maintainer. `just` is optional sugar if already installed.
4. **CI:** add `astral-sh/setup-uv@v10.4.2` (for pinned `uvx ruff@0.17.8`), install `shellcheck` alongside the existing Linux rendering packages, and replace the separate Build/Test steps with `tools/check.sh --ci`. Add `timeout-minutes: 5` to the test job. Target wall time is under 2.5 min, but **the actual shard balance and CI time are not measured here**.
5. **Config to add:** root `global.json` (SDK 10.0.100, `rollForward: latestFeature`, no prerelease), CI-only `ContinuousIntegrationBuild` + `TreatWarningsAsErrors` in `csharp/Directory.Build.props`, minimal `.editorconfig`, `ruff.toml`, `tools/check.sh`, `.githooks/{pre-commit,pre-push}`, and the workflow update below. **Do not add** NuGet lock files (the Linux-conditional `SkiaSharp.NativeAssets.Linux` reference makes one lock file fail on the other OS; verified below), central package management, coverage collection, golden-image screenshot tests, typos, or gitleaks. Remove the two unused `coverlet.collector` references and fix the duplicate `'gto'` dictionary key Ruff finds in `tools/sanitize_car_names.py`.
6. **Screenshots:** does not pay as a pixel-golden regression suite across macOS arm64 and Linux x64. Keep `--shots` as a manual/visual tool. If automation is wanted later, add only a cheap structural smoke check (files exist, PNG decodes, expected dimensions, not blank), not byte/pixel goldens and not Verify.
7. **Coverage:** does not earn a place for this solo game project. No coverage gate; remove the unused collector references.

### Exact files

**`global.json`** (root; add `"test": { "runner": "Microsoft.Testing.Platform" }` only if the migration is done later):

```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestFeature",
    "allowPrerelease": false
  }
}
```

**`csharp/Directory.Build.props`** (replace existing contents):

```xml
<Project>
  <PropertyGroup>
    <Version>1.0.0</Version>
    <Company>found42</Company>
    <Product>2-5 Racer</Product>
    <ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>
    <TreatWarningsAsErrors Condition="'$(CI)' == 'true'">true</TreatWarningsAsErrors>
  </PropertyGroup>
</Project>
```

**`.editorconfig`** (root, minimal; tested logic on a sample, not against this repo):

```ini
root = true

[*]
charset = utf-8
end_of_line = lf
insert_final_newline = true
trim_trailing_whitespace = true

[*.cs]
indent_style = space
indent_size = 4
csharp_new_line_before_open_brace = all
```

**`ruff.toml`** (root; only bug-level rules, not style):

```toml
[lint]
select = ["E9", "F"]
```

**`tools/check.sh`** (make executable: `chmod +x tools/check.sh`. Tested only with `bash -n` and ShellCheck on a temp copy, not executed in this repo):

```bash
#!/usr/bin/env bash
# One local/CI check entry point.
# Usage: tools/check.sh [--fast|--ci]
#   (default)  full local checks
#   --ci       full checks with CI=true (warnings as errors)
#   --fast     pre-commit checks; no .NET build or tests
set -euo pipefail

root=$(CDPATH='' cd -- "$(dirname -- "$0")/.." && pwd)
cd "$root"

fast=0
case "${1:-}" in
  "") ;;
  --fast) fast=1 ;;
  --ci) export CI=true ContinuousIntegrationBuild=true ;;
  *) echo "usage: tools/check.sh [--fast|--ci]" >&2; exit 2 ;;
esac

export SDL_VIDEO_DRIVER=dummy SDL_AUDIO_DRIVER=dummy RACER_MUTE=1
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
export TESTINGPLATFORM_TELEMETRY_OPTOUT=1
ruff_version=0.17.8

echo "== git whitespace"
git diff --cached --check
git diff --check

echo "== Python line limit, unit tests, lint"
python3 tests/line_limit_check.py
python3 -m unittest discover -s tests
uvx "ruff@$ruff_version" check --no-cache tools tests

echo "== shellcheck"
shellcheck tools/*.sh

if [ "$fast" -eq 1 ]; then
  echo "fast checks passed"
  exit 0
fi

echo "== .NET build (Release)"
dotnet build csharp/Racer.sln -c Release --nologo

echo "== .NET whitespace format check"
dotnet format whitespace csharp/Racer.sln --verify-no-changes --no-restore

results="${TMPDIR:-/tmp}/racer-check-$$"
mkdir -p "$results"
pids=()
names=()

start_test() {
  local name="$1" project="$2" filter="${3:-}" log
  log="$results/$name.log"
  local args=(test "$project" -c Release --no-build --no-restore --nologo
    --blame-hang-timeout 2m --blame-hang-dump-type mini
    --logger "trx;LogFileName=$name.trx" --results-directory "$results/$name")
  if [ -n "$filter" ]; then args+=(--filter "$filter"); fi
  dotnet "${args[@]}" >"$log" 2>&1 &
  pids+=("$!")
  names+=("$name")
}

echo "== .NET tests (6 processes: Core, Audio, 4 Game class shards)"
start_test core-tests csharp/tests/Racer.Tests/Racer.Tests.csproj
start_test audio-tests csharp/tests/Racer.Audio.Tests/Racer.Audio.Tests.csproj
start_test game-menus csharp/tests/Racer.Game.Tests/Racer.Game.Tests.csproj \
  "FullyQualifiedName~Racer.Game.Tests.MenuFlowTests"
start_test game-render csharp/tests/Racer.Game.Tests/Racer.Game.Tests.csproj \
  "FullyQualifiedName~Racer.Game.Tests.RenderTests|FullyQualifiedName~Racer.Game.Tests.WorkbenchTests|FullyQualifiedName~Racer.Game.Tests.DetailTests"
start_test game-customize csharp/tests/Racer.Game.Tests/Racer.Game.Tests.csproj \
  "FullyQualifiedName~Racer.Game.Tests.CustomizeTests"
start_test game-parts csharp/tests/Racer.Game.Tests/Racer.Game.Tests.csproj \
  "FullyQualifiedName~Racer.Game.Tests.LiveryTests|FullyQualifiedName~Racer.Game.Tests.EffectsTests|FullyQualifiedName~Racer.Game.Tests.ExtrasTests|FullyQualifiedName~Racer.Game.Tests.HoodAndWheelTests|FullyQualifiedName~Racer.Game.Tests.WheelArchTests"

failed=0
i=0
while [ "$i" -lt "${#pids[@]}" ]; do
  if ! wait "${pids[$i]}"; then
    failed=1
    echo "FAILED: ${names[$i]}" >&2
  fi
  sed "s/^/[${names[$i]}] /" "$results/${names[$i]}.log"
  i=$((i + 1))
done

if [ "$failed" -ne 0 ]; then
  echo "FAILED; logs, TRX files and hang dumps kept in $results" >&2
  exit 1
fi
rm -rf "$results"
echo "all checks passed"
```

> Shard membership is a starting point, not a measured balance: each Game test class appears exactly once. Rebalance if per-class times show a hot shard. The `2m` per-test hang timeout is also a starting value; tune it to the slowest legitimate test.

**`.githooks/pre-commit`** (executable):

```sh
#!/bin/sh
set -eu
root=$(git rev-parse --show-toplevel)
exec "$root/tools/check.sh" --fast
```

**`.githooks/pre-push`** (executable; full local run, about 1 min target):

```sh
#!/bin/sh
set -eu
root=$(git rev-parse --show-toplevel)
exec "$root/tools/check.sh"
```

Enable once per clone:

```sh
git config core.hooksPath .githooks
```

**`.github/workflows/csharp.yml`** (test job portion; keep the existing `release` job unchanged):

```yaml
on:
  pull_request:
    paths:
      - 'csharp/**'
      - 'tools/**'
      - 'tests/**'
      - 'data/**'
      - '.github/workflows/csharp.yml'
      - 'global.json'
      - '.editorconfig'
      - 'ruff.toml'
      - '.githooks/**'
  push:
    branches: [main]
    tags: ['v*']
  workflow_dispatch:
```

```yaml
jobs:
  test:
    runs-on: ubuntu-latest
    timeout-minutes: 5
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'
      - uses: astral-sh/setup-uv@v10.4.2
      - name: Install Linux rendering dependencies
        run: sudo apt-get update && sudo apt-get install -y libfontconfig1 fonts-dejavu-core shellcheck
      - name: Check
        run: tools/check.sh --ci
```

Keep the existing top-level `env` (`SDL_VIDEO_DRIVER=dummy`, `SDL_AUDIO_DRIVER=dummy`, `RACER_MUTE: '1'`, `DOTNET_NOLOGO`, `DOTNET_CLI_TELEMETRY_OPTOUT`); the script sets the same values so local runs match.

Before enabling the Ruff gate, delete the duplicate `'gto': 'GTO'` entry at `tools/sanitize_car_names.py:124` (it already exists at line 92 with the same value), and remove the two `coverlet.collector` `PackageReference`s from `csharp/tests/Racer.Tests/Racer.Tests.csproj` and `csharp/tests/Racer.Audio.Tests/Racer.Audio.Tests.csproj`. Also plan for the first `dotnet format whitespace` / CI run: repo-wide formatting and warning cleanliness were not checked here.

---

## Findings

### 1. xUnit v3 and Microsoft.Testing.Platform on .NET 10

**Current versions (NuGet API, 2026-12-21).** `xunit.v3` **4.0.4** (latest stable; `xunit.v3.mtp-v2` also 4.0.4; `xunit` v2 remains 2.9.3), `xunit.runner.visualstudio` **4.0.2**, `Microsoft.Testing.Platform` and its HangDump/CrashDump/TrxReport/Telemetry extensions **2.5.3**, `Microsoft.Testing.Extensions.CodeCoverage` **18.12.0**. **[read]** <https://api.nuget.org/v3-flatcontainer/xunit.v3/index.json>, <https://api.nuget.org/v3-flatcontainer/xunit.runner.visualstudio/index.json>, <https://api.nuget.org/v3-flatcontainer/microsoft.testing.platform/index.json>, <https://api.nuget.org/v3-flatcontainer/microsoft.testing.extensions.hangdump/index.json>, <https://api.nuget.org/v3-flatcontainer/microsoft.testing.extensions.trxreport/index.json>, <https://api.nuget.org/v3-flatcontainer/microsoft.testing.extensions.codecoverage/index.json> (all fetched 2026-12-21).

**What migration from 2.9.3 involves here.** xUnit v3 test projects are standalone executables: set `<OutputType>Exe</OutputType>`, replace `xunit` with `xunit.v3`, and (for MTP-only) drop `Microsoft.NET.Test.Sdk` and `xunit.runner.visualstudio`; xUnit recommends keeping the VSTest packages temporarily only while some developer environment still uses VSTest. Assertions are largely a superset; `async void` tests fail fast and `IAsyncLifetime` changes to `ValueTask` (none of these appear in this repo's test files from inspection). **[read]** <https://xunit.net/docs/getting-started/v3/migration>, <https://xunit.net/docs/getting-started/v3/microsoft-testing-platform> (2026-12-21).

**Config that changes if migrating.**
- Microsoft's migration guide says add `<UseMicrosoftTestingPlatformRunner>true</UseMicrosoftTestingPlatformRunner>` (typically in `Directory.Build.props`) and, for .NET 10, put `"test": { "runner": "Microsoft.Testing.Platform" }` in `global.json`; the extra `--` is not needed in MTP mode. xUnit v3 4.x defaults to MTP v2 (MTP v1 support removed). **[read]** <https://learn.microsoft.com/en-us/dotnet/core/testing/migrating-vstest-microsoft-testing-platform>, <https://xunit.net/releases/v3/4.0.0>, <https://learn.microsoft.com/en-us/dotnet/core/tools/global-json> (2026-12-21).
- `csharp/tests/Racer.Game.Tests/AssemblyInfo.cs` uses `[assembly: CollectionBehavior(DisableTestParallelization = true)]`. In xUnit v3 4.0 those `CollectionBehavior` properties are obsolete and un-callable; the replacement is `[assembly: Parallelization(Mode = ParallelMode.None)]` (v3 4.0 also adds an `All` parallel mode; in-process parallelism still cannot be used while the renderer/text caches are single-threaded statics). **[read]** <https://xunit.net/releases/v3/4.0.0>, <https://xunit.net/docs/running-tests-in-parallel> (2026-12-21).
- xUnit packages from 3.2.0 include `Microsoft.Testing.Extensions.Telemetry`; opt out with `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` (already included in the proposed script env). **[read]** <https://xunit.net/docs/getting-started/v3/microsoft-testing-platform> (2026-12-21).
- `--filter-class` is an xUnit MTP filter (repeatable / multiple values in one switch); under VSTest today the equivalent is `--filter "FullyQualifiedName~..."`, which the brief says already works for class splitting. **[read]** <https://xunit.net/docs/getting-started/v3/microsoft-testing-platform>, <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest> (2026-12-21).

**What MTP buys, honestly.**
- **Startup:** Microsoft describes MTP as "more lightweight and faster than VSTest"; the gain is per test application startup, not the 100+ s of test work. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest> (2026-12-21).
- **Reports:** TRX under VSTest is built in (`--logger "trx;..."`). Under MTP, `--report-trx` requires referencing the `Microsoft.Testing.Extensions.TrxReport` package; MTP also offers opt-in GitHub Actions/Azure DevOps/HTML/JUnit/CTRF extensions, each its own package. Not a reason to migrate for this repo. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/testing/migrating-vstest-microsoft-testing-platform>, <https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-test-reports> (2026-12-21).
- **Hang/crash dumps:** VSTest has `--blame-hang-timeout`, `--blame-hang-dump-type`, `--blame-crash` built in. MTP instead requires `Microsoft.Testing.Extensions.HangDump`/`CrashDump` packages and `--hangdump`/`--hangdump-timeout`/`--crashdump`. So MTP is not needed to get hang protection. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest>, <https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-crash-hang-dumps>, <https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-cli-options> (2026-12-21).
- **Built-in sharding/partitioning:** **not in any stable release as of 2026-12-21.** The MTP CLI options reference (updated 2026-11-06) lists no shard option; stable MTP is 2.5.3. The testfx changelog lists `--shard-count N` under `[3.0.0] - Unreleased`, and the sharding issue was closed on 2026-11-30 pointing to that PR plus MSTest's own `--partition` selector. The `xunit.v3` 4.0.4 nuspec depends on `Microsoft.Testing.Platform` **2.5.3** (via `xunit.v3.core.mtp-v2` 4.0.4), so a migration gets the current stable MTP 2.5.3 but still not MTP 3.0's unreleased `--shard-count`. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-cli-options>, <https://github.com/microsoft/testfx/blob/main/docs/Changelog-Platform.md>, <https://github.com/microsoft/testfx/issues/4068>, <https://api.nuget.org/v3-flatcontainer/xunit.v3.core.mtp-v2/4.0.4/xunit.v3.core.mtp-v2.nuspec>, <https://api.nuget.org/v3-flatcontainer/microsoft.testing.platform/index.json> (2026-12-21).
- **Running test classes in parallel processes from one project:** no built-in switch today. The practical method is what this repo already knows works: launch several test-process invocations from a script, each filtered to a disjoint set of classes (`--filter "FullyQualifiedName~..."` under VSTest, or `--filter-class` under MTP/xUnit v3). xUnit's `ParallelMode.All` is in-process test parallelism, not process sharding. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-cli-options>, <https://xunit.net/docs/running-tests-in-parallel> (2026-12-21); **[given]** class-filter process splitting works in this repo.

**Verdict: not worth doing now.** It is a moderate migration with no sharding payoff today, and VSTest already covers the needed hang diagnostics and TRX. If the project later wants MTP, the migration is bounded: set `OutputType` to `Exe`, use `xunit.v3` 4.0.4 (or `xunit.v3.mtp-v2` 4.0.4 explicitly), add `UseMicrosoftTestingPlatformRunner=true` and `"test": {"runner": "Microsoft.Testing.Platform"}` in `global.json`, switch the assembly attribute to `[assembly: Parallelization(Mode = ParallelMode.None)]`, replace the VSTest filter with `--filter-class`, and add the HangDump/TrxReport packages only if you want dumps/TRX under MTP. Not run here; migration steps are **[read]** from the sources above.

### 2. Hang protection and diagnostics under VSTest today

- `dotnet test --blame-hang-timeout <TIMESPAN>` is a **per-test** timeout; on timeout, VSTest triggers a dump and terminates the test host and all child processes. It implies `--blame` and `--blame-hang`. For xUnit the timer is renewed after every test case. Supported on macOS with `net5.0`+. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest> (2026-12-21).
- `--blame-hang-dump-type full|mini|none` controls the dump; `none` terminates the host without a dump. `--blame-crash` and `--blame` (sequence file, crash ordering, no dump) also exist. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest> (2026-12-21).
- TRX is built into VSTest, no package: `--logger "trx;LogFileName=name.trx"` and `--results-directory <dir>`; with sharded processes use a separate results directory per shard so filenames don't collide. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest> (2026-12-21).
- `.runsettings`: `<RunConfiguration><TestSessionTimeout>ms</TestSessionTimeout></RunConfiguration>` cancels the whole test session after the millisecond limit (0 = infinite); the blame collector supports `<CollectDumpOnTestSessionHang TestTimeout="..." HangDumpType="full|mini|none" />` and `<CollectDump .../>`. **[read]** <https://github.com/microsoft/vstest/blob/main/docs/configure.md>, <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest> (2026-12-21).

Optional `.runsettings` if you prefer session-level protection over CLI flags (not run here; exact element names are from the docs):

```xml
<?xml version="1.0" encoding="utf-8"?>
<RunSettings>
  <RunConfiguration>
    <TestSessionTimeout>240000</TestSessionTimeout>
  </RunConfiguration>
  <DataCollectionRunSettings>
    <DataCollectors>
      <DataCollector friendlyName="blame" enabled="true">
        <Configuration>
          <CollectDumpOnTestSessionHang TestTimeout="2m" HangDumpType="mini" />
        </Configuration>
      </DataCollector>
    </DataCollectors>
  </DataCollectionRunSettings>
</RunSettings>
```

The proposed script uses CLI flags instead (`--blame-hang-timeout 2m --blame-hang-dump-type mini --logger "trx;..." --results-directory ...`) so each shard is protected independently and the command line stays visible. The 2m value is a starting point; tune it to the slowest real test and keep the job's `timeout-minutes` as the outer guard. **[not run]**

### 3. `dotnet format --verify-no-changes`

- Subcommands: `whitespace`, `style`, `analyzers`; without one, `dotnet format` runs all. `--verify-no-changes` exits nonzero if changes are needed. Preferences come from `.editorconfig` if present, otherwise defaults; the docs warn it may restore, compile, and run analyzers, and `--no-restore` skips implicit restore. The exit code is documented only as "non zero". **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-format> (2026-12-21).
- **Sample results [sample]** (throwaway `net10.0` console project, SDK 10.0.404 on macOS arm64, no packages):
  - Unspaced dense code (`public int One(){int a=1;int b=2;return a+b;}`, one-line `if`/`for` blocks): `dotnet format whitespace` **rewrote spacing and layout** (`int a = 1; int b = 2; return a + b;`), added a blank line after the file-scoped namespace, and moved the type's brace to its own line. It **did not split multi-statement method bodies or single-line `if`/`for` blocks onto separate lines** — they stayed one-line with normalized spaces. This held both with no `.editorconfig` and with `csharp_new_line_before_open_brace = all`.
  - Already-spaced repo-style dense code (multiple statements and one-line blocks on one line): formatter changed only the missing blank line after `namespace`; dense lines were preserved.
  - `--verify-no-changes` exit code was **2** when changes were needed; applying changes exited 0. A verify run on the tiny sample took **1.20 s** wall (`/usr/bin/time`), with `--no-restore` and no packages.
  - Formatting the repo itself was not run; whether the existing tree already passes and what it costs on the six-project solution are **not verified**.
- **Verdict:** `whitespace` is compatible with dense one-line `Ui/` code *once spacing is already normalized*, so it can be a cheap gate; do not use default `dotnet format` or `style`/`analyzers` fixers in the check (more churn, needs rule configuration). Run `dotnet format whitespace csharp/Racer.sln` once locally and inspect the diff before turning on `--verify-no-changes`; the proposed `.editorconfig` is minimal and its only non-default C# formatting option is the tested `csharp_new_line_before_open_brace = all`.

### 4. Analyzer settings and NuGet audit defaults in .NET 10

Measured on a tiny `net10.0` sample with SDK 10.0.404 (`dotnet msbuild -getProperty:...`) **[sample]**:

| Property | Default measured | Notes |
| --- | --- | --- |
| `EnableNETAnalyzers` | `true` | Already on for net10.0; no need to set |
| `AnalysisLevel` | `latest` | `EffectiveAnalysisLevel` = `10.0` (matches TFM) |
| `AnalysisMode` | empty (default mode) | Only default rules; no need to set |
| `EnforceCodeStyleInBuild` | `false` | IDE style analyzers stay out of command-line build |
| `NuGetAudit` | `true` | Audit already runs on restore |
| `NuGetAuditMode` | `all` | Audits direct + transitive for net10.0+ |
| `NuGetAuditLevel` | `low` | Lowest severity reported |
| `RestoreEnablePackagePruning` | `true` | .NET 10 default for net10.0 |
| `ContinuousIntegrationBuild` | empty | **not auto-set** by SDK with `CI=true` / `GITHUB_ACTIONS=true` in this sample |
| `TreatWarningsAsErrors` | `false` | Set only for CI |

Sources **[read]**: code analysis is enabled by default for .NET 5+; `AnalysisMode` default/`Recommended`/`All` semantics and `AnalysisLevel` defaults — <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview>, <https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/configuration-options>, <https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props> (2026-12-21). `ContinuousIntegrationBuild` indicates a CI build — <https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props> (2026-12-21). NuGet audit defaults (`NuGetAudit=true`, `NuGetAuditLevel=low`, `NuGetAuditMode=all` for net10.0+) and warning codes NU1900–NU1905 — <https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages> (2026-12-21).

**What earns its keep:** only `ContinuousIntegrationBuild=true` and `TreatWarningsAsErrors=true` under `Condition="'$(CI)' == 'true'"`. Leave `EnableNETAnalyzers`, `AnalysisLevel`, `AnalysisMode`, `NuGetAudit`, `NuGetAuditMode` at defaults; do not set `EnforceCodeStyleInBuild`. Note two consequences: (a) the repo's warning count with warnings-as-errors is unknown until CI runs; (b) NuGet audit warnings (NU1901–NU1904) become errors under `TreatWarningsAsErrors` per NuGet docs, so a new advisory will fail CI. That is acceptable here, or add `<WarningsNotAsErrors>$(WarningsNotAsErrors);NU1901;NU1902;NU1903;NU1904</WarningsNotAsErrors>` if advisories should stay non-blocking. **[read]** <https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages> (2026-12-21).

### 5. `global.json`, NuGet lock files, central package management

- **`global.json`:** docs give the exact idiomatic example `version: "10.0.100"`, `rollForward: "latestFeature"`, which selects the highest installed feature band/patch within 10.0 ≥ 10.0.100 (e.g. 10.0.404) and fails on another major/minor. If `rollForward` is omitted, the default is `patch` (does not roll across feature bands). Set `allowPrerelease: false` because outside Visual Studio the default is `true`. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/global-json> (2026-12-21). This matches `actions/setup-dotnet` with `dotnet-version: '10.0.x'` (existing workflow). Caveat from the same docs: with package lock files, `rollForward: disable` is recommended to keep SDK and implicit package graph in lockstep — another reason not to take on lock files casually. **[read]** (same URL).
- **NuGet lock files with the OS-conditional Linux package: verified failure.** The repo's `Racer.Game.csproj` references `SkiaSharp` and `SkiaSharp.NativeAssets.macOS` unconditionally and `SkiaSharp.NativeAssets.Linux` only when `IsOSPlatform('Linux')`. **[sample]** with `SkiaSharp` 4.159.0, macOS native unconditional, Linux native conditioned on a property: generating `packages.lock.json` on "macOS" (Linux condition false) and then running `dotnet restore --locked-mode` with the Linux condition true failed with **exit 1, `NU1004`** ("package references have changed ... lock file is inconsistent"). Generating the lock on "Linux" (Linux native present) and restoring locked with the condition false **also failed with `NU1004`** in the other direction. So a single lock file cannot be used on both OSes with this conditional reference. **[sample]** (same package versions/conditions as repo, minus the game code).
  - Workarounds if lock files are ever required: per-OS lock files via OS-conditioned `NuGetLockFilePath` (tested on a sample: on macOS with `IsOSPlatform('OSX')` restore wrote `packages.macos.lock.json` instead of `packages.lock.json` **[sample]**; `NuGetLockFilePath` semantics are documented at <https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files>, fetched 2026-12-21), or making the Linux package unconditional so both OSes share one graph. Both add upkeep. **Recommendation: skip lock files.** Versions are exact, non-floating PackageReferences; the game project has only four direct package IDs; the principal benefit (freezing resolution) is small relative to the OS lock-file trap and the `rollForward` coupling. **[read]** lock behavior/locked mode: <https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files> (2026-12-21).
- **Central Package Management (CPM):** `Directory.Packages.props` + `<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`, `<PackageVersion>` items, `<PackageReference>` without `Version`; also supports transitive pinning. **[read]** <https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management> (2026-12-21). For six projects (three test projects + Game referencing packages; Core/Audio none) and exact versions already aligned, CPM does not remove meaningful work and adds indirection. **Skip CPM for now**; reconsider if package count or project count grows. It does not fix the OS-conditional graph issue.

### 6. Screenshot regression for `--shots` PNGs

Facts from the repo: `Shots.cs` renders all five scene groups (`menus`, `garage`, `bench`, `dealer`, `race`) to PNGs headlessly, each scene in its own `Shots` instance, with embedded fonts and Linux system font fallback (`libfontconfig1`, `fonts-dejavu-core` in CI) and SkiaSharp 4.159 on both macOS arm64 and Linux x64. There are no committed screenshot goldens; `--shots` is a CLI tool.

- **Verify** (NuGet `Verify.XunitV3` **33.9.4**; fetched 2026-12-21 from <https://api.nuget.org/v3-flatcontainer/verify.xunitv3/index.json>): Verify now has a built-in opt-in **PNG SSIM comparer** (`VerifierSettings.UseSsimForPng()`, default threshold 0.98) explicitly intended for images that differ slightly from anti-aliasing, font hinting, or platform-specific rasterization — exactly the cross-OS issue here. **[read]** <https://github.com/VerifyTests/Verify/blob/main/docs/comparer.md> (2026-12-21). It also supports `UniqueForOSPlatform()` naming. **[read]** <https://github.com/VerifyTests/Verify/blob/main/docs/naming.md> (2026-12-21). **But** from v33 (every release after 2026-09-01) Verify participates in the Open Source Maintenance Fee: revenue-generating organizations ≥ US$10k/year and government agencies must pay; individuals and non-revenue open-source projects are exempt **but** must declare a time-bounded exemption in the build via SponsorCheck (at most 12 months ahead), or the build fails with SC021; see the maintenance-fee docs. **[read]** <https://github.com/VerifyTests/Verify/blob/main/docs/maintenance-fee.md> (2026-12-21). That is a recurring build-policy chore and a new dependency/binary check, conflicting with "free, minimal upkeep for one maintainer". **Reject Verify here**, even though its SSIM feature is technically a good fit.
- **Plain SkiaSharp pixel diff:** no new dependency, but pixel-exact comparison has the same cross-platform anti-aliasing/font-hinting instability (Verify's docs explicitly call out those sources of difference, **[read]** same comparer URL), so it would need thresholds/tolerance and baseline management written and tuned in-repo. Not worth it.
- **Structural checks:** cheap and stable across OSes if you later want automation: assert expected PNG filenames, PNG decode, expected pixel dimensions (`--size` × `--dpr`), non-blank/non-transparent coverage, maybe horizontal/vertical color distribution or a few semantic invariants. But this only catches gross breakage — likely already caught by `Shots.Run` exiting nonzero and existing renderer/UI tests — and adds runtime to every run (`--shots` was not timed here). **Recommendation: no golden-image suite; keep `--shots` manual for visual review.** If wanted later, add one structural smoke test, no Verify, no golden files. The actual cross-OS pixel difference was not measured in this research; the risk is documented by Verify and by the differing font stacks.

### 7. Coverage: coverlet / Microsoft.Testing.Extensions.CodeCoverage

- Existing state: `coverlet.collector` 6.0.4 is referenced in `Racer.Tests` and `Racer.Audio.Tests`, not in `Racer.Game.Tests`; the workflow never passes `--collect` or `--coverage`, so those references collect nothing. Latest NuGet `coverlet.collector` is **10.1.1**; `Microsoft.Testing.Extensions.CodeCoverage` is **18.12.0** (NuGet API, fetched 2026-12-21: <https://api.nuget.org/v3-flatcontainer/coverlet.collector/index.json>, <https://api.nuget.org/v3-flatcontainer/microsoft.testing.extensions.codecoverage/index.json>).
- VSTest coverage with Coverlet is `--collect:"XPlat Code Coverage"`. Under MTP, Coverlet's standard collector experience is not supported; Microsoft's extension uses `--coverage` and the `Microsoft.Testing.Extensions.CodeCoverage` package (closed-source, free-to-use license per docs), or `coverlet.MTP` provides `--coverlet`. **[read]** <https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-vstest>, <https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-code-coverage>, <https://xunit.net/docs/getting-started/v3/code-coverage-with-mtp> (2026-12-21).
- **Verdict: does not earn a place for a solo game project.** No coverage target/PR gate; coverage output adds artifacts and time (especially with the renderer tests) without a decision it informs. Remove the two unused `coverlet.collector` references; if a one-off number is ever wanted, add `coverlet.collector` temporarily locally or use MTP coverage later — do not put coverage in CI. **[read]** sources above; no coverage run was performed.

### 8. One local command, hooks, and Python/shell checks

**Compared options**

| Option | Extra dependencies | Hook handling | Verdict for this repo |
| --- | --- | --- | --- |
| Plain `tools/check.sh` + `git config core.hooksPath .githooks` | None beyond tools the checks need (bash, Python, dotnet, uvx, shellcheck) | Tracked `.githooks/pre-commit`, `.githooks/pre-push`; one local `git config` per clone | **Choose.** Same script locally and in CI, fast/full modes, no new runner. `core.hooksPath` and hook working-directory behavior are documented at <https://git-scm.com/docs/git-config> and <https://git-scm.com/docs/githooks> (2026-12-21). |
| `just` | One external binary; developers/CI need it (or CI calls the script) | None by default | Optional sugar (`just check`, `just fast`). Not needed for one maintainer; already installed at 1.59.0 locally, latest 1.60.0 (GitHub releases API, 2026-12-21). It is a command runner, not a hook manager or test runner. **[read]** <https://just.systems/man/en/> (2026-12-21). |
| Lefthook | One Go binary + `lefthook.yml`; `lefthook install` writes `.git/hooks` | Parallel jobs, staged-file globs, `stage_fixed` | Good if many file-globbed linters need parallel staging behavior; overkill here, and hook logic would duplicate `check.sh` unless hooks just call the script. Latest v2.3.3. **[read]** <https://lefthook.dev/> (2026-12-21; releases via GitHub API). |
| `pre-commit` | Python package + first-run download/build of hook environments | `.pre-commit-config.yaml`, `pre-commit install` | Heavy for one maintainer/small Python surface; hook repos/revs to maintain. Latest 4.7.0. **[read]** <https://pre-commit.com/> (2026-12-21). |
| `prek` | Single Rust binary, pre-commit-compatible config, faster, no Python needed | `prek install` | Better than pre-commit if you want that hook ecosystem, but still an extra dependency/config layer for 2 checks; latest 0.6.2. **[read]** <https://github.com/j178/prek> (2026-12-21). |

**Python: Ruff via pinned `uvx`.** Use `uvx "ruff@0.17.8" check --no-cache tools tests` (latest PyPI ruff is 0.17.8; `uvx tool@version` syntax is documented at <https://docs.astral.sh/uv/guides/tools/>). `uv`/`uvx` 0.14.0 is already installed locally; CI adds `astral-sh/setup-uv@v10.4.2` (latest release tag per GitHub API, 2026-12-21). **[sample/copy]** on a copy of `tools/*.py` + `tests/*.py` with locally installed **ruff 0.17.0** (not 0.17.8): default rule set reported **79** issues; `ruff check --select E9,F` reported **1** real issue, `F601 Dictionary key literal 'gto' repeated` at `tools/sanitize_car_names.py:124` (duplicate of line 92; same value `GTO`); `ruff format --check` would reformat **15 files**. Therefore: gate only `[lint] select = ["E9", "F"]`; fix the duplicate key; **skip `ruff format` for now** (large churn: quote style, wrapping, argument layout) rather than adding a formatting gate. `ruff.toml` pins behavior explicitly because the 0.17 default set is much broader than before. Not verified with 0.17.8 itself.

**ShellCheck.** Existing `tools/package_macos.sh` passes **ShellCheck 0.11.0** with exit 0 **[ran read-only]**. The current 0.12.0 reports three SC2337 warnings in it (measured afterwards, now fixed). Current release is 0.12.0 (GitHub releases API, 2026-12-21); ShellCheck docs list GitHub Actions (Linux) among preinstalled platforms, and the updated workflow installs `shellcheck` via apt so it is guaranteed. **[read]** <https://github.com/koalaman/shellcheck> (2026-12-21). Including `shellcheck tools/*.sh` in the fast checks is cheap and catches real quoting/portability errors in the growing shell surface (the check script plus packaging script).

**typos.** Fast Rust spell checker with low false positives by design and TOML allowlists for names/acronyms. **[read]** <https://github.com/crate-ci/typos> (2026-12-21), latest v1.53.0 (GitHub API). It is not installed locally, would add a binary + config/allowlist maintenance for a codebase full of car/engine names, and Python/C# tests do not depend on prose. **Reject for now**; add only if documentation typos become a recurring problem.

**gitleaks.** GitHub secret scanning and push protection are already on (given), and gitleaks' own README now says it is feature-complete, will receive security patches only, and the maintainer is shifting focus to Betterleaks. **[read]** <https://github.com/gitleaks/gitleaks> (2026-12-21; latest v8.30.1). Adding it locally/CI would duplicate push protection with an extra binary and a maintenance-risk tool. **Reject.** (If local pre-commit secret scanning is ever needed, evaluate a maintained successor rather than adding gitleaks automatically.)

**Hook layout.** `core.hooksPath` cannot be committed (it is repo-local Git config), so document `git config core.hooksPath .githooks` in `csharp/README.md` or the root README; hooks must be executable. Pre-commit stops `git commit` if `tools/check.sh --fast` fails; pre-push runs full checks. `--fast` should stay under a few seconds: two `git diff --check` calls, line-limit script, Python unittest discovery, Ruff on all Python files (small), ShellCheck on two scripts. Full checks add build + format + tests, targeting about 1 minute locally on 18 cores; the CI wall time depends on shard balance and is not verified here. **[sample script syntax only]**: `bash -n` and ShellCheck 0.11.0 on the proposed `check.sh` copy (see below).

---

## Not verified

- No `dotnet build`, `dotnet test`, `dotnet format`, or timing was run inside the repository; no repo-wide warning count, format cleanliness, or shard timing exists in this report.
- `tools/check.sh`, `.githooks/*`, the CI workflow change, `dotnet format whitespace csharp/Racer.sln`, and the `--blame-hang-timeout`/TRX flags were **not executed**; the extracted script and hooks were only checked with `bash -n` and ShellCheck 0.11.0 outside the repo (both clean after fixing one `CDPATH` warning). The shard balance and CI wall time are therefore unmeasured.
- Ruff was run on copies with locally installed **0.17.0**, not pinned 0.17.8; results may differ slightly. The `ruff format` churn count (15 files) is from 0.17.0.
- The `dotnet format` sample used a tiny standalone project, not the repo; its cost on the full solution is unknown.
- The lock-file mismatch was verified on a minimal sample matching the repo's package conditions; the per-OS `NuGetLockFilePath` snippet was only tested for macOS file creation, not full cross-OS locked-mode cycles.
- xUnit v3 migration was not attempted on a sample; migration details are from xUnit/Microsoft docs only. No test of MTP 2.5.3 or the unreleased MTP 3.0 `--shard-count` was possible.
- No screenshot PNGs were generated or compared across macOS and Linux; the cross-OS pixel difference is a documented risk, not a measurement. `--shots` runtime was not measured.
- No hang or crash dump was triggered; `.runsettings` XML was not validated by VSTest.
- GitHub-hosted runner preinstalled tool versions (Python, shellcheck, uv action behavior) were not verified; the workflow explicitly installs `shellcheck` and uses `astral-sh/setup-uv@v10.4.2` (release tag confirmed via GitHub API, not tested in Actions).
