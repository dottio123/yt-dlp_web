# history-video-details

Changes: History.razor detail line under title (token fallback, title tooltip, text-truncate) probing main file off render path with cancel-on-refresh/dispose; MediaDetailsService/Runner (ffprobe via ArgumentList, cache path+size+mtime, SemaphoreSlim(2), 10s timeout, process-tree kill, missing-ffprobe logged once); MediaDetailsFormatter (length/resolution/container/codecs, attached_pic ignored, no dangling separators); YtDlpOptions.FfprobePath + Program.cs registration + AGENTS.md setting.

Tests: 403 passed (Docker dotnet test), 0 failed. Cancel-on-refresh tested via MediaDetailsService timeout seam; component-level cancel-on-refresh has no public seam (covered by Dispose/@implements IDisposable).

ffprobe: present in app image (`ffprobe version 8.1.4`).
