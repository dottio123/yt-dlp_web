# Review round 2: notify-tab-progress (f6b929c), Opus 5.5, read-only
Verdict: No blockers. No SHOULD-FIX. Round 1's 2 BLOCKERS + 4 SHOULD-FIX + NITs 7-11 really fixed. Q1-Q8 hold. 3 NITs.

Round-1 items verified in code:
- B1: `DownloadNotificationTracker.cs:48-66` gives each submit its own `Batch`; outcomes counted at the terminal transition (`:153-169`); Clear keeps them in `Counted`; `ReplaceJob` (`:72-108`) un-counts the old outcome, and a batch that is already summarized falls back to a single. Tests: sequence, overlap, Clear mid-batch, retry in batch and single, dedupe (`DownloadNotificationTrackerTests.cs:64-186`).
- B2: tracker is pure (no JS, no DI); `DownloadNotifier.razor` owns interop, the toggle and init/dispose, and disposes the `DotNetObjectReference` (`:204`). Home is +38 lines vs master (1180).
- S3: `Home.razor:17` `<PageTitle>@DownloadTabTitle.Title(jobs, tabEndFailed)</PageTitle>`; JS title code deleted. S4: `Tracker.cs:193` freezes the mark only when `isBackground`. S5: `@bind:get/@bind:set` (`Notifier:9`). S6: `NotificationName` uses the title, then the file name, then the host, then `Download` (`Tracker:212-224`); never the URL or query.
- Threading: `Observe` runs in `OnParametersSetAsync` (renderer context); JS callbacks are wrapped in `InvokeAsync`; `Register`/`ReplaceJob` run from UI handlers. All of it is single-threaded on the circuit. Prerender: no interop, and the `null` end-state callback is harmless.
- Home queue paths unchanged: submit (`:1057`), both retry paths (`:937`, `:1128`), Clear, result open. Click (Q8) goes through `NotificationJobClicked` (`Home.razor:887`) or `ytScroll.to("download-jobs")`.
- Merge: `git merge-tree origin/master origin/feat/notify-tab-progress` gives a clean tree identical to the branch (`7aea6d4`). Merge base = master tip `c5d27de` (PR #39 already included), so it fast-forwards with 0 conflicts.
- Tests (Docker `sdk:8.0-alpine`, branch archive): Passed 449, Failed 0.

NIT
1. `notify.js:126`: every batch summary shares `tag: 'yt-dlp-batch'`. When 2 overlapping batches end in the same 1 s refresh, the second notification replaces the first, so one Q4 summary is lost. Fix: carry a batch id on `DownloadNotification` and tag `yt-dlp-batch-<id>`.
2. `DownloadNotifier.razor:76-88`: if the page is disposed while `ytNotify.init` is still pending, `notifyReady` is set afterwards and `ytNotify.dispose` is never called. JS listeners stay bound to a disposed ref; calls fail silently until the next init. Fix: `if (disposed) { try { await JS.InvokeVoidAsync("ytNotify.dispose"); } catch {} return; }` right after init.
3. `DownloadNotificationTracker.cs:115-117`: a job that ends and is cleared, possibly from another tab with the same owner, inside one 1 s refresh window leaves `Pending` without being counted. The summary under-counts and a single gets no notification. The window is small; accept it, or note it in the doc comment. Also dead exports at `notify.js:104-106,115-117` (`isEnabled`, `isBackground` are not called since `init` returns both): delete them.

Untested: real browser (permission prompt, switch OFF after dismiss/deny, focus/blur callbacks over SignalR, live title, click focus). Same gap as the implementer report.
