# Task cleanup-leftovers: small leftovers from today's work

Read D:/Git/yt-dlp_web/docs/orchestration/tasks/usability-common.md first and follow it (no Live pages, no screenshots). Branch `chore/cleanup-leftovers`. Keep your final report under 12 lines.

## Do
1. DRH-255 (https://linear.app/dontrehudson/issue/DRH-255), all three bullets: with two tabs, a prune in one tab must not drop the other tab's finished batch before it is counted (keep a short-lived list of pruned jobs + outcomes that trackers can still consume, e.g. 2 minutes); the "queue full" message when nothing is queued or running must fit the real state; notification click for a pruned failure / a still-listed cancelled job goes somewhere sensible. Review notes: D:/Git/yt-dlp_web/docs/orchestration/reports/review2-drh-246.md. Tests.
2. Windows/IIS: yt-dlp output decoding. Set `StandardOutputEncoding`/`StandardErrorEncoding = Encoding.UTF8` on the yt-dlp `ProcessStartInfo` and `PYTHONIOENCODING=utf-8` (and `--encoding utf-8` only if the build's yt-dlp accepts it), so non-ASCII titles aren't garbled. Test where possible.
3. Dead code: `DownloadProgressUpdate.TitleOnly` and its registry branch are no longer set by production code (single progress template since PR #39). Remove them and the stale comment; keep the title and retry tests.
4. Subtitles: `YtDlpArguments.cs:160` uses `en.*`, which also matches YouTube auto-translated tracks (e.g. `en-ar`) and triggers HTTP 429. Use a list that keeps real English tracks and the original-language auto track but skips translations (check yt-dlp docs for `--sub-langs` regex/exclusion syntax, e.g. `en,en-orig,en-US,en-GB` or `en.*,-en-..`), and update line 184 and tests. "all" stays "all".

## Constraints
Don't change UI layout. Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole.

## Report
Commit, push `origin HEAD:chore/cleanup-leftovers`, write docs/orchestration/reports/cleanup-leftovers.md (each item -> done/how, diff stat, tests) and end your turn with it.
