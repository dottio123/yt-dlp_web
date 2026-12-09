DRH-219-backend — backend tasks 1–3
Task 1: Added `IsAcquired` after limiter acquisition; held-permit, waiting-cancel and unlimited cases covered.
Task 2: Added browser/tab-partitioned registry; 25/batch, 50/owner, detached snapshots, retry/cancel/clear and 24 h idle sweep.
Task 3: Added hosted scoped runner, cancellation, retries, server IP capture, periodic sweep, shutdown drain and DI registration.
Diff stat: 7 files changed, 741 insertions(+), 3 deletions(-).
Checks: task 1 filter 34 passed; task 2 filter 5 passed; task 3 filter 41 passed; full Docker fallback 337 passed.
Open issues: Home/UI queue wiring is deferred; no UI changes made.
Risks not tested: hosted runner uses a fake `IDownloadService`; live UI-to-runner and hosted real-process cancellation remain unverified.
