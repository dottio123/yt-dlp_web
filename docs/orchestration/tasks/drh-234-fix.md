# drh-234-fix: theme button does nothing (Linear DRH-234, follow-up to PR #9)
User report on the test server: clicking the sidebar theme button does nothing.
Lead's reading of the code (confirm, don't trust):
- PR #9 renamed `window.ytTheme` getTheme/setTheme/toggleTheme to get/set/toggle. NavMenu.razor OnAfterRenderAsync still
  calls `ytTheme.getTheme` (now missing); errors are swallowed by empty `catch { }`.
- `toggle()` calls `this.set(...)`; if Blazor interop doesn't bind `this`, it throws and is swallowed too.
- theme.js is referenced without a version, so browsers may run a cached old theme.js that has no `toggle`.
Fix (files under yt-dlp_web/yt-dlp_web/ only):
- wwwroot/theme.js: expose getTheme/setTheme/toggleTheme (+ resolved) as the API, no `this` inside; keep get/set/toggle
  as aliases. Keep dark|light|system, default dark, matchMedia live switching, MutationObserver, enhancedload.
- Components/Layout/NavMenu.razor: call ytTheme.getTheme / ytTheme.toggleTheme; replace empty catches with a
  `catch (JSException ex)` that logs via ILogger<NavMenu> (no UI change).
- Components/App.razor: cache-bust the theme.js script tag (e.g. `theme.js?v=2`, or a static version constant).
Do not touch: Home.razor, options.js, services, config/, Package/, build outputs.
Checks:
- Docker fallback tests from AGENTS.md all pass (184 on the quality branch, 168 on master).
- Run the app in Docker (`docker compose -p drh234fix up --build -d` on a free port, e.g. map 7031:8080) and in a real
  browser (Playwright or similar) click the theme button 3 times: `data-theme` on <html> and the button label go
  Dark -> Light -> System; with System, emulate prefers-color-scheme light/dark and confirm <html data-theme> follows.
  Reload on each choice: no flash. Save one screenshot per state to docs/orchestration/reports/drh-234-fix-*.png.
  Then `docker compose -p drh234fix down`.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Commit on your branch: "Fix theme toggle (DRH-234)". Do not push.
Report: write docs/orchestration/reports/drh-234-fix.md (<=15 lines: root cause confirmed, changes, diff stat, tests,
  browser check results, screenshot paths) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
