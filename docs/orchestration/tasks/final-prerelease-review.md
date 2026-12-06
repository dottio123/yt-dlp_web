# final-prerelease-review: Final Pre-Release Code Review (v1.4.0..HEAD)

Goal: Read-only final pre-release review of all changes since `v1.4.0` (`git diff v1.4.0..HEAD`) across PR #26 (frontend/a11y/modals), PR #27 (backend/security/reliability/Docker), and PR #28 (tech debt/API tests) before cutting the next release.
Skills to read and apply (by exact path):
- `D:\Git-other\.cursor\skills\thermo-nuclear-code-quality-review\SKILL.md`
- `C:\Users\admin\.claude\plugins\marketplaces\claude-plugins-official\plugins\claude-security\skills\claude-security\SKILL.md`

Scope: Full diff `v1.4.0..HEAD` plus surrounding context in touched files (`Program.cs`, `Services/**`, `Components/**`, `wwwroot/**`, `Dockerfile`, `docker-entrypoint.sh`, `docker-compose.yml`, `yt-dlp_web.slnx`, `tests/yt-dlp_web.Tests/**`).
Do not touch: Read-only review. Do NOT edit any file in this worktree and do NOT commit. Only write the report file below. No screenshots.

Check specifically for:
- Cross-track integration: `Components/Home/*` and `Home.razor` with updated `DownloadService` errors/cleanup; `History.razor` with UTC-to-local `DownloadGroups`; `Logs.razor` in-memory filter with `LoggingService`; `AboutModal`/`MediaPlayerModal` + `dialog.js` lifecycle/dispose/theme parity.
- Security & reliability: `YtDlpArguments` SSRF & arg building, `DownloadStore` reparse-point guards, `Program.cs` ZIP streaming abort/disposal & HTTP 400/404 status codes, `UpdateService` timeout/kill/subscriber isolation, `CookieStore` sync check-in, `Dockerfile`/`docker-entrypoint.sh`/`docker-compose.yml` startup & binary verification.
- Release readiness: dead/stray files, `AGENTS.md` compliance, test quality & assertions in `ApiEndpointsTests`, `FileVersionServiceTests`, `UpdateServiceTests`, `ClientInfoServiceTests`, and whether anything blocks tagging the next release.

Constraints:
- Verify every finding against actual source lines; zero speculative findings; skip documented by-design traits in `AGENTS.md`.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.

Report:
- Write `D:\Git\yt-dlp_web\docs\orchestration\reports\final-prerelease-review.md` (<=25 lines) and end your turn with the same text.
- Format: `VERDICT: READY` or `VERDICT: FIXES NEEDED`, followed by `BLOCKER` / `SHOULD-FIX` / `NIT` (or `No findings`), each line `[category] file:line — concrete failure — one-line fix`.
- Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
