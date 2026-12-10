# [DRH-246 review](/D:/Git/yt-dlp_web/docs/orchestration/reports/review-drh-246.md) · ux/drh-246 @ cde3ea0

✅ **Done**
- Verified that admission, pruning, and retry share the registry lock. Insufficient capacity leaves rows intact. In 200 races for the last slot, exactly one submit or retry succeeded and the queue stayed at 50.
- Docker SDK 8 build had 0 warnings. All 618 tests passed. Both review probes passed, including the reproduction below. Merge-tree and diff checks passed. Both theme variables exist, and the row actions wrap in the mobile CSS.

🧪 **Untested**
- Browser unload prompt, notification click-through, and rendered 390 px layout.

**BLOCKER**
- `DownloadNotificationTracker.cs:120` / `DownloadJobRegistry.cs:52` — If a failed job is pruned before the next refresh, the batch summary omits it and the title can show success. A two-job probe reproduced “1 finished” with one failure. Preserve pruned terminal outcomes until the tracker consumes them, and cover a completion and prune between snapshots.

**SHOULD-FIX**
- `Home.razor:573` — If the last job finishes while the JS enable call awaits its reply, the next render sees the old flag and skips disabling the listener. Serialize the interop calls and reconcile with current job state after each reply.
- `Home.razor:1046` — Clicking an already delivered notification does nothing after its job is pruned. Fall back to History for a pruned success and the Downloads list for a pruned failure.
**NIT**
- `Home.razor:72` — The HTTPS link opens the guide at the top. Append `#reverse-proxy-setup`.

⚠️ **Handoff**
- Ghostex declined the item update because the coordinator owns the work item.
