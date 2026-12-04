# cookies-1: Backend for per-browser YouTube cookies (plan T1+T2)

Read first: docs/orchestration/designs/youtube-cookies.md (Decisions 1–4, 6–9, Risks) and AGENTS.md.
Work on branch `feat/youtube-cookies` (already checked out). Commit your work there; do not push or merge.

Goal: server side of per-browser cookie upload + retry-with-cookies. No UI page (a later task builds it).
1. `ICookieStore`/`CookieStore` (singleton): save upload for a browser id (Netscape cookies.txt only,
   ≤1 MB, keep only youtube.com/google.com incl. subdomains, return kept/dropped/earliest expiry or an
   error), status, delete, touch (activity), and checkout/checkin for a run (decrypt to owner-only temp
   file; re-encrypt what yt-dlp wrote back; always delete temp). Encrypt with Data Protection, purpose
   `yt-dlp_web.Cookies.v1`; files `config/cookies/<sha256(id)>`; unreadable file = no cookies.
2. `CookieSweepService` (hosted): delete entries idle > `YtDlp:CookieIdleHours` (default 24); keep at
   most `YtDlp:MaxCookieBrowsers` (default 50), evicting oldest idle. Add both to YtDlpOptions + appsettings.
3. Browser id: random 256-bit id in cookie `ytdlp_browser` (HttpOnly, SameSite=Strict, Secure on HTTPS,
   persistent). Issue it on the first HTTP request; hand it to the Blazor circuit from the initial request
   (HttpOnly can't be read later). Activity (page load, download) touches it.
4. `YtDlpArguments.Build`: optional cookies path → `--cookies <path>` via ArgumentList, before `--`.
5. `DownloadService`: first attempt without cookies; on sign-in/age/members/bot-check errors (match
   several phrases, e.g. "Sign in to confirm", "confirm your age", "members-only", "use --cookies") and
   stored cookies exist, retry once with them (new job token / clean partials; progress stage
   "Retrying with your cookies"). Expose a flag that the error was a sign-in error (UI will link the
   Cookies page). `/api/download` never passes a browser id → never uses cookies.
6. Never log cookie contents. Log retries via ILoggingService (relatedType "Download").
7. Make sure `config/cookies` exists and is owned by uid 1000 in the container (docker-entrypoint.sh).

Do not touch: Razor pages other than what step 3 needs, wwwroot, config/, Package/, build outputs.
Tests (xUnit, tests/yt-dlp_web.Tests): parser/filter/limits, encrypt round-trip, sweep + cap, error
phrase detection, `--cookies` before `--`, retry only once and only with cookies, API path no cookies,
temp file deleted on success/failure/cancel.
Acceptance: `dotnet build yt-dlp_web.slnx` and `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj`
pass (Docker fallback in AGENTS.md if App Control blocks the test host).
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report: write docs/orchestration/reports/cookies-1.md (≤15 lines: changes, diff stat, tests, open issues,
the public ICookieStore/DownloadService API the UI task will call) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
Finish all, then report.
