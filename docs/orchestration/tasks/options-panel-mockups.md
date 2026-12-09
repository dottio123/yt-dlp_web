# Task options-panel-mockups: reorganize the download options panel (mockups only)

User feedback on PR #32 (clip + SponsorBlock): "The time text boxes do not need to take up that much space on desktop. I wonder if there is a more aesthetic solution? Also, this options list is growing long. Is there a more optimal method of organizing categories? Tabs?"

## Context
- Current panel: yt-dlp_web/yt-dlp_web/Components/Home/DownloadOptionsPanel.razor (+ DownloadOptionsState.cs, wwwroot/app.css tokens). Screenshots of today's state: D:/Git/yt-dlp_web/docs/orchestration/reports/DRH-222-ui/*.png.
- Coming next (design approved, D:/Git/yt-dlp_web/docs/orchestration/designs/clip-sponsor-queue.md "Download queue"): URL box grows to several lines; a "Keep downloading if I close this tab" checkbox; clip fields disabled when >1 URL. Mockups must leave room for these.
- App look: CSS variables in wwwroot/app.css, dark + light themes, icon rail sidebar, Bootstrap utilities, inline SVG icons.

## Deliver
One self-contained HTML file `docs/orchestration/designs/options-panel-mockups.html` (no external requests except https CDNs; inline CSS copied from app.css tokens) showing 3 distinct options side by side or stacked, each at desktop (~720px content) and phone (390px) width, dark theme (a light variant for the one you recommend):
- A. Tabs (e.g. Format / Embeds / Clip & SponsorBlock / Advanced).
- B. Collapsible grouped sections (accordion) with a one-line summary of current choices per closed section.
- C. Your best idea (e.g. chips summary + popover, two-column grid).
Each option: compact clip time inputs (narrow fixed-width fields, e.g. "Start [ 1:30 ] - End [ 2:05 ]" on one line), SponsorBlock mode + categories, existing format/quality/embed options, keep-running checkbox. Under each: 2-3 lines of pros/cons. Mark your recommendation and why.
Mockups only: do NOT edit project code. Use real labels from the Razor file.

## Report
Write docs/orchestration/reports/options-panel-mockups.md (10 lines max: options, recommendation, full path of the HTML) and end your turn with it. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
