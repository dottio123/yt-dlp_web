# cookies-9: Cookies never used for "Please sign in"; prompt to upload and retry

Branch `feat/youtube-cookies`, only thread editing. New commits only (no amend/rebase/reset), own paths, no push.

Bug (user test on http://localhost:7023, cookies uploaded, file in config/cookies): the download still fails with
  ERROR: [youtube] VjEddZh-z0g: Please sign in. This helps protect our community. Use --cookies-from-browser or
  --cookies for the authentication. See  https://github.com/yt-dlp/yt-dlp/wiki/FAQ#how-do-i-pass-cookies-to-yt-dlp ...
Cause: DownloadService.cs:492 `SignInReasons` has no "Please sign in", so IsSignInError=false: no retry, no link.
Fix 1 (matcher): a `[youtube]` ERROR line is a sign-in error if its reason starts with a known phrase (add
"Please sign in") OR it contains yt-dlp's own login hint "Use --cookies-from-browser or --cookies for the
authentication" (yt-dlp appends it only to login-required errors; titles can't produce an ERROR line). Unit-test
with this exact line, the existing phrases, and a title containing "Please sign in" (must not match).

Fix 2 (user request: "when a download fails because of authentication, it should prompt you to upload and try again"):
On Home.razor, when `IsSignInError`:
- Show a prompt (modal or inline panel styled like MediaPlayerModal/AboutModal; dark + light) with: one line why
  ("YouTube needs you to be signed in for this video"), a file picker for cookies.txt (same ICookieStore.SaveAsync
  path, limits and kept/dropped message as Cookies.razor; share the code, don't copy it), a link "How to export
  cookies" to /cookies, and a button "Upload and try again" that saves the cookies and reruns the same download
  with the browser id (the retry uses the cookies).
- If cookies were already stored and the cookie retry still failed: say "Your saved cookies didn't work (expired or
  signed out). Upload fresh ones." with the same picker and retry button.
- Not a secure context (plain HTTP LAN): show the existing "Cookie upload needs HTTPS" text instead of the picker.
- Cancel/close leaves the error shown as today.

Acceptance: `dotnet build yt-dlp_web.slnx`, `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` pass
(Docker fallback in AGENTS.md). Run the app in Docker on localhost and show the prompt by triggering a sign-in
error (a fake yt-dlp stub or test hook is fine; no real account needed); screenshots dark + light to
C:\Users\admin\AppData\Local\Ghostex\Data\i\cookies-9\.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report: write docs/orchestration/reports/cookies-9.md (≤15 lines: done/not, diff stat, tests, screenshots, open
issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
Finish all, then report.
