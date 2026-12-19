# Research 04 — Workflow changes and runner choices to eliminate macOS runner waits

> **Parent reconciliation (2026-12-19):** Agent 2 independently verified both `SkiaSharp.NativeAssets.Linux` + `libfontconfig1` and `SkiaSharp.NativeAssets.Linux.NoDependencies` pass all 78 tests on Linux; the final change uses `SkiaSharp.NativeAssets.Linux` + the apt step from this report, with the package reference conditional on `$([MSBuild]::IsOSPlatform('Linux'))`. See `00-summary-and-decision.md`.

Researched 2026-12-19 (UTC). Scope: `.github/workflows/csharp.yml`, `tools/package_macos.sh`, and first-party GitHub / action / runner-image sources. No workflow or source files were changed; the only file written is this report. Recommended YAML below is a **sketch, not applied**.

## Bottom line

1. **Move the `test` job to `ubuntu-latest`; keep `release` on `macos-latest`.** This is the only workflow/runner change that removes normal PR/main CI from the capacity-constrained macOS pool. GitHub documents macOS runners as demand-constrained (`macos-runner-capacity` note) and gives macOS a lower plan concurrency cap (5) than total standard jobs (20 on Free). Ubuntu standard runners are 4 vCPU / 16 GB (vs macOS `macos-latest` 3-core M1 / 7 GB) and free/unlimited on public repos.
2. **This is not a workflow-only flip.** `Racer.Game` references `SkiaSharp` 4.159.0, whose `net10.0` dependencies include only `SkiaSharp.NativeAssets.macOS` and `.Win32`. On Linux, `Racer.Game.Tests` will fail to load `libSkiaSharp.so` unless a Linux native package is added to `csharp/src/Racer.Game/Racer.Game.csproj` (details and apt prerequisites in `05-linux-toolchain-dependencies.md`). Treat that project change as a prerequisite to the runner move.
3. **Add PR-only workflow concurrency as a secondary mitigation.** Use a group scoped to the workflow and either the PR number or `github.head_ref`, with `github.run_id` fallback for non-PR events so `main`, tag, and manual runs are never cancelled. Concurrency removes stale/superseded PR runs, but it does **not** cure a single job waiting on a constrained macOS pool.
4. **Action/version and cache changes are hygiene, not queue fixes.** Current majors are `actions/setup-dotnet@v6` (latest `v6.1.0`, 2026-11-03) and `actions/checkout@v7` (latest `v7.0.1`, 2026-07-20); the workflow uses `v4`/`v4`. `setup-dotnet` caching exists but requires `packages.lock.json` files; this repo has none, so `cache: true` alone will fail.
5. **Paid/alternative runners do not fit the no-added-cost constraint.** Larger runners are unavailable to this personal-user public repo (only org/enterprise Team or Enterprise Cloud) and are billed even for public repos. Arm64 standard runners (`ubuntu-24.04-arm`, `ubuntu-26.04-arm`) are free for public repos but offer no documented queue advantage and share the standard concurrency pool. Self-hosted runners are explicitly discouraged for public repos because fork PR code can run on them.
6. **Release stays on macOS and is not on the PR path.** `tools/package_macos.sh` aborts unless `uname -s` is Darwin and uses `sips`, `iconutil`, `codesign`, `lipo`, `ditto`, `shasum` to build/sign/smoke-test the `osx-arm64` app. The `release` job's tag-only `if` and `needs: test` mean it never requests a runner on PR/main runs. Keep it on `macos-latest` (currently macOS 26 arm64).

## Ranked recommendation

| Rank | Change | Expected impact on "waiting for a runner" | Confidence | Main risk / prerequisite |
|---|---|---|---|---|
| 1 | Prerequisite: add `SkiaSharp.NativeAssets.Linux` 4.159.0 to `Racer.Game.csproj`; then change `test.runs-on` to `ubuntu-latest` (optionally add apt fonts/fontconfig step) | **High.** Removes PR/main CI from the macOS arm64 pool and its documented high-demand start delays; exposes CI to standard Linux pool with 4 vCPU/16 GB and higher account concurrency headroom | High for removing macOS exposure; medium-high for test parity until a Linux dry run passes | Native/font behavior on Linux (system-font arrow fallback in `RenderTests`), apt packages, `ubuntu-latest` now maps to Ubuntu 26.04 |
| 2 | Add top-level `concurrency` keyed per PR, non-PR keyed by `run_id`, cancel-in-progress only on `pull_request` | **Medium** for rapid PR pushes: supersedes older runs while they are pending/running, cutting duplicate queue entries and compute | High (documented syntax/semantics) | Must include `github.workflow` prefix (groups are repository-wide/case-insensitive); never group all `main`/tags with `cancel-in-progress: true`; old PR runs are cancelled, not kept for history |
| 3 | Keep `release` on `macos-latest`; no change to tag-only guard or `needs: test` | **Positive/neutral:** contains macOS usage to version tags; zero effect on PR waits because release never gets a runner off tags | High | Tag release still waits for the macOS pool; cost of a failed/slow tag release remains |
| 4 | Bump `actions/checkout@v4` → `@v7`, `actions/setup-dotnet@v4` → `@v6`; optionally enable NuGet lock files + setup-dotnet cache | **Low:** action setup is already 1–25 s in repo history; caching only trims restore/install seconds, not queue time | High for version facts; low for any wait impact | `cache: true` without lock files errors; lock files add repo churn; checkout v7 fork-checkout guard is for `pull_request_target`/`workflow_run` only |
| 5 | Consider `ubuntu-24.04-arm`/`ubuntu-26.04-arm` or paid/self-hosted runners | **None established / not recommended** | High that paid and self-hosted are unsuitable; arm64 queue effect unverified | Arm64 free only for public repos; no documented capacity benefit; larger runners paid and ineligible for user account; self-hosted public-repo security warning |

## 1. Runner labels, capacity, and jobs on different operating systems

### Current image mappings (first-party)

- `actions/runner-images` README (`https://raw.githubusercontent.com/actions/runner-images/main/README.md`, fetched 2026-12-19) lists:
  - `Ubuntu 26.04`, x64, YAML label **`ubuntu-latest` or `ubuntu-26.04`**.
  - `Ubuntu 24.04`, x64, `ubuntu-24.04`; `Ubuntu 26.04 Arm64`, `ubuntu-26.04-arm`; `Ubuntu 24.04 Arm64`, `ubuntu-24.04-arm`.
  - `macOS 26 Arm64`, arm64, **`macos-latest`, `macos-26`, or `macos-26-xlarge`**; `macOS 15 Arm64`, `macos-15`.
- GitHub docs, *Choosing the runner for a job* / *GitHub-hosted runners reference* (`https://docs.github.com/en/actions/reference/runners/github-hosted-runners`, fetched 2026-12-19), public-repo standard table:
  - Linux x64: 4 CPU, 16 GB RAM, 14 GB SSD; labels `ubuntu-latest`, `ubuntu-24.04`, `ubuntu-22.04`, `ubuntu-26.04`.
  - Linux arm64: 4 CPU, 16 GB, 14 GB; labels `ubuntu-24.04-arm`, `ubuntu-22.04-arm`, `ubuntu-26.04-arm`.
  - macOS arm64: **3 (M1) CPU, 7 GB RAM, 14 GB SSD**; labels `macos-latest`, `macos-15`, `macos-26`, `xcode-27`.
  - macOS Intel: 4 CPU, 14 GB; `macos-15-intel`, `macos-26-intel`.
  - "Use of the standard GitHub-hosted runners is free and unlimited on public repositories."
- GitHub docs note `-latest` is the latest stable image GitHub provides and may not be the newest OS release. Because `ubuntu-latest` now rolls to Ubuntu 26.04, pin `ubuntu-24.04` if stability against that OS transition is preferred; both are documented 4 vCPU/16 GB Linux labels.

### Availability, queueing, and concurrency

- GitHub docs *Actions limits* (`https://docs.github.com/en/actions/reference/limits`; raw `https://raw.githubusercontent.com/github/docs/main/content/actions/reference/limits.md`):
  - Job concurrency limits for GitHub-hosted runners: Free **20 total / 5 macOS**; Pro **40 / 5**; Team **60 / 5**; Enterprise **500 / 50**. The macOS cap is shared across standard and larger macOS runners. Support can increase limits.
  - Same page embeds the macOS capacity note: *"During periods of high demand, jobs that run on macOS runners may take longer to start. GitHub monitors macOS usage and plans capacity to meet demand over time."* (`https://raw.githubusercontent.com/github/docs/main/data/reusables/actions/macos-runner-capacity.md`).
- `https://docs.github.com/en/actions/reference/runners/larger-runners` says standard GitHub-hosted runners with prescribed labels such as `ubuntu-latest` are always in a "warm" state, while larger runners may need VM assignment time. This is not a zero-queue guarantee for standard Linux, but there is no Linux-specific high-demand warning comparable to the macOS note.
- Local repo history (further detail in `03-run-history-evidence.md` and `01-macos-runner-queue-research.md`): all nine runner-assigned `csharp` `test` jobs used `macos-latest`; eight had 2–3 s queue waits, and one awaiting re-run waited **603 s** before getting a runner. The release job was always skipped/cancelled without a runner on non-tag runs. Those waits are pool capacity, not the account's 5-macOS concurrency cap (this workflow normally runs one test job at a time). Moving the job to Ubuntu directly addresses that pool; concurrency alone does not fix a single run waiting in a cold/constrained macOS pool.

### Can one workflow mix OSes?

Yes. GitHub docs, *Choosing the runner for a job* (`https://docs.github.com/en/actions/how-tos/write-workflows/choose-where-workflows-run/choose-the-runner-for-a-job`; reusable `.../choosing-runner-github-hosted.md`): *"If you use a GitHub-hosted runner, each job runs in a fresh instance of a runner image specified by `runs-on`."* `runs-on` is a per-job key, so `test` can use `ubuntu-latest` while `release` uses `macos-latest`; `needs: test` is an ordinary job dependency and does not require the same runner OS. No artifact handoff is needed because `release` checks out the repo and rebuilds/publishes `osx-arm64` itself.

### .NET 10 on Ubuntu

- `actions/runner-images` `Ubuntu2604-Readme.md` (`https://raw.githubusercontent.com/actions/runner-images/main/images/ubuntu/Ubuntu2604-Readme.md`, fetched 2026-12-19) lists `.NET Core SDK` including `10.0.115`, `10.0.204`, `10.0.303`, `10.0.404` in the `.NET Tools` section. Exact patch list changes as images refresh; the important fact is .NET 10 is a first-class installed SDK, and `setup-dotnet` can resolve/install `10.0.x` cross-platform.
- All projects target `net10.0`; `Racer.Game` pulls `ppy.SDL3-CS` 2026.1217.0 (includes `runtimes/linux-x64/native/libSDL3.so` and linux-arm64, verified in local NuGet cache) and `SkiaSharp` 4.159.0. **Skia is the blocker**: its local `.nuspec` `net10.0` group depends only on `SkiaSharp.NativeAssets.macOS` and `SkiaSharp.NativeAssets.Win32`; `SkiaSharp.NativeAssets.macOS` has only `runtimes/osx/native/libSkiaSharp.dylib`. Adding `SkiaSharp.NativeAssets.Linux` 4.159.0 (confirmed on NuGet; `runtimes/linux-x64/native/libSkiaSharp.so` and linux-arm64 present) is required. Its Linux `.so` links `libfontconfig.so.1`; prefer it over `.NoDependencies` because `RenderTests.TextMeasuresWithLetterSpacingAndFallback` expects system-font arrow glyphs via `SKFontManager.Default.MatchCharacter`.
- Workflow-only alternatives (running only `Racer.Tests`/`Racer.Audio.Tests` on Ubuntu while `Racer.Game.Tests` stays on macOS) do **not** eliminate waits because a macOS job remains required on every PR. They are inferior to the one-package Linux prerequisite.

## 2. `actions/setup-dotnet` and `actions/checkout` versions and caching

Fetched from GitHub REST API `releases/latest` and raw `main` on 2026-12-19:

| Action | Current latest | Current major | Workflow uses | Notes |
|---|---|---|---|---|
| `actions/setup-dotnet` | `v6.1.0` (published 2026-11-03) | **v6** (`v6.0.0`, 2026-07-16) | `@v4` | `action.yml` runs `using: node24`; supports `dotnet-version`, `cache`, `cache-dependency-path`, `architecture`, `check-latest`. README: v6 migrated internals to ESM with "No changes to action inputs, outputs, or behavior"; v5 breaking change was Node 20 → Node 24 requiring runner ≥ `v2.327.1`. |
| `actions/checkout` | `v7.0.1` (published 2026-07-20) | **v7** (`v7.0.0`, 2026-06-18) | `@v4` | v7 README: safer fork handling (refuses fork checkout on `pull_request_target`/`workflow_run` unless `allow-unsafe-pr-checkout: true`), ESM/dependency updates. v6 moved persisted credentials to `$RUNNER_TEMP`; authenticated Docker container actions need runner ≥ `v2.329.0`. This workflow uses neither trigger nor container actions. |

### setup-dotnet caching: works, but not with this repo as-is

From `https://raw.githubusercontent.com/actions/setup-dotnet/main/README.md` (`## Caching NuGet Packages`) and `action.yml`:

- `cache` defaults to `false`; caches the NuGet **global-packages** folder using `@actions/cache`.
- The action searches for NuGet lock files named **`packages.lock.json`**, hashes them for the cache key, and **"If lock file does not exist, this action throws error."** Use `cache-dependency-path` for multiple/non-root files (wildcards or list supported).
- Documented example: `cache: true` together with `dotnet restore --locked-mode`.
- Repo check: `find csharp -name packages.lock.json -o -name global.json -o -name NuGet.config` returned nothing. Therefore adding `cache: true` now would break the job. To use it, first enable NuGet lock files (e.g., `RestorePackagesWithLockFile`) and commit them, then set `cache-dependency-path: '**/packages.lock.json'`; otherwise skip caching or use `actions/cache` explicitly on `~/.nuget/packages`.
- Queue impact: observed `setup-dotnet` step times were 1–25 s in repo history, so this is not a multi-minute-wait fix. It is optional after the runner migration.

## 3. PR-only concurrency: syntax, semantics, pitfalls

Official docs: `https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-workflow-concurrency` and `https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#concurrency`.

- At workflow level, a concurrency group can be any string/expression using `github`, `inputs`, or `vars` contexts. Only one running job/workflow per group; a new queued run is `pending` and, by default, cancels an existing pending run in that group. `cancel-in-progress: true` (or a boolean expression) also cancels the currently running job/workflow in that group. `cancel-in-progress` may be an expression using allowed contexts.
- Group names are **case-insensitive** and shared repository-wide; docs warn that names must be unique across workflows unless you intend cross-workflow cancellation. Prefixing with `github.workflow` prevents collisions.
- Trigger path filters (`pull_request.paths`) only decide whether a run is created; they do not stop an older already-queued PR run when a newer commit is pushed. Concurrency handles that supersession.

### `github.ref` vs `github.head_ref` (and PR number)

| Key | Value on `pull_request` | Value on `push`/`workflow_dispatch` | Consequence if used as group with `cancel-in-progress: true` |
|---|---|---|---|
| `github.ref` | PR merge ref `refs/pull/<PR_NUMBER>/merge` (`https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows`) | `refs/heads/main`, `refs/tags/v1.0.0`, or branch | Stable per PR, so good for cancelling PR updates **only if** cancellation is conditional. Unconditional use also cancels previous `main` runs on successive pushes and can make a manual dispatch on `main` cancel a push run. Tags have distinct refs so separate tag releases do not cancel each other. |
| `github.head_ref` | Source branch name; only defined for `pull_request`/`pull_request_target` (`https://docs.github.com/en/actions/reference/workflows-and-actions/contexts`) | Undefined | Docs' fallback pattern `${{ github.head_ref || github.run_id }}` gives unique groups for non-PR events so they are never cancelled. Edge case: two PRs from different forks with the same branch name share a key and cancel each other. |
| `github.event.pull_request.number` | PR number (from `github.event` payload) | Undefined → `github.run_id` | Unique and stable per PR even across forks; best fit for this workflow. |

`github.run_id` is unique per workflow run within the repository and does not change on re-run (contexts docs).

### Recommended concurrency block

Official documented fallback pattern (from concurrency docs):

```yaml
concurrency:
  group: ${{ github.workflow }}-${{ github.head_ref || github.run_id }}
  cancel-in-progress: true
```

Hardened variant recommended here (avoids cross-fork branch-name collisions and makes non-PR no-cancel explicit):

```yaml
concurrency:
  group: ${{ github.workflow }}-${{ github.event.pull_request.number || github.run_id }}
  cancel-in-progress: ${{ github.event_name == 'pull_request' }}
```

Behavior of the recommended block:

- **PR opened/synchronize/reopened:** same group `csharp-<PR number>`; new run cancels the previous run (even if it is still waiting for a runner), `cancel-in-progress` is `true`.
- **Push to `main`, push tag `v*`, `workflow_dispatch`:** PR number is undefined, so group is `csharp-<unique run_id>`; `cancel-in-progress` is `false`. No main CI run cancels another, no tag release is cancelled, and a manual dispatch cannot cancel a push run.
- **Pitfalls avoided:** unique cross-workflow prefix; no unconditional cancellation of `main`/tag runs; no reliance on `github.ref` alone; `queue: max` is not combined with `cancel-in-progress` (invalid per docs). Keeping `cancel-in-progress` false on non-PR events is belt-and-suspenders because their group is already unique.
- **Tradeoff:** cancelled PR runs show as cancelled and their logs stop; the latest commit still gets a fresh check. This is intended.

## 4. Runner alternatives

| Option | First-party support | Cost / eligibility for this repo | Verdict |
|---|---|---|---|
| `ubuntu-latest` standard x64 | Docs: 4 vCPU/16 GB, 20/40/60/500 total concurrent cap by plan; standard runners free/unlimited on public repos (`github-hosted-runners`, `actions-runner-pricing`) | Free; repo is public (`GET /repos/nicolas-found42/2-5-racer`: `private: false`, owner type `User`) | **Primary choice** for build/test |
| Standard arm64 `ubuntu-24.04-arm` / `ubuntu-26.04-arm` | Docs list 4 vCPU/16 GB public-repo arm64 labels; GitHub Changelog 2025-08-07: arm64 standard hosted runners GA for public repos, 4 vCPU, **public repos only**, free | Free; arm64 fixed only available in public repos; private repos need paid larger arm runners | **Viable fallback/experiment only.** No documented shorter queue; same account concurrency pool. SkiaSharp Linux package and SDL package include linux-arm64 natives. |
| Larger runners (including macOS larger) | `larger-runners` reference; pricing page: only for **organizations/enterprises on GitHub Team or Enterprise Cloud**, billed per minute, **"Larger runners are not free for public repositories"**; macOS larger arm64 is `macos-latest-xlarge` (5 vCPU M2) | Paid; personal-user-owned repo is ineligible as-is; violates no-added-cost budget | **Not recommended.** Paid larger macOS could bypass slow standard macOS capacity only by spending money, not applicable here. |
| Self-hosted | Docs *Adding self-hosted runners*: **"We recommend that you only use self-hosted runners with private repositories"** because forks of a public repo can run dangerous code on the machine via a PR; Free/Pro/Team/etc. self-hosted usage is not billed per minute, but hardware/ops/security are yours | Indirect cost; public repo fork-code risk; requires persistent machine and hardening | **Not recommended.** |
| Third-party hosted runners (e.g., RunsOn, Blacksmith, WarpBuild) | Not GitHub first-party docs; requires marketplace app/account/billing | Likely paid / external account; out of budget and trust scope | **Not recommended under constraints.** |

`ubuntu-slim` (1 CPU/5 GB, public-repo standard) is documented but weaker than `ubuntu-latest`; no queue benefit documented.

## 5. Release job and `tools/package_macos.sh`

Verified by reading `tools/package_macos.sh` (lines cited):

- Line 15: `[ "$(uname -s)" = Darwin ] || { echo "macOS only (needs codesign, iconutil, ditto)"; exit 1; }`.
- Lines 18–20: `dotnet publish csharp/src/Racer.Game -c Release -r osx-arm64 --self-contained true ... -o dist/publish`.
- Lines 22–29: build `.icns` via `sips` and `iconutil`.
- Lines 56–62: ad-hoc sign via `codesign --force --deep --sign -`, verify with `codesign --verify --deep --strict`, verify executable and every `*.dylib` with `file`/`lipo` for `arm64`.
- Lines 64–69: smoke-run `dist/2-5 Racer.app/Contents/MacOS/Racer --mute --frames 180 --capture dist/smoke.png` under dummy SDL drivers and assert `180 frames`.
- Lines 71–73: zip via `ditto -c -k --sequesterRsrc --keepParent`, checksum via `shasum -a 256`.
- Line 10 prepends `$HOME/Library/Application Support/dotnetup/dotnet` to PATH; on a hosted runner that path is absent, but `setup-dotnet` has already put working `dotnet` next on PATH, so this is harmless.

Therefore the release job must remain on a macOS arm64 runner (`macos-latest`, currently macOS 26 arm64). It uses ad-hoc signing only (no certificates/secrets), and `gh release create` uses `github.token` with `contents: write`. Its guard `if: startsWith(github.ref, 'refs/tags/v')` plus `needs: test` means:

- On PRs and pushes to `main`, the release job is skipped and requests no runner (confirmed by repo run history: `runner_id: null`, no steps).
- On `v*` tag pushes, `test` runs first (on Ubuntu after the move), then `release` requests a macOS runner once. Only tag releases still face macOS queue delay.
- Cross-OS `needs: test` is valid; release re-checks out the tagged commit and rebuilds, so no artifact transfer is needed.
- Pinning `runs-on: macos-26` instead of `macos-latest` would make the image explicit; it does not change pool capacity or PR behavior. Optional only.

## 6. Concrete recommended workflow diff sketch (NOT applied)

Prerequisite outside the workflow (owned by Linux toolchain research; required for full solution tests to run on Ubuntu):

```diff
--- a/csharp/src/Racer.Game/Racer.Game.csproj
+++ b/csharp/src/Racer.Game/Racer.Game.csproj
@@
     <PackageReference Include="SkiaSharp" Version="4.159.0" />
     <PackageReference Include="SkiaSharp.NativeAssets.macOS" Version="4.159.0" />
+    <PackageReference Include="SkiaSharp.NativeAssets.Linux" Version="4.159.0" />
```

Workflow diff sketch:

```diff
--- a/.github/workflows/csharp.yml
+++ b/.github/workflows/csharp.yml
@@
 on:
   pull_request:
     paths: ['csharp/**', 'tools/**', 'tests/**', 'data/**', '.github/workflows/csharp.yml']
   push:
     branches: [main]
     tags: ['v*']
   workflow_dispatch:
 
+# Cancel superseded PR runs only. Non-PR runs get a unique run_id group and are
+# never cancelled (main pushes, tags/releases, manual dispatches stay independent).
+concurrency:
+  group: ${{ github.workflow }}-${{ github.event.pull_request.number || github.run_id }}
+  cancel-in-progress: ${{ github.event_name == 'pull_request' }}
+
 permissions:
   contents: read
@@
 jobs:
   test:
-    runs-on: macos-latest
+    runs-on: ubuntu-latest
     steps:
-      - uses: actions/checkout@v4
-      - uses: actions/setup-dotnet@v4
+      - uses: actions/checkout@v7
+      - uses: actions/setup-dotnet@v6
         with:
           dotnet-version: '10.0.x'
+      - name: Install Linux rendering dependencies
+        run: sudo apt-get update && sudo apt-get install -y libfontconfig1 fonts-dejavu-core
       - name: Build
         run: dotnet build csharp/Racer.sln -c Release
       - name: Test
         run: dotnet test csharp/Racer.sln -c Release --no-build
 
   release:
     if: startsWith(github.ref, 'refs/tags/v')
     needs: test
     runs-on: macos-latest
@@
-      - uses: actions/checkout@v4
-      - uses: actions/setup-dotnet@v4
+      - uses: actions/checkout@v7
+      - uses: actions/setup-dotnet@v6
         with:
           dotnet-version: '10.0.x'
```

Notes on the diff:

- The apt step is defense-in-depth; `libfontconfig1`/fonts may already be present on the Ubuntu image, but the workflow should not rely on transitive installs. `fonts-noto-color-emoji` is already in the runner image toolset.
- If pinning for stability against `ubuntu-latest` moving to Ubuntu 26.04, change `runs-on` to `ubuntu-24.04` (both are documented 4 vCPU/16 GB x64 standard labels). Prefer a dry-run PR on the current `ubuntu-latest` first.
- Optional cache addition only after adding lock files:
  ```yaml
  # only if packages.lock.json files are committed (repo currently has none)
  cache: true
  cache-dependency-path: '**/packages.lock.json'
  ```
- Action bumps are separable; if you want minimal risk in the first PR, land the runner move + concurrency first and bump actions separately. Nothing in the queue fix depends on the action bumps.

## 7. Risks, validation, and unresolved items

- **Linux test parity unverified in this report.** Package/compile evidence indicates Ubuntu is viable after adding Linux Skia assets; actual Linux execution of `dotnet test` (especially font fallback in `RenderTests.TextMeasuresWithLetterSpacingAndFallback` and menu text hit-testing in `MenuFlowTests`) still needs a CI dry-run. If fonts differ, adjust apt packages (fontconfig + DejaVu/Noto) rather than reverting to macOS.
- **`ubuntu-latest` moving target.** It currently maps to Ubuntu 26.04. If unexpected runner-image regressions occur, pin `ubuntu-24.04` without changing the capacity logic.
- **Ubuntu can still queue in theory.** GitHub publishes no zero-queue SLA for standard runners; account-wide job concurrency (20+ total) or a GitHub-wide incident could queue Ubuntu jobs. The change removes the specific documented macOS high-demand mechanism and the 5-job macOS cap path.
- **Concurrency cancels PR runs by design.** Required status checks will show the latest run; cancelled old runs are expected. No `main`/tag/manual cancellation occurs with the recommended group/expression.
- **Release still waits on macOS for tags.** This is unavoidable while packaging macOS arm64 with macOS-only tools. Its queue delay affects releases only, not PRs.
- **Unresolved:** exact owner plan tier (Free/Pro/Team) was not queried; regardless, macOS cap is 5 on Free/Pro/Team and standard public runners are free/unlimited. Whether GitHub's Jan–Feb capacity additions reduce macOS waits is future/out of scope. Whether `macos-15` pinning or arm64 Ubuntu has shorter queues is not documented and not relied upon.

## 8. Primary sources (all fetched 2026-12-19)

- GitHub docs, *Choosing the runner for a job*: `https://docs.github.com/en/actions/how-tos/write-workflows/choose-where-workflows-run/choose-the-runner-for-a-job`; raw reusable: `https://raw.githubusercontent.com/github/docs/main/data/reusables/actions/jobs/choosing-runner-github-hosted.md`.
- GitHub docs, *GitHub-hosted runners reference*: `https://docs.github.com/en/actions/reference/runners/github-hosted-runners`.
- GitHub docs, *Actions limits*: `https://docs.github.com/en/actions/reference/limits`; raw `https://raw.githubusercontent.com/github/docs/main/content/actions/reference/limits.md`; macOS capacity reusable: `https://raw.githubusercontent.com/github/docs/main/data/reusables/actions/macos-runner-capacity.md`.
- GitHub docs, *Control the concurrency of workflows and jobs*: `https://docs.github.com/en/actions/how-tos/write-workflows/choose-when-workflows-run/control-workflow-concurrency`; workflow syntax `https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax#concurrency`.
- GitHub docs, *Contexts*: `https://docs.github.com/en/actions/reference/workflows-and-actions/contexts`; *Events that trigger workflows*: `https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows`.
- GitHub docs, *Larger runners reference*: `https://docs.github.com/en/actions/reference/runners/larger-runners`; *Actions runner pricing*: `https://docs.github.com/en/billing/reference/actions-runner-pricing`; *GitHub Actions billing*: `https://docs.github.com/en/billing/concepts/product-billing/github-actions`.
- GitHub Changelog, arm64 hosted runners for public repos GA (2025-08-07): `https://blog.github.com/changelog/2025-08-07-arm64-hosted-runners-for-public-repositories-are-now-generally-available`.
- GitHub docs, *Adding self-hosted runners*: `https://docs.github.com/en/actions/how-tos/manage-runners/self-hosted-runners/add-runners`.
- `actions/runner-images` README and image readmes: `https://raw.githubusercontent.com/actions/runner-images/main/README.md`, `https://raw.githubusercontent.com/actions/runner-images/main/images/ubuntu/Ubuntu2604-Readme.md`.
- Actions releases/APIs: `https://api.github.com/repos/actions/setup-dotnet/releases/latest` (`v6.1.0`), `https://api.github.com/repos/actions/setup-dotnet/releases/tags/v6.0.0`, `.../tags/v5.0.0`, `https://api.github.com/repos/actions/checkout/releases/latest` (`v7.0.1`), `.../tags/v7.0.0`, `.../tags/v5.0.0`.
- Action docs/metadata: `https://raw.githubusercontent.com/actions/setup-dotnet/main/action.yml`, `https://raw.githubusercontent.com/actions/setup-dotnet/main/README.md`, `https://raw.githubusercontent.com/actions/checkout/main/action.yml`, `https://raw.githubusercontent.com/actions/checkout/main/README.md`.
- NuGet: `https://www.nuget.org/packages/SkiaSharp.NativeAssets.Linux/4.159.0`, `https://www.nuget.org/packages/SkiaSharp.NativeAssets.Linux.NoDependencies/4.159.0`, flatcontainer nupkgs for `SkiaSharp.NativeAssets.Linux` 4.159.0 and `SkiaSharp` 4.159.0; local `~/.nuget/packages/skiasharp/4.159.0/skiasharp.nuspec`, `~/.nuget/packages/ppy.sdl3-cs/2026.1217.0/runtimes/linux-x64/native/libSDL3.so`.
- Repo API: `https://api.github.com/repos/nicolas-found42/2-5-racer` (`private: false`, owner type `User`).
- Local repo files: `.github/workflows/csharp.yml` lines 1–52, `tools/package_macos.sh` lines 1–74, `csharp/src/Racer.Game/Racer.Game.csproj`, `csharp/tests/Racer.Game.Tests/RenderTests.cs`, `MenuFlowTests.cs`, `Scripted.cs`.

## Manifest

- Path: `/Users/nicolas/Documents/github/2-5-racer/research/ci-runner-wait/04-workflow-optimization-research.md`
- Changed: **yes** — created this report only. No workflow, source, csproj, script, branch, or commit changes; no temp artifacts outside the approved temp directory.
- Key claims with evidence:
  - `ubuntu-latest` currently maps to Ubuntu 26.04 x64: `actions/runner-images/main/README.md` available-images table (fetched 2026-12-19).
  - `macos-latest` maps to macOS 26 arm64, 3-core M1 / 7 GB; Ubuntu standard 4 CPU / 16 GB; public standard runners free/unlimited: docs `github-hosted-runners` and `choose-the-runner-for-a-job`.
  - macOS high-demand start delays and 5-job macOS concurrency cap: raw `macos-runner-capacity.md` + `limits.md`; Free/Pro/Team/Enterprise table.
  - Mixed-OS jobs valid: `choosing-runner-github-hosted.md` ("each job runs in a fresh instance ... specified by runs-on") + per-job `runs-on` workflow syntax.
  - .NET 10 present on Ubuntu 26.04 image: `Ubuntu2604-Readme.md` `.NET Tools`; Linux Skia prerequisite: `SkiaSharp` 4.159.0 `.nuspec` dependencies + NuGet `SkiaSharp.NativeAssets.Linux` 4.159.0 runtime contents and `libfontconfig.so.1` string.
  - Current action majors/versions and breaking notes: GitHub REST `releases/latest` and `releases/tags` for setup-dotnet (`v6.1.0`, `v6.0.0`, `v5.0.0`) and checkout (`v7.0.1`, `v7.0.0`, `v5.0.0`); setup-dotnet README caching section and `action.yml` (`cache`, `cache-dependency-path`, Node 24); repo has no `packages.lock.json`.
  - Concurrency syntax/semantics and pitfalls: official concurrency docs + workflow syntax + contexts + events pages; recommended group uses `github.event.pull_request.number || github.run_id` and `github.event_name == 'pull_request'`.
  - Larger runners eligibility/billing: `larger-runners` docs + `actions-runner-pricing` ("only available for organizations and enterprises using Team or Enterprise Cloud"; "not free for public repositories"); repo API shows public User-owned repo.
  - Self-hosted public-repo warning: `add-runners` docs warning.
  - Release requirements: read `tools/package_macos.sh` lines 10, 15, 18–29, 56–73; release trigger guard at `csharp.yml:34-52`; `release` only on tags and never runner-assigned on PR/main in repo run history.
- Unresolved: actual Linux execution of tests after adding Linux Skia asset (needs CI dry-run; 05 covers package/build feasibility); exact owner plan tier (not needed for macOS-5 cap or public free tier); whether arm64 Ubuntu or pinned macOS image has any capacity difference (undocumented; not recommended as primary fix); future GitHub macOS capacity changes.
