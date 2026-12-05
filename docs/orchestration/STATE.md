Lead: yt-dlp_web Project Lead #2 · S3w:P1gws:G7j70

# STATE — yt-dlp_web

Updated: 2026-12-05

## Snapshot
- Branch `master` @ bc77d45. Test server worktree D:/Git/yt-dlp_web-testserver now detached @ bc77d45.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; tests in tests/yt-dlp_web.Tests.
- Tracker: this file (no Todoist project configured for yt-dlp_web yet).

## Open work
- 2026-12-05 lighter improvements: DRH-232 done (PR #2, free pool OpenCode Nemotron; it could not run dotnet/docker from its shell, Lead verified via Docker: 133 tests, image builds). DRH-228 done (PR #3, Codex Luna; browser reload check pending user Q2 on test server 7023). DRH-231 + DRH-229 running. DRH-230 CI awaiting user Q1.
- W1 YouTube cookies: backend + UI + review fixes (f1705df) + HTTPS-only (18b37e3) done, 116 tests pass. Re-review cookies-7 done (2 BLOCKER, 8 SHOULD-FIX, 1 NIT); fixes cookies-8 done (3e58a41, 9474086), 127 tests pass. User test (Q18): cookies never used — 'Please sign in' not matched; plus prompt-to-upload-and-retry on Home. cookies-9/9b done (48a27aa, pushed): matcher + 'Use cookies' checkbox in Options + shared uploader, 132 tests. cookies-9c done (a31a5d6, 133 tests). Test server rebuilt @ a31a5d6. User retest OK (Q19). DONE: PR #1 merged to master (86d0883). Test server: http://localhost:7023 from worktree D:/Git/yt-dlp_web-testserver (detached @ latest origin/feat/youtube-cookies), data D:/Git/yt-dlp_web-test-config, compose docs/orchestration/test-server/.

## Threads
- Docker health check (G6kl5, Codex Luna medium, branch ghostex/424e0158) - DRH-231
- Show yt-dlp version (G8did, Codex Luna medium, branch ghostex/365b1843) - DRH-229

## Decisions / notes
- 2026-12-05: No dotnet on host; build/test via Docker fallback. .NET 8 SDK can't build .slnx; build the csproj. Free-pool OpenCode shell lacked docker too: give it non-build tasks or verify yourself.
- 2026-12-04: Lead: browser id cookie SameSite=Lax (Strict lost the id on external-link visits); revoke historical key 767ccfc1 at startup.
- 2026-12-04: Orchestration set up (ORCHESTRATION.md, STATE.md).
- 2026-12-04: Q16 cookie-assisted downloads stay in shared History (no per-browser privacy).
- 2026-12-04: Q15 cookie features require HTTPS (trusted reverse proxy) or localhost; browser cookie becomes __Host- Secure.
- 2026-12-04: Q14 Data Protection keys stay in config/keys; documented as a secret instead of cert wrapping.

## Backlog
- Linear project "yt-dlp_web: features & QoL" (P-DRH-4, team DRH): https://linear.app/dontrehudson/project/yt-dlp-web-features-and-qol-bb74620fb02b; DRH-217..233 (17 issues), created 2026-12-04, none started.
