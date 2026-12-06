Lead: yt-dlp_web Project Lead #3 · S3w:P1gws:G6bty (Claude Opus 5.5)

# STATE — yt-dlp_web

Updated: 2026-12-05 (Lead #3: DRH-238 merged; DRH-239 polish round 2 on Gemini)

## Snapshot
- `master` @ a6054df (PR #18 merged). Test server :7023 from worktree D:/Git/yt-dlp_web-testserver, currently detached @ 3c746cf (DRH-239 branch preview incl. motion + slide-open), healthy.
  Rebuild: in that worktree `git fetch && git checkout --detach origin/master`, then
  `docker compose -p yt-dlp-web-test -f docs/orchestration/test-server/docker-compose.test.yml up --build -d`; verify with `docker ps` + `curl localhost:7023/healthz`.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; 168 tests in tests/yt-dlp_web.Tests.
- Tracker: Linear P-DRH-4 (team DRH). No Todoist project for yt-dlp_web.
- Ghostex numbers questions per coordinator: Lead #3 used Q1-Q22 (next-tag reserves a number; user answered Q11 as "Q12").

## Threads
- "Visual polish round 2" S3w:P1gws:G9n8l (W14), Antigravity gemini-4-hydrogen, branch ghostex/12ff6e7c, worktree D:/Git/yt-dlp_web-12ff6e7c, task docs/orchestration/tasks/drh-239.md (port 7038). Full professional design pass + 5 user findings. Gemini done: 04861ff + report f39b730 (12 files +1962/-879; 217 tests; Playwright both themes 1280/390). Lead review: handlers/@bind identical to master, JS selectors/localStorage keys untouched, DRH-238 a11y rules kept. Branch pushed (no PR yet) and ON THE TEST SERVER :7023 (detached @ f39b730, NOT master) for user review. Q20: user "Looks very cleaned up. Nice." (direction approved); bug: collapsed rail footer icons hidden (`.nav-utility-btn > span` matches span.nav-icon) + "one final polish" = user clarified: a MOTION pass (add/tune animations, motion tokens, reduced-motion) -> G9n8l done: 05605ca (.nav-label fix + motion tokens/enter animations/reduced-motion) + report 3d13fab; 217 tests; Lead review OK (markup-only razor, no transition:all, every animation covered under reduced motion). Pushed, on :7023, asked user (Q21). Follow-up done: bd63452 (spinner aria-hidden, skeleton classes), pushed, on :7023. Q21 user: collapsibles and cards snap open, wants them to SLIDE open -> round 3 sent to G9n8l (grid 0fr/1fr height reveal, open+close for options/History row/mobile nav, open for cards; may always-render with class+inert from existing bools; Gemini pushes). Done c70b132 + report 2ae19d6 (pushed). Lead review: handlers/@bind identical; bug: overflow:visible on open flips at t=0 (discrete prop, no allow-discrete) -> content spills during slide; fixed 3c746cf (revealClip keyframe), 217 tests, pushed, on :7023; asked user (Q22). Then: PR, merge, test server back to master, ask about release.
- After each report: verify, push, PR, `gh pr checks --watch`, merge with merge commit, resolve thread, remove worktree + branches, Linear Done,
  rebuild test server, ask user to check in browser.

## Next up
- DRH-239 visual polish round 2 (Gemini full pass, user open to drastic changes; "high-quality professional look"). Then release: ask before tagging v1.3.0.
- Then pick next Linear P-DRH-4 backlog items with the user: DRH-219, 220, 222, 225, 226, 227.

## Pools note
- 2026-12-05 user: new OpenRouter skill/update; OpenRouter free models are available in OpenCode with API access ($10 credit → 1,000/day, 20/min).
  See D:\Ghostex\ghostex-lead\skills\pools\SKILL.md "OpenRouter pool" and free-models.md. Paid OpenRouter models only with user approval.
- Gemini 4 Hydrogen (Antigravity) hung twice on the DRH-224 review, but after the 2026-12-05 reset it reviewed DRH-238 cleanly and found 2 real blockers. Antigravity has no --read-only mode: start it in the worktree and tell it not to edit.

## Done this session (2026-12-04/05)
- PR #18 DRH-238 visual cleanup (a6054df), Codex Sol High: audit (27 items) -> user picked all 4 bundles (Q18) -> implement. Reviews: Lead (About trigger moved out of sidebar, global 40px buttons), Gemini 4 Hydrogen via Antigravity on user request (13 findings incl. 2 blockers: Bootstrap .text-muted !important beat the token; focus ring lost to Bootstrap focus rules), Lead (mouse-click red ring, toolbar grid lost to d-flex !important). Contrast >=4.90:1 both themes. 217 tests, Playwright 4 pages x 2 themes x 1280/390.
- PR #17 DRH-218 link preview (9393c72), Codex Sol High, 3 Lead review rounds (cookie checkout leak blocker, per-browser cookie cache, null-height crash, fail-fast pipes, saved quality kept). 217 tests, Playwright YouTube jNQXAC9IVRw. User confirmed (Q17).
- PR #16 DRH-237 History round 2 (5337a84): multi-select delete + /download-zip/{token}, OpenCode Nemotron free pool, 2 Lead review rounds (non-ASCII Content-Disposition, Results.Ok after body, select-all state, spaces in names). 206 tests, curl + Playwright. User confirmed (Q14).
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
- 2026-12-05 Q20: DRH-239 new look approved ("Looks very cleaned up. Nice."); fix collapsed-rail icons + one final polish pass.
- 2026-12-05 Q19 (answered in chat): DRH-238 not ship-ready. User found 5 issues (Cookies info icon, History card corner bevel, Select all/Delete selected wrap, nav open jump, Bootstrap blue focus on tabs) and wants Gemini to do a full pass, open to drastic changes, professional look -> DRH-239.
- 2026-12-05 Q18: DRH-238 do all 4 bundles (phone layout + History buttons, readability/focus/motion, page polish, CSS tokens/tidy).
- 2026-12-05 Q16: DRH-218 design approved as proposed. User: after DRH-218, Codex visual cleanup (DRH-238) before shipping. User OK with two steps: Codex audit list first, user picks, then implement.
- 2026-12-05 Q15: next = DRH-218 link preview.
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
  Done: DRH-217, 218, 221, 223, 224, 228-238. Remaining: DRH-239 (running), 219, 220, 222, 225, 226, 227.
