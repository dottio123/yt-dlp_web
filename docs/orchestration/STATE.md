Lead: yt-dlp_web Project Lead #2 · S3w:P1gws:G7j70

# STATE — yt-dlp_web

Updated: 2026-12-05

## Snapshot
- Branch `master` (after PR #6 merge). Test server worktree D:/Git/yt-dlp_web-testserver detached @ 3b3659d.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; tests in tests/yt-dlp_web.Tests.
- Tracker: this file (no Todoist project configured for yt-dlp_web yet).

## Open work
- 2026-12-05 lighter improvements: DRH-232 done (PR #2, free pool OpenCode Nemotron; it could not run dotnet/docker from its shell, Lead verified via Docker: 133 tests, image builds). DRH-228 done (PR #3, Codex Luna; user confirmed in browser). DRH-231 done (PR #4, 135 tests). DRH-229 done (PR #5, 137 tests; manual update click + theme screenshots untested). Test server rebuilt @ 3b3659d. Q2 saved options confirmed by user. DRH-230 CI done (PR #6, first run passed in 44s; free pool did it cleanly). Approved (Q1) with care for Actions minutes: not a required check, docs paths ignored, cancel-in-progress; repo is public so standard runners are free.
- W1 YouTube cookies: backend + UI + review fixes (f1705df) + HTTPS-only (18b37e3) done, 116 tests pass. Re-review cookies-7 done (2 BLOCKER, 8 SHOULD-FIX, 1 NIT); fixes cookies-8 done (3e58a41, 9474086), 127 tests pass. User test (Q18): cookies never used — 'Please sign in' not matched; plus prompt-to-upload-and-retry on Home. cookies-9/9b done (48a27aa, pushed): matcher + 'Use cookies' checkbox in Options + shared uploader, 132 tests. cookies-9c done (a31a5d6, 133 tests). Test server rebuilt @ a31a5d6. User retest OK (Q19). DONE: PR #1 merged to master (86d0883). Test server: http://localhost:7023 from worktree D:/Git/yt-dlp_web-testserver (detached @ latest origin/feat/youtube-cookies), data D:/Git/yt-dlp_web-test-config, compose docs/orchestration/test-server/.

## Threads

- S3w:P1gws:G6k0e "Download cleanup and disk guard" · Codex GPT-6 Luna medium · branch ghostex/c5399568 · DRH-224 · W7 · needs review thread (Gemini Hydrogen) before merge
- S3w:P1gws:G6myo "Review cleanup and disk guard" · Claude Sonnet medium (Gemini G09rw hung twice with no output, marked done) · read-only review of ghostex/c5399568 (143 tests pass) · task drh-224-review.md · W8
- DRH-233 merged (PR #7, 971e689). DRH-224 branch is 1 behind on DownloadService.cs: rebase before its PR. Add to its fix round: docker-compose.yml env lines for all 4 settings (${VAR:-default} pattern, like MAX_CONCURRENT_DOWNLOADS) + docs/docker-setup.md table rows (user asked).

## Decisions / notes
- 2026-12-05: CI must never block work: no required check; if Actions unavailable, run Docker test fallback locally before merge. Ghostex Quick-terminal rebuild of test server silently failed once: verify with docker ps.
- 2026-12-05: No dotnet on host; build/test via Docker fallback. .NET 8 SDK can't build .slnx; build the csproj. Free-pool OpenCode shell lacked docker too: give it non-build tasks or verify yourself.
- 2026-12-04: Lead: browser id cookie SameSite=Lax (Strict lost the id on external-link visits); revoke historical key 767ccfc1 at startup.
- 2026-12-04: Orchestration set up (ORCHESTRATION.md, STATE.md).
- 2026-12-04: Q16 cookie-assisted downloads stay in shared History (no per-browser privacy).
- 2026-12-04: Q15 cookie features require HTTPS (trusted reverse proxy) or localhost; browser cookie becomes __Host- Secure.
- 2026-12-04: Q14 Data Protection keys stay in config/keys; documented as a secret instead of cert wrapping.

## Backlog
- Linear project "yt-dlp_web: features & QoL" (P-DRH-4, team DRH): https://linear.app/dontrehudson/project/yt-dlp-web-features-and-qol-bb74620fb02b; DRH-217..233 (17 issues), created 2026-12-04, none started.

- 2026-12-05: Q3 asked: next round pick among DRH-233, DRH-224, DRH-223, DRH-217.
