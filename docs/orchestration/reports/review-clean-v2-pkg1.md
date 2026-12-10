# FIX FIRST — Package 1 review

Reviewed `a93c097` against `master` (`13ee320`). Paths under `Services/` are relative to `yt-dlp_web/yt-dlp_web/`.

- **BLOCKER** — `Services/DownloadService.cs:280`: If synchronous cookie check-in throws, the shared `finally` skips token unregistration and permit release. Master’s nested cleanup still released the permit in this case. Put permit cleanup in an outer `finally` and cover a throwing check-in.
- **SHOULD** — `Services/DownloadService.cs:210`, `Services/MediaPreviewService.cs:105`: While unrelated jobs occupy all permits, a queued download now holds the browser’s jar. A same-browser preview can hit its 100 ms checkout deadline and run without cookies even though no download is using that jar yet. Cover this saturated case and preserve authenticated preview behavior.
- **SHOULD** — `Services/CookieStore.cs:298`: Jar handoff wakes every waiter and lets newcomers race them. Moving the wait ahead of the limiter puts the whole same-browser backlog into that race. There is no lock cycle, but older jobs can repeatedly lose until timeout under sustained arrivals. Verify bounded progress or use ordered handoff.

Caller cancellation, timeout, disconnect-grace cancellation and deletion during permit wait reach checkout disposal. Permit ownership starts after a successful wait. Browser isolation, cancellation attribution and failed-kill quarantine retain their existing paths.
The locator preserves token matching, partial exclusions, newest media/thumbnail, first-enumerated ties and ordinal subtitle order. Preview rechecks preserve key and TTL and unwind the slot and checkout on cache hits.
Pinned-branch Docker run passed all 722 tests. No live browser disconnect or sustained-arrival stress test was run.
