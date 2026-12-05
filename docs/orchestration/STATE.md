Lead: yt-dlp_web Project Lead #3 · S3w:P1gws:G6bty (Claude Opus 5.5)

# STATE — yt-dlp_web

Updated: 2026-12-05 (Lead #3 dispatched both)

## Snapshot
- `master` @ 4117e11 (PR #15 merged). Test server :7023 from worktree D:/Git/yt-dlp_web-testserver, detached @ 4117e11, healthy.
  Rebuild: in that worktree `git fetch && git checkout --detach origin/master`, then
  `docker compose -p yt-dlp-web-test -f docs/orchestration/test-server/docker-compose.test.yml up --build -d`; verify with `docker ps` + `curl localhost:7023/healthz`.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; 168 tests in tests/yt-dlp_web.Tests.
- Tracker: Linear P-DRH-4 (team DRH). No Todoist project for yt-dlp_web.
- Ghostex numbers questions per coordinator: Lead #3 used Q1-Q11.

## Threads
- "History round 2: multi-select + zip" S3w:P1gws:G6gsa (W10), OpenCode Nemotron free pool, branch ghostex/history-multi-select-zip (b1ab1df+2318e77), worktree D:/Git/yt-dlp_web-f70b02e5, task docs/orchestration/tasks/drh-237.md. Round 1 reported (205 tests, curl ok, no Playwright). Lead review sent fix round: non-ASCII/quote Content-Disposition, Results.Ok after body, abort handling, header checkbox state, JS interop catch, Playwright.
- After each report: verify, push, PR, `gh pr checks --watch`, merge with merge commit, resolve thread, remove worktree + branches, Linear Done,
  rebuild test server, ask user to check in browser.

## Next up
- DRH-237 in progress (thread above). Then next backlog pick with the user.
- Then pick next Linear P-DRH-4 backlog items with the user: DRH-218..227 remaining, DRH-237 (History round 2: multi-select delete + zip).

## Pools note
- 2026-12-05 user: new OpenRouter skill/update; OpenRouter free models are available in OpenCode with API access ($10 credit → 1,000/day, 20/min).
  See D:\Ghostex\ghostex-lead\skills\pools\SKILL.md "OpenRouter pool" and free-models.md. Paid OpenRouter models only with user approval.
- Gemini 4 Hydrogen (Antigravity) hung twice on the DRH-224 review; prefer Claude Sonnet / Codex Terra for reviews for now.

## Done this session (2026-12-04/05)
- PR #15 DRH-223 History round 1 (4117e11), OpenCode Nemotron free pool, 198 tests. Mobile: table scrolls inside box (not stacked). Round 2 -> DRH-237. User confirmed (Q10).
- PR #14 DRH-235 scroll to result/error on finish (da49fba), OpenCode Nemotron free pool, 189 tests, Playwright viewport check.
- PR #13 DRH-221 follow-up (556a659), Codex Luna: --write-auto-subs for EmbedSubs with en.* only (Lead review: not with "all"),
  MKV cover.jpg attachment present (player limitation), options grouped. 189 tests. Auto-captions embed unverified (429).
- PR #12 DRH-236 icon-rail sidebar (8b883f1), Claude Sonnet, 187 tests, Playwright 1280/390. User confirmed (Q5).
  Nit: if localStorage is blocked, nav.js MutationObserver reverts the toggle (rare; not fixed).
- PR #1 YouTube cookies (86d0883). PR #2 DRH-232, #3 DRH-228, #4 DRH-231, #5 DRH-229, #6 DRH-230 CI.
- PR #10 DRH-217+221 quality picker + embeds (368becc), Codex Luna, Sonnet review fixed, 187 tests. Chapters/subs embed unverified (429). User visual check asked.
- PR #9 DRH-234 System theme (fc4ea88), free pool (OpenCode Nemotron) + Lead Docker tests 168/168. User Q1: button did nothing -> PR #11 fix (0336b60, theme.js?v=2), Codex Luna, browser-checked. User confirmed works (Q3).
- PR #7 DRH-233 friendlier errors (971e689). PR #8 DRH-224 cleanup + disk guard (55da5dd), env vars in docker-compose.yml + docs/docker-setup.md.

## Decisions / notes
- 2026-12-05 Q11: next = DRH-237 History round 2 (multi-select delete + zip per entry).
- 2026-12-05 Q9: DRH-223 History grouping uses expandable rows (table row per download, chevron shows files). Q8: round 1 first (group, clean titles, search/sort/filter, disk use); round 2 = multi-select delete + zip.
- 2026-12-05 user: no screenshot requirements in thread tasks; the user does visual reviews on the test server. Screenshots only if truly needed.
- 2026-12-05 Q6: not yet tagging v1.3.0 (first image.yml run). Don't re-ask unless asked or a release is wanted.
- 2026-12-05 Q5: next round = Quality picker + embed metadata (DRH-217 + DRH-221).
- 2026-12-05: CI must never block work: not a required check; if Actions unavailable, run Docker test fallback locally before merge.
  A Ghostex Quick-terminal rebuild of the test server silently failed once: verify with docker ps.
- 2026-12-05: No dotnet on host; build/test via Docker fallback. .NET 8 SDK can't build .slnx; build the csproj.
- 2026-12-04: Browser id cookie SameSite=Lax; revoke historical key 767ccfc1 at startup.
- 2026-12-04: Q16 cookie downloads stay in shared History. Q15 cookie features need HTTPS or localhost. Q14 DP keys stay in config/keys.

## Backlog
- Linear P-DRH-4: https://linear.app/dontrehudson/project/yt-dlp-web-features-and-qol-bb74620fb02b (DRH-217..233).
  Done: DRH-217, 221, 223, 224, 228-236. Remaining: DRH-218, 219, 220, 222, 225, 226, 227; DRH-237 in progress.
