Lead: yt-dlp_web Project Lead #2 · S3w:P1gws:G7j70 (handing off 2026-12-05; next Lead reads this file first)

# STATE — yt-dlp_web

Updated: 2026-12-05 (handoff)

## Snapshot
- `master` @ 7f97bd6 (PR #8 merged). Test server :7023 from worktree D:/Git/yt-dlp_web-testserver, detached @ 55da5dd, healthy.
  Rebuild: in that worktree `git fetch && git checkout --detach origin/master`, then
  `docker compose -p yt-dlp-web-test -f docs/orchestration/test-server/docker-compose.test.yml up --build -d`; verify with `docker ps` + `curl localhost:7023/healthz`.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; 168 tests in tests/yt-dlp_web.Tests.
- Tracker: Linear P-DRH-4 (team DRH). No Todoist project for yt-dlp_web.
- Next question number: Q7.

## Threads
- (none running; no worktrees besides the test server)

## Next up (user-approved, NOT dispatched yet — user asked for handoff first)
1. Q5 → DRH-217 Quality picker + DRH-221 Embed metadata/chapters/thumbnail/subs, one thread (shared Home.razor, options.js, YtDlpArguments).
   - Task file ready: docs/orchestration/tasks/drh-217-221.md (report: docs/orchestration/reports/drh-217-221.md).
   - Planned: `Codex | gpt-6-luna | medium | --worktree`. Security-sensitive (YtDlpArguments) → no free pool.
   - Then: link DRH-217 + DRH-221, item add, Linear → In Progress.
2. System theme (user request 2026-12-05, "Let's also add System theme"). No Linear issue yet: check duplicates, create in DRH / P-DRH-4.
   - Code: wwwroot/theme.js (key `yt_dlp_theme`, only dark|light, default dark, `window.ytTheme` get/set/toggle, MutationObserver + enhancedload re-apply);
     Components/App.razor lines 13-15 inline anti-flash script; Components/Layout/NavMenu.razor line ~67 toggle button (sun/moon by currentTheme);
     wwwroot/app.css `:root,[data-theme="dark"]` / `[data-theme="light"]`; AboutModal.razor line ~100 mentions dark & light.
   - Scope idea: add `system` (follows prefers-color-scheme, listens for changes); inline script resolves it; toggle cycles dark→light→system
     with a system icon + title; keep stored dark/light working; default for new users = decide (keep dark unless user says otherwise).
   - Exclude Home.razor and options.js (item 1 edits them). Can run in parallel with item 1.
   - Low-stakes UI → free pool fits (now incl. OpenRouter free, see below); free-pool shell lacks docker/dotnet, so Lead verifies via Docker fallback.
- After each report: verify, push, PR, `gh pr checks --watch`, merge with merge commit, resolve thread, remove worktree + branches, Linear Done,
  rebuild test server, ask user to check in browser.

## Pools note
- 2026-12-05 user: new OpenRouter skill/update; OpenRouter free models are available in OpenCode with API access ($10 credit → 1,000/day, 20/min).
  See D:\Ghostex\ghostex-lead\skills\pools\SKILL.md "OpenRouter pool" and free-models.md. Paid OpenRouter models only with user approval.
- Gemini 4 Hydrogen (Antigravity) hung twice on the DRH-224 review; prefer Claude Sonnet / Codex Terra for reviews for now.

## Done this session (2026-12-04/05)
- PR #1 YouTube cookies (86d0883). PR #2 DRH-232, #3 DRH-228, #4 DRH-231, #5 DRH-229, #6 DRH-230 CI.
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
  Done: DRH-224, 228, 229, 230, 231, 232, 233. Remaining include DRH-217, 221 (next), DRH-223 and others.
