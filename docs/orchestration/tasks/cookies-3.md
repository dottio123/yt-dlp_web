# cookies-3: Cookies page, error link and docs (plan T3)

Read first: docs/orchestration/designs/youtube-cookies.md (Decision 5, "Instructions content") and AGENTS.md.
Branch `feat/youtube-cookies` (checked out; backend already committed in 573f5d8). Commit there; do not push or merge.
Backend API to use (do not change its behaviour): inject `BrowserCookieSession` (`.BrowserId`) and
`ICookieStore`: `SaveAsync(id, stream, ct)` (returns kept/dropped/earliest expiry or an error), `GetStatus(id)`,
`Delete(id)`. Downloads: `IDownloadService.DownloadAsync(req, progress, ct, browserId: id)`; `DownloadResult.IsSignInError`.

Build:
1. `Components/Pages/Cookies.razor` (`@rendermode InteractiveServer`, route `/cookies`):
   - Status card: no cookies / uploaded time, cookie count, earliest cookie expiry, "deleted after 24 h idle"
     (read the real `CookieIdleHours` setting), "Delete my cookies now" button.
   - Upload: InputFile for a .txt (≤1 MB); after upload show "Kept N YouTube/Google cookies, dropped M others"
     or the store's error message.
   - Instructions: Chrome/Edge "Get cookies.txt LOCALLY"; Firefox "cookies.txt"; steps: open a private/incognito
     window → sign in to YouTube → export cookies for youtube.com → close the private window → upload here.
     Warning: do not use the old "Get cookies.txt" extension (no "LOCALLY"); it was removed for stealing data.
     Note: cookies are only used when YouTube asks for sign-in, are stored encrypted, and are never used by the API.
2. Sidebar nav link "Cookies" (Components/Layout) with an inline SVG icon like the others.
3. `Home.razor`: pass `browserId: BrowserCookieSession.BrowserId` to downloads; when `IsSignInError`, show a
   link "Add YouTube cookies" to `/cookies` in the error area.
4. `docs/cookies.md`: the same instructions plus server notes (`YtDlp__CookieIdleHours`, `YtDlp__MaxCookieBrowsers`,
   storage under config/cookies, encrypted). Add the settings to AGENTS.md "Settings" list and the page to its Layout.
Style: CSS variables in wwwroot/app.css, Bootstrap utilities; dark and light themes must both look right.
Do not touch: Services/*, Program.cs, tests (unless a test breaks), config/, Package/.

Acceptance: `dotnet build yt-dlp_web.slnx` passes; `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes
(Docker fallback in AGENTS.md). Run the app (`docker compose up --build -d`, http://localhost:7022) and save
screenshots to docs/orchestration/reports/cookies-3/: Cookies page dark + light without cookies, and after
uploading a small fake Netscape cookies.txt that mixes youtube.com and other domains. Stop the container afterwards.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report: write docs/orchestration/reports/cookies-3.md (≤15 lines: changes, diff stat, tests, screenshot paths, open
issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
Finish all, then report.
