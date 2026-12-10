# Review: history-video-details (PR #37)

Tests: 399 passed (Docker `dotnet test`), 0 failed. UI pass: PASS (1280 dark/light clean; 360 wraps/clips detail line).

- **BLOCKER** `History.razor`: Missing `@implements IDisposable` — Blazor never calls `Dispose()`, so `probeCts` is never cancelled on navigation/dispose.
- **BLOCKER** `History.razor`: `ProbeGroupsAsync` overwrites `probeCts` without cancelling/disposing the prior CTS; `ScheduleRefreshAsync` calls `Task.Delay(50)` without `ct` and `InvokeAsync(StateHasChanged)` without disposal/cancellation guard.
- **SHOULD-FIX** `MediaDetailsService.ProbeAsync`: Logs `"ffprobe timed out"` on caller cancellation (`ct`) instead of distinguishing `timeoutCts`; logs per-file warning when `ffprobe` is missing instead of once.
- **SHOULD-FIX** `MediaDetailsFormatter`: `Parse` should ignore `disposition.attached_pic` streams (embedded cover art on `.m4a`/`.mp3` breaks audio-only formatting); `Format` emits dangling ` · ` when fields are missing; `TimeSpan.FromSeconds` needs `double.IsFinite` + `>= 0` guard.
- **SHOULD-FIX** `History.razor`: `ProbeGroupsAsync` fans out all playable rows into `Task.WhenAll` at once; detail `<div>` lacks `text-truncate` (wraps 3 lines / clips token at 360px).
- **NIT** `ProcessMediaDetailsRunner`: Ignores non-zero `proc.ExitCode` and creates a redundant single-token `CreateLinkedTokenSource(ct)`.
- **NIT** `MediaDetailsTests`: No test for `CacheCap` (2000) eviction or `SemaphoreSlim(2)` concurrency cap.

Screenshots: `D:\Git\yt-dlp_web-b3a61904\docs\orchestration\reports\history-details-ui\history-1280-dark.png`, `D:\Git\yt-dlp_web-b3a61904\docs\orchestration\reports\history-details-ui\history-360-light.png`
