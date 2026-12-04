# cookies-6: HTTPS-only cookie features + key storage docs (user decisions Q14, Q15)

Read first: docs/orchestration/reports/cookies-4.md (findings at BrowserCookieSession.cs:36 and Program.cs:32),
docs/orchestration/designs/youtube-cookies.md, AGENTS.md. Branch `feat/youtube-cookies`, you are the only thread
editing now. New commits only (no amend/rebase/reset), only your own paths, do not push.

Q15 (user chose: require HTTPS, localhost allowed):
1. Browser id cookie becomes `__Host-ytdlp_browser`: Secure, HttpOnly, SameSite=Strict, Path=/, no Domain.
   Old `ytdlp_browser` cookie: ignore it and expire it. Same for the renew POST from BrowserCookieBridge.
2. "Secure context" = `Request.IsHttps` (after the existing UseForwardedHeaders, so Caddy/nginx with
   X-Forwarded-Proto works) OR the request host is localhost/127.0.0.1/[::1]. Check that Chrome and Firefox keep a
   Secure cookie on http://localhost; if one doesn't, say so in the report.
3. Not a secure context: issue no id, Cookies page shows a short explanation ("Cookie upload needs HTTPS. Open this
   site through your HTTPS reverse proxy, or on the server itself as localhost.") with upload/delete disabled,
   downloads run without cookies (no retry), nothing else changes.
4. The browser's Secure flag is the real protection (a spoofed X-Forwarded-Proto can't make the browser send the
   cookie over HTTP); keep the current ForwardedHeaders setup, no new setting.
Q14 (user chose: keep keys as is, document it):
5. docs/cookies.md and docs/docker-setup.md: config/keys holds the Data Protection keys that decrypt
   config/cookies; anyone who can read the config folder or its backups can decrypt stored cookies, so protect and
   back it up like a secret. The HTTPS requirement and how localhost is allowed. Keep AGENTS.md accurate.
6. Q16 (no code change): cookie-assisted downloads stay in shared History; say so in docs/cookies.md.

Tests (xUnit) for the secure-context check (HTTPS, forwarded HTTPS, localhost variants, plain HTTP LAN host) and
cookie flags/name. Acceptance: `dotnet build yt-dlp_web.slnx` and
`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` pass (Docker fallback in AGENTS.md).
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report: write docs/orchestration/reports/cookies-6.md (≤15 lines: per item done/not, diff stat, tests, open issues)
and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
Finish all, then report.
