# Task DRH-219-ui-review: UI pass + browser test of the download queue (read-only)

Spec: D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue.md ("Download queue", "Lead defaults", Q22) and layout C in D:/Git/yt-dlp_web/docs/orchestration/designs/options-panel-mockups.html. Builder report: docs/orchestration/reports/DRH-219-ui.md. PR: https://github.com/dottio123/yt-dlp_web/pull/33
Diff: `00f9000...origin/feat/drh-219-queue` (UI only; backend already reviewed). Read-only: do NOT edit, commit or push anything except your report and screenshots.

## Run
`docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-review .` then `docker run --rm -d -p 7031:8080 --name ytdlp-review ytdlp-review`; open http://localhost:7031 (loopback = full features). Stop and remove the container when done.
Short real videos for tests: https://www.youtube.com/watch?v=jNQXAC9IVRw (19 s). Use audio-only/low quality to keep it fast; if YouTube rate-limits (429), say so and use failing URLs (https://example.com/nothing) for status checks.

## Check in the browser (1280 and 390, dark and light)
- Look vs layout C: textarea + URL count, keep-running row, job list rows/status chips/buttons, spacing, contrast, focus rings.
- 1 URL: job appears, progress, result card opens, auto-scroll to it works.
- 3 URLs (2 good, 1 bad): clip fields disabled with reason, preview hidden, statuses update, failed shows reason, Retry and Clear finished work, Cancel on a queued/running job.
- Reload mid-download: list restored. Keep-running on, close tab, reopen: job continued. Checkbox remembered after reload.
- 26 URLs: rejected with a clear message.
Save screenshots to docs/orchestration/reports/DRH-219-ui/ (1280-dark, 1280-light, 390-dark, 390-light, joblist-mixed.png) and list full paths.

## Report
Write docs/orchestration/reports/DRH-219-ui-review.md: BLOCKER / SHOULD-FIX / NIT with file:line, then each browser check pass/fail, screenshot paths; 25 lines max. End your turn with it. Do not publish pages. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
