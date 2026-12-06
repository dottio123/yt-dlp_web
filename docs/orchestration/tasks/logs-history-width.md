# logs-history-width: Logs details wrap + History table fits without side-scroll (desktop)
User report: (1) on desktop, Logs "Details" text doesn't word-wrap; (2) the History table isn't wide enough and needs side-to-side scrolling. Read AGENTS.md first.
Shell: plain `bash` starts WSL here. Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`.

## Where
- Components/Layout/MainLayout.razor.css: `.content-container { max-width: 1040px; }` caps every page.
- Components/Pages/History.razor (~line 158): title `text-truncate` with inline `max-width: 340px`; 6 columns (select, main, type, size, date, actions with Play + icon buttons). Sub-table file name ~line 277 has inline `max-width: 300px`.
- Components/Pages/Logs.razor (~lines 60-120): Details column = `.log-message` + `.log-file-meta` (inline-flex, `max-width: min(500px, 100%)`, file name `.text-truncate`, nowrap).
- wwwroot/app.css: `.modern-table`, `.history-table ...` (~1205-1260), `.log-message`/`.log-file-meta` (~1311), mobile rules in `@media (max-width: 767.98px)` / `575.98px` (~1601-1780).

## Change
1 History: on desktop widths (>= 992px, sidebar expanded or collapsed) the table must fit its card with no horizontal scroll.
  - Let wide table pages use more room: e.g. a modifier class so History and Logs get a wider container (around 1280px) while Home/Cookies keep 1040px. Do it through a class/CSS, not by changing every page.
  - Make the Download (title) column take the remaining width and truncate with ellipsis instead of a fixed 340px (replace the inline max-width with a CSS rule; e.g. `max-width: 0; width: 100%` on the cell or `table-layout` approach - your call). Same for the 300px file name in the sub-table.
  - Keep date/size/actions on one line. Keep the existing phone layout (< 768px) working as it is.
2 Logs: long Details text and long file names wrap onto more lines inside the Details column on desktop; nothing pushes the table wider than its card. Timestamp, Event and Client IP stay single-line. Keep the phone card layout as it is.
- Move inline width styles you touch into app.css. Keep dark and light themes working. Respect the existing motion tokens; no new animations.
Do not touch anything else (no C#/services, no config/, Package/, build outputs). Do not read files under config/.

## Check
- Docker test fallback from AGENTS.md: all 217 tests pass.
- `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t lhw .` passes; then `docker rmi lhw`.
- No screenshots needed; the user reviews on the test server.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`.

## Deliver
- Commit on your branch: "Logs details wrap and History table fits on desktop". Do NOT push.
- End your turn with: commit hash, `git diff --stat origin/master`, test summary line, build result, and 2-3 lines on what you changed for each fix.
Report tersely: fragments, no filler; keep commands and numbers verbatim.
