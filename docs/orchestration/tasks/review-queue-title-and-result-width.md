# Review queue-title-and-result-width (read-only)

Read-only review. Do not edit, commit or push anything.

Diff: `git diff origin/master...origin/fix/queue-title-and-result-width` (13 files, +186/-11).
Goal of the change: show the video title instead of the URL in the Home Downloads list (via a new yt-dlp `--progress-template "download-title:title-progress:%(info.title)s"`), and stop the Download Complete card growing wider than the other cards (`.arrive-reveal` grid fix in `wwwroot/app.css`).

Check:
- `Services/ProgressParser.cs`, `YtDlpArguments.cs`, `DownloadService.cs`: template argument built via ArgumentList; title parsing can't be confused with real progress lines or break existing stage/percent parsing; title text from the video can't inject markup or break parsing (titles containing `:`, `%`, newlines, very long).
- `DownloadJobRegistry.cs`: title ticks don't reset or regress progress; thread safety matches existing snapshot updates; title survives retries correctly.
- `DownloadJobDisplay.cs`, `DownloadJobList.razor`, `DownloadProgressCard.razor`: fallback order file name -> title -> URL; tooltip; Razor encodes text.
- `app.css`: grid fix doesn't break the reveal animation or other `.arrive-reveal` users.
- Tests cover the above.

Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Findings ranked BLOCKER / SHOULD-FIX / NIT, each with file:line, the failure and a one-line fix, 25 lines or fewer. Write it to D:/Git/yt-dlp_web/docs/orchestration/reports/review-queue-title-and-result-width.md and end your turn with the same text. Report tersely: fragments, no filler; keep code, paths and numbers verbatim.
