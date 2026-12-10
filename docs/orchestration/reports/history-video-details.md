# history-video-details

Changes: History.razor detail line under title (token fallback, title tooltip, text-truncate) probing main file off render path with immediate flush per probe, cancel-on-refresh/dispose via @implements IDisposable + Interlocked.Exchange; probing starts only in OnAfterRenderAsync(firstRender) (never during SSR prerender); MediaDetailsService/Runner (ffprobe via ArgumentList, show_entries format=duration:stream so disposition.attached_pic is emitted, cache path+size+mtime, SemaphoreSlim(2), 10s timeout, process-tree kill, missing ffprobe logged once, cancelled probes never cached, failures cached with short 5-min TTL for retry); MediaDetailsFormatter (length/resolution/container/codecs, attached_pic skipped, no dangling separators); YtDlpOptions.FfprobePath + Program.cs registration + AGENTS.md setting.

Tests: 405 passed (Docker dotnet test), 0 failed, 0 warnings. Added cancelled-probe-then-retry, failure-retried-after-short-TTL, cache-cap eviction (injectable cap), concurrency cap (2), attached_pic, missing-fields, invalid-duration, timeout tests.

ffprobe: present in app image (`ffprobe version 8.1.4`). MP3 with embedded cover art formats `0:04 · MP3 · MP3 128 kbps` (cover art skipped via disposition.attached_pic), not `160p · MP3 · PNG/MP3`.

Slow fill fixed: removed batching delay; each row flushes immediately on probe completion. Playwright E2E in app image, 6 test files: initial load all 6 rows detailed in 24ms total (3-6ms/row); Refresh during probing all 6 rows detailed in 25ms total (3-9ms/row). No null cache poisoning; every playable row shows details within a few seconds both times.
