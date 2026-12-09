✅ **Done**

- Wrote [DRH-219-backend-review.md](D:/Git/yt-dlp_web-15006706/docs/orchestration/reports/DRH-219-backend-review.md).
- Docker fallback at `d808784` passed 337, failed 0, skipped 0.

🧪 **Untested**

- Hosted runner with a real limiter and child process. Existing process fixtures exercise `DownloadService` directly.

⚠️ **Review findings**

- BLOCKER `Services/DownloadJobRegistry.cs:102`, `Services/DownloadJobRunner.cs:106` — Bind cancellation before publishing rows. Cancel can claim a visible row before callback registration, return true, and let the job launch.
- BLOCKER `Services/DownloadJobRunner.cs:148`, `Services/DownloadJobRegistry.cs:88` — Decide cancellation and completion under the same registry lock. An accepted cancel can be missed before signaling, or a late token read can turn a timeout into Cancelled. Preserve successful results.
- BLOCKER `Services/DownloadJobRunner.cs:131`, `Services/DownloadJobRunner.cs:173` — Keep the CTS alive through in-flight manual, shutdown and disconnect signals. Worker disposal can overlap cancellation. Replace the two dictionaries and completion proxy with one tracked attempt lifecycle.
- SHOULD-FIX `Services/DownloadJobRunner.cs:85` — Gate dispatch on shutdown before draining. Closing the writer wakes the reader before the cancellation loop, so buffered jobs can start during shutdown.
- SHOULD-FIX `Services/DownloadJobRegistry.cs:134` — Preserve the server-derived `ClientIp` on retry. `NewJob` overwrites the copied value with null and download logs show `Unknown`.
- SHOULD-FIX `DownloadJobRegistryTests.cs:41` — Add gated submit/retry/clear/sweep races at the row cap and foreign-owner cancel/retry/clear plus fresh-tab isolation. Current overlap only proves callbacks release the registry lock.
- SHOULD-FIX `DownloadJobRunnerTests.cs:49` — Gate cancel before callback binding, cancel against success/timeout and CTS disposal, and shutdown with buffered jobs. Exercise real runner cancellation with a held permit, process-tree exit and partial-file cleanup, then verify permit reuse.
- SHOULD-FIX `DownloadCookieTests.cs:166` — Let an uncancelled waiter acquire after release and assert a cancelled waiter launches nothing and leaves capacity intact.
- NIT `Services/DownloadJobRegistry.cs:66` — Touch existing partitions on page open. Creating empty partitions retains every unused tab for 24 h.
- NIT `Services/DownloadJobRegistry.cs:132` — Delete `RetryClaimed`. Atomic replacement under the lock already makes the old ID single-use.
- Ghostex rejected the item update because the coordinator owns work items for this thread.
