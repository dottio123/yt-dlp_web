# drh-224-review: Review branch ghostex/c5399568 (DRH-224 cleanup + disk guard) before merge
Worktree: D:\Git\yt-dlp_web-c5399568 (branch ghostex/c5399568, 1 commit on master 50ac6e9). Review `git diff master...HEAD`.
Read-only review: do NOT edit code, commit, or push. Write findings only.
Read first: AGENTS.md, docs/orchestration/tasks/drh-224.md (the spec).
Focus (this code deletes user files and touches concurrency):
- Can the sweep ever delete outside config/downloads, a directory, a symlink target, or a file of a running/just-finished job?
  (DownloadStore.DeleteRegularFile, List() reparse filter, DownloadCleanupSelector, DownloadLimiter.ActiveTokens.)
- Active-token lifecycle in DownloadService: Register/Unregister on every path (success, failure, cancel, timeout,
  termination-unconfirmed ContinueWith). Any leak (token never removed) or early removal while yt-dlp still writes?
- Selector correctness: retention + cap combined, oldest-first, cap counting protected files, DateTime.Now vs file.Modified kind.
- Disk guard: `new DriveInfo(_downloadsPath)` on Linux (container) and Windows: works for a sub-directory path? Throws if the
  directory is missing/unmountable? An exception there must not crash or wedge a download.
- Logging: successful sweep is logged via `LogError` — wrong level for the Logs page? Which ILoggingService method fits?
- Settings: defaults (retention 0, cap 0, MinFreeDiskMB 500, interval 60 min 5) bound and documented in AGENTS.md + appsettings.json.
- Tests cover the spec list (age, cap, oldest-first, active-token skip, recent-file skip, both-zero no-op, guard message, traversal).
Optional check (no dotnet on host): Docker fallback test command in AGENTS.md -> expect 143 pass.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: write docs/orchestration/reports/drh-224-review.md (<=20 lines): verdict (merge / fix first), then each finding as
  severity (blocker/should/nit) + file:line + one-line reason + suggested fix. End your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
