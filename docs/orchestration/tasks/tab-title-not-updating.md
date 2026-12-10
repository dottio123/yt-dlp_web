# Task tab-title-not-updating: browser tab title doesn't show download progress

Bug (user, 2026-12-10, on the test server at current master): during a download the browser tab title never changes to `42% · YT-DLP Web`. Design: D:/Git/yt-dlp_web/docs/orchestration/designs/notify-tab-progress.md (Q5-Q7). Built in PR #40; later PRs (#45-#53, especially #51/#53 touching layout and #52 Home queue) may have broken it.

## Do
- Find the real cause before fixing: `Components/Pages/Home.razor` `<PageTitle>@DownloadTabTitle.Title(...)`, `Services/DownloadTabTitle.cs`, `Components/Home/DownloadNotifier.razor`, `Components/App.razor` HeadOutlet / render mode, `Components/Layout/*`. Common suspects: HeadOutlet not interactive so PageTitle in an InteractiveServer page doesn't update; another page/layout PageTitle overriding; jobs snapshot not passed; JS still writing document.title.
- Prove it in a real browser run if you can (Playwright or a headless browser against the app running locally on a short non-YouTube file, e.g. https://samplelib.com/mp4/sample-5s.mp4, YouTube rate-limits this machine): document.title shows `NN% · YT-DLP Web` while downloading and `✓ Done` / normal after, per the design.
- Fix it and add a test for the logic you change (title text logic is already tested; add a bUnit-free C# test where possible, or describe the browser check).

## Constraints
- Don't change the theme control (another thread) or queue behaviour.
- Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail). No screenshots. Do not publish Live pages or run ghostex show.
- Check: `dotnet build` 0 warnings, `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (Docker fallback in AGENTS.md).

## Report
Branch `fix/tab-title-progress`, commit, push `origin HEAD:fix/tab-title-progress`. Write docs/orchestration/reports/tab-title-not-updating.md (10 lines max: root cause, fix, browser proof, tests) and end your turn with it. Report tersely.
