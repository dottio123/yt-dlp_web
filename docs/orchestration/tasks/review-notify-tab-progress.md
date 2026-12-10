# Review: notify-tab-progress (read-only, thermo-nuclear)

Read and follow D:\Git-other\.cursor\skills\thermo-nuclear-code-quality-review\SKILL.md. Read-only: report findings, change no code.
Diff: `git diff origin/master...origin/feat/notify-tab-progress` (7 files, +669/-13).

Design it must implement: D:/Git/yt-dlp_web/docs/orchestration/designs/notify-tab-progress.md (decisions Q1-Q8 + Lead decisions). Implementer report: D:/Git/yt-dlp_web/docs/orchestration/reports/notify-tab-progress.md.

Focus, structural findings first:
- Every design decision implemented as written (background-only, toggle opt-in, batch summary, title formats, Done/Failed until return, click opens result).
- `Components/Pages/Home.razor`: end-of-job detection runs once per job (no duplicate or missed notifications across re-renders, reconnects, retries, clears); batch membership and overlapping batches; JS interop guarded (prerender, disconnected circuit); DotNetObjectReference disposed; no leaks or races with the existing queue refresh.
- `wwwroot/notify.js`: permission flow, localStorage try/catch, focus/visibility listeners removed on dispose, title restore matches `PageTitle`.
- `Services/DownloadTabTitle.cs` + tests: formats and edge cases.
- Notification text never contains cookies, browser IDs or paths. Text is not interpreted as HTML.
- Size: is 669 lines justified, or should Home.razor logic move into a testable class?

Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
BLOCKER / SHOULD-FIX / NIT, each with file:line, the failure and a one-line fix, 25 lines or fewer; say "No blockers" plainly when there are none. Write it to D:/Git/yt-dlp_web/docs/orchestration/reports/review-notify-tab-progress.md and end your turn with the same text. Report tersely: fragments, no filler; keep code, paths and numbers verbatim.
