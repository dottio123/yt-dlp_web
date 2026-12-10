# Queue title + result card width (fix round 1)

- **Cause (width):** `.arrive-reveal` was a grid with no column template, so its implicit `auto` column sized to the min-content of the nowrap `.text-truncate` file name; a long/unbroken name made that track (and the card) wider than `.content-container`. Shorter results looked fine; switching back showed the wide one.
- **Fix (width):** `.arrive-reveal { grid-template-columns: 100%; }` and `.arrive-reveal-inner { min-width: 0; max-width: 100%; }` in `wwwroot/app.css`; the h5 keeps ellipsizing via its existing `text-truncate`.
- **Fix (title):** the title is the LAST field of the one `ProgressParser.Template` (`...|%(info.title)s`) and `YtDlpArguments.Build` passes a single `--progress-template`, so percent/speed/ETA keep flowing (the second template in round 0 made yt-dlp overwrite the download template). `ProgressParser` splits the record with `Split('|', 6)` so a title containing `|` or `:` stays whole, strips ANSI (line-level) and control chars, bounds it at 300, treats empty/`NA` as none, and attaches it to every later stage update. `DownloadProgressUpdate.Title` -> `DownloadJobSnapshot.Title` (registry `TitleOnly` path still preserves progress and state, title carried across retries). `DownloadJobDisplay` = file name -> title -> URL, URL tooltip; rendered by `DownloadJobList` and `DownloadProgressCard`.
- **Real yt-dlp check** (container yt-dlp 2026.12.06, the exact `YtDlpArguments.Build` flags for a default request, generic extractor on `https://samplelib.com/mp4/sample-5s.mp4`): `download-progress:` percent lines appear and carry the title:
  `download-progress:  0.0%|   2.72MiB|       N/A| 478.53KiB/s|00:05|sample-5s`
  `download-progress: 36.8%|   2.72MiB|       N/A|   2.19MiB/s|00:00|sample-5s`
- **Width check** (Playwright, `app.css` + real card DOM): result card 972 px at 1280 px and 360 px at 390 px, equal to the other cards, dark + light, with a 150-char unbroken name; `document.scrollWidth` equals the viewport; h5 reports `text-overflow: ellipsis`.
- **Tests:** `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` in `mcr.microsoft.com/dotnet/sdk:8.0-alpine` -> 428 passed, 0 failed.
- **Build:** `dotnet build yt-dlp_web.slnx` in `mcr.microsoft.com/dotnet/sdk:10.0-alpine` -> succeeded, 0 warnings, 0 errors (SDK 8 cannot read `.slnx`).
- **Diff stat (fix round 1):** 6 files changed, 74 insertions(+), 71 deletions(-).
- **Open:** queued rows show the URL until that job's first progress line arrives; `DownloadProgressCard` is still unused by `Home.razor`; no full in-app download was exercised (parser/args units plus the raw yt-dlp run above).
- Not touched: clip/`--download-sections`, cookies, config, auth.
