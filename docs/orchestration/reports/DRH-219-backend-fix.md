# DRH-219 backend fix

- BLOCKER 1 → Bound the attempt before row publication. A visible job can be cancelled before dispatch.
- BLOCKER 2 → Serialized cancel claims and completion. Success stays Done. The first stop cause preserves timeout diagnostics.
- BLOCKER 3 → Tracked one attempt and its worker task. CTS disposal waits for manual, shutdown, and disconnect signaling.
- SHOULD-FIX shutdown → Closed dispatch before draining. Buffered jobs settle without creating worker scopes.
- SHOULD-FIX retry IP → Preserved server-derived `ClientIp` across retry.
- SHOULD-FIX registry tests → Gated submit/retry/clear/sweep at the 50-row cap. Covered foreign-owner actions and fresh-tab isolation.
- SHOULD-FIX runner tests → Gated pre-dispatch cancellation, completion, CTS disposal, and buffered shutdown. Real limiter and child processes verified tree exit, partial cleanup, and permit reuse.
- SHOULD-FIX limiter test → Cancelled waiter launched nothing. Remaining waiter acquired after release and returned capacity.
- NITs → Page open touches existing partitions only. Removed `RetryClaimed`.
- Code and tests → 6 files changed, 524 insertions(+), 173 deletions(-).
- Docker fallback → 346 passed, 0 failed, 0 skipped.
