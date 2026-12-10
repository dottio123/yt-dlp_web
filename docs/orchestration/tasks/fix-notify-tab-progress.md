# Fix round 1: notify-tab-progress (branch feat/notify-tab-progress)

Review: D:/Git/yt-dlp_web/docs/orchestration/reports/review-notify-tab-progress.md. Read it in full. Lead confirmed BLOCKER 1 (`batchJobIds` is one set across all submits).

Fix, in this order:
1. BLOCKER 2 first (structure): move the end-of-job state machine out of `Home.razor` into a pure `Services/DownloadNotificationTracker.cs` (`Observe(snapshot)` -> notifications to show + end state; owns per-submit batch membership). Move interop, toggle and `DotNetObjectReference` into a `<DownloadNotifier>` child component; Home passes the jobs. Home.razor should end up close to its size on master. Keep the existing `batchJobIds` uses that predate this branch (e.g. `DownloadFailureText.For`) working.
2. BLOCKER 1: per-submit batches (`Batch(Id, JobIds)`); each batch gets its own summary when its own jobs are terminal; count at the terminal transition so Clear mid-batch can't drop jobs; overlapping batches stay separate. xUnit tests for: two batches in sequence, two overlapping, Clear mid-batch, retry replacing a job id, single job, no duplicate notification on repeated snapshots.
3. SHOULD-FIX 3: drive the title through `<PageTitle>@DownloadTabTitle.Title(...)</PageTitle>`; delete JS `setTitle/resetTitle` and the duplicated default title strings; JS raises `OnTabActivated` on every focus/visible and .NET clears the end mark. Leaving Home must not leave a progress title.
4. SHOULD-FIX 4: Done/Failed mark only when the run ends while the tab is in the background; if it ends in the foreground, back to the normal title.
5. SHOULD-FIX 5: switch uses `@bind:get`/`@bind:set` so a dismissed or denied prompt shows the switch OFF.
6. SHOULD-FIX 6: notification text never shows the submitted URL; fall back to the URL host or a generic name.
7. The NITs in the review, where cheap.

Not in scope: webhook, server endpoints, `YtDlpArguments.cs`. No screenshots.
Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

Check: `dotnet build` 0 warnings and `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (Docker fallback in AGENTS.md); `node --check wwwroot/notify.js`.

Report: commit, push `origin HEAD:feat/notify-tab-progress`, update docs/orchestration/reports/notify-tab-progress.md (15 lines max: each review item -> fixed/how or skipped/why, diff stat, tests) and end your turn with it. Report tersely.
