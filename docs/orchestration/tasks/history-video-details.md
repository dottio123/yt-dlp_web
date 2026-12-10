# Task history-video-details: show length, resolution, container, codecs in History

Design (read it, it is the spec): docs/orchestration/designs/history-video-details.md.

## Scope
- `Services/MediaDetailsService.cs` (+ interface, register singleton in Program.cs): `GetAsync(fullPath, ct)` returns details or null. Runs ffprobe via `ProcessStartInfo.ArgumentList` only: `-v error -print_format json -show_entries format=duration:stream=codec_type,codec_name,width,height,bit_rate -i <path>`. Paths only from `IDownloadStore`. Put the process call behind a small runner interface so tests can fake it.
- Cache: `ConcurrentDictionary` keyed by full path + size + last-write UTC; cap ~2000 entries (drop oldest or clear). `SemaphoreSlim(2)` for concurrency; 10 s timeout, kill process tree on timeout/cancel. Failures return null; log once (warning) via ILogger, not ILoggingService.
- ffprobe path: new `YtDlpOptions.FfprobePath` (`YtDlp__FfprobePath`); default `ffprobe` (container has it via the ffmpeg package); on Windows use `tools/ffprobe.exe` when it exists, else `ffprobe`. Add one line to AGENTS.md Settings.
- Pure static parser + formatter (testable): rules for length, resolution, container, codec names and the audio-only line are in the design's Defaults section. Use `MediaFileTypes` to skip images/subtitles.
- `Components/Pages/History.razor`: the muted line under the title (currently `@group.Token`) shows the details when known, else the token; the line gets `title="@group.Token"`. Probe each group's main file after the list loads, off the render path; update rows as results arrive (`InvokeAsync(StateHasChanged)`, batched); cancel on refresh and on dispose. Keep the tabular/monospace look only for the token fallback; details use the normal small muted font.
- Tests in tests/yt-dlp_web.Tests: parser/formatter (video, audio-only, portrait, >1 h, missing fields, unknown codec, bad JSON); service cache hit (runner called once), different size/mtime re-probes, timeout returns null.

## Do not touch
Download flow, auth/cookies code, config/, .env/key files, CI workflows, version/changelog.

## Check (must pass)
Docker test fallback in AGENTS.md. Also in the Docker SDK image confirm `ffprobe` exists in the app image: `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-hvd .` then `docker run --rm --entrypoint ffprobe ytdlp-hvd -version | head -1`. Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Work in a worktree branch `feat/history-video-details` (never on master). Commit, push `origin HEAD:feat/history-video-details`, write docs/orchestration/reports/history-video-details.md (8 lines max: changes, test count, ffprobe check) and end your turn with it. Do not publish pages. Report tersely: fragments, no filler; keep code, paths, commands, errors and numbers verbatim.
