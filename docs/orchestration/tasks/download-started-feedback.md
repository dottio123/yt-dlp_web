# Task download-started-feedback: show clearly that a download started

Read the design addendum first: D:/Git/yt-dlp_web/docs/orchestration/designs/notify-tab-progress.md, section "Addendum 2026-12-10". Implement its three parts exactly.

## Where
- Button feedback: `Components/Pages/Home.razor` (Download button and submit path), `wwwroot/app.css`.
- Sticky bar: new small component under `Components/Home/` fed the same job snapshot as the Downloads list; in-view detection via IntersectionObserver in a small JS module (existing interop guard pattern); `wwwroot/app.css`. Must not cover the PWA/mobile safe area or the mobile nav; respects prefers-reduced-motion.
- Started notification: `Components/Home/DownloadNotifier.razor`, `Services/DownloadNotificationTracker.cs` (add a started event; finish/fail rules unchanged), `wwwroot/notify.js` (show with auto-close, click handler). Unit tests for the tracker change and any C# text/visibility logic.

## Constraints
- Keep tab title, finish/fail notifications, queue pruning and the theme button working.
- Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail). No screenshots. Do not publish Live pages or run ghostex show.
- Check: `dotnet build` 0 warnings, `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (Docker fallback in AGENTS.md).

## Report
Branch `feat/download-started-feedback`, commit, push `origin HEAD:feat/download-started-feedback`. Write docs/orchestration/reports/download-started-feedback.md (12 lines max: changes, diff stat, tests, untested) and end your turn with it. Report tersely.
