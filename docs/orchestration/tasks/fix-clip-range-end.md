# Fix round 1: clip-range-end (branch fix/clip-range-end)

Review: D:/Git/yt-dlp_web/docs/orchestration/reports/review-clip-range-end.md (no blockers). Read it in full.

1. First merge `origin/master` into the branch (merge-tree says clean; PR #39 added the title progress template).
2. SHOULD-FIX 1: pass `--no-embed-chapters` for every clip (SponsorBlock mark + clip must not stretch the file). Test it, and re-run the real ffprobe check for clip + SponsorBlock mark (metadata off): duration = clip length ±2 s.
3. SHOULD-FIX 2: subtitle clipping can never fail a finished download: catch `Exception` per `ClipFile` call and log a warning via the logger (`relatedType` "Download"). Test with an absurd cue time.
4. SHOULD-FIX 3: shift (or strip) inline `<hh:mm:ss.mmm>` word timestamps inside cue text so they sit within the shifted cue. Test.
5. NITs: tab after end time; ms rounding derived from total ms; keep UTF-8 BOM if present; call `ClipFile` only for `.vtt`/`.srt` and log a skip for others; log when `ClipFile` returns false; one-line UI hint near the clip fields that clipped downloads save subtitles as separate files (`Components/Home/DownloadOptionsPanel.razor`, existing CSS variables).

Not in scope: `en.*` subtitle language list, notifications code. No screenshots.
Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

Check: `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes on the merged tree (Docker fallback in AGENTS.md) + the ffprobe check in 2.

Report: commit, push `origin HEAD:fix/clip-range-end`, update docs/orchestration/reports/clip-range-full-download.md (15 lines max: each review item -> fixed/how or skipped/why, tests, ffprobe) and end your turn with it. Report tersely.
