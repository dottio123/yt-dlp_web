# DRH-222 Review: Clip Range & SponsorBlock

## Code Review
- BLOCKER: None.
- SHOULD-FIX: `yt-dlp_web/yt-dlp_web/Components/Home/DownloadOptionsPanel.razor:98,103` — `inputmode="numeric"` on `#clipStart`/`#clipEnd` opens a digits-only mobile keypad without `:`, blocking `m:ss`/`h:mm:ss` entry on phones; remove `inputmode` or use `text`.
- NIT: `yt-dlp_web/yt-dlp_web/Components/Pages/Home.razor:455` — `FormatClock` uses `TimeSpan.ToString(@"h\:mm\:ss")`, which drops days if `duration >= 24h`.
- NIT: `tests/yt-dlp_web.Tests/ApiEndpointsTests.cs:142-152` — covers 400 for bad clip/unknown category, but omits 400 for active `sponsorBlockMode` with empty `sponsorBlockCategories` (covered at unit level in `ClipAndSponsorTests.cs:201-208`).
- Verified: `ArgumentList` only, `--` before URL, allow-list validation on `SponsorBlockMode`/8 categories, `/api/download` 400 on bad input, `ClipRange.TryParseTime` overflow/negative/60+ field/decimal/whitespace/`start>=end` checks, `0s`/`end` blank-bound suffixes read cleanly, `options.js` persists mode/categories (not clip times), Q4 preview-length check works, tests have real assertions.

## UI Pass (1280 & 390, Dark & Light)
- Alignment & overflow: `Clip` and `SponsorBlock` align with existing sections (`left: 317.5px` @1280, `54.5px` @390); zero horizontal overflow (`scrollWidth === innerWidth`).
- Labels, contrast, focus: All labels/helpers/checkboxes legible in dark & light; `#clipStart` focus ring `2px solid rgb(255, 59, 92)` clear in both themes.
- Error & disabled states: `2:00`/`1:00` shows `Clip end must be after clip start.` (`role="alert"`) and disables Download; `remove` with 0 categories shows `Select at least one sponsor category.` and disables Download.
- UI NIT: `DownloadOptionsPanel.razor:117,125` — `col-md-5`/`col-md-7` wraps last 2 category checkboxes onto row 2; `col-md-4`/`col-md-8` would balance better.
- Screenshots:
  - `D:\Git\yt-dlp_web-8003e065\docs\orchestration\reports\DRH-222-ui\1280-dark.png`
  - `D:\Git\yt-dlp_web-8003e065\docs\orchestration\reports\DRH-222-ui\1280-light.png`
  - `D:\Git\yt-dlp_web-8003e065\docs\orchestration\reports\DRH-222-ui\390-dark.png`
  - `D:\Git\yt-dlp_web-8003e065\docs\orchestration\reports\DRH-222-ui\390-light.png`
