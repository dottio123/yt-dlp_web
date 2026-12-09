# Task DRH-222-review: review clip range + SponsorBlock (read-only)

Spec: docs/orchestration/designs/clip-sponsor-queue.md ("Clip a time range", "Skip sponsor segments"; Q17 out of scope). Builder report: docs/orchestration/reports/DRH-222.md.
Diff: `master...ca5bf2b` (branch checked out here). Read-only: do NOT edit, commit or push anything except your report file.

## 1. Code review
Check against AGENTS.md rules: ArgumentList only, allow-list validation, no raw user text in args or file names, `--` before URL, /api/download 400 on bad input. Look for: time-parse edge cases (overflow, negative, 60+ minutes/seconds fields, decimals, whitespace), start>=end, suffix with blank bounds (`0s`/`end`: say if it reads well), SponsorBlock categories outside allow-list, persistence of mode/categories in options.js, Q4 check vs preview length, test quality (real assertions, not fixture-only).

## 2. UI pass (user rule: UI gets a higher-model pass before the user sees it)
Run the app from this worktree (e.g. `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-review .` then `docker run --rm -d -p 7031:8080 --name ytdlp-review ytdlp-review`; stop it when done). Open http://localhost:7031, expand download options. Check the new fields/select/checkboxes at 1280 and 390 widths in dark and light themes: alignment with existing options, labels, focus rings, contrast, disabled/inline error states (enter start 2:00 end 1:00). Save 4 screenshots to docs/orchestration/reports/DRH-222-ui/ (1280-dark, 1280-light, 390-dark, 390-light) and list their full paths.
No real downloads needed.

## Report
Write docs/orchestration/reports/DRH-222-review.md: BLOCKER / SHOULD-FIX / NIT with file:line, then UI findings and screenshot paths; 25 lines max. End your turn with the same text. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
