# history-fit-2: History still side-scrolls on desktop + stale CSS after updates
User (W17 Q28): History still side-scrolls after PR #21. Read AGENTS.md first.
Shell: plain `bash` starts WSL here. Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`.

## Findings (Lead, headless Chromium on the test server)
- 1280/1440/1920 viewport: fits. 1024/900/800 (sidebar expanded): table 809px in a 714/590/490px box.
  Fixed columns: select 48 + title min 180 + type 97 + size 103 + date 180 + actions 203 = ~811px.
- The user's browser showed full, untruncated titles: it kept the OLD app.css. `app.css` and
  `yt-dlp_web.styles.css` links have no version, and responses have no Cache-Control, so updates can be served stale.

## Change
1 Cache busting in `Components/App.razor`: add a content-hash version (`?v=<hash>`) to app.css, yt-dlp_web.styles.css
  and the local .js files (theme.js etc. - replace hand-made `?v=2`/`?v=3`). Use `IFileVersionProvider` if it resolves
  (Microsoft.AspNetCore.Mvc.ViewFeatures), else a small singleton that hashes the file once from WebRootFileProvider.
  Check: `curl -s /` shows `app.css?v=...` and the URL changes when app.css changes.
2 History fits its card with no horizontal scroll at viewport >= 992px, sidebar expanded AND collapsed, groups open or closed:
  - Below 1200px viewport: Play button icon-only (keep the aria-label/title), date shows the date with the time on a
    second line (render date and time in two spans; one line again at >= 1200px), title column min-width 140px.
  - Keep Type/Size, the action alignment placeholders (make them match the icon-only Play too) and the phone layout (< 768px).
  - 768-991px: fitting is nice to have; scrolling inside the card is acceptable there.
- Move any inline styles you touch into app.css. Dark and light themes. No new animations.
Do not touch anything else (no services, config/, Package/, build outputs). Do not read files under config/.

## Check
- Docker test fallback from AGENTS.md: all tests pass. `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t hf2 .` passes.
- Run the built image on a free port with a few long-titled fake files is optional; at minimum measure with Playwright
  (python image mcr.microsoft.com/playwright/python:v1.49.0-noble, `pip install playwright==1.49.0`): on /history at
  992, 1024, 1100, 1280, 1440 wide, sidebar expanded and collapsed, every `.history-expand` clicked, print
  `.table-responsive` scrollWidth vs clientWidth. They must be equal. Then `docker rmi hf2`. No screenshots.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`.

## Deliver
- Commit: "History fits at laptop widths; CSS and JS links carry a version". Do NOT push.
- End your turn with: commit hash, `git diff --stat origin/master`, test summary line, the scrollWidth/clientWidth table.
Report tersely: fragments, no filler; keep commands and numbers verbatim.
