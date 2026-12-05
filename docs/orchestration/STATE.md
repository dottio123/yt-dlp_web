Lead: yt-dlp_web Project Lead #3 · S3w:P1gws:G6bty (Claude Opus 5.5)

# STATE — yt-dlp_web

Updated: 2026-12-05 (Lead #3 dispatched both)

## Snapshot
- `master` @ fc4ea88 (PR #9 merged). Test server :7023 from worktree D:/Git/yt-dlp_web-testserver, detached @ fc4ea88, healthy.
  Rebuild: in that worktree `git fetch && git checkout --detach origin/master`, then
  `docker compose -p yt-dlp-web-test -f docs/orchestration/test-server/docker-compose.test.yml up --build -d`; verify with `docker ps` + `curl localhost:7023/healthz`.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; 168 tests in tests/yt-dlp_web.Tests.
- Tracker: Linear P-DRH-4 (team DRH). No Todoist project for yt-dlp_web.
- Next question number: Q7.

## Threads
- "Quality picker and embed options" S3w:P1gws:G2qdw · Codex gpt-6-luna medium · worktree D:/Git/yt-dlp_web-3dbc4554 branch ghostex/3dbc4554
  Task docs/orchestration/tasks/drh-217-221.md, report docs/orchestration/reports/drh-217-221.md. Linear DRH-217 + DRH-221 In Progress.
- "Fix theme toggle button" S3w:P1gws:G0to6 · Codex gpt-6-luna medium · worktree D:/Git/yt-dlp_web-bcf9b3f8 branch ghostex/bcf9b3f8
  User Q1: theme button does nothing after PR #9. Likely NavMenu still calls removed ytTheme.getTheme + `this` in toggle + uncached-busted theme.js. Task tasks/drh-234-fix.md.
- "Review quality picker branch" S3w:P1gws:G54g5 · Claude Sonnet (read-only) · reviews ghostex/3dbc4554 (941358a, 6c8d391, 4e0ed59; 184 tests, WebM thumb fallback in DownloadService).
  Task tasks/drh-217-221-review.md. Chapters/subs embed unverified (HTTP 429). Quality thread G2qdw idle: send review fixes to a new Luna thread, not the reviewer.
- After each report: verify, push, PR, `gh pr checks --watch`, merge with merge commit, resolve thread, remove worktree + branches, Linear Done,
  rebuild test server, ask user to check in browser.

## Pools note
- 2026-12-05 user: new OpenRouter skill/update; OpenRouter free models are available in OpenCode with API access ($10 credit → 1,000/day, 20/min).
  See D:\Ghostex\ghostex-lead\skills\pools\SKILL.md "OpenRouter pool" and free-models.md. Paid OpenRouter models only with user approval.
- Gemini 4 Hydrogen (Antigravity) hung twice on the DRH-224 review; prefer Claude Sonnet / Codex Terra for reviews for now.

## Done this session (2026-12-04/05)
- PR #1 YouTube cookies (86d0883). PR #2 DRH-232, #3 DRH-228, #4 DRH-231, #5 DRH-229, #6 DRH-230 CI.
- PR #9 DRH-234 System theme (fc4ea88), free pool (OpenCode Nemotron) + Lead Docker tests 168/168. User Q1: button does nothing -> fix thread.
- PR #7 DRH-233 friendlier errors (971e689). PR #8 DRH-224 cleanup + disk guard (55da5dd), env vars in docker-compose.yml + docs/docker-setup.md.

## Decisions / notes
- 2026-12-05 Q6: not yet tagging v1.3.0 (first image.yml run). Don't re-ask unless asked or a release is wanted.
- 2026-12-05 Q5: next round = Quality picker + embed metadata (DRH-217 + DRH-221).
- 2026-12-05: CI must never block work: not a required check; if Actions unavailable, run Docker test fallback locally before merge.
  A Ghostex Quick-terminal rebuild of the test server silently failed once: verify with docker ps.
- 2026-12-05: No dotnet on host; build/test via Docker fallback. .NET 8 SDK can't build .slnx; build the csproj.
- 2026-12-04: Browser id cookie SameSite=Lax; revoke historical key 767ccfc1 at startup.
- 2026-12-04: Q16 cookie downloads stay in shared History. Q15 cookie features need HTTPS or localhost. Q14 DP keys stay in config/keys.

## Backlog
- Linear P-DRH-4: https://linear.app/dontrehudson/project/yt-dlp-web-features-and-qol-bb74620fb02b (DRH-217..233).
  Done: DRH-224, 234, 228, 229, 230, 231, 232, 233. Remaining include DRH-217, 221 (next), DRH-223 and others.
