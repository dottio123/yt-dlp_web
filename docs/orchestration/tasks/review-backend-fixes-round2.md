# review-backend-fixes-round2: Address Backend PR Review Findings

Goal: Fix the review findings in `D:\Git\yt-dlp_web\docs\orchestration\reports\review-backend-pr.md` on branch `ghostex/harden-yt-dlp-backend`.
Scope: `yt-dlp_web/yt-dlp_web/Services/{DownloadGroups,YtDlpArguments,UpdateService}.cs`, `Dockerfile`, `docker-entrypoint.sh`, `tests/yt-dlp_web.Tests/**`.
Do not touch: `Components/**`, `wwwroot/**`, `docker-compose.yml`, `yt-dlp_web.slnx`, `.github/**`, `config/`.

Required fixes:
1. `Services/DownloadGroups.cs:79`: `TryParseToken` creates `DateTime` from UTC `NewJobToken()` without `DateTimeKind.Utc` / `.ToLocalTime()`, making History show UTC vs local time. Construct with `DateTimeKind.Utc` and convert `.ToLocalTime()` (update/add unit test in `DownloadGroupsTests.cs`).
2. `Services/YtDlpArguments.cs:203`: in `IsPrivateNetworkAddress`, also block `0.0.0.0/8` (`bytes[0] == 0`), block `metadata.google.internal` / `*.internal` (or `metadata.google.internal` specifically), and when `allowPrivateNetworkUrls` is `false` for non-literal hostnames, check `Dns.GetHostAddresses` (if resolution succeeds and ANY address is private/loopback/link-local/unspecified, reject; if `SocketException`/offline, do not falsely reject so offline unit tests and yt-dlp error handling still work). Add unit tests in `YtDlpArgumentsTests.cs` (incl. `0.1.2.3`, `metadata.google.internal`).
3. `Dockerfile:35` & `docker-entrypoint.sh:12`: tighten binary validation before `mv` — after `chmod +x "$tmp"`, verify `"$tmp" --version >/dev/null 2>&1` (in Dockerfile & entrypoint, where python3 is installed) so HTML, JSON, or plain-text error bodies can never replace `/usr/local/bin/yt-dlp`.
4. `Services/UpdateService.cs:137,209`: pass a short 5s timeout `CancellationTokenSource` to post-kill `WaitForExitAsync` (catch `OperationCanceledException`) so an unkillable process cannot hold `_runLock` forever.

Constraints: Commit to `ghostex/harden-yt-dlp-backend` with `[skip ci]` in the commit message; do not push. No screenshots.
Acceptance: Docker test suite passes cleanly:
`docker run --rm -v "${PWD}:/host:ro" mcr.microsoft.com/dotnet/sdk:8.0-alpine sh -c "mkdir -p /work && cp -r /host/yt-dlp_web /host/tests /host/yt-dlp_web.slnx /work/ && rm -rf /work/*/bin /work/*/obj /work/*/*/bin /work/*/*/obj && dotnet test /work/tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj"`
And `sh -n` passes on normalized `docker-entrypoint.sh`.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: update `docs/orchestration/reports/review-backend-fixes.md` (<=15 lines: changes, diff stat, tests, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
