# Task DRH-219-backend-fix: fix queue backend review findings

Review (the spec for this task): D:/Git/yt-dlp_web/docs/orchestration/reports/DRH-219-backend-review.md. Fix all 3 BLOCKERs, all SHOULD-FIXes and both NITs.
Background: D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue-plan.md tasks 1-3 (Risk lines) and D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue.md ("Download queue", Q22).
Branch: this worktree starts from `origin/feat/drh-219-queue` (commit d808784).

## Key direction
- One tracked attempt lifecycle per job (replace the two dictionaries + completion proxy): cancellation bound before the row is published; cancel vs completion decided under the registry lock; CTS kept alive until every in-flight signal (manual, shutdown, disconnect) completes; successful results never turned into Cancelled; timeouts stay timeouts.
- Shutdown: stop dispatch before draining; buffered jobs never start during shutdown.
- Retry keeps the server-derived ClientIp. Remove RetryClaimed. Don't create empty partitions on page open (touch existing only).
- Tests: the race/ownership/real-runner tests listed in the review, deterministic (gates/TaskCompletionSource, no sleeps).

## Do not touch
Home.razor, Components/*, wwwroot/*, BrowserCookieSession.cs, CookieStore.cs, config/, .env/key files, CI workflows.

## Check (must pass)
Docker test fallback in AGENTS.md. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Commit, push `origin HEAD:feat/drh-219-queue`, write docs/orchestration/reports/DRH-219-backend-fix.md (15 lines max: each finding -> fix or why not, diff stat, test count) and end your turn with it. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
