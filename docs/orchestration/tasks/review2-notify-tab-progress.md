# Review round 2: notify-tab-progress (read-only)

Read-only review. Do not edit, commit or push anything.

Round 1 review: D:/Git/yt-dlp_web/docs/orchestration/reports/review-notify-tab-progress.md (2 BLOCKERS, 4 SHOULD-FIX). Fix round: `git diff 1fe72ed..origin/feat/notify-tab-progress`; whole branch: `git diff origin/master...origin/feat/notify-tab-progress`. Implementer report: D:/Git/yt-dlp_web/docs/orchestration/reports/notify-tab-progress.md. Design: D:/Git/yt-dlp_web/docs/orchestration/designs/notify-tab-progress.md.

Check:
- Each round-1 item really fixed (not just claimed): per-submit batches incl. overlap, Clear mid-batch, retry `ReplaceJob`; `DownloadNotificationTracker` is pure and tested; `DownloadNotifier` owns interop and disposes the `DotNetObjectReference`; `<PageTitle>` drives the title; foreground end gives the normal title; switch shows OFF after a dismissed/denied prompt; no URL in notification text.
- New problems introduced by the refactor: Home behaviour regressions in the queue (submit, retry, clear, result open), interop on prerender/disconnect, `isBackground` updates from JS, thread safety of tracker calls from snapshot callbacks vs JS callbacks.
- Design decisions Q1-Q8 still hold.
- Mergeability with master (PR #39 touched `DownloadJobRegistry.cs`, `DownloadJobList.razor`, `app.css`): trial merge in a temp branch, report conflicts.

Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
BLOCKER / SHOULD-FIX / NIT, each with file:line, the failure and a one-line fix, 25 lines or fewer; say "No blockers" plainly when there are none. Write it to D:/Git/yt-dlp_web/docs/orchestration/reports/review2-notify-tab-progress.md and end your turn with the same text. Report tersely: fragments, no filler; keep code, paths and numbers verbatim.
