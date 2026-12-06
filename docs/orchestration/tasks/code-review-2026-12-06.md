# code-review-2026-12-06: Full Codebase Code Review

Goal: Lead a thorough, evidence-backed code review of `yt-dlp_web` to identify bugs, security risks, concurrency/reliability flaws, tech debt, frontend/a11y issues, and test/CI gaps.

Skills to read and apply (by exact path):
- `D:\Git-other\.cursor\skills\thermo-nuclear-code-quality-review\SKILL.md`
- `C:\Users\admin\.claude\plugins\marketplaces\claude-plugins-official\plugins\claude-security\skills\claude-security\SKILL.md`
- `C:\Users\admin\.claude\plugins\synced\4737f00a-9c26-46b5-8716-ff717d2d44ae_4d267937-28fa-4aaf-b510-12a54c6cdde5\2da0c8d9-1e96-4394-b0f4-3249613186f8~g2\skills\code-review\SKILL.md`
- `C:\Users\admin\.claude\plugins\synced\4737f00a-9c26-46b5-8716-ff717d2d44ae_4d267937-28fa-4aaf-b510-12a54c6cdde5\2da0c8d9-1e96-4394-b0f4-3249613186f8~g2\skills\tech-debt\SKILL.md`
- `C:\Users\admin\.claude\plugins\synced\4737f00a-9c26-46b5-8716-ff717d2d44ae_4d267937-28fa-4aaf-b510-12a54c6cdde5\2da0c8d9-1e96-4394-b0f4-3249613186f8~g2\skills\testing-strategy\SKILL.md`
- `C:\Users\admin\.gemini\config\plugins\modern-web-guidance-plugin\skills\modern-web-guidance\SKILL.md`

Scope:
- Backend & API: `yt-dlp_web/yt-dlp_web/Program.cs`, `Services/**`, `yt-dlp_web/Program.cs`, `yt-dlp_web.csproj`, `appsettings*.json`
- Frontend: `Components/**`, `wwwroot/app.css`, `wwwroot/*.js`, `wwwroot/manifest.webmanifest`, `wwwroot/index.html`
- Infra & tests: `Dockerfile`, `docker-entrypoint.sh`, `docker-compose.yml`, `caddy/Caddyfile`, `.github/workflows/**`, `tests/yt-dlp_web.Tests/**`

Exclusions & constraints:
- Read-only review: do NOT edit any code, tests, docs, config, or workflow files, and do NOT commit. Only write the report file below.
- Do NOT touch `config/`, `Package/*.zip`, or build outputs. No screenshots.
- Check `AGENTS.md` first. Skip documented by-design traits (no auth/anonymous endpoints, X-Forwarded-For behind reverse proxy) unless there is an actual bug or bypass beyond what is documented.
- Verify every finding against actual source lines before reporting; zero speculative findings.
- Focus on high-signal issues: process/arg injection, path traversal, cookie/DP key handling, concurrency/cancellation/leaks, error handling, dead/stray files, Blazor circuit/state/JS interop, CSS/a11y/theme parity, test gaps, Docker/CI hazards.

Acceptance:
- Finish all areas in one pass, then report.
- `git status --short` shows zero modified/untracked files outside `docs/orchestration/reports/code-review-2026-12-06.md`.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.

Report:
- Write full ranked findings to `docs/orchestration/reports/code-review-2026-12-06.md` grouped as `BLOCKER`, `SHOULD-FIX`, `NIT`.
- Each finding: `[category] file:line — concrete failure/impact — one-line fix`.
- End your turn with a summary (<=25 lines): counts per severity, every BLOCKER and top SHOULD-FIX items verbatim, `git status` check, and the report path.
- Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
