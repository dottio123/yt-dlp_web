# Review 4: history-video-details (PR #37)

Tests: 405 passed, 0 failed, 0 skipped (Docker `dotnet test`).
Review 3 BLOCKER fixed: `MediaDetailsService.cs:85-100,137-141` never caches cancelled probes, caches successes, and caches failures only for the 5-min TTL (`_failureTtl`); semaphore (`WaitAsync(ct)` before `try/finally Release`) and CTS lifetimes (`using var` + `Interlocked.Exchange`) are sound; `History.razor:381-390,546-554` probes only in `OnAfterRenderAsync(firstRender)` and on Refresh; tests in `MediaDetailsTests.cs` (`GetAsync_CancelledProbeThenRetry_ReProbesAndReturnsDetails`, `GetAsync_FailureRetriedAfterShortTtl`) are meaningful.

- **BLOCKER**: None.
- **SHOULD-FIX**: None.
- **NIT** `History.razor:689-699`: `ProbeGroupsAsync` could return early if `_disposed` before allocating a new `CancellationTokenSource` (harmless as `ProbeGroupAsync` checks `_disposed` and `finally` disposes `cts`).

UI pass: **PASS** (fresh container `:7031`, 6 playable files incl. cover-art MP3 `0:04 · MP3 · MP3 128 kbps`, 0 console/page/server errors). Timings (nav/refresh to 6/6 playable rows detailed): a) first load `807.5 ms`, b) Refresh while probing `197.7 ms` (from 2/6), c) second tab mid-probe Tab 1 `758.1 ms` / Tab 2 `319.8 ms` (6/6 both).
Screenshots: `D:\Git\yt-dlp_web-7edd30a1\docs\orchestration\reports\history-details-ui\history-1280-dark.png`, `D:\Git\yt-dlp_web-7edd30a1\docs\orchestration\reports\history-details-ui\history-360-light.png`.
