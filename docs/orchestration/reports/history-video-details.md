# history-video-details

Changes: MediaDetailsService/IMediaDetailsRunner/ProcessMediaDetailsRunner (ffprobe via ArgumentList, cache keyed by path+size+mtime, SemaphoreSlim(2), 10s timeout, process-tree kill), MediaDetailsFormatter (parser + formatter), YtDlpOptions.FfprobePath + Program.cs registration + AGENTS.md setting; History.razor details line under title (token fallback, title tooltip), probing main file off render path with batched StateHasChanged and cancel on refresh/dispose.

Tests: 399 passed (389 existing + 10 new parser/formatter/service tests).

ffprobe: present in app image (`ffprobe version 8.1.4`).
