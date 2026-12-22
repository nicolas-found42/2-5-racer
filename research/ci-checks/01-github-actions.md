# GitHub Actions improvements for this repository

> **Corrected after checking against the repository (2026-12-21).** Read [00-summary-and-decision.md](00-summary-and-decision.md) for what was adopted. This report is wrong on two points, fixed below: the test counts came from an older note, and the game tests are not limited to one core.

Researched 2026-12-21 against the repository as it stands today and primary sources (docs.github.com, GitHub Changelog, action repositories, dependabot-core, tool docs). The only repository file created is this report. No commits, builds, test runs, workflow dispatches, pushes, or API writes were performed. See "Verification actually performed" and "Not verified" at the end.

## Recommendation

1. **Upgrade and SHA-pin every action, with a same-line version comment.** The current `actions/checkout@v4` and `actions/setup-dotnet@v4` pins declare Node 20, which GitHub removed from runners on 2026-09-23; replace them with `checkout@v7.0.1` and `setup-dotnet@v6.1.0` at their full commit SHAs, and pin every new action the same way. (GitHub now offers GA workflow lockfiles as a stronger alternative; see §2 for why this report keeps SHA pins for a one-maintainer setup and treats lockfiles as a follow-up.)
2. **One Ubuntu test job, one build, three test projects run as three parallel processes.** Do not build once and fan out via artifacts: each extra job repeats checkout/setup/apt and the 432 MB `Racer.Game.Tests` build output would have to be uploaded/downloaded. Move `dotnet test` from sequential solution execution into three concurrent project processes in the same job and emit TRX for each. Measure per-project times from TRX on the first run; the 2.5-minute PR target is not yet proven because per-project timings are unknown (risk below).
3. **Run Python tests and the line-limit check in CI** in a small parallel job with pinned `setup-python`, `numpy==2.5.5`, `unittest`, and `line_limit_check.py`.
4. **Add a lint job** with `actionlint` 1.7.12 and `zizmor` 1.33.1 (via `zizmor-action` v0.9.2 pinned by SHA). No zizmor config is needed once actions are SHA-pinned and `persist-credentials: false` is set.
5. **Always run the workflow and make `ci` the single required check.** Remove the `pull_request.paths` filter (it skips README/research-only PRs and skipped workflows leave pending checks), add an always-run aggregate `ci` job with `if: always()` and `needs: [lint, test, python]`, and require only `ci` in a repository ruleset.
6. **Do not enable NuGet caching.** `setup-dotnet` caching requires committed `packages.lock.json` files (it errors without them), and restore is inside a measured 26-second build; lock files plus cache are upkeep not justified by current timings.
7. **Make failures useful without third-party reporter actions.** Upload TRX (and any future failure screenshots under `artifacts/screenshots/`) with 3-day retention, write a Markdown table and failed-test list to `$GITHUB_STEP_SUMMARY`, and emit up to 10 `::error` annotations for failed tests. Current tests do not write screenshots (see §7).
8. **Harden and split macOS packaging.** Build/attest on macOS in a `package` job; publish from an Ubuntu `release` job with only `contents: write`. Use `actions/attest@v4.2.2` (new implementations should use `attest`, not `attest-build-provenance`), `persist-credentials: false`, and draft-then-publish releases with repository setting "Enable release immutability". Add a `workflow_dispatch` boolean input `package` for a macOS dry run; PRs never schedule macOS.
9. **Adopt the `dependabot.yml` below** (GitHub Actions + NuGet at `/csharp`, weekly, grouped minor/patch, 7-day cooldown) and describe (do not apply) the ruleset payload in §9.

### Complete proposed `.github/workflows/csharp.yml`

Validated locally with `actionlint` 1.7.12 and `zizmor` 1.33.1 against a temporary copy plus the proposed `dependabot.yml` (both clean); not executed on GitHub Actions.

```yaml
name: CI

on:
  pull_request:
  push:
    branches: [main]
    tags: ['v*']
  workflow_dispatch:
    inputs:
      package:
        description: Build and attest the macOS package (dry run; no release)
        type: boolean
        default: false

concurrency:
  group: ${{ github.workflow }}-${{ github.event.pull_request.number || github.run_id }}
  cancel-in-progress: ${{ github.event_name == 'pull_request' }}

permissions:
  contents: read

env:
  SDL_VIDEO_DRIVER: dummy
  SDL_AUDIO_DRIVER: dummy
  RACER_MUTE: '1'
  DOTNET_NOLOGO: '1'
  DOTNET_CLI_TELEMETRY_OPTOUT: '1'

jobs:
  lint:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - name: actionlint
        shell: bash
        run: |
          bash <(curl -fsSL https://raw.githubusercontent.com/rhysd/actionlint/v1.7.12/scripts/download-actionlint.bash) 1.7.12
          ./actionlint -color
      - name: zizmor
        uses: zizmorcore/zizmor-action@1b4550e929643b8b26a62303c6bd64814271a4f1 # v0.9.2
        with:
          version: '1.33.1'
          advanced-security: false
          annotations: true

  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73 # v6.1.0
        with:
          dotnet-version: '10.0.x'
      - name: Install Linux rendering dependencies
        run: sudo apt-get update && sudo apt-get install -y libfontconfig1 fonts-dejavu-core
      - name: Build
        run: dotnet build csharp/Racer.sln -c Release
      - name: Test in parallel processes
        shell: bash
        run: |
          set +e
          pids=()
          for project in \
            csharp/tests/Racer.Tests/Racer.Tests.csproj \
            csharp/tests/Racer.Audio.Tests/Racer.Audio.Tests.csproj \
            csharp/tests/Racer.Game.Tests/Racer.Game.Tests.csproj; do
            name="$(basename "$project" .csproj)"
            dotnet test "$project" -c Release --no-build \
              --results-directory artifacts/test-results \
              --logger "trx;LogFileName=${name}.trx" &
            pids+=("$!")
          done
          status=0
          for pid in "${pids[@]}"; do
            wait "$pid" || status=1
          done
          exit "$status"
      - name: Test summary and annotations
        if: failure()
        env:
          TEST_RESULTS: artifacts/test-results
        run: |
          python3 - <<'PY'
          import glob, os, re, xml.etree.ElementTree as ET

          root = os.environ["TEST_RESULTS"]
          summary_path = os.environ["GITHUB_STEP_SUMMARY"]

          def tag(element):
              return element.tag.rsplit("}", 1)[-1]

          def md(text, limit=300):
              text = re.sub(r"\s+", " ", text or "").strip()
              text = text.replace("|", "\\|")
              return text[:limit] + ("..." if len(text) > limit else "")

          def cmd(text):
              return (text or "").replace("%", "%25").replace("\r", "%0D").replace("\n", "%0A")

          rows, failures, annotations = [], [], []
          for path in sorted(glob.glob(os.path.join(root, "*.trx"))):
              project = os.path.basename(path).removesuffix(".trx")
              tree = ET.parse(path)
              counters = next((e for e in tree.iter() if tag(e) == "Counters"), None)
              total = counters.get("total", "?") if counters is not None else "?"
              passed = counters.get("passed", "?") if counters is not None else "?"
              failed = counters.get("failed", "?") if counters is not None else "?"
              rows.append(f"| {md(project)} | {total} | {passed} | {failed} |")
              for result in tree.iter():
                  if tag(result) != "UnitTestResult" or result.get("outcome") not in {"Failed", "Error", "Timeout", "Aborted"}:
                      continue
                  name = result.get("testName") or "(unnamed test)"
                  message = ""
                  for element in result.iter():
                      if tag(element) == "Message" and element.text:
                          message = element.text
                          break
                  failures.append((project, name, md(message)))
                  annotations.append(f"::error title=Test failed in {md(project, 80)}::{cmd(name)}: {cmd(md(message, 500))}")

          with open(summary_path, "a", encoding="utf-8") as summary:
              summary.write("## C# test results\n\n")
              if not rows:
                  summary.write("No TRX files were produced (the build or test runner failed before writing results).\n")
              else:
                  summary.write("| Project | Total | Passed | Failed |\n| --- | ---: | ---: | ---: |\n")
                  summary.write("\n".join(rows) + "\n\n")
                  if failures:
                      summary.write("### Failed tests\n\n")
                      for project, name, message in failures:
                          summary.write(f"- `{project}`: `{name}` - {message}\n")
                  else:
                      summary.write("All executed tests passed.\n")
          for line in annotations[:10]:
              print(line)
          PY
      - name: Upload failure diagnostics
        if: failure()
        uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
        with:
          name: test-failures
          path: |
            artifacts/test-results/
            artifacts/screenshots/
          retention-days: 3
          if-no-files-found: ignore

  python:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - uses: actions/setup-python@6d4fd22b20465ccc0f7354476588e8df7c9ca0e0 # v7.1.0
        with:
          python-version: '3.13'
      - name: Install numpy
        run: python -m pip install --disable-pip-version-check numpy==2.5.5
      - name: Python unit tests
        run: python -m unittest discover -s tests -v
      - name: Line limit check
        run: python tests/line_limit_check.py

  ci:
    name: ci
    if: always()
    needs: [lint, test, python]
    runs-on: ubuntu-latest
    permissions: {}
    steps:
      - name: Require all jobs to succeed
        env:
          NEEDS: ${{ toJSON(needs) }}
        run: |
          python3 - <<'PY'
          import json, os, sys
          results = {name: data["result"] for name, data in json.loads(os.environ["NEEDS"]).items()}
          bad = {name: result for name, result in results.items() if result != "success"}
          if bad:
              print(f"Required jobs did not succeed: {bad}")
              sys.exit(1)
          print("All required jobs succeeded")
          PY

  package:
    if: (github.event_name == 'push' && startsWith(github.ref, 'refs/tags/v')) || (github.event_name == 'workflow_dispatch' && inputs.package)
    runs-on: macos-latest
    permissions:
      contents: read
      id-token: write
      attestations: write
      artifact-metadata: write
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73 # v6.1.0
        with:
          dotnet-version: '10.0.x'
      - name: Package
        shell: bash
        run: |
          if [ "${GITHUB_REF_TYPE}" = "tag" ]; then
            tools/package_macos.sh "${GITHUB_REF_NAME#v}"
          else
            tools/package_macos.sh
          fi
          mkdir -p release-assets
          cp dist/2-5-Racer-*-macos-arm64.zip dist/2-5-Racer-*-macos-arm64.zip.sha256 release-assets/
      - name: Attest build provenance
        uses: actions/attest@1e69f48acb82d1966a394da916b4c1698aa569d6 # v4.2.2
        with:
          subject-path: release-assets/2-5-Racer-*-macos-arm64.zip
      - name: Upload package
        uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
        with:
          name: macos-arm64-package
          path: release-assets/
          retention-days: 7
          if-no-files-found: error

  release:
    if: github.event_name == 'push' && startsWith(github.ref, 'refs/tags/v')
    needs: [ci, package]
    runs-on: ubuntu-latest
    permissions:
      contents: write
    steps:
      - name: Download package
        uses: actions/download-artifact@9000827ccba6bdab643e8b6fd33ac0654aef8333 # v8.0.2
        with:
          name: macos-arm64-package
          path: release-assets
      - name: Draft release
        env:
          GH_TOKEN: ${{ github.token }}
        run: |
          gh release create "$GITHUB_REF_NAME" \
            release-assets/2-5-Racer-*-macos-arm64.zip \
            release-assets/2-5-Racer-*-macos-arm64.zip.sha256 \
            --repo "$GITHUB_REPOSITORY" --draft --verify-tag \
            --title "2-5 Racer $GITHUB_REF_NAME" --generate-notes
      - name: Publish immutable release
        env:
          GH_TOKEN: ${{ github.token }}
        run: gh release edit "$GITHUB_REF_NAME" --repo "$GITHUB_REPOSITORY" --draft=false
```

### Complete proposed `.github/dependabot.yml`

```yaml
version: 2

updates:
  - package-ecosystem: github-actions
    directory: "/"
    schedule:
      interval: weekly
    cooldown:
      default-days: 7
    groups:
      actions-minor-patch:
        patterns: ["*"]
        update-types: ["minor", "patch"]

  - package-ecosystem: nuget
    directory: "/csharp"
    schedule:
      interval: weekly
    cooldown:
      default-days: 7
    groups:
      nuget-minor-patch:
        patterns: ["*"]
        update-types: ["minor", "patch"]
```

One-time repository settings (**not applied; describe only**): enable the repository setting **Settings → Releases section → Enable release immutability** (future releases only), and create the ruleset in §9. No extra accounts, paid runners, or third-party services are needed.

## Findings

### 1. Latest action majors, latest release tags, commit SHAs, Node runtimes, deprecations

All data fetched 2026-12-21 from each repository's `releases/latest` GitHub API endpoint, `git ls-remote --tags`, the tag's `action.yml`, and `git/ref/tags/<tag>` (to check tag object type). **Every latest release tag in the table is a lightweight tag pointing directly to the displayed commit** (`object.type = commit`). In the major-tag column, all are also direct commits except `attest-build-provenance@v4`, whose annotated tag object `8beda2b7ed98355c0e97c0a63bec38ae472e66c4` peels to `4d101475d8b20a2381f78447822ac1eab6504dd8`; `setup-uv` and `zizmor-action` publish no floating major tag. The commit SHA column gives the peeled commit to pin. Full 40-character commit SHAs are what should be written in `uses:`.

| Action | Latest release (published) | Latest major (floating tag) | Commit SHA to pin (peeled) | Runtime in `action.yml` | Notes / deprecation affecting current pins |
| --- | --- | --- | --- | --- | --- |
| `actions/checkout` | `v7.0.1` (2026-07-20) | `v7` = `3d3c42e5aac5ba805825da76410c181273ba90b1` | `3d3c42e5aac5ba805825da76410c181273ba90b1` | `node24` | Current `@v4` (latest v4 is v4.4.0, same SHA as tag `v4`: `11d5960a326750d5838078e36cf38b85af677262`) still declares `node20`. v5 moved to node24; v6 relocates persisted credentials to `$RUNNER_TEMP`; v7 adds fork-PR checkout guard for `pull_request_target`/`workflow_run` (not used here). |
| `actions/setup-dotnet` | `v6.1.0` (2026-11-03) | `v6` = `0f4a354dd5547a28c70b7853dbd95d5b67886e73` | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` | `node24` | Current `@v4` (v4.3.1 = `67a3573c9a986a3f9c594539f4ab511d57bb3ce9`) still declares `node20`. v5 moved to node24; v6 is an ESM migration with no input/output changes. |
| `actions/cache` | `v6.1.0` (2026-06-26) | `v6` = `55cc8345863c7cc4c66a329aec7e433d2d1c52a9` | `55cc8345863c7cc4c66a329aec7e433d2d1c52a9` | `node24` | Not recommended here (see §5). v4 declares `node20`; v5 moved to node24, v6 updates `@actions/*`/ESM. README still carries older v1/v2 deprecation notice. |
| `actions/upload-artifact` | `v7.0.2` (2026-10-07) | `v7` = `cf430e030ddbb5b0abf93d22962f4752f3646cd9` | `cf430e030ddbb5b0abf93d22962f4752f3646cd9` | `node24` | v4 (latest v4.6.2) declares `node20`; v7 is used for failure TRX and package handoff. v1–v3 are old/deprecated; not used. |
| `actions/download-artifact` | `v8.0.2` (2026-10-07) | `v8` = `9000827ccba6bdab643e8b6fd33ac0654aef8333` | `9000827ccba6bdab643e8b6fd33ac0654aef8333` | `node24` | v4 declares `node20`; v8 is used only in the tag-only release job. |
| `actions/setup-python` | `v7.1.0` (2026-10-22) | `v7` = `6d4fd22b20465ccc0f7354476588e8df7c9ca0e0` | `6d4fd22b20465ccc0f7354476588e8df7c9ca0e0` | `node24` | Not currently used. v4 still declares `node16`; v6 moved to node24, v7 is ESM with no input/output changes. |
| `astral-sh/setup-uv` | `v10.4.2` (2026-12-03) | **v10 (no floating `v10` tag published)** | `36300bab3f61b84e19f32b6bd26b7897f3c7e951` | `node24` | Not recommended here (no uv project/lockfile; extra action). Must pin the exact release tag/SHA because no v10 major tag is published. |
| `zizmorcore/zizmor-action` | `v0.9.2` (2026-11-24) | **v0 (no floating `v0` tag published)** | `1b4550e929643b8b26a62303c6bd64814271a4f1` | composite (bash + runner `python3`; downloads a hash-pinned zizmor wheel; optional SARIF upload uses pinned `github/codeql-action/upload-sarif`) | Uses zizmor 1.33.1 by default in this release. README warns it is pre-1.0 ("early development"). We pin `version: '1.33.1'` explicitly as well as the action SHA. |
| `actions/attest` | `v4.2.2` (2026-08-04) | `v4` = `1e69f48acb82d1966a394da916b4c1698aa569d6` | `1e69f48acb82d1966a394da916b4c1698aa569d6` | `node24` | Recommended replacement for `attest-build-provenance`; generate SLSA build provenance with `subject-path`. |
| `actions/attest-build-provenance` | `v4.2.2` (2026-08-06) | `v4` annotated tag object `8beda2b7ed98355c0e97c0a63bec38ae472e66c4` | peeled `4d101475d8b20a2381f78447822ac1eab6504dd8` (same commit as `v4.2.2`) | composite wrapper around `actions/attest` | Still maintained, but v4.2.2 release notes say: "As of version 4, `actions/attest-build-provenance` is simply a wrapper on top of `actions/attest` ... new implementations should use `actions/attest` instead." |

**Node 20 is gone, not merely deprecated.** GitHub Changelog: Node 20 was deprecated 2025-09-19; runners began using Node 24 by default on 2026-06-16; and **on 2026-09-23 "Node 20 is no longer available in GitHub Actions"** — "Runners now use Node 24 for JavaScript actions. The temporary ... opt-out is no longer available," and "If you use JavaScript actions in your workflows, update to the latest versions of those actions that support Node 24." Thus the current `checkout@v4` and `setup-dotnet@v4` steps are executed by the runner under forced Node 24 even though their `action.yml` files still declare `node20`; they are unsupported combinations and two/four majors behind. The migration is not just metadata: checkout v5/v6/v7 and setup-dotnet v5/v6 are the Node 24 releases. (Sources: <https://github.blog/changelog/2025-09-19-deprecation-of-node-20-on-github-actions-runners/>, <https://github.blog/changelog/2026-09-23-node-20-is-no-longer-available-in-github-actions/>, each fetched 2026-12-21; action metadata: `https://github.com/<owner>/<repo>/blob/<tag>/action.yml` for the listed tags; release tags/dates/SHAs: `https://api.github.com/repos/<owner>/<repo>/releases/latest`, `https://api.github.com/repos/<owner>/<repo>/git/ref/tags/<tag>`, and `git ls-remote --tags https://github.com/<owner>/<repo>.git`, all fetched 2026-12-21.)

Runtime/deprecation details from each action's own repo (fetched 2026-12-21): checkout README at `v7.0.1` ("v5: updated to node24", "v6: persist-credentials in `$RUNNER_TEMP`", "v7: safer fork PR handling, ESM") <https://github.com/actions/checkout/blob/v7.0.1/README.md>; setup-dotnet README at `v6.1.0` (V5 node20→node24, V6 ESM) <https://github.com/actions/setup-dotnet/blob/v6.1.0/README.md>; setup-python README at `v7.1.0` (V6 node24, V7 ESM) <https://github.com/actions/setup-python/blob/v7.1.0/README.md>; cache README at `v6.1.0` <https://github.com/actions/cache/blob/v6.1.0/README.md>; upload-artifact README at `v7.0.2` <https://github.com/actions/upload-artifact/blob/v7.0.2/README.md>; download-artifact README at `v8.0.2` <https://github.com/actions/download-artifact/blob/v8.0.2/README.md>; setup-uv README/action.yml at `v10.4.2` <https://github.com/astral-sh/setup-uv/blob/v10.4.2/README.md> and <https://github.com/astral-sh/setup-uv/blob/v10.4.2/action.yml>; zizmor-action README/action.yml at `v0.9.2` <https://github.com/zizmorcore/zizmor-action/blob/v0.9.2/README.md>; attest README at `v4.2.2` <https://github.com/actions/attest/blob/v4.2.2/README.md>; attest-build-provenance v4.2.2 release <https://github.com/actions/attest-build-provenance/releases/tag/v4.2.2>.

### 2. SHA pinning, Dependabot, grouping/cooldown, and the new lockfile option

**Pinning format.** Use the full 40-character commit SHA followed by a comment on the same line, e.g. `uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1`. GitHub docs recommend full-length SHA pins; the workflow syntax requires the full SHA, not abbreviated. (Source: <https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/find-and-customize-actions> and <https://docs.github.com/en/actions/reference/security/secure-use>, fetched 2026-12-21.)

**Does Dependabot update version comments and SHA pins?** Yes. The supported-ecosystems docs say Dependabot supports `owner/repo@vX` and `owner/repo@<commit>` references, and "**Dependabot updates the version documentation of GitHub Actions when the comment is on the same line**, such as `actions/checkout@<commit> #<tag or link>`". A comment on a separate line is not updated. Do not use local `./...` actions if you want Dependabot updates (none exist here). (Source: <https://docs.github.com/en/code-security/reference/supply-chain-security/supported-ecosystems-and-repositories>, fetched 2026-12-21.)

**Does Dependabot update NuGet lock files?** Yes, when they exist. GitHub's Dependabot docs do not spell out NuGet lock-file behavior in prose, but the primary updater implementation and tests in `dependabot/dependabot-core` do: NuGet discovery treats `packages.lock.json` as an additional project file, the modified-files tracker watches it, and a file-writer test updates a `.csproj` from 1.0.0 to 2.0.0 while asserting `packages.lock.json` contains `"resolved": "2.0.0"`. (Sources: <https://github.com/dependabot/dependabot-core/blob/main/nuget/helpers/lib/NuGetUpdater/NuGetUpdater.Core.Test/Update/FileWriters/FileWriterWorkerTests.cs> around the lock-file test, <https://github.com/dependabot/dependabot-core/blob/main/nuget/helpers/lib/NuGetUpdater/NuGetUpdater.Core/Utilities/ProjectHelper.cs>, and <https://github.com/dependabot/dependabot-core/blob/main/nuget/helpers/lib/NuGetUpdater/NuGetUpdater.Core/Run/ModifiedFilesTracker.cs>, fetched 2026-12-21.) Treat this as source/test evidence, not a live Dependabot run (see Not verified).

**NuGet `directory` must be `/csharp`, not `/`.** The current NuGet updater's discovery enumerates entry-point files directly inside the configured workspace directory (`.sln`, `.slnx`, `.proj`, `.csproj`, ...) and expands a solution; `csharp/Racer.sln` contains all six projects. A `/` directory has no solution/project at the repository root, so `/csharp` is the right `directory`. (Sources: <https://github.com/dependabot/dependabot-core/blob/main/nuget/helpers/lib/NuGetUpdater/NuGetUpdater.Core/Discover/DiscoveryWorker.cs> (`FindEntryPoints` enumerates `workspacePath`; `RunForDirectoryAsync` expands entry points), and local `csharp/Racer.sln`, fetched/read 2026-12-21.)

**Config keys and constraints.**
- `version: 2`, `updates`, `package-ecosystem`, `directory`, `schedule.interval` are required; GitHub Actions uses `directory: "/"` so it finds `.github/workflows`. (Source: <https://docs.github.com/en/code-security/reference/supply-chain-security/dependabot-options-reference> and <https://docs.github.com/en/code-security/dependabot/working-with-dependabot/keeping-your-actions-up-to-date-with-dependabot>, fetched 2026-12-21.)
- `cooldown` applies only to version updates, never security updates; if omitted Dependabot already applies a default 3-day cooldown. `default-days` is 1–90 and is supported for both GitHub Actions and NuGet; **GitHub Actions does not support the SemVer-bump-specific cooldown days**, while NuGet does. `include`/`exclude` accept up to 150 patterns each. (Source: same options reference, fetched 2026-12-21.)
- `groups`: `patterns`, `exclude-patterns`, `update-types` (`patch`, `minor`, `major`), `dependency-type`, `applies-to`; a dependency matches at most the first group. Grouping minor+patch and leaving majors as individual PRs keeps one grouped PR small and reviewable while still letting one maintainer merge routine bumps at once. Grouped branch/PR names use the group identifier. (Source: same options reference, fetched 2026-12-21.)
- `schedule.interval` accepts `daily`, `weekly`, `monthly`, `quarterly`, `semiannually`, `yearly`, or `cron`; `weekly` is the simplest fit. (Source: same options reference, fetched 2026-12-21.)

**Tradeoff / newer alternative: workflow dependency lockfiles.** As of 2026-10-28 GitHub Actions workflow lockfiles are GA on Free/Team/Enterprise Cloud. `.github/workflows/actions.lock` is generated by the `gh actions-lock` CLI extension (`gh extension install github/gh-actions-lock`), lets workflows keep readable tags, pins every action including transitive dependencies, and **Dependabot regenerates the matching lockfile entry in the same PR for onboarded workflows** without extra config. GitHub's secure-use docs now say the lockfile "is the strongest protection available, and supersedes SHA pinning for repositories that adopt it"; the concept doc says SHA pinning in workflow files is "no longer necessary" once a workflow is onboarded. This report still proposes SHA pins because (a) it needs no extra CLI extension or generated lockfile, (b) zizmor's default `unpinned-uses` blanket policy passes with SHA pins and would flag tag refs in an adopted workflow, and (c) the repository has one maintainer and seven action references. Risk: SHA pins are now the older recommendation; lockfiles also cover transitive action dependencies, which SHA pins do not. Revisit lockfiles if you want the strongest current GitHub guidance or add third-party actions with transitive action dependencies. (Sources: <https://github.blog/changelog/2026-10-28-github-actions-workflow-lockfiles-are-generally-available/>, <https://docs.github.com/en/actions/reference/security/secure-use>, <https://docs.github.com/en/actions/concepts/security/workflow-dependency-lockfiles>, <https://docs.github.com/en/actions/how-tos/secure-your-work/lock-workflow-dependencies>, all fetched 2026-12-21.)

**Dependabot alert caveat for SHA pins.** GitHub's secure-use docs state Dependabot "only creates alerts for vulnerable actions that use semantic versioning and will not create alerts for actions pinned to SHA values." Offsetting this, the `dependabot.yml` above still opens weekly version-update PRs that move SHA pins and comments. (Source: <https://docs.github.com/en/actions/reference/security/secure-use>, fetched 2026-12-21.)

### 3. Workflow linters: actionlint and zizmor

**Local commands (verified 2026-12-21 on this machine):**

```sh
# actionlint 1.7.12 (Homebrew install; brew install actionlint)
actionlint -color .github/workflows/csharp.yml

# zizmor 1.33.1 via uv (online audits need a token; without GH_TOKEN it runs offline)
GH_TOKEN=$(gh auth token) uvx zizmor@1.33.1 --format plain .github/workflows/csharp.yml
uvx zizmor@1.33.1 --format github .github/workflows/csharp.yml   # emits ::error/::warning annotations, exits 14 on findings
```

`actionlint` can also be installed with `go install github.com/rhysd/actionlint/cmd/actionlint@v1.7.12`, Homebrew, or the documented download script; `zizmor` with `brew install zizmor`, `uv tool install zizmor`, `uvx zizmor`, pip, or its official container. (Sources: <https://github.com/rhysd/actionlint/blob/v1.7.12/docs/install.md>, <https://github.com/rhysd/actionlint/blob/v1.7.12/docs/usage.md>, <https://docs.zizmor.sh/installation/>, <https://docs.zizmor.sh/usage/>, fetched 2026-12-21.) The CI workflow uses the pinned download script URL (`.../v1.7.12/scripts/download-actionlint.bash`, HTTP 200 checked) and `zizmorcore/zizmor-action` with `version: '1.33.1'`. The action bootstraps zizmor from a hash-pinned wheel lock and passes `github.token` for online audits; its `annotations: true` mode uses `--format=github`, requires `advanced-security: false` (mutually exclusive), and propagates zizmor's non-zero exit code, so it blocks the PR. (Source: <https://github.com/zizmorcore/zizmor-action/blob/v0.9.2/action.yml>, <https://github.com/zizmorcore/zizmor-action/blob/v0.9.2/action.sh>, <https://github.com/zizmorcore/zizmor-action/blob/v0.9.2/README.md>, fetched 2026-12-21.)

**What actionlint found on the current workflow:** none. `actionlint -color .github/workflows/csharp.yml` exited 0 (1.7.12, run 2026-12-21).

**What zizmor 1.33.1 found on the current `.github/workflows/csharp.yml`** (run locally both offline and with `GH_TOKEN=$(gh auth token)` for online audits; same six visible findings, exit code 14):

| Severity / confidence | Audit | Location | Message |
| --- | --- | --- | --- |
| Medium / Low | `artipacked` | line 29 (`actions/checkout@v4` in `test`) | does not set `persist-credentials: false` |
| Medium / Low | `artipacked` | line 47 (`actions/checkout@v4` in `release`) | does not set `persist-credentials: false` |
| High / High | `unpinned-uses` | lines 29, 30, 47, 48 | action is not pinned to a hash (required by blanket policy) — one finding per `uses:` |

The plain-format summary also printed "9 findings (3 suppressed, ...)" while listing these six actionable findings and their six unsafe/safe fix suggestions; the six above are the visible findings from both runs. (Source for audits: <https://docs.zizmor.sh/audits/>, fetched 2026-12-21; actual output from local zizmor 1.33.1 run 2026-12-21.)

**Config needed:** none. The proposed workflow sets `persist-credentials: false` on every checkout and pins every `uses:` to a 40-character SHA; running zizmor 1.33.1 on the temporary proposed workflow **and** proposed `dependabot.yml` produced `No findings to report. Good job! (7 suppressed)` and exit 0. A `zizmor.yml` would only be needed if you chose to keep mutable tag references (e.g., with lockfiles) and wanted to override the default `unpinned-uses` blanket hash policy; this report does not recommend weakening it. (Source: <https://docs.zizmor.sh/configuration/>, <https://docs.zizmor.sh/audits/#unpinned-uses>, fetched 2026-12-21; local zizmor 1.33.1 run on temporary files 2026-12-21.)

### 4. Build once + fan tests out to parallel jobs vs parallel processes in one job

Given: 4-vCPU `ubuntu-latest`, build 26 s, setup-dotnet 1 s, apt 8 s, checkout 11 s, sequential `dotnet test csharp/Racer.sln` 339 s (measured today, not by this report). `Racer.Game.Tests/AssemblyInfo.cs` explicitly disables xUnit parallelization ("The renderer and text caches are single-threaded by design ... tests run one at a time": `[assembly: CollectionBehavior(DisableTestParallelization = true)]`); `Racer.Game.Tests` has 94 tests, `Racer.Audio.Tests` 38, `Racer.Tests` 28 (measured; the report first quoted 24 and 16 from an older note). (Source: `csharp/tests/Racer.Game.Tests/AssemblyInfo.cs` and test projects read 2026-12-21; counts from the existing Linux verification note in `research/ci-runner-wait/00-summary-and-decision.md`.)

**Overheads that decide it:**
- **Fresh job per job.** Each GitHub-hosted job gets a fresh runner instance; jobs do not share a workspace. Every extra test job repeats runner allocation (unmeasured for Ubuntu), checkout (11 s measured), setup-dotnet (1 s), apt (8 s), and job teardown: ≥20 s of measured steps per extra job before a test can start, plus runner startup/queue (not measured). (Source: <https://docs.github.com/en/actions/reference/runners/github-hosted-runners>, fetched 2026-12-21; step timings from today's repository measurement.)
- **Artifact handoff cost.** To build once and test in other jobs, the build job must upload build outputs and each test job must download/extract them. Existing local Release output sizes (inspected 2026-12-21, not rebuilt): `Racer.Game.Tests/bin/Release/net10.0` 432 MB, `Racer.Tests` 11 MB, `Racer.Audio.Tests` 5.2 MB — the 432 MB is mostly bundled SDL/Skia native runtimes for every RID. `actions/upload-artifact` compresses with zlib level 6 by default (level 0 recommended for large, incompressible files) and v4+ does not allow multiple jobs to upload to the same artifact; download extracts the archive. Transfer time on CI was not measured, but it is new work that does not exist in a single job. (Source: <https://github.com/actions/upload-artifact/blob/v7.0.2/README.md>, fetched 2026-12-21; local `du` output 2026-12-21.)
- **CPUs vs processes.** One job has 4 vCPU. Running three project test processes in one job uses up to three cores even if each test assembly is serial; `Racer.Game.Tests` runs its tests one at a time, though a test may use several cores itself (three of its all-cars tests now do). Separate jobs each get 4 vCPU (12 vCPU total), which helps only where a test assembly itself uses multiple cores or where the tests are CPU-bound enough to oversubscribe 4 vCPU. Also, each job's test process is independent; separate jobs do not fix uneven project times (wall time is always the slowest shard).
- **Job minimums / billing granularity.** Standard GitHub-hosted runners are free and unlimited on public repositories, so there is no billable-minute penalty here. For paid/private contexts GitHub rounds each job up to the nearest whole minute, which is another reason not to multiply short jobs; regardless, each extra job has fixed wall-clock setup cost. (Sources: <https://docs.github.com/en/billing/reference/actions-runner-pricing>, <https://docs.github.com/en/actions/concepts/billing-and-usage>, <https://docs.github.com/en/actions/reference/limits>, fetched 2026-12-21.)
- **Aggregate `ci` job.** One extra Ubuntu job with no checkout is added either way to make the required check reliable (§6).

**Recommendation: parallel processes in one job** (as in the proposed workflow). It builds once, pays checkout/setup/apt once, transfers no artifact, and uses the 4 vCPU for the three test projects concurrently. Expected wall time is roughly `20 s setup/checkout/apt + 26 s build + max(project test time)` (plus runner startup), not the current ~6.5 min. It is also ~15 lines of bash and keeps TRX files local for summary/upload.

**Why not build-job + matrix test jobs:** it adds one upload, N downloads, N extra checkouts/setups/apts and runner starts for a 26 s build; it only wins if individual test projects are themselves multi-core CPU-bound and the 4 vCPU in one job is the bottleneck. There is no evidence for that yet and `Racer.Game.Tests` explicitly runs single-threaded. Even then, wall time remains dominated by the slowest project unless that project is also sharded.

**Risk against the 2.5-minute budget:** fixed work before test execution is about 46 s (20 s steps + 26 s build), leaving roughly 100 s for the slowest test process (ignoring runner/queue time) to stay under 150 s. Per-project test times were not measured and are not in the earlier research; if one project alone takes >100 s, three-way process parallelism will not meet 2.5 minutes. The proposed workflow writes per-project TRX, so the first run gives exact per-project durations; if needed, shard the slow project's test classes into more filtered `dotnet test` processes (still within the 4-vCPU job) rather than adding artifact handoff. This is stated as a risk, not a promised timing.

### 5. NuGet caching with `setup-dotnet`

`actions/setup-dotnet` caching (`cache: true`) caches the NuGet `global-packages` folder. Its README says the action "searches for NuGet Lock files (`packages.lock.json`) in the repository root, calculates their hash and uses it as part of the cache key. **If lock file does not exist, this action throws error.** Use `cache-dependency-path` for cases when multiple dependency files are used, or they are located in different subdirectories." The documented example pairs `cache: true` with `dotnet restore --locked-mode`; a monorepo example uses `cache-dependency-path: subdir/packages.lock.json`. (Source: <https://github.com/actions/setup-dotnet/blob/v6.1.0/README.md> "Caching NuGet Packages" and "Caching NuGet packages in monorepos", fetched 2026-12-21.)

**Requirements if enabled:** commit `packages.lock.json` for every project (opt in with `<RestorePackagesWithLockFile>true</RestorePackagesWithLockFile>` in `csharp/Directory.Build.props`, then run restore to generate one beside each of the six `.csproj` files), set `cache-dependency-path: '**/packages.lock.json'`, and ideally restore with `--locked-mode`. NuGet docs warn that a lock file is permanent once present and SDK/target changes can cause locked-mode failures (NU1004); the setup-dotnet README also notes the action only restores `global-packages` and suggests `DisableImplicitNuGetFallbackFolder` if NU1403 appears. (Sources: <https://github.com/actions/setup-dotnet/blob/v6.1.0/README.md>, <https://learn.microsoft.com/en-us/nuget/consume-packages/package-references-in-project-files#locking-dependencies>, fetched 2026-12-21.)

**Is it justified now? No.** There are no `packages.lock.json` files in this repo, so `cache: true` alone would fail. More importantly, restore is inside a 26-second build (measured today); caching can only remove part of that, while adding a restore/save cycle, lock-file churn in every NuGet PR, and a new failure mode (locked restore vs SDK roll-forward). `setup-dotnet` itself takes 1 s and no cache action is needed. Skip it. If you later add lock files for reproducibility (or to feed Dependabot), `cache: true` + `cache-dependency-path: '**/packages.lock.json'` becomes a low-cost addition, but it is not worth the upkeep today. (Source for lock-file need and restore guidance: setup-dotnet README above; timing from today's repository measurement.)

### 6. Path filtering vs required status checks, and the aggregate `ci` job

GitHub docs are explicit: **"If a workflow is skipped due to path filtering, branch filtering, or a commit message, then checks associated with that workflow will remain in a 'Pending' state. A pull request that requires those checks to be successful will be blocked from merging."** The required-status-check troubleshooting table repeats this and says "Avoid requiring workflows that can be skipped." A job skipped by a conditional reports "Success", but "a job [that] depends on a failed job ... is skipped and may not block merging"; the documented fix is "Use `always()` with `needs` for required checks that depend on other jobs." (Sources: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax>, <https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks>, fetched 2026-12-21.)

**Applied here:** the current `pull_request.paths` list (`csharp/**`, `tools/**`, `tests/**`, `data/**`, workflow file) omits `README.md`, `research/**`, `.github/dependabot.yml` and other files; a docs/research PR would not run `csharp.yml` at all. The proposed workflow removes `paths:` from `pull_request` so every PR gets the same checks (Ubuntu minutes are free/unlimited for public repos and the full run is intended to be ~2.5 min), keeps tags/main triggers, and makes only the aggregate job the required check. The three real jobs always run, so no result should be `skipped`; the aggregate treats any non-`success` (failure, cancelled, skipped) as failure. The workflow must never be path-filtered at the whole-workflow level if its check is required.

**Exact aggregate YAML (standalone excerpt of the proposed workflow):**

```yaml
  ci:
    name: ci
    if: always()
    needs: [lint, test, python]
    runs-on: ubuntu-latest
    permissions: {}
    steps:
      - name: Require all jobs to succeed
        env:
          NEEDS: ${{ toJSON(needs) }}
        run: |
          python3 - <<'PY'
          import json, os, sys
          results = {name: data["result"] for name, data in json.loads(os.environ["NEEDS"]).items()}
          bad = {name: result for name, result in results.items() if result != "success"}
          if bad:
              print(f"Required jobs did not succeed: {bad}")
              sys.exit(1)
          print("All required jobs succeeded")
          PY
```

`if: always()` makes the job report an explicit failure even when `lint`, `test`, or `python` fails or is cancelled; reading `needs.*.result` (via `toJSON(needs)` into an env var, avoiding expression injection into the shell) is the "use `always()` with `needs`" pattern docs point to. `release`/`package` are deliberately not in `ci`'s `needs`, so PRs never wait on macOS. (Source for `needs`/`always()` and job outputs: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax>, <https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/use-jobs>, and the required-status-checks troubleshooting page above, fetched 2026-12-21; YAML and script validated locally with actionlint/zizmor 2026-12-21.)

### 7. Useful output on failure: step summary, annotations, TRX and screenshot artifacts

- **`$GITHUB_STEP_SUMMARY`.** Append GitHub-flavored Markdown to the file named by the per-step `GITHUB_STEP_SUMMARY` environment variable. Docs: each step is limited to 1 MiB, summaries are isolated per step, and a job shows at most 20 step summaries; adding a summary is recommended for test result summaries so reviewers need not open logs. (Source: <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-commands> "Adding a job summary", fetched 2026-12-21.)
- **Annotations.** Workflow commands are `::error file={name},line={line},col={col},title={title}::{message}` (also `::warning`, `::notice`); they appear on the PR/checks UI and are limited per step (zizmor-action's README notes a 10-annotation step limit). The proposed Python script parses every `artifacts/test-results/*.trx`, writes a per-project table plus failed tests to `$GITHUB_STEP_SUMMARY`, and prints up to 10 `::error title=Test failed in ...::...` annotations with `%`, CR, LF escaped. It uses only stdlib `xml.etree.ElementTree`, no third-party reporter action. (Source: workflow commands page above and <https://github.com/zizmorcore/zizmor-action/blob/v0.9.2/README.md> annotation-limit warning, fetched 2026-12-21; TRX script logic was smoke-tested locally against a synthetic TRX on 2026-12-21, not against a real `dotnet test` run.)
- **Artifacts with short retention.** `actions/upload-artifact` `retention-days` must be 1–90 inclusive; default 90. Set 3 days for failure diagnostics and 7 days for the macOS package handoff. The upload step uses `if: failure()` and `if-no-files-found: ignore`, so a build failure with no TRX does not create a second failure; `name` is unique per run (v4+ cannot upload to the same artifact from multiple jobs). (Source: <https://github.com/actions/upload-artifact/blob/v7.0.2/README.md> "Retention Period" and "Customization if no files are found", fetched 2026-12-21.)

```yaml
      - name: Upload failure diagnostics
        if: failure()
        uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
        with:
          name: test-failures
          path: |
            artifacts/test-results/
            artifacts/screenshots/
          retention-days: 3
          if-no-files-found: ignore
```

**Screenshot caveat:** `Racer.Game.Tests` currently writes no PNGs or screenshots (I searched the project for file writes; it only creates save JSON files under temp paths; rendering tests assert on in-memory `SKBitmap` pixels), so today the artifact contains TRX only. The `artifacts/screenshots/` path is ready for future failure-capture code; generating screenshots on failure would require a test/helper change (e.g., saving the in-memory frame when a render assertion fails), which is outside this workflow-only research. (Source: local `csharp/tests/Racer.Game.Tests/*.cs` and `Scripted.cs`, read 2026-12-21.)

### 8. Release hardening and testing the macOS package before a tag

**Recommended structure (implemented in the proposed workflow):**
- **PRs/main never request macOS.** Only `package` requests `macos-latest`, and only on a `v*` tag push or a manual `workflow_dispatch` with `package: true`. On normal dispatch the input defaults false. This tests the exact package, attestation and artifact path on `main` before tagging without delaying any PR. (Source: GitHub workflow syntax events/inputs <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax>, fetched 2026-12-21.)
- **Least privilege:** workflow top-level `contents: read`; `lint`/`test`/`python` inherit only read; aggregate `ci` overrides to `permissions: {}`; `package` adds `contents: read`, `id-token: write`, `attestations: write`, `artifact-metadata: write`; `release` has only `contents: write` and does not check out code. `gh` commands use `GH_TOKEN: ${{ github.token }}` scoped to their step, `--repo "$GITHUB_REPOSITORY"`, and both jobs use SHA-pinned actions. (Source for attestation permissions: <https://github.com/actions/attest/blob/v4.2.2/README.md> and <https://docs.github.com/en/actions/how-tos/secure-your-work/use-artifact-attestations/use-artifact-attestations>, fetched 2026-12-21; GitHub actions permissions list includes `artifact-metadata: write` in <https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax>, fetched 2026-12-21.)
- **`persist-credentials: false` on every checkout.** Checkout v7 defaults `persist-credentials: true`, which writes an auth token for later git commands; none of the jobs push via git (`gh release` uses its own token; tests/lint/python only read). Setting it false is also what clears zizmor's two `artipacked` findings. (Source: <https://github.com/actions/checkout/blob/v7.0.1/README.md> and <https://github.com/actions/checkout/blob/v7.0.1/action.yml>, fetched 2026-12-21.)
- **Artifact attestations.** `actions/attest-build-provenance` is still current (v4.2.2, 2026-08-06) but since v4 it is "simply a wrapper on top of `actions/attest`", and its release note says existing users may continue while "new implementations should use `actions/attest` instead." The proposed workflow calls `actions/attest@v4.2.2` with `subject-path: release-assets/2-5-Racer-*-macos-arm64.zip`; `subject-path` accepts a glob. Artifact attestations are available in public repositories on all current GitHub plans (private/internal require Enterprise Cloud); public repos use the Sigstore Public Good Instance. (Sources: <https://github.com/actions/attest-build-provenance/releases/tag/v4.2.2>, <https://github.com/actions/attest/blob/v4.2.2/README.md>, <https://docs.github.com/en/actions/concepts/security/artifact-attestations>, fetched 2026-12-21.)
- **Immutable releases.** GA since 2025-10-28; enable via repository **Settings → Releases section → Enable release immutability** (applies to future releases only). Once enabled, publishing locks assets and the Git tag, and automatically creates a release attestation. Docs recommend creating a draft, attaching all assets, then publishing; the proposed `release` job does `gh release create ... --draft --verify-tag` then `gh release edit ... --draft=false`, so assets are complete before immutability locks them. (Sources: <https://docs.github.com/en/code-security/concepts/supply-chain-security/immutable-releases>, <https://docs.github.com/en/code-security/how-tos/secure-your-supply-chain/establish-provenance-and-integrity/prevent-release-changes>, <https://github.blog/changelog/2025-10-28-immutable-releases-are-now-generally-available/>, fetched 2026-12-21; `gh release create --draft` / `gh release edit --draft=false` confirmed in local `gh` help 2026-12-21.)

**How the release flow works on a tag:** push tag `v1.0.0` → `test`/`lint`/`python` run on Ubuntu, `package` runs in parallel on `macos-latest`, builds via unchanged `tools/package_macos.sh 1.0.0`, stages the zip + `.sha256`, attests the zip, uploads artifact `macos-arm64-package` (7-day retention). `ci` passes, then `release` downloads the artifact and creates/publishes the draft release. If tests fail, `release` is skipped; the macOS package is still uploaded as a workflow artifact for inspection.

### 9. Repository ruleset requiring the aggregate check (describe only; not applied)

Require the single job context `ci` from the GitHub Actions app (`integration_id: 15368`, confirmed as the GitHub Actions app ID via `GET /apps/github-actions`; rulesets can optionally bind a required check to an integration ID). The REST endpoint is `POST /repos/{owner}/{repo}/rulesets`; `target` defaults to `branch`, `enforcement` accepts `active`/`disabled`/`evaluate` (`evaluate` needs Enterprise), and `required_status_checks.parameters` requires `strict_required_status_checks_policy` and accepts `required_status_checks` with `context` and optional `integration_id`. (Sources: <https://docs.github.com/en/rest/repos/rules>, <https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-rulesets/available-rules-for-rulesets>, <https://api.github.com/apps/github-actions> (`id: 15368`), fetched 2026-12-21.)

Exact payload and command (do **not** run during this research):

```sh
gh api --method POST repos/{owner}/{repo}/rulesets --input - <<'JSON'
{
  "name": "main-ci",
  "target": "branch",
  "enforcement": "active",
  "conditions": {
    "ref_name": {
      "include": ["~DEFAULT_BRANCH"],
      "exclude": []
    }
  },
  "rules": [
    {
      "type": "required_status_checks",
      "parameters": {
        "strict_required_status_checks_policy": true,
        "do_not_enforce_on_create": false,
        "required_status_checks": [
          {
            "context": "ci",
            "integration_id": 15368
          }
        ]
      }
    },
    { "type": "deletion" },
    { "type": "non_fast_forward" }
  ]
}
JSON
```

`~DEFAULT_BRANCH` targets the default branch without naming it. `strict_required_status_checks_policy: true` requires PRs to be tested against the latest base; set it to `false` if the extra rebase/rerun is undesired for a solo maintainer. `deletion` and `non_fast_forward` are optional extras preventing branch deletion/force-push; omit them if you want only the check rule. `gh api` substitutes `{owner}`/`{repo}` from the current repository when run inside the checkout. Verify with a read-only `GET repos/{owner}/{repo}/rulesets` after applying, then require `ci` in branch protection instead if you prefer the UI.

### Rejected tools / changes that do not earn their upkeep

- **`astral-sh/setup-uv` (v10.4.2):** no `pyproject.toml`/`uv.lock` in the repo; Python tests need only stdlib + NumPy. Adding a Node 24 action (and no floating major tag exists) for one `pip install numpy` is extra supply-chain surface; rejected. If uv is adopted later for tooling, pin exact tag SHA and `version`.
- **`actions/cache`/`setup-dotnet cache`:** requires lock files and only trims part of a 26 s build; rejected for now (§5).
- **Third-party test reporter actions (e.g. dorny/test-reporter):** another third-party action to pin/audit, while TRX + a 40-line stdlib parser already produces summary, annotations and artifact; rejected.
- **zizmor SARIF upload (`advanced-security: true`, `security-events: write`):** useful for a security dashboard, but default zizmor-action mode does not fail the job on findings (README); our `advanced-security: false` + `annotations: true` gate is simpler and blocks PRs without granting security-events write. Rejected for now.
- **Matrix test jobs via artifacts:** extra jobs/transfers for a 26 s build; weak evidence of multi-core test behavior; rejected (§4).
- **Path-filtered workflow:** leaves required checks pending; rejected (§6).
- **Workflow lockfiles (`gh actions-lock`):** not rejected forever — GitHub's strongest current guidance and Dependabot-compatible — but deferred to keep this change to one workflow + one Dependabot file and avoid zizmor policy work (§2).

## Verification actually performed (2026-12-21)

- Read `.github/workflows/csharp.yml`, `csharp/README.md`, `tools/package_macos.sh`, `csharp/**/*.csproj`, `csharp/Racer.sln`, `csharp/Directory.Build.props`, `tests/*.py`, relevant `tools/*.py` imports, `research/ci-runner-wait/00-summary-and-decision.md` and `04-workflow-optimization-research.md`, and `Racer.Game.Tests` sources/AssemblyInfo. Did not run builds, tests, package script, game, or audio.
- Ran `actionlint 1.7.12` on current workflow (exit 0) and on the proposed workflow in a temporary directory (exit 0).
- Ran `uvx zizmor` 1.33.1 offline and with `GH_TOKEN` (online) on current workflow (6 visible findings, exit 14) and on the temporary proposed workflow + proposed `dependabot.yml` (no findings, exit 0). Also ran zizmor `--format github` on current workflow (exit 14, annotations format checked).
- Smoke-tested the TRX summary/annotation Python snippet against a synthetic TRX file in `/tmp` (output summary and escaped annotation as expected).
- Queried public GitHub APIs / `git ls-remote` for action release tags, SHAs and `action.yml` metadata; fetched the primary docs and tool docs cited above. Checked PyPI JSON for `numpy` 2.5.5 (`requires_python >=3.12`). Checked local `gh release create/edit --help` for flags.

## Not verified

- No workflow was run on GitHub Actions; no build, `dotnet test`, Python unit tests, line-limit check, macOS packaging script, attestation, release draft/publish, or immutable-release setting was executed. The 2.5-minute PR target and per-project test times are unmeasured; parallel-process wall time and whether the slowest project needs sharding are unknown.
- Ubuntu runner startup/queue time, artifact upload/download time, and actual CI build-output size were not measured; the 432 MB local Release directory is an inspection of existing local outputs, not a fresh CI build.
- Dependabot's config was not validated by GitHub's service; only YAML syntax, docs and zizmor's dependabot audit were checked. Whether Dependabot updates NuGet lock files/version comments is taken from official docs and dependabot-core source/tests, not a live Dependabot PR.
- `zizmorcore/zizmor-action` was not run in Actions; behavior (`advanced-security: false` + `annotations: true`, exit-code propagation, version 1.33.1 wheel lock) is inferred from reading its `action.yml`, `action.sh` and README. The `download-actionlint.bash` URL at v1.7.12 was checked (HTTP 200) but not executed in CI.
- `actions/attest` was not run; the extra `artifact-metadata: write` requirement comes from its README, while the docs page lists only `id-token`/`attestations`/`contents`; whether GitHub accepts the job with that permission in production is not exercised. `actions/attest` output/attestation verification in `gh` was not run.
- The draft-then-publish `gh release create` / `gh release edit --draft=false` flow was not run; local `gh` help documents the flags, but the GitHub-hosted runner's `gh` version was not checked.
- The ruleset payload was not submitted or schema-validated against the live API (only read from docs/API reference and checked app ID via `GET /apps/github-actions`).
- Workflow lockfiles/`gh-actions-lock` were researched from docs/changelog but not installed or tested; interaction with zizmor tag-reference policy is inferred from zizmor's default blanket hash policy.
- The Python CI job (`numpy==2.5.5`, Python 3.13) and screenshot upload path were not executed; current tests produce no PNG screenshots, so screenshot upload is a future-convention path only.
- All API/tag/version facts are as of 2026-12-21; tags and action releases can move after this date.
