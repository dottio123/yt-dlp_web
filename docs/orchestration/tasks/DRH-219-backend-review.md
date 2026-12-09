# Task DRH-219-backend-review: review the download queue backend (read-only)

Read and follow D:\Git-other\.cursor\skills\thermo-nuclear-code-quality-review\SKILL.md. Read-only: report findings, change no code (only write your report file).
Diff: `5f24b62...origin/feat/drh-219-queue` (queue tasks 1-3: acquired marker, DownloadJobRegistry, DownloadJobRunner). Builder report: docs/orchestration/reports/DRH-219-backend.md on that branch.
Spec: D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue-plan.md tasks 1-3 (Risk lines are the checklist) and D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue.md ("Download queue", "Lead defaults", Q22 per-tab fallback).

## Focus
- Concurrency: lock discipline (no callbacks/cancel signals under the registry lock), submit/retry/clear/expiry races, cancel vs completion, CancellationTokenSource lifetime and disposal, permit leaks in DownloadLimiter, host shutdown drain.
- Ownership: a job ID from another browser/tab can never list, cancel, retry or clear it; per-tab partitions never restored.
- Memory: caps (25/batch, 50/owner), 24 h idle eviction, no unbounded growth from finished jobs or CTS registrations.
- Process lifecycle: cancelled running job kills the process tree and cleans partial files via existing DownloadService paths.
- Tests: do they exercise real races or only happy paths with fakes? Name missing tests.
Run the Docker test fallback in AGENTS.md once to confirm the count. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Write docs/orchestration/reports/DRH-219-backend-review.md: BLOCKER / SHOULD-FIX / NIT with file:line, 25 lines or fewer, and end your turn with the same text. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
