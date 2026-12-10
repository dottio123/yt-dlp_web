# Review 2: history-video-details (PR #37)

Tests: 403 passed (Docker `dotnet test`, 1 xUnit1031 warning at `MediaDetailsTests.cs:243`), 0 failed. UI pass: FAIL (360px `text-truncate` ellipsis + token tooltip + image token + Refresh-while-probing all OK with 0 server/page errors, but real `ffprobe` on `.mp3` with cover art still formats as `300p · MP3 · MJPEG/MP3` and only 2/5 playable rows updated after 4s on reload).

- **BLOCKER** `History.razor`: `Dispose()` does not use `Interlocked.Exchange(ref probeCts, null)`, `ProbeGroupsAsync` `finally` nulls `probeCts` without disposing `cts` (leaked CTS on normal completion), and `ScheduleRefreshAsync()` still awaits `Task.Delay(50)` without `ct` and calls `InvokeAsync(StateHasChanged)` without a disposal/cancellation guard.
- **BLOCKER** `MediaDetailsService.cs`: `-show_entries` (`format=duration:stream=codec_type,codec_name,width,height,bit_rate`) omits `stream_disposition=attached_pic`, so real `ffprobe` never emits `disposition.attached_pic` and `IsAttachedPic` never triggers on actual `.mp3`/`.m4a` cover art.
- **SHOULD-FIX** `MediaDetailsTests.cs`: `GetAsync_CacheCapEvictsOldest` only probes 3 files and asserts a cache hit — it does not test `CacheCap` (2000) eviction; `GetAsync_ConcurrencyCapped_AllComplete` triggers `xUnit1031` (`t.Result`).
- **SHOULD-FIX** `History.razor`: UI load only surfaced 2/5 probed rows within 4s (likely `ScheduleRefreshAsync` / `SemaphoreSlim(2, 2)` / `ProbeGroupsAsync` still fanning out all rows via `Task.WhenAll`).
- **NIT** `ProcessMediaDetailsRunner.cs` / `History.razor`: `RunAsync` still ignores non-zero `proc.ExitCode`; `GroupDetailsTooltip` leaves a trailing `" — "` when `group.Token` is null.

Screenshots: `D:\Git\yt-dlp_web-3fb695b4\docs\orchestration\reports\history-details-ui\history-1280-dark.png`, `D:\Git\yt-dlp_web-3fb695b4\docs\orchestration\reports\history-details-ui\history-1280-light.png`, `D:\Git\yt-dlp_web-3fb695b4\docs\orchestration\reports\history-details-ui\history-360-dark.png`
