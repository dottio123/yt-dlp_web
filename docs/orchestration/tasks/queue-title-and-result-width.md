# Task queue-title-and-result-width: two Home page UI fixes

## 1. Show the video title in the Downloads list
While a job is queued/downloading, the Downloads card row shows the raw URL (e.g. `https://www.youtube.com/watch?v=...&pp=...`). Show the video title instead once it is known (yt-dlp reports it early; the link preview already fetches titles, see `DownloadJobRegistry.cs`, `DownloadService.cs`, `ProgressParser.cs`). Keep the URL as fallback until the title arrives, and as a `title` tooltip. Long titles ellipsize on one line as finished rows already do. Files: `Components/Home/DownloadJobList.razor`, `DownloadProgressCard.razor`, the job model in `Services/`.

## 2. Result player too wide and off-centre
After a download, "Show result" opens the Download Complete card (`Components/Home/DownloadResultCard.razor`) with the video player. On the first result in a session the card is wider than the cards above it and shifted right; a second download in the same session renders at the right width, but switching back to the first still shows it too wide. Find the cause (likely a long unbroken file name/title, video intrinsic width, or a min-width/flex child) and fix it so the card always matches the width and left/right edges of the other Home cards at 1280 px and 390 px, both themes. Long titles must wrap or ellipsize, never widen the card.

## Not in scope
- Clip/`--download-sections` logic (another thread works on `YtDlpArguments.cs`: don't touch it). No auth, cookies, config/.

## Constraints
- AGENTS.md conventions: CSS variables in `wwwroot/app.css`, keep dark and light themes working.
- Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'` (plain `bash` starts WSL).
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Check
`dotnet build yt-dlp_web.slnx` and `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` pass (Docker fallback in AGENTS.md if Windows App Control blocks the test host). Add a unit test for the title-vs-URL display choice if it lives in C#.

## Report
Work on branch `fix/queue-title-result-width`, commit, push `origin HEAD:fix/queue-title-result-width`. Write docs/orchestration/reports/queue-title-and-result-width.md (15 lines max: cause of the width bug, changes, diff stat, test summary, open issues) and end your turn with that same report. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
