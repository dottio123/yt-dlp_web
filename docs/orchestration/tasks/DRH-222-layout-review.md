# Task DRH-222-layout-review: review options panel layout C (read-only)

Spec: D:/Git/yt-dlp_web/docs/orchestration/designs/options-panel-mockups.html section "C. Two-column grid + active…" (user picked C). Builder notes: "Round 3" in docs/orchestration/reports/DRH-222.md.
Diff: `5f24b62...origin/feat/drh-222-clip-sponsorblock` (branch checked out here). Read-only: do NOT edit, commit or push anything except your report and screenshots.

## 1. Code review (small)
Razor/CSS only: bindings, IDs and validation unchanged; chips are real checkboxes with labels and visible focus; summary pills correct; CSS uses existing variables; no regressions in other options.

## 2. UI pass (user rule: UI gets a higher-model pass before the user sees it)
Run the app: `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-review .` then `docker run --rm -d -p 7031:8080 --name ytdlp-review ytdlp-review`; stop and remove it when done.
- Compare against mockup C at 1280 and 390, dark and light: grid, pills, chips, compact clip fields, spacing, contrast, focus rings, error states (start 2:00 end 1:00; Remove with no categories).
- Auto-scroll (user asked it to keep working well): submit a URL that fails fast (e.g. `https://example.com/nothing`) and confirm the page scrolls to the error card at 1280 and 390, with the card fully visible and not under any sticky header. Say if the scroll feels off (jump vs smooth, overshoot).
Save screenshots to docs/orchestration/reports/DRH-222-ui-c/ (1280-dark, 1280-light, 390-dark, 390-light, plus scroll-390.png) and list full paths.

## Report
Write docs/orchestration/reports/DRH-222-layout-review.md: BLOCKER / SHOULD-FIX / NIT with file:line, then UI findings, auto-scroll result and screenshot paths; 25 lines max. End your turn with the same text. Do not publish pages. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
