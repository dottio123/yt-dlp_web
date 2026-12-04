# cookies-7: Re-review of the whole cookies feature before PR

Read and follow D:\Git-other\.cursor\skills\thermo-nuclear-code-quality-review\SKILL.md.
Read-only: report findings, change no code, do not commit, do not switch branches.
Diff: `git diff master...18b37e3` in D:\Git\yt-dlp_web (branch `feat/youtube-cookies`).
Context: docs/orchestration/designs/youtube-cookies.md (approved design), AGENTS.md, the first review
docs/orchestration/reports/cookies-4.md and the fix reports cookies-5.md, cookies-6.md.
User decisions since the first review: keys stay in config/keys, documented (Q14); cookie features need HTTPS or
localhost, `__Host-` Secure cookie (Q15); cookie-assisted downloads stay in shared History (Q16).

Focus, in order:
1. Verify each cookies-4 finding is really fixed (or covered by Q14-Q16); name any that is not.
2. New problems from the fixes: per-browser checkout locking (deadlocks, leaks on exceptions), the renew POST
   endpoint (CSRF, abuse, unauthenticated writes), secure-context check (Host header spoofing to "localhost"
   over LAN HTTP; does the browser still refuse to send the Secure cookie?), orphan temp cleanup at startup.
3. Cookie secrecy on every path; nothing logs or returns cookie contents or the browser id.
4. UI (Components/Pages/Cookies.razor, Home.razor, NavMenu.razor): see screenshots in
   C:\Users\admin\AppData\Local\Ghostex\Data\i\cookies-6\. Check: the disabled file input in dark theme
   (white box, "No file chosen" barely visible in chrome-http-lan.png); page content flush to the left edge with no
   sidebar visible in the screenshots (is the layout applied?); timestamps shown as "+00:00".
5. Tests: gaps that matter for the above.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report as BLOCKER / SHOULD-FIX / NIT, 25 lines or fewer, each with file:line and a one-line fix. Write it to
docs/orchestration/reports/cookies-7.md and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
