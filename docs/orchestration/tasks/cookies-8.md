# cookies-8: Fix re-review findings

Read first: docs/orchestration/reports/cookies-7.md (the re-review). Branch `feat/youtube-cookies`, you are the only
thread editing. New commits only (no amend/rebase/reset), only your own paths, do not push.

Fix (lead's decisions in brackets):
1. Program.cs:32 historical key [revoke, don't wrap]: at startup, if key `767ccfc1-4ef2-457c-9f85-82fdaf85e914`
   (committed in e96b102) is in the ring, revoke it via IKeyManager so it is never used; log once without key
   material. Note in docs/cookies.md: cookies encrypted under a revoked key need re-uploading.
2. BrowserCookieSession.cs:86 cross-site visit [use SameSite=Lax]: keep `__Host-`, Secure, HttpOnly, Path=/;
   Lax is sent on top-level GET navigations, so an external link no longer strands the upload. Renew stays POST
   with the Origin check. Test: external-link visit then reload keeps the same id.
3. DownloadService.cs:269 failed kill: bound termination; quarantine the checkout until exit is confirmed; Delete
   from the circuit awaits asynchronously and never blocks the UI forever.
4. CookieStore.cs:301: delete legacy `ytdlp-cookies-*` temp jars at startup too; warn on repeated sweep failures
   (no paths with ids, no contents).
5. BrowserCookieSession.cs:69 renew: throttle writes per id server-side; tests for absent id, wrong/missing
   Origin, wrong method.
6. BrowserCookieSession.cs:98: document the boundary (server-side check is UX only; the browser's Secure flag is the
   protection; forwarded HTTPS needs a trusted proxy) in docs/cookies.md and docs/docker-setup.md.
7. BrowserCookieSession.cs:92: issue ids only on page (document) requests, never on static files or /api/*;
   identity responses get `Cache-Control: no-store`.
8. App.razor:24 sidebar/gutters missing in screenshots: reproduce on http://localhost:7023 (test server, running
   18b37e3) at desktop width; fix if real, otherwise say why the screenshots lacked it.
9. app.css:161 disabled file input: theme background, text and `::file-selector-button` with existing tokens;
   dark and light.
10. yt-dlp_web.csproj:14 NU1903: update Microsoft.AspNetCore.Components.WebAssembly.Server to the latest 8.0.x
    (separate commit).
11. Cookies.razor:116: render times in UTC and label them "UTC".

Tests (xUnit) for 1, 2, 3, 5, 7. Acceptance: `dotnet build yt-dlp_web.slnx` and
`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` pass (Docker fallback in AGENTS.md); screenshots of the
cookies page dark + light, desktop width, with sidebar, saved to C:\Users\admin\AppData\Local\Ghostex\Data\i\cookies-8\.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report: write docs/orchestration/reports/cookies-8.md (≤15 lines: per item done/not, diff stat, tests, screenshot
paths, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
Finish all, then report.
