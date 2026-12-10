# Task clip-range-full-download: clip downloads the rest of the video

Bug (user, 2026-12-10): 11-minute YouTube video, clip 1:19-4:00. The file starts at 1:19 but runs to the end of the video instead of stopping at 4:00. Output name had "(clip 1m19s-4m00s)", format mkv.

## Scope
- Find why the end of the range is lost and fix it. Look at `Services/YtDlpArguments.cs` (`--download-sections`, `--force-keyframes-at-cuts`), `Services/DownloadService.cs`, `Components/Home/DownloadOptionsState.cs`, `DownloadOptionsPanel.razor` (parsing of "4:00" style input).
- Prove the cause with a real run before fixing: run the app's yt-dlp args against a short public video with a mid-range clip and check duration with ffprobe (`ffprobe -v error -show_entries format=duration -of csv=p=0 <file>`). Also check the separate video+audio merge path (bestvideo+bestaudio) and mkv/mp4 outputs, plus SponsorBlock on/off.
- Add or update unit tests in `tests/yt-dlp_web.Tests` that pin the fixed argument/parse behaviour.

## Not in scope
- UI layout, queue titles, result card (another thread). No changes to auth, cookies, config/.

## Constraints
- AGENTS.md rules: ArgumentList only, `--` before URL, allow-list validation.
- Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'` (plain `bash` starts WSL).
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Check
`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (if Windows App Control blocks the test host, use the Docker fallback in AGENTS.md), plus the ffprobe duration from the real run equals the clip length (±2 s).

## Report
Work on branch `fix/clip-range-end`, commit, push `origin HEAD:fix/clip-range-end`. Write docs/orchestration/reports/clip-range-full-download.md (15 lines max: root cause, changes, diff stat, test summary, ffprobe before/after, open issues) and end your turn with that same report. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
