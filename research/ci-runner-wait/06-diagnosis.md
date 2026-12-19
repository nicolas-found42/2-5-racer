# 06 — Diagnosis: "CI takes forever waiting for a macOS runner"

> **Parent reconciliation (2026-12-19):** Linux feasibility was subsequently verified end-to-end: adding `SkiaSharp.NativeAssets.Linux` 4.159.0 (conditional on Linux) and installing `libfontconfig1`/`fonts-dejavu-core`, the full solution builds and all 78 tests pass in an Ubuntu 24.04 x64 container. The implemented fix moves `test` to `ubuntu-latest`, keeps `release` on `macos-latest`, and adds PR-only concurrency. See `00-summary-and-decision.md`.

Date of investigation: 2026-12-19 (UTC). Repo: `nicolas-found42/2-5-racer` @ `main` (`5430fde`).
Diagnosis agent: read-only on repo; only this file created. Temporary artifacts: `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-6/`.

## TL;DR verdict

1. **"Always waiting several minutes for a runner" is false as a general pattern.** The `csharp` workflow has existed only since 2026-12-18 19:31:34Z (it was introduced by PR #21). Of its 10 `test` job attempts, **all 7 successful runs had a queue delay (`job.started_at − job.created_at`) of 2–3 seconds** (median 3 s). Actual job runtime is 52–96 s; total run time is normally ~1–1.5 min, and the wait is step execution, not queueing.
2. **There was one real, ~28-minute bad episode on PR #21**, 2026-12-18 19:36–20:03Z (run `50373110520`, commit `d847fe1`):
   - Attempt 1: `test` job `155404890688` never acquired a runner (`runner_id: 0`, `runner_name: ""`, `steps: []`) and was **automatically cancelled after exactly 900 s (15 min)** with annotation *"The job was not acquired by Runner of type hosted even after multiple attempts"* plus *"Due to capacity constraints, jobs targeting macOS arm64 runners may experience longer queue times."*
   - Attempt 2: queued **603 s (10 min 3 s)** before getting runner `GitHub Actions 1000018458`, ran 18 s, then was cancelled by user `@nicolas-found42` (annotation *"The run was canceled by @nicolas-found42."*).
3. **Root cause of the bad episode (high confidence, ~0.9): GitHub-side capacity shortage for hosted macOS arm64 runners (`macos-latest`), not repo/workflow configuration.** The platform's hosted-runner acquisition attempt fails after an automatic 15-minute window. GitHub staff confirmed in `actions/runner-images#15291` (2026-11-12 and 2026-11-20 comments) that this is a macOS hosted-runner capacity issue, that `timeout-minutes` does not cause it, and that the 15-minute cancel is automatic. Multiple public reports from 2026-12-17/18 match this exact signature.
4. **An earlier, separate and already-fixed issue:** the first workflow version used `runs-on: macos-14` (commit `524da4e`). `macos-14` was retired 2026-11-02; jobs using it fail immediately with *"The configuration 'macos-14-arm64-us-default' is not supported"*. Commit `47e8498` ("ci: run on macos-latest, macos-14 is not available") fixed this at 19:33:56Z; run `50372685306` on `47e8498` passed with a 3 s queue. Current `.github/workflows/csharp.yml:23,37` already uses `macos-latest`.
5. **No repo-side blocking mechanics contribute:** `main` is unprotected (404 "Branch not protected"), rulesets `[]`, branch rules `[]`, repo self-hosted runners `total_count: 0`, no concurrency group in `.github/workflows/csharp.yml:1-52`, and Actions is enabled. Pages workflow (`ubuntu-latest`) had no multi-minute waits (81 jobs, median 6 s, max 23 s).
6. **Most likely reason the user perceives a recurring problem:** the PR #21 episode involved workflow churn and manual retries across ~33 minutes (two `macos-14` config failures, one 15-minute acquisition failure, one 10-minute queue for retry that was then cancelled by user, plus a tag run cancelled by user 7 s in). All runs after 20:03:41Z (6 `csharp` runs, 7 successful test jobs including 2026-12-19) queued in 2–3 s. GitHub's own issue threads also note retries "usually" help but can take several attempts during capacity dips.

---

## Feedback loop / reproduction

Because this is a historical CI/infrastructure problem, the tight loop is an API measurement/classification script over stored API snapshots (no repo mutation):

- Fetch: `python3 $TMP/fetch_jobs.py` (calls `GET /repos/nicolas-found42/2-5-racer/actions/runs?per_page=100` and `GET /repos/nicolas-found42/2-5-racer/actions/runs/{id}/attempts/{attempt}/jobs?per_page=100`).
- Check: `python3 $TMP/check_queue.py`

Output already run:

```
REPRO RED: run 50373110520 attempt1 test job cancelled after 900s with no runner (runner_name="") and no steps: True
GREEN baseline: all 7 successful latest-attempt test jobs queued <= 3s
latest-attempt test jobs: 10 outliers:
  (50377936251, 2.0, 'cancelled-user')
  (50373110520, 603.0, 'cancelled-user')
  (50372234034, 0.0, 'cancelled-no-runner')
```

The script is red-capable on the exact symptom (multi-minute no-runner cancellation) and green on the normal state (≤3 s queue). It is deterministic against `jobs.json`.

---

## Evidence

### A. Workflow history and current config

- `.github/workflows/csharp.yml` (current, `c553d2d` / `6a9aac9`):
  - `test`: `runs-on: macos-latest` (line 23), steps checkout@v4, setup-dotnet@v4 with `10.0.x`, `dotnet build csharp/Racer.sln -c Release`, `dotnet test csharp/Racer.sln -c Release --no-build` (lines 24–32).
  - `release`: `if: startsWith(github.ref, 'refs/tags/v')`, `needs: test`, `runs-on: macos-latest` (line 37), packages via `tools/package_macos.sh` (macOS-only script; needs `codesign`, `iconutil`, `sips`, `ditto`, `lipo`; builds osx-arm64 self-contained app — `tools/package_macos.sh:9,17-24,58-67`).
  - No `concurrency:` key, no `timeout-minutes:` anywhere in the 52-line file.
- `git show 524da4e:.github/workflows/csharp.yml` had `runs-on: macos-14`; `git diff 524da4e 47e8498` changes both jobs to `macos-latest`; commit `47e8498` is titled `ci: run on macos-latest, macos-14 is not available`.
- `GET /repos/nicolas-found42/2-5-racer/actions/workflows`:
  - `csharp` (id `459657905`) created `2026-12-18T14:31:34-05:00` = **2026-12-18 19:31:34Z**, updated `20:03:40Z`.
  - `pages-build-deployment` (id `457402320`) created 2026-12-16.
- `GET /repos/nicolas-found42/2-5-racer/actions/runs?per_page=100`: 37 total runs (27 Pages, 10 `csharp`).

### B. Every `csharp` `test` job attempt (from per-run `/attempts/{n}/jobs`)

All timestamps UTC. Queue = `started_at − created_at`; jobs cancelled before runner have `started_at = created_at`, `runner_id: 0`, `runner_name: ""`, `steps: []`, so queue column shows 0 only because of API normalization — true wait is created→completed.

| Run ID | Attempt | Event / branch / SHA | Job created | Job started | Completed | Queue / wall | Result | Runner | Annotations / notes |
|---|---|---|---|---|---|---|---|---|---|
| 50372234034 | 1 | PR `csharp-port` `524da4e` | 19:31:35 | 19:31:35 | 19:31:35 | 0 s | cancelled | none | labels `macos-14`; *"The configuration 'macos-14-arm64-us-default' is not supported"* (job `155401881496`) |
| 50372234034 | 2 | same (re-run at 19:33:02Z) | 19:33:04 | 19:33:04 | 19:33:04 | 0 s | cancelled | none | same unsupported `macos-14` annotation (job `155402819436`) |
| 50372685306 | 1 | PR `csharp-port` `47e8498` | 19:34:02 | 19:34:05 | 19:34:57 | **3 s / 52 s** | **success** | GitHub Actions 1000018451 | labels `macos-latest` |
| 50373110520 | 1 | PR `csharp-port` `d847fe1` | 19:36:22 | 19:36:22 | 19:51:22 | **900 s wall, no runner** | cancelled (auto) | `runner_id: 0`, empty name, `steps: []` | job `155404890688`: *"The job was not acquired by Runner of type hosted even after multiple attempts"* + *"Due to capacity constraints, jobs targeting macOS arm64 runners may experience longer queue times."* |
| 50373110520 | 2 | same (re-run at 19:53:15Z) | 19:53:17 | 20:03:20 | 20:03:38 | **603 s queue / 18 s exec** | cancelled (user) | GitHub Actions 1000018458 | job `155415228520`: *"The run was canceled by @nicolas-found42."*; cancelled during `setup-dotnet` (steps list non-empty) |
| 50377815836 | 1 | push `main` `c553d2d` | 20:03:42 | 20:03:44 | 20:04:45 | **2 s / 61 s** | **success** | GitHub Actions 1000018459 | main merge push |
| 50377936251 | 1 | push tag `v1.0.0` `c553d2d` | 20:04:26 | 20:04:28 | 20:04:35 | 2 s / 7 s | cancelled (user) | GitHub Actions 1000018461 | cancelled during checkout; *"The run was canceled by @nicolas-found42."*; release `v1.0.0` already created/published 20:03:38/20:04:23 |
| 50400457189 | 1 | PR `remove-web-app` `6a9aac9` | 22:20:00 | 22:20:03 | 22:21:09 | **3 s / 66 s** | **success** | GitHub Actions 1000018494 | |
| 50442439410 | 1 | push `main` `0b440f4` | 04:17:50 | 04:17:53 | 04:18:59 | **3 s / 66 s** | **success** | GitHub Actions 1000018532 | 2026-12-19 |
| 50444499484 | 1 | PR `car-cosmetic-parts` `6d3bbb2` | 04:39:55 | 04:39:57 | 04:41:22 | **2 s / 85 s** | **success** | GitHub Actions 1000018536 | 2026-12-19 |
| 50444914626 | 1 | PR `car-cosmetic-parts` `c14e6e5` | 04:44:25 | 04:44:27 | 04:45:24 | **2 s / 57 s** | **success** | GitHub Actions 1000018538 | 2026-12-19 |
| 50445064235 | 1 | push `main` `5430fde` | 04:45:59 | 04:46:02 | 04:47:38 | **3 s / 96 s** | **success** | GitHub Actions 1000018539 | 2026-12-19 |

Summary: successful `macos-latest` test queue times = `[3, 2, 2, 3, 3, 2, 3]` s; execution durations = `[52, 61, 66, 66, 57, 85, 96]` s. `release` jobs were all skipped (non-tag) or cancelled before runner (tag run), so no release job has ever run on a runner in visible history (`runner_id: null`).

### C. Pages workflow comparison (`ubuntu-latest`)

From the same jobs snapshot: 81 Pages jobs, queue min 0 s, median 6 s, max 23 s (all 37 Pages runs, 27 build and 54 other jobs). One Pages deploy failure at 04:18:55Z (run `50442438525`) was a deploy-step failure after a 19 s queue, unrelated to runner waiting.

### D. Repo configuration / permissions / protection

- `GET /repos/nicolas-found42/2-5-racer` → `private: false`, `visibility: public`, created `2026-12-17T03:27:55Z`.
- `GET /repos/nicolas-found42/2-5-racer/branches/main/protection` → HTTP 404 `{"message":"Branch not protected"}`; `/rulesets` → `[]`; `/rules/branches/main` → `[]`. **No required status checks gate merges**; PR #21 was merged manually at 20:03:39Z while its `test` check was cancelled (comment at 20:03:36Z: *"The hosted macOS arm64 job never got a runner (GitHub capacity); the same workflow passed on 47e8498."*).
- `GET .../actions/permissions` → `enabled: true`, `allowed_actions: all`; `GET .../actions/runners` → `total_count: 0`, `runners: []`; `GET .../actions/runner-groups` → 404 (user repo). No self-hosted runners/groups.
- No environments with approval gates except auto-created `github-pages` branch policy.

### E. GitHub status and external corroboration

- `GET https://www.githubstatus.com/api/v2/summary.json` at investigation time: `All Systems Operational`, Actions operational, Pages operational.
- `GET https://www.githubstatus.com/api/v2/incidents.json`: no Actions-tagged incident on 2026-12-18. Dec 18 entry is an "Incident with GitHub services" (impact `none`, no components, timestamp 20:30Z); per `03-run-history-evidence.md` §6 its update says push/LFS errors ~19:55–20:13Z, not runner capacity. The wait started 19:36:22Z, 19 minutes before that window, and the same label had succeeded at 19:34:02Z (3 s queue), so the status-page silence does not contradict label-level macOS capacity shortage — GitHub maintainer comment in `actions/runner-images#15291` explicitly says there is no status page for individual runner labels.
- External primary sources:
  - https://github.com/actions/runner-images/issues/15291 — maintainer `v-davit-ioramashvili` 2026-11-12: *"In these jobs a macOS arm64 machine is assigned but never comes online, so the job is re-queued and cancelled after 15 minutes. Your `timeout-minutes` doesn't cause this. It's intermittent on the hosting side and not caused by the image…"*; 2026-11-20: *"These jobs are cancelled because no machine becomes available in time. This is a capacity issue with the macOS hosted runners, not a problem with the images. We've seen it on arm64 `macos-15` and `macos-26`… The cancel after 15 minutes … is automatic, so you don't need to cancel anything yourself. There's no status page for individual runner labels…"* Issue remains open with matching 0-step, `runner_id: 0` reports on 2026-12-15 and 2026-12-17/18, including `macos-latest` (`macos-26-arm64`) on 2026-12-18 (`kolkov` comment 7845344380, runs 50309624391/50305899062).
  - https://github.com/actions/runner/issues/4833 — opened 2026-11-02: *"Hosted macOS jobs never acquire a runner and cancel after 15 minutes"*; matching API signature (`conclusion: cancelled`, `runner_name: ""`, zero steps, no logs, ~15 min), reports continuing Dec 9 and Dec 17 (`macos-latest`, "persistently"). Comment from a reporter's GitHub Support reply (Nov 5) confirms a "recent incident temporarily affected macOS hosted-runner capacity".
  - https://github.blog/changelog/2026-10-01-github-actions-macos-14-runner-image-retirement/ — macOS 14 images retired 2026-11-02; `macos-14`/`macos-14-large`/`macos-14-xlarge`; recommended arm64 labels include `macos-latest` (`macos-26`), `macos-15`, etc.
  - https://www.warpbuild.com/answers/why-are-macos-github-actions-jobs-queued-for-capacity (verified 2026-12-09) — summarizes the exact notices, says `macos-latest` = macOS 26 arm64, ~15-minute cancellation on acquisition failure, and lists plan macOS concurrency limit (5 concurrent on Free/Pro/Team, shared with larger runners).
- Account-wide uncertainty: the Free-plan macOS concurrency limit of 5 is shared across the account and private repos are not visible via API; I did not verify concurrent macOS jobs in other repos at 19:36Z. However, the check-run annotations explicitly name hosted capacity and acquisition failure, only one macOS job was pending in this repo, and multiple unrelated public repos reported the same signature on the same days, so account concurrency is at most a minor possible contributor, not the primary cause.

---

## Hypotheses (ranked, with falsification tests)

1. **H1 — GitHub-hosted macOS arm64 capacity shortage → acquisition failure after 15 min (CONFIRMED, high confidence ~0.9).**
   - Prediction: zero-step cancelled job, `runner_id: 0`, empty runner name, `runner_name: ""`, 900 s wall, check-run annotation "not acquired by Runner of type hosted…" + arm64 capacity notice, same behavior in other repos/labels, `timeout-minutes` irrelevant.
   - Observed: exactly all of these for job `155404890688` (`GET /check-runs/155404890688/annotations`, job JSON); independent GitHub staff confirmation and Dec 17–18 reports. Residual caveat: account-wide concurrency unseen.
2. **H2 — Retired `macos-14` label blocked initial runs (CONFIRMED for runs at 19:31/19:33Z, but NOT the cause of the 15-min wait; already fixed).**
   - Prediction: immediate unsupported-config annotation, zero runner, resolved by `macos-latest`.
   - Observed: jobs `155401881496`/`155402819436` failed with *"The configuration 'macos-14-arm64-us-default' is not supported"*; fixed by `47e8498`; the later stalled run used `macos-latest`. Falsified as the cause of the 900 s wait.
3. **H3 — Repo config, self-hosted runner, concurrency group, or required check / branch protection caused waits (RULED OUT).**
   - Prediction if true: workflow concurrency key, runner groups/labels misconfigured, protection/ruleset blocking, or all macOS runs affected.
   - Observed: no `concurrency`, no `timeout-minutes`, 0 self-hosted runners, no protection/rulesets, no required checks; 7/7 successful runs queue 2–3 s including 25 s before and 20 s after the stalled run. Falsified.
4. **H4 — Platform-wide GitHub Actions outage or status-page incident caused waits (RULED OUT as general incident; capacity shortage is label-scoped and not shown on status page).**
   - Prediction if true: Actions/Pages jobs on `ubuntu-latest` also queue, status incident tagged Actions.
   - Observed: Pages jobs median 6 s max 23 s; Actions operational with no Actions-tagged incident Dec 18; the Dec 18 push/LFS incident began ~19:55Z, 19 min after attempt 1 stuck. Falsified for general outage; consistent with H1's label-scoped shortage.
5. **H5 — No bug; normal CI runtime (52–96 s) or retry churn is misread as runner wait (CONTRIBUTING perception factor, confirmed in data).**
   - Prediction: queue times small while total run times 1–2 min; only one episode has multi-minute wait.
   - Observed: successful test jobs queue 2–3 s, run 52–96 s; one 28-min episode on PR #21 with repeated workflow edits/retries/cancellations. Explains why the symptom is not reproducible now and why it felt like "always" during that PR.

---

## What would falsify the diagnosis

- **Falsifies H1/capacity:** the same stalled job record (`155404890688`) showing a runner assigned (`runner_id > 0` or non-empty runner name), executed steps, or a cancellation reason other than hosted acquisition failure; or retries/no-config-change identical runs consistently acquiring runners in seconds while this repo's jobs still fail without the capacity annotations. Also falsified if GitHub later attributes this exact run to account-level concurrency exhaustion (e.g., other repos under this account holding all 5 macOS slots at 19:36–19:51Z).
- **Falsifies the "not always" conclusion:** any successful `csharp` run with queue wait >60 s on latest attempts (currently none; baseline max 3 s across 7 jobs), or multiple future runs reproducing multi-minute queues.
- **Falsifies H2:** already resolved — the `macos-14` annotation and commit `47e8498` are direct evidence; note it only affected the first two attempts, which were already cancelled/resolved before the 900 s wait.
- **Would falsify the proposed retry fix's safety:** a real test failure that has `conclusion == cancelled` and `steps == []` (unlikely; real failures have steps) or a `workflow_run` retry looping on non-acquisition cancellations. Test classification rule against historical run `50373110520`: attempt 1 job (`steps: []`) qualifies; attempt 2 (`steps` length 8, cancelled during setup-dotnet) must **not** be auto-retried.

---

## Ranked fix recommendations

**1. Add automatic bounded retry for zero-step, never-acquired jobs (best direct mitigation; works entirely around the platform bug).**
- Why: the 15-minute automatic cancel is GitHub-side and cannot be changed from workflow YAML (`timeout-minutes` only counts after a runner starts). Re-running is the only way to get a new acquisition attempt; community reports show a retry often succeeds (but may need several attempts during capacity dips, as documented in `runner-images#15291`).
- Design: add a small Linux workflow triggered on `workflow_run` completion of `csharp` (or a scheduled/`workflow_dispatch` watcher), with `permissions: { actions: write, contents: read }`, running on `ubuntu-latest` (observed queue ~6 s), that:
  1. reads `GET /repos/{owner}/{repo}/actions/runs/{run_id}/attempts/{attempt}/jobs`;
  2. selects jobs where `conclusion == "cancelled" && (steps == null || steps.length == 0)` and `runner_name == ""` (also check `runner_id == 0`; `check_run` annotation contains "not acquired by Runner of type hosted" if available);
  3. if any match and `run_attempt < 5`, calls `gh run rerun "$RUN_ID" --job "$JOB_ID"` (or `--failed` for the job subset);
  4. never retries jobs that executed steps (e.g., cancelled-by-user runs like tag run `50377936251` or attempt 2 job `155415228520`).
- Security/guardrails: `workflow_run` runs in default-branch context and must not check out or execute untrusted PR code; only call the API. Cap attempts (e.g., 4–5) to bound cost/queue load. Keep the final failure visible (do not mask real test failures).
- Verification: run the selector against stored historical jobs JSON — it must select job `155404890688` (run `50373110520` attempt 1) and reject the tag run's job (`steps` non-empty, cancelled by user), attempt 2 (`steps` non-empty), and success/failure jobs. Then dispatch a normal run and verify the `workflow_run` helper succeeds without rerunning a passing run; optionally test with a throwaway workflow containing a zero-step cancelled job if possible.

**2. Decouple fast PR feedback from macOS arm64 where possible (reduces exposure to the queue).**
- Move the pure .NET build/unit-test portion (`Racer.Core`, `Racer.Audio`, and whichever test projects don't need macOS native assets) to `ubuntu-latest`, keeping a macOS job only for what needs Apple Silicon/native assets (likely `Racer.Game.Tests`, smoke, and all of `release`). All projects target `net10.0`; only `Racer.Game` references `SkiaSharp.NativeAssets.macOS` (`csharp/src/Racer.Game/Racer.Game.csproj`) and `tools/package_macos.sh` is explicitly Darwin-only, so a full Linux build/test is **not yet verified** — first add a throwaway/test PR job on `ubuntu-latest` to see which projects restore/build/run there (SkiaSharp/SDL native assets may need Linux equivalents, or split tests to avoid `Racer.Game` on Linux).
- Expected effect: PRs get build/test feedback in ~1 min from Ubuntu capacity (observed Pages ubuntu median queue 6 s), while macOS remains for architecture-specific validation and tags. If Linux cannot run `Racer.Game`, at least keep the macOS job non-blocking for PRs (already no branch protection) or accept that release tags must use macOS.

**3. Add concurrency cancellation for PR refs (minor, reduces self-inflicted duplicate queue entries).**
- E.g. workflow-level or job-level `concurrency: { group: csharp-${{ github.ref }}, cancel-in-progress: ${{ github.event_name == 'pull_request' }} }` so rapid pushes don't leave old PR runs waiting for scarce macOS runners. Evidence shows only one job was queued in normal runs and each PR had at most 1–2 runs, so this would not have prevented the Dec 18 incident; it's cheap insurance. Avoid cancelling tag/release runs (`github.event_name == 'pull_request'` guard or separate group).

**4. Do NOT just switch `runs-on` to another hosted label.**
- `macos-latest` is already `macos-26` arm64 per the Oct 1 2026 changelog; `macos-15` and `macos-26` arm64 are both reported affected in `runner-images#15291`, and `-xlarge` arm64 shares the same account macOS limit and is also arm64. `macos-15-intel` would avoid the arm64 notice for tests but is the wrong architecture for this Apple Silicon release (`tools/package_macos.sh` requires arm64), and the project's test suite may rely on arm64 runtime. Not a reliable fix for release packaging.
- Self-hosted Mac / third-party macOS runner pool is the only way to remove GitHub-hosted macOS queue dependence, but adds maintenance/security burden; GitHub recommends self-hosted only for private repos with trusted workload. Given this repo's post-incident runs queue in 2–3 s and it's a small public project, defer until/unless multi-minute waits recur.

**5. Operational follow-up for release tags.**
- The only tag run (`v1.0.0`, run `50377936251`) was cancelled by user after 7 s during checkout, and every `release` job so far is skipped/cancelled without running. If a tag job hits acquisition failure, the release won't publish until retried; recommendation #1 should include tag runs (with `run_attempt` cap) and not be guarded away by concurrency. Also avoid manually creating the GitHub release before the tag workflow's `Publish release` step (the current `gh release create` would fail on duplicate release).

---

## Verification plan / success criteria

- **Immediate:** run selector test against historical jobs (above); monitor next ~10 `csharp` PR/push runs via `GET .../runs/{id}/attempts/{attempt}/jobs`: expect successful queue ≤5 s like baseline (7/7 ≤3 s), and if an acquisition failure occurs (runner_id 0, steps []), the helper retries automatically within ~1 min on ubuntu-latest and logs the retry count/attempt number.
- **After Linux split (if implemented):** run the new ubuntu job on a test PR; verify `dotnet build/test` passes on `ubuntu-latest`; compare PR check latency and runner queue; ensure macOS-only jobs remain for arm64/release. Success: PR fast checks no longer wait on macOS; macOS queue failures isolated to macOS-only checks.
- **For "always" regression monitoring:** keep `check_queue.py` (or equivalent) in a local/CI query over `jobs`: flag any successful job with queue >60 s or any zero-step cancelled job; current baseline n=7 successful, max 3 s.
- **Falsification check to revisit if phenomenon continues:** if future episodes show multi-minute waits with successful assignment (not acquisition failure) or show non-macOS jobs queuing, re-open investigation; that would point to a different cause (e.g., account concurrency, new outage, or workflow concurrency cancellation).

---

## Manifest

- **Path:** `/Users/nicolas/Documents/github/2-5-racer/research/ci-runner-wait/06-diagnosis.md`
- **Changed:** yes — created/overwrote this single output file only. No commits, no branches, no other repo modifications. Temp artifacts in `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-6/` (`fetch_jobs.py`, `check_queue.py`, `jobs.json`, `runs_pages.json`, `workflows.jsonl`).
- **Claims with evidence:**
  1. `csharp` workflow created 19:31:34Z Dec 18; 37 total repo runs (10 csharp, 27 pages) — `GET /actions/workflows`, `/actions/runs?per_page=100`.
  2. 7/7 successful csharp test jobs queued 2–3 s, ran 52–96 s; table of every attempt from `/runs/{id}/attempts/{n}/jobs`.
  3. Single bad episode run `50373110520` attempt 1: 900 s wall, `runner_id: 0`, `runner_name: ""`, `steps: []`, annotation "not acquired by Runner of type hosted even after multiple attempts" + arm64 capacity notice — `GET /actions/runs/50373110520/attempts/1/jobs` and `GET /check-runs/155404890688/annotations`; attempt 2 queue 603 s, cancelled 18 s in by `@nicolas-found42` — `/attempts/2/jobs`, `GET /check-runs/155415228520/annotations`.
  4. Initial `macos-14` runs cancelled with "The configuration 'macos-14-arm64-us-default' is not supported"; current workflow uses `macos-latest` after commit `47e8498` — annotations on `155401881496`/`155402819436`, `git diff 524da4e 47e8498`, `.github/workflows/csharp.yml:23,37`.
  5. No branch protection/rulesets/required checks; no self-hosted runners; no concurrency in workflow — API responses and workflow file.
  6. Pages ubuntu jobs median 6 s, max 23 s; no Actions incident on status page Dec 18 — API snapshot, `githubstatus.com/api/v2/*`.
  7. GitHub staff confirm macOS arm64 hosted capacity issue, auto 15-min cancel, timeout-minutes not cause, no per-label status — `runner-images#15291`, `actions/runner#4833`; macos-14 retirement and macos-latest=macos-26 — GitHub changelog 2026-10-01.
  8. Fix recommendations and falsifiers as above.
- **Unresolved / limitations:**
  - Exact initiator and reason for every cancellation is not in the API except where annotations exist: attempt 1 auto (acquisition failure annotation), attempt 2 and tag run cancelled by user `@nicolas-found42` (annotations); the two `macos-14` attempts failed config and were re-run at 19:33:02Z (who clicked re-run not visible, but `triggering_actor` is `nicolas-found42`; likely workflow fix push/rerun).
  - Account-wide macOS concurrency across other (possibly private) repos at 19:36–19:51Z cannot be verified with repo-scoped public API; GitHub annotations and cross-repo reports strongly favor platform capacity, but a contribution from account quota cannot be ruled out with 100% certainty.
  - No `release` job has ever actually run on a runner, so its queue behavior is inferred from the identical `runs-on: macos-latest` test job, not directly measured.
  - Linux split feasibility for `Racer.Game` tests is untested; `SkiaSharp.NativeAssets.macOS` is currently the only native package referenced.
  - Tag `v1.0.0` run cancellation and duplicate-release interaction not fully investigated beyond job steps/annotation; outside runner-wait primary cause.
  - Other research files `01-macos-runner-queue-research.md` and `03-run-history-evidence.md` exist in the same directory (not modified by me); this diagnosis corroborates their run-history statistics and adds the decisive check-run annotations and external staff confirmation.
