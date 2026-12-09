# Task DRH-219-plan: implementation plan for the download queue (no code)

Design (the spec, approved by the user): docs/orchestration/designs/clip-sponsor-queue.md, section "Download queue" plus "Lead defaults". Do not reopen settled decisions; list any real conflict under Open questions.

## Goal
Write `docs/orchestration/designs/clip-sponsor-queue-plan.md`: ordered tasks a cheaper implementer (OpenCode Go DeepSeek V4.1 Flash) can do one at a time, each 1-3 files where possible.

## Read (only what you need)
yt-dlp_web/yt-dlp_web: Services/DownloadService.cs, DownloadLimiter.cs, CircuitConnectionTracker.cs, BrowserCookieSession.cs (browser ID only, read-only), Components/Pages/Home.razor, Components/Home/*, wwwroot/options.js, Program.cs (DI and /api/download).
Note: a parallel thread adds clip/SponsorBlock fields to DownloadRequest and the options panel; plan around them, do not depend on their exact names.

## Plan must cover
- Job registry service (in memory, keyed by secure browser ID; states queued/downloading %/done/failed/cancelled; 50 per browser, 24 h idle eviction; thread safety), how jobs run outside the Blazor circuit, and how DownloadLimiter queues them.
- Opt-in keep-running vs disconnect cancel (CircuitConnectionTracker / DisconnectGraceSeconds).
- Multi-line URL box (max 25, shared options, preview only for one URL, clip fields disabled when >1 URL), job list UI under the form, cancel/retry/clear, result card for jobs started in this tab, reload restores list, keep-running checkbox remembered.
- /api/download behaviour stays compatible.
- Per task: files, acceptance criteria, a command check, risk notes (races, process kill, memory growth).

## Constraints
Read-only on project code: write only the plan file and the report. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Write docs/orchestration/reports/DRH-219-plan.md (15 lines max: plan summary, task count, risks, open questions) and end your turn with the same text. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
