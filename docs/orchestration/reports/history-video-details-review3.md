# Review 3: history-video-details (PR #37)

Tests: 403 passed, 0 failed, 0 xUnit1031 warnings (Docker `dotnet test`).
Review 2 fixes verified: CTS disposed on completion and `Dispose()` via `Interlocked.Exchange`; `ScheduleRefreshAsync` checks `_disposed`/`ct` without delay; `-show_entries format=duration:stream` + `attached_pic` skip works (`0:04 · MP3 · MP3 128 kbps`); non-zero `ExitCode` returns `null`; `GetAsync_CacheCapEvictsOldest` tests real `cacheCap: 2` eviction; `GroupDetailsTooltip` has no trailing `" — "`.

- **BLOCKER** `MediaDetailsService.cs:62-67,101-105`: `ProbeAsync` swallows `OperationCanceledException` and returns `null`, and `GetAsync` writes that `null` into `_cache`. On Blazor SSR prerender dispose (or Refresh while probing), cancelled in-flight probes permanently poison `_cache` with `null`, leaving 3/5 playable rows blank forever.

UI pass: **FAIL** (fill time: 2/5 playable rows filled in 4.8s; remaining 3/5 timed out >30s due to `_cache` `null` poisoning). Cover-art MP3 showed `0:04 · MP3 · MP3 128 kbps`. Refresh while probing: 0 page/Blazor/server errors.
Screenshots: `D:\Git\yt-dlp_web-446467b1\docs\orchestration\reports\history-details-ui\history-1280-dark.png`, `D:\Git\yt-dlp_web-446467b1\docs\orchestration\reports\history-details-ui\history-360-light.png`.
