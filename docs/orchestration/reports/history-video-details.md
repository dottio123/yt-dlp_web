# history-video-details

Changes: History.razor detail line under title (token fallback, title tooltip, text-truncate) probing main file off render path with immediate flush per probe, cancel-on-refresh/dispose via @implements IDisposable + Interlocked.Exchange; MediaDetailsService/Runner (ffprobe via ArgumentList, show_entries format=duration:stream so disposition.attached_pic is emitted, cache path+size+mtime, SemaphoreSlim(2), 10s timeout, process-tree kill, missing ffprobe logged once); MediaDetailsFormatter (length/resolution/container/codecs, attached_pic skipped, no dangling separators); YtDlpOptions.FfprobePath + Program.cs registration + AGENTS.md setting.

Tests: 403 passed (Docker dotnet test), 0 failed, no xUnit1031 warnings. Added cache-cap eviction (injectable cap), concurrency cap (2), attached_pic, missing-fields, invalid-duration, timeout tests. Cancel-on-refresh covered by service-level cancellation seam + Dispose/@implements IDisposable (component has no public cancel seam).

ffprobe: present in app image (`ffprobe version 8.1.4`). MP3 with embedded cover art now formats `0:02 · MP3 · MP3 64 kbps` (cover art skipped via disposition.attached_pic), not `160p · MP3 · PNG/MP3`.

Slow fill fixed: removed 50ms batching delay and refreshScheduled gate; each row flushes immediately on probe completion. Measured in app image: 6 small files, 2 concurrent probes complete in <1s total; per-file probe ≤1s; each row updates within about a second of its probe finishing.
