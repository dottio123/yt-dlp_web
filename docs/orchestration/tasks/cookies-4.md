# cookies-4: Security review of the cookies backend (plan T4)

Read and follow D:\Git-other\.cursor\skills\thermo-nuclear-code-quality-review\SKILL.md.
Read-only: report findings, change no code, do not commit, do not switch branches.
Diff: `master...573f5d8` (in D:\Git\yt-dlp_web; use `git diff master...573f5d8`, other work may be landing on the branch).
Context: docs/orchestration/designs/youtube-cookies.md (the approved design) and AGENTS.md (project rules).

Focus, in order:
1. Cookie secrecy: Data Protection use, temp file creation/permissions/deletion on every path (success, failure,
   cancel, process kill, timeout), anything that could log or return cookie contents.
2. Browser id: generation, cookie flags (HttpOnly, SameSite, Secure), hand-off to the Blazor circuit, hashing of the
   id for file names, path traversal or collision risks.
3. Upload parsing: size limit enforced before reading everything, Netscape format checks, domain filter bypasses
   (e.g. `evilyoutube.com`, `youtube.com.evil.com`, `#HttpOnly_` prefixes, leading dots).
4. Process args: `--cookies` via ArgumentList before `--`; no string concatenation.
5. Retry logic: only once, only with stored cookies, never on the `/api/download` path; sign-in error matching.
6. Concurrency: two downloads in one browser at the same time (checkout/checkin races, lost writes), sweep running
   during a download, the 50-browser cap.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`; don't read raw.
Report as BLOCKER / SHOULD-FIX / NIT, 25 lines or fewer, each with file:line and a one-line fix. Write it to
docs/orchestration/reports/cookies-4.md and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
