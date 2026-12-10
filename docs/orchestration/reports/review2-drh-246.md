# DRH-246 review 2 · ux/drh-246 @ 9d1c26c (fix round only, master merge ae676a9 ignored)

No blockers. The round-1 single-tab blocker is fixed: Home acknowledges a finished row only after the notifier has counted it, the ack and pruning share the registry lock, and retried rows start unacknowledged. Docker SDK 8: 647/647 branch tests pass. Two probe tests I added in a scratch copy failed on purpose to show the cases below. Merge-tree against origin/master a288b6e: clean.

Can the queue get stuck on "Queue is full"? No. The 1 s refresh re-renders Home, and every render acknowledges every finished row. Only Home submits (`/api/download` does not use the job registry), so a full queue clears on the next render after the page opens or reconnects. That covers a tab closed with Keep downloading on, reconnects, and several tabs. The remaining effects are short-lived (see the NIT below).

**SHOULD-FIX**
- `Home.razor:600` / `DownloadJobRegistry.cs:176`: The ack applies to every tab in a browser, but each tab has its own tracker. Tab A's ack lets tab A's submit prune tab B's finished batch before tab B's tracker sees it. A probe (2-job batch in tab B with 1 success and 1 failure, then tab A acks and submits 2 rows at the 50-row cap) gave tab B 0 notifications and no failure mark in the title. The window is one refresh (≤1 s), but it has no limit while tab B's circuit is disconnected or frozen, because Blazor stops rendering after 10 batches the client has not acknowledged. Fix: keep a short-lived, bounded record (id, outcome) of pruned finished rows in each partition, and have the tracker count a pending id found there as finished.

**NIT**
- `DownloadJobRegistry.cs:53`: While finished rows are not yet acknowledged, a submit gets "Cancel a queued or running download", even when nothing is queued or running. Probe: 50 unacknowledged finished rows were rejected with that text. This happens on a click before the first post-load render is acknowledged, or within about 1 s of a job finishing. Fix: return "Finished downloads are still updating; try again" when only unacknowledged rows block, or remove the gate with the fix above.
- `Home.razor:1121`: Clicking the notification for a pruned failure scrolls to a list that no longer shows the failure. A live Cancelled row does nothing on click, but a pruned one scrolls. Fix: store the final snapshot in `terminalOutcomes` and call `ShowFailure`.

Verified with no findings: the leave-warning sync runs one JS call at a time, re-checks after each reply, and hands teardown on dispose to the call in flight. The pruned-success click opens History. The HTTPS link anchor `#reverse-proxy-setup` matches `docs/docker-setup.md:78`.

🧪 Untested: The browser leave prompt, notification clicks, and a real two-tab session were not run.
