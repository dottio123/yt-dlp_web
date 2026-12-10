# Review: notify-tab-progress (1fe72ed), Opus 5.5, read-only, thermo-nuclear
Verdict: 2 BLOCKERS. Q1-Q3, Q5, Q6, Q8 OK; Q4 batch counts and Q7 foreground case wrong.

BLOCKER
1. `Home.razor:630` + `:1265-1266`: `batchJobIds` is one set for all batches, never reset per submit. Batch A (3) ends -> summary; batch B (2) submitted without Clear -> B's summary counts A+B (`5 finished`). A and B overlapping -> one merged summary, A's held until B ends. Breaks Q4. Fix: per-submit `Batch(Id, JobIds)`, summarize each when its own jobs are terminal; count at the terminal transition so a mid-batch Clear can't drop jobs.
2. `Home.razor:350-363,599-657,1000-1106`: +250 lines into a 1142-line page (-> 1392), 9 new fields, the end-of-job state machine sits untested inside `ApplySnapshot`; blocker 1 lives there and no test can reach it. 669 lines not justified. Fix: pure `DownloadNotificationTracker` (`Observe(snapshot)` -> notifications + end state, owns local/batch membership) with xUnit tests + `<DownloadNotifier>` child component owning interop, toggle, `DotNetObjectReference`; Home passes `jobs`.

SHOULD-FIX
3. `Home.razor:17` vs `notify.js:8,47,122`: JS overwrites the Blazor-owned `<title>`; `YT-DLP Web | Download` in 3 places (`PageTitle`, `DownloadTabTitle.DefaultTitle`, `notify.js:8`); activation sniffs `✓`/`✕` prefix; `DisposeAsync` never resets the title, so leaving Home mid-download can keep `42% · YT-DLP Web` (`document.title=` replaces HeadOutlet's text node; unverified in browser). Code-judo fix: `<PageTitle>@DownloadTabTitle.Title(jobs, lastRunFailed)</PageTitle>`, delete `setTitle/resetTitle/sentTabTitle/defaultTitle/DefaultTitle`; JS raises `OnTabActivated` on every focus/visible, .NET clears `lastRunFailed` if set.
4. Q7 foreground: run ends while the tab is focused -> `✓ Done` sticks until blur + refocus (no event fires). Fix: freeze `lastRunFailed` only when background (`ytNotify.isBackground`, `notify.js:111`, currently unused), else default title.
5. `DownloadJobList.razor:28`: `checked="@NotifyEnabled"` + `@onchange`; dismissing the prompt keeps `notifyEnabled` false->false, no diff, switch stays visually ON while off (denied: ON + disabled). Fix: `@bind:get="NotifyEnabled" @bind:set="..."`.
6. `Home.razor:624` -> `DownloadJobDisplay.cs:23`: a job failing before its title is known (sign-in errors) notifies with the full submitted URL (query tokens; OS notification centre / lock screen). Lead decision: title or file name only. Fix: fall back to URL host or `DownloadJobDisplay.Fallback`.

NIT
7. `Home.razor:622`: `singleNotified` dead; only reached after `terminalSeen.Add` (`:613`) succeeded, pruned identically. Delete.
8. `Home.razor:626,641`: enqueues while `!notifyEnabled`/`!notifyReady`; queue never drains if init failed (`:1002`). Enqueue only when enabled; `show` re-checks anyway.
9. `Home.razor:464-467`: 3 round trips; `init` already returns availability (ignored). Return `{permission, enabled}` from `init`.
10. `DownloadTabTitle.cs:63,74`: `No downloads finished` and `Cancelled`/default branches unreachable from callers; class also owns notification copy. Trim; rename `DownloadTabText` or split.
11. All-cancelled batch still notifies `3 cancelled` (user did it). Skip when finished + failed == 0.

OK: no interop in prerender; JS calls guarded (`JSException`/`JSDisconnectedException`); `DotNetObjectReference` disposed `:1177`; listeners removed in `dispose`, idempotent across reconnect; localStorage try/catch; Notification text is plain text, no cookies/browser IDs/paths (file name on Done); Q5-Q7 strings match. Tests not re-run (read-only).
