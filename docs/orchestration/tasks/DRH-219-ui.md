# Task DRH-219-ui: download queue UI (plan tasks 4-8)

Plan (the spec): D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue-plan.md tasks 4, 5, 6, 7, 8. Design: D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue.md ("Download queue", "Lead defaults", "Decisions after sign-off").
Branch: this worktree starts from `origin/feat/drh-219-queue` (backend done: DownloadJobRegistry, DownloadJobRunner; master's layout C merged in). Use the backend's API as it is; do not change Services/* except a missing read-only accessor, and say so in the report.

## Must hold
- Q22 per-tab fallback: no secure browser ID (plain HTTP, non-loopback) -> jobs keyed to this tab only, never restored, always cancelled on disconnect, keep-running checkbox hidden, note "Use HTTPS to keep jobs across reloads." Do NOT block downloads on HTTP (this overrides the plan's open-question gating).
- Layout C look (D:/Git/yt-dlp_web/docs/orchestration/designs/options-panel-mockups.html section C shows the URL textarea and keep-running row): URL box grows to several lines (max 25 URLs, count shown), clip fields disabled with a reason when >1 URL, preview only for one URL, keep-running checkbox remembered per browser (options.js).
- Job list under the form: URL/title, status (queued, downloading %, done with links, failed with reason, cancelled), Cancel / Retry / Clear finished. Result card + auto-scroll (DRH-235, `ytScroll.to`) still fire for a job started in this tab.
- CSS on existing app.css variables, both themes; keyboard-usable buttons with labels.
Commit after each plan task. Finish all five, then report.

## Do not touch
BrowserCookieSession.cs, CookieStore.cs, auth/cookie logic, config/, .env/key files, CI workflows, version/changelog.

## Check (must pass)
Each task's Check command where runnable, then the Docker test fallback in AGENTS.md, then `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-queue .`. Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Push `origin HEAD:feat/drh-219-queue`, write docs/orchestration/reports/DRH-219-ui.md (15 lines max: per task, diff stat, tests, what you could not check) and end your turn with it. Do not publish pages. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
