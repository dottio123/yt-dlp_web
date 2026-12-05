Lead: yt-dlp_web Project Lead #3 · S3w:P1gws:G6bty (Claude Opus 5.5)

# STATE — yt-dlp_web

Updated: 2026-12-05 (Lead #3: DRH-218 merged, DRH-238 audit dispatched)

## Snapshot
- `master` @ 9393c72 (PR #17 merged). Test server :7023 from worktree D:/Git/yt-dlp_web-testserver, detached @ 9393c72, healthy.
  Rebuild: in that worktree `git fetch && git checkout --detach origin/master`, then
  `docker compose -p yt-dlp-web-test -f docs/orchestration/test-server/docker-compose.test.yml up --build -d`; verify with `docker ps` + `curl localhost:7023/healthz`.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; 168 tests in tests/yt-dlp_web.Tests.
- Tracker: Linear P-DRH-4 (team DRH). No Todoist project for yt-dlp_web.
- Ghostex numbers questions per coordinator: Lead #3 used Q1-Q18 (next-tag reserves a number; user answered Q11 as "Q12").

## Threads
- "Visual cleanup audit" S3w:P1gws:G1jqx (W14), Codex (large-work setting: GPT 6.2 Sol High), branch ghostex/e5806bf0, worktree D:/Git/yt-dlp_web-e5806bf0, task docs/orchestration/tasks/drh-238.md. Step 1 audit only -> reports/drh-238-audit.md; then user picks (ask), then send step 2 to the same thread. Turn 1 (22f19fe, 25 items) was source-only, skipped rendered pass; sent back for Playwright both themes 1280/390, [seen]/[source] marks, History row claim corrected. Turn 2 (6077c8e, 27 items, rendered both themes 1280/390). Q18: user picked all 4 bundles. Step 2 sent (task drh-238-implement.md). Step 2 turn 1 = cc4afb4 (11 files +171/-32, 217 tests, contrast light 4.90:1 / dark 5.18:1). Lead review sent back: About trigger moved out of sidebar (AboutModal moved NavMenu->MainLayout), global button min-height 40px hits desktop, indent nit. Turn 2 = bd3d70d (amended; all 3 fixed). Branch renamed by Ghostex to ghostex/visual-polish-implementation. PR #18 open, CI pass, NOT merged: user asked for a Gemini review first -> thread "Gemini review DRH-238" S3w:P0m10:G2bj6, Antigravity gemini-4-hydrogen, review-only in the same worktree (Antigravity has no --read-only; told not to edit). Gemini finished cleanly (no hang, worktree untouched): 13 findings, 2 blockers verified (Bootstrap .text-muted !important #6c757d beats the token; :where focus ring loses to Bootstrap/app.css focus rules). All 13 sent to Codex G1jqx (new commit, no amend). Gemini thread resolved. Codex 162d06c fixed them (contrast all >=4.90:1, focus computed-style checked), but Lead review found 2 regressions, sent back: plain :focus red ring on mouse click for buttons/nav; toolbar !important removed while History.razor:92-93 still has Bootstrap d-flex/align-items-center (!important) so the 390 grid is lost. Bundles were (phone+History buttons, readability/focus/motion, page polish, behind-the-scenes CSS); fix artifacts in audit report included.
- After each report: verify, push, PR, `gh pr checks --watch`, merge with merge commit, resolve thread, remove worktree + branches, Linear Done,
  rebuild test server, ask user to check in browser.

## Next up
- DRH-238 visual cleanup (user: "tighten up the UI/UX before we ship"): step 2 implementing all 4 bundles. No new features. Then release.
- Then pick next Linear P-DRH-4 backlog items with the user: DRH-219, 220, 222, 225, 226, 227.

## Pools note
- 2026-12-05 user: new OpenRouter skill/update; OpenRouter free models are available in OpenCode with API access ($10 credit → 1,000/day, 20/min).
  See D:\Ghostex\ghostex-lead\skills\pools\SKILL.md "OpenRouter pool" and free-models.md. Paid OpenRouter models only with user approval.
- Gemini 4 Hydrogen (Antigravity) hung twice on the DRH-224 review; prefer Claude Sonnet / Codex Terra for reviews for now.

## Done this session (2026-12-04/05)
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
  Done: DRH-217, 218, 221, 223, 224, 228-237. Remaining: DRH-238 (audit running), 219, 220, 222, 225, 226, 227.
