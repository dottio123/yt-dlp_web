# Task notify-tab-progress: browser notifications + tab-title progress (DRH-226 part 1)

Read the approved design first: D:/Git/yt-dlp_web/docs/orchestration/designs/notify-tab-progress.md. Implement every decision in it (Q1-Q8 and Lead decisions) exactly; do not add the webhook part.

## Where
- Home page and its components: `Components/Pages/Home.razor`, `Components/Home/DownloadJobList.razor` (Downloads card: put the Notify me toggle with its controls), job snapshots from `Services/DownloadJobRegistry.cs` / `DownloadJobDisplay.cs` (use `DownloadJobDisplay.Title` for names).
- New JS module `wwwroot/notify.js` (load like other wwwroot scripts, see `App.razor`): permission request, show notification (only when `document.hidden || !document.hasFocus()`), click handler that focuses the window and calls back into .NET (DotNetObjectReference) to open that job's result, `setTitle`, reset title on `visibilitychange`/`focus`. Guard every interop call like existing Home/History interop (prerender, disconnected circuit).
- localStorage key `yt_dlp_notify` (try/catch around access).
- Put the title text and batch-summary logic in a small C# class (e.g. `Services/DownloadTabTitle.cs`) so it is unit-testable; Razor only calls it.
- Styling in `wwwroot/app.css` with existing CSS variables; dark and light themes.

## Not in scope
- Server endpoints, service worker, webhook, auth/cookies/config. Don't touch `YtDlpArguments.cs` (another branch changes it).

## Constraints
- Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'` (plain `bash` starts WSL).
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
- No screenshots.

## Check
`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (if Windows App Control blocks the test host, use the Docker fallback in AGENTS.md) with new unit tests for: single title `42% · YT-DLP Web`, multi `3 downloading · 42% · YT-DLP Web` (queued not in average), `✓ Done` / `✕ Failed` end states, batch summary text ("5 finished, 1 failed"), single-download notification text. `dotnet build` 0 warnings.

## Report
Work on branch `feat/notify-tab-progress`, commit, push `origin HEAD:feat/notify-tab-progress`. Write docs/orchestration/reports/notify-tab-progress.md (15 lines max: changes, diff stat, test summary, what is untested in a real browser, open issues) and end your turn with that same report. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
