# final-prerelease-fixes: Pre-Release Review Blocker & Should-Fix Patches

Goal: Fix the 1 BLOCKER and 2 SHOULD-FIX items from `docs/orchestration/reports/final-prerelease-review.md`.
Scope: `yt-dlp_web/yt-dlp_web/docker-entrypoint.sh`, `yt-dlp_web/yt-dlp_web/Services/DownloadStore.cs`, `yt-dlp_web/yt-dlp_web/Services/YtDlpArguments.cs`, `tests/yt-dlp_web.Tests/{DownloadStoreTests,YtDlpArgumentsTests}.cs`.
Do not touch: `Components/**`, `wwwroot/**`, `Dockerfile`, `docker-compose.yml`, `.github/**`, `config/`.

Required fixes:
1. `docker-entrypoint.sh:5-24`: Do NOT exit/crash container startup when `UPDATE_YTDLP=1` fails (network error, non-200, HTML body, or failed `--version`). Wrap the update logic in a non-fatal helper function/subshell that always removes `"$tmp"` on failure, logs a warning (`keeping existing executable`), and lets the script fall through to `mkdir`/`chown` and `exec su-exec appuser dotnet yt-dlp_web.dll "$@"`. Verify `sh -n` passes on normalized `docker-entrypoint.sh`.
2. `Services/DownloadStore.cs:31-58`: In `TryResolve`, after verifying `dir == RootPath`, if `Path.Exists(full)` is true, check `File.GetAttributes(full)` and return `false` if `FileAttributes.Directory` or `FileAttributes.ReparsePoint` is set (protects `/download/{fileName}`, `/download-zip/{token}`, and `Delete` without breaking non-existent path tests). Add unit test in `DownloadStoreTests.cs` verifying `TryResolve` rejects a symlink (guarded for Unix / symlink creation).
3. `Services/YtDlpArguments.cs:212`: Catch `Exception ex when (ex is SocketException or ArgumentException)` around `Dns.GetHostAddresses(host)` so overlong/malformed hostnames never throw unhandled `ArgumentException`. Add unit test in `YtDlpArgumentsTests.cs`.

Constraints: Follow `AGENTS.md`. Commit to this worktree branch with `[skip ci]` in the commit message; do not push. No screenshots.
Acceptance: Docker test command passes with 0 warnings:
`docker run --rm -v "${PWD}:/host:ro" mcr.microsoft.com/dotnet/sdk:8.0-alpine sh -c "mkdir -p /work && cp -r /host/yt-dlp_web /host/tests /host/yt-dlp_web.slnx /work/ && rm -rf /work/*/bin /work/*/obj /work/*/*/bin /work/*/*/obj && dotnet test /work/tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj"`
And `sh -n` passes on normalized `docker-entrypoint.sh`.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: write `docs/orchestration/reports/final-prerelease-fixes.md` (<=15 lines: changes, diff stat, tests, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
