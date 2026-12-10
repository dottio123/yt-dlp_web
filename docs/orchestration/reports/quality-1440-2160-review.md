# quality-1440-2160-review

- **BLOCKER:** None.
- **SHOULD-FIX:** None.
- **NIT:** None.
- **Code check:** `QualityFormats` adds `2160`/`1440`; Prefer MP4 uses `res,ext:mp4:m4a` only for `1440`/`2160` (1080 and below unchanged at `ext:mp4:m4a`) with `--merge-output-format mp4`; `Validate` allow-list, `Home.razor` saved-options allow-list, `PreviewQuality.IsEnabled` gating, `QualityPill`, and unit tests all verified.
- **Tests:** Docker SDK Alpine `dotnet test`: 389 passed, 0 failed, 0 skipped.
- **UI pass:** PASS — 1280 dark & 390 light clean; option order (`Best`, `2160p (4K)`, `1440p`, `1080p`, `720p`, `480p`, `Smallest file`); 240p preview (`jNQXAC9IVRw`) disables `2160`/`1440` (and 1080/720/480); summary pill shows `2160p` / `1440p`.
- **Screenshots:**
  - `D:\Git\yt-dlp_web-3da2f39a\docs\orchestration\reports\quality-ui\picker-1280-dark.png`
  - `D:\Git\yt-dlp_web-3da2f39a\docs\orchestration\reports\quality-ui\picker-390-light.png`
  - `D:\Git\yt-dlp_web-3da2f39a\docs\orchestration\reports\quality-ui\pill-1280-dark.png`
