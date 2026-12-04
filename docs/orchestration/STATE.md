Lead: yt-dlp_web Project Lead #1 · S3w:P1gws:G2toh

# STATE — yt-dlp_web

Updated: 2026-12-04

## Snapshot
- Branch `master` @ 373ed97 (merge of fix/review-bug-fixes, v1.2.1). Tree clean. No extra worktrees.
- Stack: ASP.NET Core 8 Blazor Server; Docker on :7022; tests in tests/yt-dlp_web.Tests.
- Tracker: this file (no Todoist project configured for yt-dlp_web yet).

## Open work
- W1 YouTube cookies: backend done (573f5d8). Review done (reports/cookies-4.md: 4 BLOCKER, 7 SHOULD-FIX). Fixes cookies-5 (8 items) running in backend thread; 3 items wait on user (Q14 key wrapping, Q15 HTTPS/__Host-, Q16 private downloads). T3 UI (Codex Terra) running. Test server: http://localhost:7023 from worktree D:/Git/yt-dlp_web-testserver (detached @c4ef19d, has Cookies page), data D:/Git/yt-dlp_web-test-config, compose docs/orchestration/test-server/.

## Threads
- G1evk Codex Terra: cookies-3 UI. G0gih Codex Sol: cookies-5 fixes.

## Decisions / notes
- 2026-12-04: Orchestration set up (ORCHESTRATION.md, STATE.md).
