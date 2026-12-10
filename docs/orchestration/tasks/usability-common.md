# Usability pass: shared rules for every DRH-243 sub-task

- Source audit (read only the section for your issue): D:/Git/yt-dlp_web/docs/orchestration/reports/usability-pass.html. Parent: https://linear.app/dontrehudson/issue/DRH-243
- Touch only the files your task names (plus `wwwroot/app.css` in the section for your component). Other threads change other pages in parallel.
- AGENTS.md conventions: CSS variables in `wwwroot/app.css`, Bootstrap utilities, inline SVG icons, dark and light themes, 1280 px and 390 px layouts. Server changes follow AGENTS.md rules (ArgumentList, `IDownloadStore.TryResolve`, `ILoggingService`).
- Put logic that can be unit-tested in C# classes, and add xUnit tests for it in `tests/yt-dlp_web.Tests`.
- Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'` (plain `bash` starts WSL).
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
- No screenshots. Do not publish Live pages or run `ghostex show`; the report text is enough.
- Check: `dotnet build` 0 warnings, `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes, 0 failed (if Windows App Control blocks the test host, use the Docker fallback in AGENTS.md; build the csproj directly on the SDK 8 image).
- Report: work on branch `ux/<issue id lowercase>` (e.g. `ux/drh-244`), commit with the issue id in the message, push `origin HEAD:ux/<issue id lowercase>`. Write docs/orchestration/reports/<issue id lowercase>.md (12 lines max: each bullet of the issue -> done/how or skipped/why, diff stat, test summary, untested) and end your turn with that same report. Report tersely: fragments, no filler; keep code, paths, commands and numbers verbatim.
