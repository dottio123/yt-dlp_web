# Task DRH-219-backend: download queue tasks 1-3 (backend only)

Plan (the spec): D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue-plan.md, tasks 1, 2 and 3 only. Design: D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue.md ("Download queue", "Lead defaults", "Decisions after sign-off": Q22 per-tab fallback when there is no secure browser ID).
Base: this worktree starts from `feat/drh-222-clip-sponsorblock` (clip/SponsorBlock fields are in DownloadRequest; that PR is not merged yet).

## Scope
- Task 1: acquired marker in DownloadService after limiter WaitAsync.
- Task 2: new Services/DownloadJobRegistry.cs + tests (per-browser partitions, 25/batch, 50/browser, 24 h idle eviction, cancel/retry/clear, lock discipline per plan risks). For Q22, design the registry so a per-tab partition key (no secure browser ID) also works: jobs keyed by a tab-scoped ID, never restored, always tied to the circuit's disconnect token.
- Task 3: new Services/DownloadJobRunner.cs (hosted service), Program.cs registration + tests.
Finish all three, then report. Commit after each task.

## Do not touch
Home.razor, Components/Home/*, wwwroot/* (UI is a later task and is being redesigned). BrowserCookieSession.cs, CookieStore.cs (read only). config/, .env/key files, CI workflows, version/changelog. /api/download behaviour stays the same.

## Check (must pass)
Each task's Check command from the plan, then the full Docker test fallback in AGENTS.md (Windows App Control may block local dotnet test). Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Write docs/orchestration/reports/DRH-219-backend.md (15 lines max: changes per task, diff stat, test summary, open issues, risks you could not test) and end your turn with the same text. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
