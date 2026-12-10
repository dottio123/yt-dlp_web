# Review round 2: queue-title-and-result-width (read-only)

Read-only review. Do not edit, commit or push anything.

Diff: `git diff origin/master...origin/fix/queue-title-and-result-width` (whole branch). Round 1 review: D:/Git/yt-dlp_web/docs/orchestration/reports/review-queue-title-and-result-width.md (its BLOCKER was two `--progress-template` values of the same type; fix commit d1e52a4 moved the title into the single download template as the last `|` field).

Goal of the change: show the video title instead of the URL in the Home Downloads list, and stop the Download Complete card growing wider than the other cards (`.arrive-reveal` grid fix in `wwwroot/app.css`).

Check:
- Round 1 BLOCKER is really fixed: exactly one `--progress-template` of type download; percent/speed/ETA parsing unchanged for every existing field; `Split('|', 6)` keeps titles with `|`; `NA`/empty titles; postprocess and other stage lines still parse.
- Nothing else in the code base parses the progress template or its field count (grep for `download-progress`, `Split('|'`, fake yt-dlp fixtures).
- `DownloadJobRegistry.cs`: title updates never regress progress/state; thread safety matches existing updates; retries carry the title.
- Display fallback file name -> title -> URL; tooltip; Razor encodes text.
- `app.css` grid fix doesn't break the reveal animation or other `.arrive-reveal` users.
- Tests cover the above.

Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Findings ranked BLOCKER / SHOULD-FIX / NIT, each with file:line, the failure and a one-line fix, 25 lines or fewer; say "No blockers" plainly when there are none. Write it to D:/Git/yt-dlp_web/docs/orchestration/reports/review2-queue-title-and-result-width.md and end your turn with the same text. Report tersely: fragments, no filler; keep code, paths and numbers verbatim.
