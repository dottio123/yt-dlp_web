# review-techdebt-tests: Tech Debt Cleanup and Minimal API Integration Tests

Goal: Implement the remaining non-sensitive cleanup and test-coverage items from `docs/orchestration/reports/code-review-2026-12-06.md`.
Scope: `yt-dlp_web/Program.cs` (delete), `yt-dlp_web/yt-dlp_web/wwwroot/index.html` (delete), `yt-dlp_web.slnx`, `docker-compose.yml`, `tests/yt-dlp_web.Tests/**`.
Do not touch: `yt-dlp_web/yt-dlp_web/Program.cs`, `Services/**`, `Components/**`, `.github/**`, `config/`, `Package/*.zip`.

Required changes:
1. Delete empty stray file `yt-dlp_web/Program.cs` (keep `yt-dlp_web/yt-dlp_web/Program.cs` untouched!).
2. Delete unused `yt-dlp_web/yt-dlp_web/wwwroot/index.html`.
3. `yt-dlp_web.slnx`: remove the `/Solution Items/` entries pointing to `bin/Debug/net8.0/tools/ffmpeg.exe` and `yt-dlp.exe`.
4. `docker-compose.yml`: remove the unused `yt-dlp-web_data` named volume and replace `UPDATE_YTDLP=1` with `UPDATE_YTDLP=${UPDATE_YTDLP:-1}`.
5. `tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj`: add `Microsoft.AspNetCore.Mvc.Testing` (`8.0.*` matching `net8.0`).
6. Add `tests/yt-dlp_web.Tests/ApiEndpointsTests.cs` using `WebApplicationFactory<Program>` with an isolated temp ContentRoot (never touching repo `config/`): cover `/healthz`, `/api/downloads` (GET, DELETE one, DELETE all), `/download/{fileName}` (200 attachment, 404 missing, traversal rejected), `/download-zip/{token}` (zip entries + 404), `/api/download` (400 on invalid URL/format, 200 with stubbed `IDownloadService`), and `/api/update` (stubbed `IUpdateService`).
7. Add `tests/yt-dlp_web.Tests/FileVersionServiceTests.cs` (tests `Url()` cache-busting query and missing-file fallback) and expand `tests/yt-dlp_web.Tests/UpdateServiceTests.cs` to cover `RunUpdate()` missing-executable failure and subprocess execution (e.g. temp script on Linux/Docker).

Constraints:
- Run bash commands via `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'` (plain `bash` starts WSL).
- Work ONLY in this worktree branch; commit with `[skip ci]` in the commit message; do NOT push. No screenshots.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.

Acceptance:
- Docker test command passes cleanly with all new tests green:
  `docker run --rm -v "${PWD}:/host:ro" mcr.microsoft.com/dotnet/sdk:8.0-alpine sh -c "mkdir -p /work && cp -r /host/yt-dlp_web /host/tests /host/yt-dlp_web.slnx /work/ && rm -rf /work/*/bin /work/*/obj /work/*/*/bin /work/*/*/obj && dotnet test /work/tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj"`

Report: write `docs/orchestration/reports/review-techdebt-tests.md` (<=15 lines: changes, diff stat, tests, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
