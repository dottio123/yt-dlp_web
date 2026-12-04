# cookies-5: Fix review findings in the cookies backend

Read first: docs/orchestration/reports/cookies-4.md (the review) and docs/orchestration/designs/youtube-cookies.md.
Branch `feat/youtube-cookies`, same folder. ANOTHER THREAD is editing Components/Pages/*, Components/Layout/*,
wwwroot/*, docs/cookies.md and AGENTS.md here right now: do not touch those files; commit only your own
paths (`git add <your files>`; never `git add -A`, `git stash`, `git reset` or `git checkout -- .`). Do not push.

Fix these findings from cookies-4.md (leave the 3 BLOCKER/SHOULD-FIX items marked "WAIT" below alone):
1. YtDlpArguments.cs:64 — pass `--ignore-config` on every attempt (initial, retry, API).
2. CookieStore.cs:247 — decrypted jars go in a dedicated owner-only temp root; delete orphans at startup and
   retry failed deletions in the sweep.
3. DownloadService.cs:258 — bound pipe draining on exit/cancel/timeout; release the checkout regardless.
4. DownloadService.cs:245 — progress from the retry: only validated numeric values and fixed stage text reach the UI.
5. DownloadService.cs:290 — match only known YouTube sign-in diagnostics (ERROR lines from the YouTube extractor),
   not substrings anywhere in output (titles, descriptions). Unit-test both sides.
6. CookieStore.cs:230 — serialize checkout→checkin per browser; keep the ciphertext check for upload/delete races.
7. CookieStore.cs:132 — delete cancels and drains active checkouts for that browser before reporting done.
8. BrowserCookieBridge.razor:18 — circuit activity must also renew the browser's `ytdlp_browser` cookie
   (same-origin HTTP request), so a reload after 24 h of circuit use keeps access.
WAIT (user deciding; do not change): Program.cs:32 key wrapping, BrowserCookieSession.cs:36 HTTPS/`__Host-`,
Program.cs:106 private cookie-assisted downloads.

Tests for each fix (xUnit). Acceptance: `dotnet build yt-dlp_web.slnx` and
`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` pass (Docker fallback in AGENTS.md; if the build
breaks only because of the other thread's unfinished Razor files, say so and test with them excluded).
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report: write docs/orchestration/reports/cookies-5.md (≤15 lines: per-finding fixed/not, diff stat, tests, open issues)
and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
Finish all, then report.
