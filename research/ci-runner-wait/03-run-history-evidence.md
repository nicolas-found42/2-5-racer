# 03 — Run history evidence: runner queue waits (`csharp` workflow)

**Fetch timestamp (UTC):** `2026-12-19T06:12:39Z` (GitHub Actions REST API; repo-wide in-progress/queued check in the same fetch). GitHub Status API checked `2026-12-19T06:13:27Z` and re-checked `2026-12-19T06:14Z` (status page `updated_at`: `2026-12-19T06:09:20Z`).

All timestamps are UTC with GitHub's 1-second resolution. **Queue wait** here = `job.started_at − job.created_at` (includes runner allocation/provisioning; `Set up job` starts ~0–1 s after `job.started_at`). **Execution** = `job.completed_at − job.started_at`. Durations are fetched/computed by script, not estimated.

## 1. Endpoints, filters, pagination

Repo: `nicolas-found42/2-5-racer` (public), authenticated `gh` CLI. No repo files were modified except this file.

| What | Endpoint / filter | Result |
|---|---|---|
| Workflows | `GET /repos/nicolas-found42/2-5-racer/actions/workflows` | 2 workflows: `csharp` id `459657905` (`.github/workflows/csharp.yml`), `pages-build-deployment` id `457402320` (`dynamic/pages/pages-build-deployment`) |
| `csharp` runs | `GET .../actions/workflows/459657905/runs?per_page=100` (`--paginate --slurp`) | 10 runs total (#1–#10), 1 page |
| Pages runs | `GET .../actions/workflows/457402320/runs?per_page=100` (`--paginate --slurp`) | 27 runs total (#1–#27), 1 page |
| Jobs per run | `GET .../actions/runs/{run_id}/jobs?per_page=100` for all 37 runs (`--paginate --slurp`) | 27 `csharp` jobs + 81 Pages jobs = 108 jobs, all fetched |
| Earlier attempts | `GET .../actions/runs/{run_id}/attempts/{1,2}/jobs` for runs `50372234034`, `50373110520` (the only runs with `run_attempt=2`) | 8 jobs; attempt 1 of both runs was never runner-assigned |
| Current queue | `GET .../actions/runs?per_page=100` (`--paginate --slurp`), filter `status ∈ {queued,in_progress,waiting,pending,requested}` | 37 runs repo-wide, **0 queued/in_progress** at `2026-12-19T06:12:39Z` |
| GitHub Status | `https://www.githubstatus.com/api/v2/summary.json`, `/incidents.json` (`curl`, no auth) | Actions **operational**, Pages **operational**; no Dec 18 Actions incident (details §6) |

Raw fetch (all 37 runs with full job + step records) saved to `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-3/actions_data.json`; scripts `fetch.py`, `analyze.py`, `stats.py` in the same directory.

## 2. `csharp` workflow — per-run and per-job facts (all 10 runs)

`test` job is the only job that ever ran on a runner. `release` job has `needs: test` / tag guard; it was **skipped** (7 successful runs) or **cancelled** (3 cancelled runs), never assigned a runner (`runner_id: null`, `runner_name: null`), so there is no release-job queue data.

| Run | Run ID | Event | Branch | SHA | Concl. | Run created | Job | Labels | Runner name / id | Job created | Job started | Job completed | Queue wait | Exec | Note |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| #1 | 50372234034 | pull_request | csharp-port | `524da4e` | cancelled | 19:31:34 (Dec 18) | test (att 1) | macos-14 | none (`0`) | 19:31:35 | 19:31:35* | 19:31:35 | 0 s* | 0 s | cancelled before runner; 0 steps |
| #1 | 50372234034 | pull_request | csharp-port | `524da4e` | cancelled | 19:31:34 | test (att 2) | macos-14 | none (`0`) | 19:33:04 | 19:33:04* | 19:33:04 | 0 s* | 0 s | cancelled before runner; 0 steps; `run_started_at` 19:33:02 |
| #2 | 50372685306 | pull_request | csharp-port | `47e8498` | success | 19:34:02 | test | macos-latest | GitHub Actions 1000018451 | 19:34:02 | 19:34:05 | 19:34:57 | **3 s** | 52 s | release skipped |
| #3 | 50373110520 | pull_request | csharp-port | `d847fe1` | cancelled | 19:36:21 | test (att 1) | macos-latest | none (`0`) | 19:36:22 | 19:36:22* | 19:51:22 | **≥900 s*** | 0 s | **never runner-assigned**; 0 steps; cancelled at 19:51:22 |
| #3 | 50373110520 | pull_request | csharp-port | `d847fe1` | cancelled | 19:36:21 | test (att 2) | macos-latest | GitHub Actions 1000018458 | 19:53:17 | 20:03:20 | 20:03:38 | **603 s** | 18 s | runner acquired, then cancelled during `setup-dotnet`; release cancelled |
| #4 | 50377815836 | push | main | `c553d2d` | success | 20:03:41 | test | macos-latest | GitHub Actions 1000018459 | 20:03:42 | 20:03:44 | 20:04:45 | **2 s** | 61 s | release skipped |
| #5 | 50377936251 | push | v1.0.0 | `c553d2d` | cancelled | 20:04:25 | test | macos-latest | GitHub Actions 1000018461 | 20:04:26 | 20:04:28 | 20:04:35 | **2 s** | 7 s | cancelled during checkout; release cancelled, no runner |
| #6 | 50400457189 | pull_request | remove-web-app | `6a9aac9` | success | 22:20:00 | test | macos-latest | GitHub Actions 1000018494 | 22:20:00 | 22:20:03 | 22:21:09 | **3 s** | 66 s | release skipped |
| #7 | 50442439410 | push | main | `0b440f4` | success | 04:17:50 (Dec 19) | test | macos-latest | GitHub Actions 1000018532 | 04:17:50 | 04:17:53 | 04:18:59 | **3 s** | 66 s | release skipped |
| #8 | 50444499484 | pull_request | car-cosmetic-parts | `6d3bbb2` | success | 04:39:54 | test | macos-latest | GitHub Actions 1000018536 | 04:39:55 | 04:39:57 | 04:41:22 | **2 s** | 85 s | release skipped |
| #9 | 50444914626 | pull_request | car-cosmetic-parts | `c14e6e5` | success | 04:44:24 | test | macos-latest | GitHub Actions 1000018538 | 04:44:25 | 04:44:27 | 04:45:24 | **2 s** | 57 s | release skipped |
| #10 | 50445064235 | push | main | `5430fde` | success | 04:45:59 | test | macos-latest | GitHub Actions 1000018539 | 04:45:59 | 04:46:02 | 04:47:38 | **3 s** | 96 s | release skipped |

\* Runs #1 and #3-attempt-1 were cancelled **without ever being assigned a runner** (`runner_id: 0`, `runner_name: ""`, `labels: ["macos-14"]`/`["macos-latest"]`, `steps: []`). For these the API sets `started_at == created_at`, so the 0 s "queue wait" and the run #3 attempt-1 "execution" are not real; the meaningful figure is created→cancelled: #3-attempt-1 = **900 s (15 m 00 s)** from 19:36:22 to 19:51:22 with no runner. Run #3 dates are Dec 18; runs #7–#10 are Dec 19. Run #1 `run_started_at` (attempt 2) = 19:33:02, 88 s after run created; run #3 `run_started_at` (attempt 2) = 19:53:15, 1014 s after original run creation — those run-level deltas mix attempt 1 + re-run delay and are **not** queue waits.

`release` job per-run (all `needs: test`): skipped on #2/#4/#6/#7/#8/#9/#10 (created/completed within the same second, `runner_id: null`, `labels: ["macos-latest"]`); cancelled on #1, #3, #5 (also `runner_id: null`). API quirk: on #2 and #9 `release.completed_at` is 1 s *before* `started_at` for skipped jobs; inconsequential.

### Queue-wait statistics (`csharp`, `test` job)

| Dataset | n | Min | Median | Mean | Max |
|---|---|---|---|---|---|
| All runner-assigned `test` jobs (#2, #3-att2, #4, #5, #6, #7, #8, #9, #10) | 9 | 2 s | **3 s** | 69.2 s | **603 s** |
| Successful `test` jobs only (#2, #4, #6, #7, #8, #9, #10) | 7 | 2 s | **3 s** | 2.6 s | **3 s** |
| Runner-assigned excluding the run #3 outlier (#2, #4, #5, #6, #7, #8, #9, #10) | 8 | 2 s | **2.5 s** | 2.5 s | **3 s** |

Raw runner-assigned queue waits (s): `3, 603, 2, 2, 3, 3, 2, 2, 3`. Raw successful-only: `3, 2, 3, 3, 2, 2, 3`. Run-created→job-started for runner-assigned tests: 3 s for every run except #3 (1619 s).

Including the never-assigned attempts: 10 `test` job attempts total (9 runner-assigned + #3-attempt-1; run #1's two attempts are additional immediate cancellations): 1 of 10 sat 900 s with no runner; 1 of 10 waited 603 s after re-run; 8 of 10 runner-assigned attempts had 2–3 s queue. On successful runs, whole-run wall clock (`created_at`→`updated_at`) is 56–99 s (median ~70 s), dominated by steps, not queue.

## 3. Step timings — separating slow steps from queue

For the 7 successful `test` jobs (all `macos-latest`), durations in seconds from `jobs[].steps[]`:

| Run | Queue | Exec | Set up job | checkout@v4 | setup-dotnet@v4 | Build | Test | Post + Complete |
|---|---|---|---|---|---|---|---|---|
| #2 | 3 | 52 | 2 | 6 | 1 | 13 | 25 | 2 |
| #4 | 2 | 61 | 2 | 8 | 10 | 11 | 26 | 1 |
| #6 | 3 | 66 | 2 | 8 | 3 | 14 | 33 | 2 |
| #7 | 3 | 66 | 2 | 9 | 3 | 16 | 31 | 2 |
| #8 | 2 | 85 | 2 | 7 | 18 | 19 | 33 | 3 |
| #9 | 2 | 57 | 1 | 10 | 1 | 13 | 28 | 2 |
| #10 | 3 | 96 | 1 | 13 | 25 | 19 | 34 | 2 |

Ranges over the 7 successful runs: setup-dotnet **1–25 s** (median 3 s), Build **11–19 s** (median 14 s), Test **25–34 s** (median 31 s), checkout **6–13 s**, Set up job 1–2 s. `setup-dotnet@v4` is the most variable step (1 s when cached vs 18–25 s on #8/#10), but it is ≤25 s — it cannot explain a multi-minute wait.

Run #3 attempt 2 (the outlier) step breakdown: `Set up job` 1 s (20:03:20–20:03:21), checkout 10 s (20:03:21–20:03:31, success), `setup-dotnet` 4 s (20:03:31–20:03:35, **cancelled**), Build/Test skipped. So only 18 s executed after the 603 s wait.

## 4. Run #3 outlier timeline (Dec 18, 2026 UTC)

- `19:36:21` — run #3 created (PR `csharp-port`, `d847fe1`).
- `19:36:22` — attempt 1 `test` job created, `macos-latest`; **never assigned a runner** (`runner_id: 0`, `steps: []`).
- `19:51:22` — attempt 1 cancelled after **900 s (15 m 00 s)** with no runner.
- `19:53:15` — attempt 2 `run_started_at` (`run_attempt: 2`).
- `19:53:17` — attempt 2 `test` job created.
- `20:03:20` — runner `GitHub Actions 1000018458` finally starts job: **603 s (10 m 03 s)** queue wait.
- `20:03:38` — job cancelled during `setup-dotnet` (18 s execution); run updated 20:03:39.
- `20:03:41` — push run #4 created on `main`; its `test` job got a runner in **2 s** (started 20:03:44) and succeeded. Pages run #26 (20:03:42) also got an `ubuntu-latest` runner in 5 s.

Total original creation→final cancellation for run #3: **1638 s (27 m 18 s)**, of which 18 s ran on a runner. Attempt 1's cancellation reason is not exposed by the API; the immediate `run_attempt: 2` is consistent with a manual re-run/cancel. Run #1 (Dec 18 19:31–19:33, `macos-14` labels) is a separate early episode: two attempts cancelled with no runner assigned (attempt 1 at 19:31:35 same second; attempt 2 at 19:33:04, two seconds after `run_started_at` 19:33:02); the workflow then ran on `macos-latest` from run #2 onward. No `csharp` run has `run_attempt > 2`.

## 5. Pages workflow (`pages-build-deployment`) — comparison on `ubuntu-latest`

27 runs (#1–#27), 2026-12-17T03:28:09Z through 2026-12-19T04:17:50Z, 81 jobs (per run: `build`, then `report-build-status` and `deploy`), all labels `ubuntu-latest`, all runner-assigned (even cancelled/failed ones have runner names). Event is `dynamic` for all. Outcomes: 26 runs fully successful; run #14's `deploy` and `report-build-status` cancelled (superseded by run #15 at 02:42:43Z); run #27's `deploy` failed (2026-12-19T04:18:49–04:18:55Z, exec 6 s, queue 19 s; `build` and `report-build-status` succeeded).

| Dataset | n | Min | Median | Max |
|---|---|---|---|---|
| Pages `build` jobs (all success) queue wait | 27 | 1 s | 6 s | 21 s |
| All 81 Pages jobs queue wait | 81 | 0 s | 6 s | 23 s |

Pages `deploy`/`report-build-status` queue waits were 1–23 s (typically 4–11 s). No multi-minute waits anywhere in the Pages history. Full per-job table was printed by `stats.py`; none exceed 23 s.

## 6. Current state and GitHub status correlation

- **Current queue:** at `2026-12-19T06:12:39Z`, all 37 repo Actions runs are `completed`; zero `queued`/`in_progress`/`waiting`/`pending`/`requested`.
- **Status components:** Actions `operational`, Pages `operational` (page updated `2026-12-19T06:09:20Z`).
- **Incident history (`incidents.json`, last 50):** no incident tagged `Actions` on 2026-12-18. The only Dec 18 entry is *"Incident with GitHub services"* (`https://stspg.io/jt93n27lr5hb`, impact `none`, components `[]`), whose update (resolved 20:39:28Z) says: *"On December 18, starting around 19:55 UTC, some users may have encountered errors when pushing commits or using Git Large File Storage (LFS)… rollback was complete at approximately 20:13 UTC."* Timestamp on entry is 20:30:00Z. The nearest Actions-tagged incidents are 2026-12-10, 2026-12-07, 2026-12-04, etc. — none on Dec 18.
- **Overlap caveat:** the run #3 wait spans 19:36:21–20:03:20Z, so attempt 2's wait (19:53:17–20:03:20) overlaps the stated 19:55–20:13Z push/LFS incident window, but the wait began ~19 min before that window and attempt 1 was already stuck from 19:36:22Z. Meanwhile push run #4 at 20:03:41Z provisioned in 2 s. There is **no confirmed Actions incident** explaining the wait in the public status record.

## 7. Reconciliation with the claim ("always waiting several minutes for a runner")

**Verdict: contradicted as a general/always claim; supported only for one bounded episode (run #3, Dec 18 ~19:36–20:03 UTC).**

- **Evidence against "always":** 8 of 9 runner-assigned `csharp` `test` jobs (and 7 of 7 successful ones) had queue waits of **2–3 seconds**; median **3 s**, max among non-outliers **3 s**. Across both workflows, 89 of 90 runner-assigned jobs (9 `csharp` + 81 Pages) started within **≤23 s** of job creation (Pages max 23 s; `csharp` non-outlier max 3 s). Current queue is empty. The ~1–1.5 minute total CI time users see on typical runs is step execution (setup-dotnet 1–25 s, build 11–19 s, test 25–34 s), not runner wait.
- **Evidence for "partly":** one episode — run #3 on PR `csharp-port` (`d847fe1`) — genuinely stalled: attempt 1 waited 900 s with no runner before cancellation, and the re-run attempt waited 603 s for a runner before being cancelled 18 s in. That is 1 of 10 `test` attempts (10%) and the only multi-minute wait in the repo's entire Actions history (all 37 runs, 108 jobs on latest attempts + 8 on prior attempts). If the user's impression comes from this run (or from watching that one PR), "waiting several minutes for a runner" is accurate for that episode; it was not a persistent pattern before or after (run #2 30 min earlier: 3 s; run #4 20 s later: 2 s).

## 8. Limitations

- **`job.created_at` for never-assigned jobs:** when a job is cancelled before runner allocation, the API sets `started_at = created_at`, `runner_id = 0`, `runner_name = ""`, `steps = []`. Thus run #3-attempt-1's true wait is only a **lower bound of 900 s** (created→cancelled); it cannot be distinguished from queueing vs other pre-start cancellation, though `run_attempt: 2` and zero steps indicate it never ran.
- **Queue wait includes runner provisioning** and any GitHub-side scheduling between `created_at` and `started_at`; the API does not separate "waiting for a macOS runner" from "runner starting up". Given 2–3 s totals on normal runs, provisioning is inside that window.
- **Workflow-level vs job-level timing:** `run.created_at`→`run.run_started_at` is not a queue measure for re-runs (run #3 shows 1014 s because it spans attempt 1 + re-run gap). Per-job timestamps were used instead. Skipped `release` jobs have API timestamp quirks (completed before started) and no runner data.
- **No release-job data:** no tag-triggered `release` job ever ran on a runner in this repo's history (run #5 on `v1.0.0` was cancelled during `test`; all others were non-tag or skipped), so `release` runner waits are unmeasured.
- **Small sample:** `csharp` workflow existed only since 2026-12-18 (~24 h before fetch): 10 runs, 9 runner-assigned test jobs (7 successful). Statistical medians are descriptive only; one outlier moves the mean from 2.5 s to 69.2 s.
- **Cancellation/re-run reasons unavailable:** API does not say why run #3 attempt 1, run #3 attempt 2, run #5, or run #1 were cancelled (manual vs concurrency vs infrastructure). The Dec 18 status incident is described as push/LFS errors, not Actions runner capacity, and is not tagged to Actions; attribution of the 603 s wait to that incident or to macOS runner capacity is **not established**.
- **Status page** is a third-party (GitHub) public feed with `impact: none` on the Dec 18 entry; it may not capture regional/capacity slowdowns. Incident list was the last 50 incidents only.

## Manifest

- **Path:** `/Users/nicolas/Documents/github/2-5-racer/research/ci-runner-wait/03-run-history-evidence.md`
- **Changed:** yes — created this file only (no commits, no branches, no other repo modifications). Temp fetch/analysis artifacts under `/private/var/folders/f_/7sw_z59s17qfpkf_0jzcs4hc0000gn/T/opencode/ci-research-3/` (`fetch.py`, `analyze.py`, `stats.py`, `actions_data.json`).
- **Claims with evidence:**
  1. `csharp` workflow has 10 runs total and 27 jobs; only `test` ever ran on a runner; all `release` jobs skipped/cancelled with `runner_id: null` — from `GET /actions/workflows/459657905/runs` and per-run `/jobs` at `2026-12-19T06:12:39Z`.
  2. Queue wait (`started_at − created_at`) for runner-assigned `csharp` `test` jobs: n=9, min 2 s, median 3 s, max 603 s (mean 69.2 s); for 7 successful jobs: min 2, median 3, max 3 s; excluding run #3: 8 jobs min 2, median 2.5, max 3 s — from per-job timestamps in §2 (run IDs listed).
  3. Single outlier episode: run #3 (`50373110520`, PR `csharp-port`, `d847fe1`, Dec 18): attempt 1 19:36:22→19:51:22 cancelled with no runner (900 s); attempt 2 job created 19:53:17, started 20:03:20 (603 s wait, runner `GitHub Actions 1000018458`), cancelled 20:03:38 (18 s exec) — from `/attempts/1/jobs`, `/attempts/2/jobs`, `/runs/50373110520`.
  4. Typical CI wall time is step execution, not queue: successful `test` runs' setup-dotnet 1–25 s, Build 11–19 s, Test 25–34 s, exec total 52–96 s, queue 2–3 s — from `jobs[].steps[]` for runs #2,#4,#6,#7,#8,#9,#10.
  5. Pages workflow: 27 runs / 81 jobs on `ubuntu-latest`; build queue min 1 s, median 6 s, max 21 s; all jobs queue min 0 s, median 6 s, max 23 s; one deploy failure on run #27 and two cancelled jobs on run #14 — from `GET /actions/workflows/457402320/runs` + jobs.
  6. No currently queued/in_progress Actions runs repo-wide (0 of 37 runs) at `2026-12-19T06:12:39Z`; Actions/Pages operational at `2026-12-19T06:09:20Z` — from `GET /actions/runs?per_page=100` and GitHub Status summary.
  7. No Actions-tagged GitHub status incident on 2026-12-18; only a push/LFS incident update citing ~19:55–20:13 UTC (`https://stspg.io/jt93n27lr5hb`) — from `incidents.json` fetched 06:13–06:14Z.
  8. Claim "always waiting several minutes for a runner" is contradicted as a general pattern and supported only for the single run #3 episode (1 of 10 `test` attempts; 8 of 9 runner-assigned jobs waited 2–3 s).
- **Unresolved:**
  - Why run #3 attempt 1 and attempt 2 were cancelled, and why the user re-ran at 19:53:15Z (API exposes no cancellation reason; likely manual, not proven).
  - Root cause of run #3's 900 s/603 s wait (GitHub macOS runner capacity vs account concurrency vs unclear link to the 19:55–20:13Z push/LFS incident). No public Actions incident exists for that window.
  - True queue wait for `csharp` `release` jobs (never ran on a runner in available history).
  - Whether `macos-latest` runner wait behavior differs for tag-triggered runs (only tag push v1.0.0 → run #5 was cancelled, no `release` execution).
  - Completed run #27 Pages `deploy` failure cause (not investigated; outside runner-wait scope; job started in 19 s and failed after 6 s).
