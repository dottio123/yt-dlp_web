# review-backend-pr: Risk Review of Backend Security & Reliability Fixes

Goal: Read-only security, correctness, and concurrency review of commit `825dfe7` (`git diff aecfc4b..825dfe7`) against `D:\Git\yt-dlp_web\docs\orchestration\tasks\review-backend-fixes.md` and `AGENTS.md`.
Scope: Diff `aecfc4b..825dfe7` (16 files: `Program.cs`, `Services/{CookieStore,DownloadService,DownloadStore,LoggingService,MediaPreviewService,UpdateService,YtDlpArguments,YtDlpOptions}.cs`, `Dockerfile`, `docker-entrypoint.sh`, and touched tests).
Do not touch: Read-only review. Do NOT edit any file in this worktree and do NOT commit. Only write the report file below. No screenshots.

Check specifically for:
- `Program.cs`: `ZipArchive` async disposal / Kestrel synchronous I/O / abort handling; `/api/download` HTTP 400 vs 500; `/download/{fileName}` 404 catch.
- `Dockerfile` & `docker-entrypoint.sh`: `curl -fsSL`, binary verification edge cases (Python zipapp / shebang / ELF), temp file cleanup, atomic `mv`.
- `DownloadService` & `DownloadStore`: orphan cleanup edge cases (`thumbnailWarning`, retries), error redaction, reparse-point check in `Delete`/`DeleteAll`.
- `UpdateService`, `LoggingService`, `CookieStore`: timeout/kill/lock release, subscriber exception isolation, cache staleness/concurrency, sync read in `Dispose`.
- `YtDlpArguments` & `MediaPreviewService`: private/loopback/link-local IP blocking (IPv4, IPv6, IPv4-mapped IPv6, hostnames like `localhost`), UTC job token compatibility with `DownloadOutputLocator`/`DownloadGroups`, `DrainBoundedAsync` bound.

Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: write `D:\Git\yt-dlp_web\docs\orchestration\reports\review-backend-pr.md` (<=25 lines) and end your turn with the same text.
Format: `BLOCKER` / `SHOULD-FIX` / `NIT` (or `No findings` if clean), each line `file:line — concrete failure — one-line fix`.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
