# Changelog

## v1.6.1 — 2026-12-23

Nightly and on-demand yt-dlp updates in the Docker image work again.

- **Updates:** yt-dlp now lives in a folder the app can write to, so updates no longer fail with a permissions error; pull the new image, no compose changes.

## v1.6.0 — 2026-12-10

Know when downloads finish, follow progress anywhere on the page, find things faster in History and Logs, and clips that end where they should.

- **Download feedback:** optional browser notifications with a "Notify me" toggle (a "started" ping, then one summary when a batch finishes or fails — click to open the result), progress in the browser tab title, a spinner-to-check mark on the Download button, and a sticky mini progress bar while the downloads list is off screen, including batch-wide progress.
- **Queue, History &amp; options:** the queue shows video titles instead of URLs, History has live search and readable placeholders, batches get a single result summary, "Download Another" takes you back to the link box at the top, file labels stay clean, deletes ask in-app first with clear feedback, selected History rows can be downloaded as one ZIP, failed downloads show the real error detail, and the pages are tidier on phones.
- **Clips:** clips no longer download the whole video; embedded subtitles are saved as a separate trimmed `.vtt` file beside the clip (clips can't embed subtitles), with a hint in the options.
- **Logs:** counts on every tab, live search, a Copy button on error rows, timestamps in your local time zone, and a note when the 200-entry cap is reached.
- **Reliability:** titles with non-English characters download correctly on Windows, fewer YouTube rate-limit (429) errors with subtitles on because translated subtitle tracks are skipped, reconnecting restores the progress bar, auto-reload keeps retrying, and queue fixes for using two tabs at once.
- **Clean-up:** an internal clean-up pass (shared ZIP handling, tidier page code, dead code removed) with no change to how the app works or looks.

## v1.5.0 — 2026-12-10

Clip a time range with SponsorBlock, batch downloads with a job list, quality up to 4K, sleep-resistant pages, and History video details.

- **Clip &amp; SponsorBlock:** clip a time range and skip or mark sponsor segments; new options panel redesign (layout C).
- **Download queue / batch:** download several URLs at once with a per-browser job list, a keep-running option, and per-tab control over HTTP.
- **Quality up to 4K:** 1440p and 2160p (4K) quality; quality choices labeled "Up to", so quality is a ceiling applied per video in a batch.
- **Sleep-resistant pages &amp; video details:** pages survive 30 minutes of sleep and auto-reload (`YtDlp__CircuitRetentionMinutes`); History rows show length, resolution, container, and codecs via ffprobe (`YtDlp__FfprobePath`).

## v1.4.1 — 2026-12-06

Security, reliability, accessibility, and deployment hardening from a full codebase review.

- **Security:** blocks private, loopback, `.internal`, and DNS-resolved private URLs by default (`YtDlp__AllowPrivateNetworkUrls`), redacts internal server paths and file listings from error responses, and rejects symlinks across download and delete paths.
- **Reliability:** hardens ZIP downloads against mid-stream aborts, cleans up failed download leftovers, bounds yt-dlp updates with timeouts and safe subscriber notifications, and verifies downloaded yt-dlp binaries with non-fatal startup fallback.
- **Accessibility &amp; UI:** migrates About and Media Player modals to native `<dialog>` (Escape key, backdrop close, focus trap and return), guards Blazor JS interop against tab disconnects, adds progressbar ARIA and unique History row IDs, filters Logs in memory, and aligns the PWA splash theme.
- **Deployment &amp; Tests:** updates `docker-compose.yml` for production GHCR image pulls with restart policy, init, and log rotation, removes dead files, and expands test coverage with Minimal API integration tests.

## v1.4.0 — 2026-12-06

Install as an App and History fixes.

- **Install as an App:** add it to your phone's home screen or install it from the browser; share a link from another app straight into the download form.
- **History:** fits laptop screens without side-scrolling; long titles and file names shorten cleanly; dates and sizes stay on one line.
- **Fixes:** the Choose File button sits flush in its box on the Cookies page, the Cookies warning card is aligned, and browsers load the newest styles right after an update.

## v1.3.0 — 2026-12-06

Quality picker and audio format; embed thumbnail/metadata/chapters/subtitles; link preview before downloading; History grouped per item with search, sort, filter, disk use, multi-select delete and zip download; optional cleanup by age or total size plus a free-disk-space guard (`YtDlp__DownloadRetentionDays`, `YtDlp__MaxDownloadsSizeGB`, `YtDlp__MinFreeDiskMB`); friendlier errors and scroll to the result; new look (icon-rail sidebar, System theme, animations, keyboard and screen-reader support).

## v1.2.1 — 2026-10-05

Security, reliability and subtitle fixes from a full code review.

### Security
- Download options are passed to yt-dlp as separate arguments and checked against allow-lists, so a crafted URL or format can no longer inject extra yt-dlp options (such as `--exec`).
- File names for download and delete are strictly resolved inside the downloads folder; path tricks like `../` are rejected.
- `config/` (Data Protection keys, logs, downloads) is no longer tracked in git. Delete `config/keys/*.xml` on existing installs to rotate the key.
- `/api/download` no longer accepts a client IP from the request body.

### Downloads
- Simultaneous downloads always get their own files (each job has a unique token in its file name).
- New **Cancel** button. Closing the browser tab cancels its download after a short grace period.
- Live streams are rejected with a clear message instead of downloading forever.
- Configurable timeout and concurrent-download limit (`DOWNLOAD_TIMEOUT_MINUTES`, `MAX_CONCURRENT_DOWNLOADS`, `DISCONNECT_GRACE_SECONDS`).
- Very long titles are shortened so downloads don't fail with "file name too long".
- yt-dlp now uses Node.js as its JavaScript runtime for YouTube, so all formats are available.

### Subtitles
- "English Only" now matches regional tracks (`en-US`, `en-GB`, `en-AU`…), not just `en`.
- The History player now shows subtitles, and both players offer every WebVTT track.
- Subtitle tracks carry their real language code instead of always `en`.

### Fixes and polish
- Progress shows the estimated total size when the exact size is unknown.
- Progress bar works in locales that use a decimal comma.
- Update errors appear in their own card instead of "Download Failed"; only one update runs at a time.
- One damaged log line no longer hides all logs; logs rotate at 5 MB.
- The yt-dlp path is configurable (`YtDlp__ExecutablePath`), and a missing binary shows a clear error.
- `TZ` setting for log timestamps and the nightly update.
- Pages call services directly instead of looping back over HTTP.

### Docs and tooling
- New `docs/docker-setup.md` with Nginx and Caddy reverse-proxy examples.
- `AGENTS.md` guide for AI coding agents.
- xUnit test project (70 tests).
- Removed unused PWA files; fixed the example Caddyfile.

## v1.2.0

Real-time progress and media preview player.
- Live progress bar with percentage, speed, ETA and size.
- Smoothed speed and ETA updates.
- In-app player on Home and in History.
- Dark and light themes with YouTube-red accents.
- Refreshed responsive layout and icons.

## v1.1.0

History and diagnostics.
- Download history with size and date sorting.
- Filterable logs for downloads, updates and errors.

## v1.0.0

Initial release.
- Containerized web interface for yt-dlp.
- Automatic daily yt-dlp updates and a manual update button.
