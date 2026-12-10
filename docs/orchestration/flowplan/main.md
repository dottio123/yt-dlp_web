# YT-DLP Web

YT-DLP Web is a self-hosted web interface for [yt-dlp](https://github.com/yt-dlp/yt-dlp). Paste one or more media links, pick your quality or format options, and download video or audio directly to your server—then preview it in your browser, save it to your device, or manage your files from any screen.

It is built for personal self-hosting or sharing with trusted people on a private network or behind a reverse proxy.

## Feature Tour

- **Video & Audio Downloads:** Paste a link to see a preview (title, channel, duration, and thumbnail) before you start, or paste multiple links (one per line) for batch downloading. Watch live progress with percentage, speed, ETA, and file size.
- **Quality Ceilings & 4K Support:** Choose **Best**, **Up to 2160p (4K)**, **Up to 1440p**, **Up to 1080p**, **Up to 720p**, **Up to 480p**, or **Smallest file**. Each "Up to" option acts as a ceiling per video in a batch. Toggle **Prefer MP4** or switch to **Extract Audio Only** (MP3, M4A, or AAC).
- **Clip a Time Range:** Trim a single video to a specific start and end time using seconds (`90`), `m:ss` (`1:30`), or `h:mm:ss` (`0:01:30`).
- **SponsorBlock:** Automatically **Remove** sponsor segments or **Mark as chapters**, with selectable categories (sponsor, intro, outro, self-promotion, interaction, preview, music/non-music, filler).
- **Subtitles & Embedding:** Embed metadata, chapters, thumbnail, and subtitles directly into the media file, or download separate subtitle tracks (**English Only** or **All Available**) and thumbnail images.
- **Download Queue & Keep-Running:** Queue multiple URLs with configurable concurrency. Over HTTPS (or `localhost`), enable **Keep downloading if I close this tab** so jobs continue in the background and survive page reloads; over plain HTTP, jobs stay scoped to the open tab. Cancel, retry, or clear finished jobs anytime.
- **History with Media Details:** Browse past downloads grouped by job with an expandable file list. Each video shows its duration, resolution, container, and codecs (via `ffprobe`), alongside search, type filtering, sorting, disk usage summary, and multi-select delete.
- **In-App Player & ZIP Downloads:** Play downloaded video and audio files right in the browser with WebVTT subtitle support, or download every file from a multi-file job together as a `.zip` archive.
- **System Logs:** Inspect download, update, and error events in the Logs viewer with automatic 5 MB log rotation.
- **YouTube Cookies:** Upload encrypted per-browser cookies on the Cookies page for videos that require sign-in (requires HTTPS or `localhost`). Cookies automatically expire after a configurable idle period.
- **Installable App (PWA):** Install YT-DLP Web to your phone's home screen or desktop browser and share links from other apps directly into the download form.
- **Dark, Light & System Themes:** Follows your system appearance or switches manually from the collapsible icon-rail sidebar.
- **Automatic & Manual Updates:** Updates `yt-dlp` automatically every night at local midnight (and on container startup when enabled), plus an **Update yt-dlp** button on the home page.
- **Storage Cleanup & Disk Guard:** Optionally auto-delete downloads older than a set number of days or when total storage exceeds a limit, and block new downloads if free disk space drops below a minimum threshold.

## How to Run It

Start the pre-built container image from GitHub Container Registry using Docker Compose:

```bash
docker compose up -d
```

Then open `http://localhost:7022` in your browser. The default Compose setup maps host port `7022` to container port `8080` and stores all persistent data in `./config` (`/app/config` inside the container).

For YouTube cookie uploads and keeping queued jobs across page reloads, serve the app over **HTTPS** using a reverse proxy (direct HTTP only enables those features on `localhost`, `127.0.0.1`, or `[::1]`). A ready-to-use Caddy example is included in `caddy/Caddyfile`, and Nginx configuration details are in `docs/docker-setup.md`.

## Settings

Configure the server using `YtDlp__*` environment variables (in `docker-compose.yml` or `.env`):

| Variable | Default | Meaning |
| --- | --- | --- |
| `YtDlp__MaxConcurrentDownloads` | `4` | Maximum simultaneous `yt-dlp` downloads; extra jobs wait in the queue (`0` for unlimited). |
| `YtDlp__TimeoutMinutes` | `180` | Minutes before an active download process tree is terminated (`0` for unlimited). |
| `YtDlp__DisconnectGraceSeconds` | `30` | Seconds to wait before canceling an active download after the browser tab disconnects. |
| `YtDlp__CircuitRetentionMinutes` | `30` | Minutes a sleeping Blazor page session is kept alive before expiring (minimum `3`). |
| `YtDlp__CookieIdleHours` | `24` | Hours of inactivity before stored browser cookies are deleted (minimum `1`). |
| `YtDlp__MaxCookieBrowsers` | `50` | Maximum number of browsers with stored cookies; oldest idle entries are evicted (minimum `1`). |
| `YtDlp__DownloadRetentionDays` | `0` | Auto-delete downloads older than this many days (`0` keeps files forever). |
| `YtDlp__MaxDownloadsSizeGB` | `0` | Maximum total size of the downloads folder in GB; oldest files are deleted when exceeded (`0` disables). |
| `YtDlp__MinFreeDiskMB` | `500` | Minimum free disk space in MB required before starting a download (`0` disables the guard). |
| `YtDlp__CleanupIntervalMinutes` | `60` | Minutes between automatic storage cleanup sweeps (minimum `5`). |
| `YtDlp__ExecutablePath` | *(auto)* | Path to the `yt-dlp` binary (defaults to `/usr/local/bin/yt-dlp` in Docker, `tools/yt-dlp.exe` on Windows). |
| `YtDlp__DenoPath` | *(empty)* | Optional path to a `deno` binary; when empty, `yt-dlp` uses Node.js (`--js-runtimes node`). |
| `YtDlp__FfprobePath` | `ffprobe` | Path to `ffprobe` for reading media details (defaults to `ffprobe` in Docker; `tools/ffprobe.exe` on Windows if present). |
| `YtDlp__AllowPrivateNetworkUrls` | `false` | Allow media URLs that resolve to private, loopback, or `.internal` addresses. Keep `false` unless needed. |

## Security Notes

- **No Built-In Authentication:** YT-DLP Web has no login or user accounts by design. Always place it behind a reverse proxy with authentication or restrict access to a private network or VPN.
- **Protect `./config` as a Secret:** `config/keys/` stores ASP.NET Core Data Protection keys that can decrypt `config/cookies/`. Never commit `config/` to git, and protect backups accordingly.
- **Private-Network URL Blocking:** By default, URLs targeting private, loopback, `.internal`, or DNS-resolved private IP addresses are blocked.
- **Forwarded Headers:** If exposed directly without a trusted reverse proxy, `X-Forwarded-For` headers can be spoofed by clients.

## Version History

- **v1.5.0 (2026-12-10):** Clip time range, SponsorBlock, multi-URL download queue with keep-running, 1440p/2160p (4K) "Up to" quality ceilings, 30-minute sleeping page retention, and `ffprobe` media details in History.
- **v1.4.1 (2026-12-06):** Security, reliability, accessibility, and deployment hardening (private-network URL blocking, native `<dialog>` modals, production GHCR Compose).
- **v1.4.0 (2026-12-06):** Installable PWA with share-target support and History laptop-width layout fixes.
- **v1.3.0 (2026-12-06):** Quality picker, metadata/chapter/thumbnail/subtitle embedding, link preview, grouped History with ZIP and multi-select delete, storage cleanup/disk guard, and icon-rail UI refresh.
- **v1.2.1 (2026-10-05):** Allow-listed `yt-dlp` arguments, path traversal guards, cancel button, Node.js runtime for YouTube, and reverse-proxy docs.
- **v1.2.0:** Real-time progress card, smoothed speed and ETA, in-app media player, and dark/light themes.
- **v1.1.0:** Download history and filterable system logs viewer.
- **v1.0.0:** Initial containerized web interface for `yt-dlp` with automatic daily and manual updates.

## How It's Built

YT-DLP Web is an ongoing experiment in AI-built software—directed by a human, with code, reviews, and testing carried out by AI agents. See the **Info** sub-page for the full workflow and tools behind it.

## Links

- **GitHub Repository:** https://github.com/dottio123/yt-dlp_web
- **Releases:** https://github.com/dottio123/yt-dlp_web/releases
- **Container Image (GHCR):** https://github.com/dottio123/yt-dlp_web/pkgs/container/yt-dlp_web (`ghcr.io/dottio123/yt-dlp_web`)
- **Upstream Engine (`yt-dlp`):** https://github.com/yt-dlp/yt-dlp
