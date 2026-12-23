# Release 1.6.1 report

A baseline 1.6.0 (YTDLP_URL=2026.11.23, UPDATE_YTDLP=1): BEFORE=2026.11.23 root:root; POST /api/update -> 400 {"success":false,"message":"exit code 100"}; log: "ERROR: Insufficient permissions to write to /usr/local/bin/yt-dlp"; AFTER=2026.11.23. Note: with default latest URL the startup root update installs 2026.12.12 and POST returns "yt-dlp is up to date" (no write attempted).
B fix ytdlp-161, UPDATE_YTDLP=0: /healthz 200 {"status":"ok"}; initial version 2026.11.23; POST 200 {"success":true,"message":"yt-dlp updated successfully","alreadyLatest":false}; version 2026.12.12; POST2 200 {"success":true,"message":"yt-dlp is up to date","alreadyLatest":true}.
C after B: /usr/local/bin/yt-dlp -> /opt/yt-dlp/yt-dlp; /opt/yt-dlp and yt-dlp appuser:appgroup, -rwxr-xr-x; docker restart -> /healthz 200 {"status":"ok"}, version 2026.12.12, symlink intact.
D fix, UPDATE_YTDLP=1: startup log "yt-dlp updated", version 2026.12.12, /opt/yt-dlp/yt-dlp appuser:appgroup; POST 200 {"success":true,"message":"yt-dlp is up to date","alreadyLatest":true}; /healthz 200 {"status":"ok"}; docker top uid 1000.
E fix, UPDATE_YTDLP=1, YTDLP_URL 404: /healthz 200 {"status":"ok"}, version kept 2026.11.23, no yt-dlp.tmp, log "curl: (22) The requested URL returned error: 404" + "yt-dlp update failed; keeping existing executable"; YTDLP_URL=https://example.com/: /healthz 200, version kept 2026.11.23, no yt-dlp.tmp, log "Downloaded yt-dlp file is HTML; keeping existing executable".
F /healthz 200 {"status":"ok"} in B and D; docker top shows dotnet uid 1000 in B and D.
Tests: Docker fallback "Passed! - Failed: 0, Passed: 749, Skipped: 0, Total: 749"; node --test 14 pass, 0 fail.
Bump: yt-dlp_web.csproj 1.6.0 -> 1.6.1; CHANGELOG.md v1.6.1 — 2026-12-23; AboutModal.razor badge v1.6.1 + top card (v1.6.0 demoted to neutral); no test pinned the version.
Final image rebuilt after bump: /healthz 200; Playwright-rendered page HTML and Changelog tab show v1.6.1; shipped DLL version 1.6.1.0.
Diff: 4 files changed, 35 insertions(+), 4 deletions(-) including this report (code/docs: 3 files, 21 insertions(+), 4 deletions(-)).
Cleanup: ytdlp161-* containers and ytdlp-161 image removed.
Open issues: none in the fix; baseline A only reproduces with a stale binary (default latest starts up already current).
