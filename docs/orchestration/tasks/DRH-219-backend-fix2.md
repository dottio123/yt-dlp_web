# Task DRH-219-backend-fix2: queue backend review round 2 fixes

Branch: this worktree starts from `origin/feat/drh-219-queue` (head 6bc0c0a). First `git merge origin/master` (PR #32 clip/SponsorBlock/layout merged there; resolve conflicts keeping both sides' behaviour).
Findings to fix (from Codex Sol re-review, Round 2):
1. `DownloadJobRegistryTests.cs:14,97`: ownership tests must bind live attempts, assert a foreign owner gets false AND the rightful owner can cancel (today both use rows with no attempt, so either owner gets false).
2. `Services/DownloadJobRegistry.cs:54,201`: `bindAttempt` delegate runs under the registry lock (breaks the no-callbacks-under-lock rule). Return bound attempts from submit and retry instead; bind outside the lock without reopening the cancel-before-bind race fixed in round 1.
3. `Services/DownloadJobRunner.cs:92,179`: on shutdown, signal all attempts without blocking on any one callback, then await drain within the host shutdown deadline (no synchronous per-attempt cancellation before `base.StopAsync`).
Background: D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue-plan.md tasks 2-3 Risk lines. Tests deterministic (gates/TaskCompletionSource, no sleeps).

## Do not touch
Home.razor, Components/*, wwwroot/*, BrowserCookieSession.cs, CookieStore.cs, config/, .env/key files, CI workflows.

## Check (must pass)
Docker test fallback in AGENTS.md. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Commit, push `origin HEAD:feat/drh-219-queue`, write docs/orchestration/reports/DRH-219-backend-fix2.md (8 lines max: each finding -> fix, merge result, test count) and end your turn with it. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
