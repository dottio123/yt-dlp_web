# review-backend-fixes: Backend Security, Reliability, and Docker Fixes

Goal: Implement backend/infra findings from `docs/orchestration/reports/code-review-2026-12-06.md`.
Scope: `yt-dlp_web/yt-dlp_web/Program.cs`, `Services/**`, `Dockerfile`, `docker-entrypoint.sh`, `tests/yt-dlp_web.Tests/**`.
Do not touch: `Components/**`, `wwwroot/**`, `docker-compose.yml`, `yt-dlp_web.slnx`, `.github/**`, `config/`, `Package/*.zip`.

Required fixes:
1. `Program.cs`: move `using var zip` inside `try/catch` (catch `OperationCanceledException`, `IOException`, `ObjectDisposedException`), copy entries asynchronously (`await fileStream.CopyToAsync(entryStream, ctx.RequestAborted)` / `await zip.DisposeAsync()` or guarded dispose); return `400` (`Results.Problem(result.ErrorMessage, statusCode: 400)`) for `YtDlpArguments.Validate` failures on `/api/download`; narrow `/download/{fileName}` 404 catch to `FileNotFoundException`/`DirectoryNotFoundException`; add `public partial class Program { }` at EOF.
2. `Dockerfile` & `docker-entrypoint.sh`: fetch yt-dlp with `curl -fsSL` to a temp file, verify downloaded file is non-empty and not HTML (e.g. `head -c 15` check or `yt-dlp --version` / ELF+shebang check), then `chmod +x` and atomic `mv` into `/usr/local/bin/yt-dlp`.
3. `Services/DownloadService.cs`: call `DeleteJobFiles(jobToken)` on any `!result.Success` (except when `thumbnailWarning` keeps media); log `_downloadsPath`/file listings server-side only and return generic `ErrorMessage`/`ErrorDetails` to callers (no paths or other users' filenames).
4. `Services/DownloadStore.cs`: enforce regular-file & non-`ReparsePoint` check in `Delete()` and `DeleteAll()` (matching `DeleteRegularFile()`).
5. `Services/UpdateService.cs`: bound `RunUpdate` (`-U`, e.g. 5m) and `RefreshVersionAsync` (`--version`, e.g. 15s) with timeout CTS + `proc.Kill(true)`; invoke each `StatusChanged` subscriber inside `try/catch`.
6. `Services/YtDlpArguments.cs`, `YtDlpOptions.cs`, `MediaPreviewService.cs`: block loopback, link-local (`169.254.0.0/16`, `fe80::/10`), unspecified, and RFC1918/ULA private IPs (incl. IPv4-mapped IPv6) by default unless `YtDlpOptions.AllowPrivateNetworkUrls` is `true` (default `false`); use `DateTime.UtcNow` in `NewJobToken()`; enforce `limit` in `MediaPreviewService.DrainBoundedAsync`.
7. `Services/LoggingService.cs` & `CookieStore.cs`: use `DateTimeOffset.Now` for log timestamps and avoid re-reading 10 MB unnecessarily (keep `ILoggingService` signature unchanged); replace `.GetAwaiter().GetResult()` in `CookieStore.CheckIn` with synchronous stream read.
8. Tests: add/update unit tests for all changes above plus `ClientInfoServiceTests`.

Constraints: Follow `AGENTS.md` (ArgumentList, TryResolve, MediaFileTypes, ILoggingService). Finish all items, commit to this branch with `[skip ci]` in message, do not push. No screenshots.
Acceptance: Docker test command passes cleanly:
`docker run --rm -v "${PWD}:/host:ro" mcr.microsoft.com/dotnet/sdk:8.0-alpine sh -c "mkdir -p /work && cp -r /host/yt-dlp_web /host/tests /host/yt-dlp_web.slnx /work/ && rm -rf /work/*/bin /work/*/obj /work/*/*/bin /work/*/*/obj && dotnet test /work/tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj"`
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: write `docs/orchestration/reports/review-backend-fixes.md` (<=15 lines: changes, diff stat, tests, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
