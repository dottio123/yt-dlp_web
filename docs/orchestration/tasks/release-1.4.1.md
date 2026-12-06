# release-1.4.1: Bump version to 1.4.1 and add changelog entries

User approved releasing v1.4.1. Read AGENTS.md first.
Shell: plain `bash` starts WSL here. Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`.

## Change (ONLY these three files)
1. `yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj`: `<Version>1.4.0</Version>` -> `<Version>1.4.1</Version>`.
2. `yt-dlp_web/yt-dlp_web/Components/AboutModal.razor`:
   - Header badge `v1.4.0` (line ~46) -> `v1.4.1`.
   - Add a `<!-- v1.4.1 -->` card at the TOP of the changelog timeline (`status-pill-error` pill `v1.4.1`, `<small class="text-muted">Latest Release</small>`), title `Security, Reliability &amp; Accessibility Hardening`, with 4 `<li><strong>Label:</strong> text</li>` bullets (escape `&` as `&amp;`, `<dialog>` as `&lt;dialog&gt;`):
     - Security: blocks private, loopback, `.internal`, and DNS-resolved private URLs by default (`YtDlp__AllowPrivateNetworkUrls`), redacts internal server paths and file listings from error responses, and rejects symlinks across download and delete paths.
     - Reliability: hardens ZIP downloads against mid-stream aborts, cleans up failed download leftovers, bounds yt-dlp updates with timeouts and safe subscriber notifications, and verifies downloaded yt-dlp binaries with non-fatal startup fallback.
     - Accessibility &amp; UI: migrates About and Media Player modals to native `&lt;dialog&gt;` (Escape key, backdrop close, focus trap and return), guards Blazor JS interop against tab disconnects, adds progressbar ARIA and unique History row IDs, filters Logs in memory, and aligns the PWA splash theme.
     - Deployment &amp; Tests: updates `docker-compose.yml` for production GHCR image pulls with restart policy, init, and log rotation, removes dead files, and expands test coverage with Minimal API integration tests.
   - On the `v1.4.0` card: change `status-pill-error` -> `status-pill-neutral` and remove `<small class="text-muted">Latest Release</small>`.
3. `CHANGELOG.md`: add `## v1.4.1 — 2026-12-06` above `## v1.4.0 — 2026-12-06` with summary `Security, reliability, accessibility, and deployment hardening from a full codebase review.` and the four bullets above.
Do NOT touch any other file (no CSS, no config/, Package/, build outputs). No screenshots.

## Check
- Docker test command from AGENTS.md: all 277 tests pass, 0 warnings:
  `docker run --rm -v "${PWD}:/host:ro" mcr.microsoft.com/dotnet/sdk:8.0-alpine sh -c "mkdir -p /work && cp -r /host/yt-dlp_web /host/tests /host/yt-dlp_web.slnx /work/ && rm -rf /work/*/bin /work/*/obj /work/*/*/bin /work/*/*/obj && dotnet test /work/tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj"`
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.

## Deliver
- Commit ONLY those three files on your worktree branch: `Release 1.4.1: version bump and changelog [skip ci]`. Do NOT push, do NOT tag.
- Write `docs/orchestration/reports/release-1.4.1.md` (<=15 lines: commit hash, `git diff --stat origin/master`, test summary, open issues) and end your turn with the same text.
- Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
