Lead: yt-dlp_web Project Lead #7 · S3w:P1gws:G9aez (Claude Opus 5.6)

# STATE — yt-dlp_web

Updated: 2026-12-23 (Lead #7: v1.6.1 released — PR #67 merged @ 0854415, tag v1.6.1, image.yml run 51384728490 success -> GHCR 1.6.1 + latest. Fix came from the user's work PA agent (6a36404): yt-dlp moved to app-owned /opt/yt-dlp, symlinked from /usr/local/bin, so in-app `yt-dlp -U` works. Published image checked; test server :7023 @ 0854415. Work deployment (Boxes-Stnd, Arcane auto-update at midnight) is handled by the user's PA. Routing panel applied and SR1 after-done rule active 2026-12-23. Nothing running.)

Previous: 2026-12-10 late (Lead #6: v1.6.0 released — tag v1.6.0 @ 399ad5a (PR #66), GitHub release up, image.yml run 48655224843 success -> GHCR 1.6.0 + latest. Covers PRs #39-#66: DRH-226 part 1, usability pass DRH-243 (Done), DRH-255/256, clean code pass DRH-257 (PRs #58-#65). Test server :7023 @ be00822. Local cleanup: all merged branches, empty worktree dirs and thread docker images removed. Linear project update posted; DRH-226 back to Backlog for the webhook part.)

## Snapshot
- `master` @ 386fe74 (PR #31 release 1.4.1 version bump @ 1dbbce0 + state commit @ 386fe74; tag v1.4.1 @ 386fe74; GHCR 1.4.1 + latest published via image.yml run 47685344980). Test server :7023 from worktree D:/Git/yt-dlp_web-testserver, detached @ 1dbbce0, stopped (2026-12-06).
  Rebuild: in that worktree `git fetch && git checkout --detach origin/master`, then
  `docker compose -p yt-dlp-web-test -f docs/orchestration/test-server/docker-compose.test.yml up --build -d`; verify with `docker ps` + `curl localhost:7023/healthz`.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; 407 tests in tests/yt-dlp_web.Tests.
- Releases: v1.3.0 (2026-12-06) https://github.com/dottio123/yt-dlp_web/releases/tag/v1.3.0; image ghcr.io/dottio123/yt-dlp_web:1.3.0 + latest (image.yml run 47662737735 success, first run). Next release: bump csproj <Version> + About badge/changelog card first.
- Tracker: Linear P-DRH-4 (team DRH). Open backlog: DRH-226 notify, DRH-225 sign-in, DRH-220 playlists. Flowplan: Projects space page "YT-DLP Web" (3b03f7ec-0828-465a-8641-419f64101619) with sub-pages Info, yaml Example, Changelogs; source drafts in docs/orchestration/flowplan/. No Todoist project for yt-dlp_web.
- Ghostex numbers questions per coordinator: Lead #3 used Q1-Q30 (next-tag reserves a number; user answered Q11 as "Q12").

## Threads
- G8j0e "1440p and 2160p quality": OpenCode Go DeepSeek V4.1 Flash high, branch feat/quality-1440-2160 (task tasks/quality-1440-2160.md). Then Hydrogen UI pass.
- OpenCode default model set to opencode-go/deepseek-v4.1-flash high (user, 2026-12-10); start-thread --model is still ignored for opencode, so new threads use this default. Use select-session-chat-model --scope session and verify the status line.
- None running (Lead #6 removed 15 merged worktrees 2026-12-10; only testserver remains). Note: G4w9q (OpenCode, --body-file start) committed straight onto local master in the main checkout, not a worktree; Lead moved it to a branch for the PR. Check `git worktree list` after free-pool threads.
- After each report: verify, push, PR, `gh pr checks --watch`, merge with merge commit, resolve thread, remove worktree + branches, Linear Done,
  rebuild test server, ask user to check in browser.

## Next up
- After v1.6.0: nothing running. Backlog: DRH-226 webhook part, DRH-225 sign-in, DRH-220 playlists. Coordinator memory: no Claude threads (usage); reviews/audits on Codex gpt-6.2-sol medium, builds free pool first. Clean code plans: designs/clean-code-plan.md (v1, done) and clean-code-plan-v2.md (done; cookie-before-permit reorder and History error-focus move deliberately dropped). Node JS tests (tests/js) are manual, not in CI (adding them to ci.yml needs user OK).
- 2026-12-10 after usability pass: PR #54 single theme button (user rejected segmented control), #55 tab title fix (static HeadOutlet; Home syncs document.title), #56 download-started feedback (button, sticky bar, started notification; design addendum in designs/notify-tab-progress.md). Test server @ f9466d2; user check asked. Open: DRH-255 (low), DRH-226 webhook part, earlier Opus NITs (Windows UTF-8 encoding, dead TitleOnly), en.* subtitle 429.
- Usability pass DRH-243: all 11 sub-issues merged (PRs #43-#53, Muse Ember 1.1 builds, Codex/Claude reviews); test server :7023 @ d9ecdc1; user visual check asked. Follow-up DRH-255 (queue edge cases, low). merge helper pattern: PR + --merge [skip ci] + remove thread worktree.
- Lead #6 2026-12-10: after Q11 browser check -> small cleanup thread: Opus NITs from docs/orchestration/reports/review2-queue-title-and-result-width.md (dead TitleOnly, UTF-8 StandardOutputEncoding on Windows), `--sub-langs en.*` 429 on auto-translate tracks. DRH-226 webhook part still open (design: docs/orchestration/designs/notify-tab-progress.md covers part 1). Coordinator memory note 1: Opus reviews OpenCode work until 2026-12-10 17:00, then Hydrogen.
- 2026-12-09 Lead #5: designing DRH-222 (clip + SponsorBlock, W1) and DRH-219 (queue, W2); design round 1 asked Q1-Q15. Plan: implement on OpenCode Go (DeepSeek V4.1 Flash high, worktree), higher-tier review before merge (user rule, memory note 1).
- Nothing queued. Pick from the Linear backlog with the user (remaining: DRH-219, 220, 222, 225, 226).
- W20 PARKED by user 2026-12-06 ("Nevermind the name change for now"); Q35/Q36 withdrawn, page retired. Resume from here if asked: Live page designs/name-logo.html. Brief: designs/name-logo-brief.md (7 Goldfish lenses done).
  After answers: clash + trademark checks (GitHub, GHCR, Docker Hub) -> one final-pick question (EGM handoff gate) -> implementation thread (logo master/16px/maskable + render script, Brand class + BrandMark, strings, drop WEB badge, delete wwwroot/index.html, OG tags, README, pin tests for frozen identifiers).
  Then ask separately: repo rename (repo setting) and image.yml dual-publish to old+new GHCR paths (workflow change).
- Nothing queued. Pick from the Linear backlog with the user.

## Pools note
- 2026-12-05 user: new OpenRouter skill/update; OpenRouter free models are available in OpenCode with API access ($10 credit → 1,000/day, 20/min).
  See D:\Ghostex\ghostex-lead\skills\pools\SKILL.md "OpenRouter pool" and free-models.md. Paid OpenRouter models only with user approval.
- Gemini 4 Hydrogen (Antigravity) hung twice on the DRH-224 review, but after the 2026-12-05 reset it reviewed DRH-238 cleanly and found 2 real blockers. Antigravity has no --read-only mode: start it in the worktree and tell it not to edit.

## Done 2026-12-09 (Lead #5)
- PR #32 DRH-222 clip range + SponsorBlock + options layout C (199a0ed): OpenCode Go DeepSeek V4.1 Flash high, 4 rounds; Hydrogen reviews x2 (1 should-fix: numeric inputmode); user Q23 -> layout mockups -> C (Q24), dimming (Q25). 327 tests, CI pass. Linear Done. Test server :7023 @ master.
- PR #33 DRH-219 download queue (eee2322): backend Codex Luna + 2 Sol 6.2 fix rounds; UI OpenCode Go 5 rounds; Codex Sol 6 review rounds (clean), Hydrogen browser tests x2. 377 tests, CI pass. User approved (Q26). Linear Done. Test server :7023 @ master.
- Go trial notes: DeepSeek V4.1 Flash handled UI + fixes well; needed review rounds for lifecycle/retry races. start-thread ignores --model for opencode: interrupt, select-session-chat-model, resend (placeholder tasks create stray pages).

## Done this session (2026-12-04/06)
- v1.4.1 released (2026-12-06): PRs #26–#31 merged (277/277 tests, 0 warnings); tag `v1.4.1` @ `386fe74`; GHCR `image.yml` run 47685344980 succeeded (`1m42s`) pushing `ghcr.io/dottio123/yt-dlp_web:1.4.1` + `latest`; release https://github.com/dottio123/yt-dlp_web/releases/tag/v1.4.1; `:7023` test server rebuilt @ `1dbbce0` (healthy).
- PR #30 Production Docker Compose cleanup (4c97e47, `G1dg0` Codex GPT-6 Luna Medium after OpenCode miss & Codex Low early stop): `docker-compose.yml` now pulls `ghcr.io/dottio123/yt-dlp_web:${IMAGE_TAG:-latest}` (removed `build:`), adds `restart: unless-stopped`, `init: true`, `json-file` log rotation, parameterized `PORT`/`YTDLP_URL`, optional env comments, and drops unused `yt-net`; synced `docs/docker-setup.md` and `AGENTS.md`. `docker compose config` passed with 0 warnings.
- Final pre-release review (`G0wfv` Gemini 4 Hydrogen Medium, `v1.4.0..HEAD`) + PR #29 Pre-release review blocker fixes (b719219, `G81au` Codex GPT-6 Luna Low): non-fatal `docker-entrypoint.sh` startup updater with POSIX `|| return 1` guards and temp cleanup (live fallback verified in container), `DownloadStore.TryResolve` symlink/directory rejection, `YtDlpArguments` DNS `ArgumentException` catch; 277/277 tests, 0 warnings in Docker. Rebuilt `:7023` test server @ b719219 (healthy). Published pre-release Live page (Q2).
- PR #28 Tech debt cleanup and Minimal API integration tests (b0b44a3, `G73ct` OpenCode Nemotron 3.5 Super VL free pool, 2 rounds): deleted stray `yt-dlp_web/Program.cs` & `wwwroot/index.html`, cleaned `.slnx` & `docker-compose.yml`, added `WebApplicationFactory` `ApiEndpointsTests`, `FileVersionServiceTests`, expanded `UpdateServiceTests` (CA1416 Windows guards). 275/275 tests, 0 warnings in Docker.
- PR #27 Backend security, reliability, and Docker hardening (fbdb067, `G1qrb` Codex GPT-6 Luna Medium, 2 rounds after `G0fhy` Gemini 4 Hydrogen review): ZIP abort disposal + async copy, `/api/download` HTTP 400 validation, narrow `/download` 404 catch, `curl -fsSL` + `--version` atomic yt-dlp swap, failed-job orphan cleanup, error path/file-listing redaction, reparse-point delete guards, `UpdateService` timeouts + safe subscriber invoke, SSRF private/`0.0.0.0/8`/`.internal`/DNS blocking, UTC job tokens with local History dates, `DrainBoundedAsync` bound, sync CookieStore check-in, and tests (253/253 pass in Docker).
- PR #26 Frontend a11y, interop, and UI polish (e724df8, `G860g` Gemini 4 Hydrogen Medium): JS interop guards on Home/History, Home.razor split into `Components/Home/*`, ARIA progressbar + History unique IDs, in-memory Logs filter, native `<dialog>` modals (`dialog.js`), theme-aware version badge, dark PWA splash bg. 233/233 tests pass in Docker. Browser visual check pending after all review tracks land.
- Full codebase code review (Lead #4, `G1mkn` Gemini 4 Hydrogen Medium, read-only worktree, 6 coding review skills): 3 verified blockers, 13 should-fix, 12 nits; 233/233 unit tests pass in Docker (`mcr.microsoft.com/dotnet/sdk:8.0-alpine`). Published Live page `docs/orchestration/reports/code-review-2026-12-06.html` (Q1).
- v1.4.0 released (user 2026-12-06, rename parked): PR #25 (fb14560), OpenCode Nemotron free pool, 233 tests, CI pass; tag v1.4.0, image.yml run 47670290016 pushed GHCR 1.4.0 + latest; release https://github.com/dottio123/yt-dlp_web/releases/tag/v1.4.0. CHANGELOG.md caught up (v1.3.0 entry is one paragraph, not bullets: nit). Test server rebuilt @ fb14560.
- PR #24 W23 Choose File button flush in its input (867443f), OpenCode Nemotron free pool, 2 rounds (round 1 margin:0 floated the button inside the padding). Docker build pass. User confirmed (Q34).
- PR #23 W17 History fit at laptop widths + CSS versioning (d299920), OpenCode Nemotron free pool, round 4 + follow-up. User confirmed (Q32); keeps db9a3f0 (Q31).
- W20 EGM brainstorm: 7 Goldfish lenses -> designs/name-logo-brief.md + Live page Q35/Q36.
- PR #22 DRH-227 PWA (753b903), OpenCode Nemotron free pool, 2 Lead review rounds (icons rendered blank: rsvg dropped feDropShadow rect; maskable==regular; url->text fallback). 233 tests, CI pass. Linear Done. Icons to be swapped after W20.
- PR #21 W17 layout fixes (0aaf3a3), OpenCode Nemotron free pool, 3 Lead review rounds (title-cell CSS inside phone media query; placeholders = invisible copies of real buttons; Lucide archive zip icon; files sub-table file cell widened outer table). History/Logs container 1280px. 217 tests, CI pass. User visual check asked (W17 Q28).
- v1.3.0 released: PR #20 version bump + changelog (47c9617), OpenCode Nemotron free pool, 217 tests, CI pass; tag v1.3.0, image.yml pushed GHCR 1.3.0 + latest, GitHub release created. Annotation: Node.js 20 actions deprecated (forced to Node 24), not failing.
- PR #19 DRH-239 visual polish round 2 (7f58a30), Gemini 4 Hydrogen (Antigravity), 4 rounds: full design pass + 5 user findings (Q19) -> approved look (Q20) + collapsed-rail icon fix + motion system -> user: slide open (Q21) -> grid 0fr/1fr reveals, always-rendered collapsibles with inert -> Ship it (Q22). Lead reviews: duplicate live-region announcement, overflow:visible discrete flip spilling content during open. 217 tests, CI pass.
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
- 2026-12-06: GitHub Actions skips `on: push: tags: ['v*']` (`image.yml`) when the tagged commit message contains `[skip ci]`. Never put `[skip ci]` on the commit a release tag points to (a docs-only commit without `[skip ci]` skips `ci.yml` via `paths-ignore: ['docs/**']` while allowing `image.yml` to run on the tag).
- 2026-12-06 Q33: hold v1.4.0 until the rename. Q32/Q34: History fit and Choose File look good.
- 2026-12-06 Q31: keep db9a3f0 Cookies warning box align center (user asked the thread directly).
- 2026-12-06 W20 answers: logo looks basic/derivative ("early AI quality"); rename the app AND the repo; name can stand alone (no yt-dlp hint); tone open; keep red; no likes/dislikes. Repo rename = repo setting -> ask before doing; GHCR path changes too.
- 2026-12-06 Q29 (W20): users = me + people I share with, anyone can self-host from the repo; logo must work everywhere; OK that repo rename changes the image path. Q30 = EGM readiness gate.
- 2026-12-06 Q28: History still side-scrolls (screenshot) -> round 4.
- 2026-12-06 Q25: PWA design approved; make the logo more distinct from YouTube (current = red rounded square + white play triangle) and consider a new name; run an elephant/goldfish brainstorm. User asked to check skill repos for updates: pulled elephant-goldfish-model (+20), ui-ux-pro-max (+14), emilkowalski (+2).
- 2026-12-06 Q23: tag v1.3.0 (done).
- 2026-12-06 Q21: collapsibles/cards should slide open (height), not snap. Q22: DRH-239 Ship it.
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
  Done: DRH-217, 218, 221, 223, 224, 228-239. Remaining: 219, 220, 222, 225, 226, 227.
