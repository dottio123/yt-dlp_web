# Docker Setup Guide

This guide covers deploying `yt-dlp_web` using Docker Compose and configuring reverse proxies, environment settings, data persistence, and localization.

---

## Quick Start

1. Pull and start the published GHCR image:
   ```bash
   docker compose up -d
   ```
2. Open your browser and navigate to:
   ```text
   http://localhost:7022
   ```

---

## Updating

Pull the latest image and recreate the container:

```bash
docker compose pull && docker compose up -d
```

Set `IMAGE_TAG` in `.env` to pin a release instead of using `latest`.

## Building from Source

Clone the repository, build it with the configured image tag, then start it:

```bash
docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ghcr.io/dottio123/yt-dlp_web:${IMAGE_TAG:-latest} .
docker compose up -d
```

---

## Configuration Settings

The container is configured via environment variables in `docker-compose.yml` or your `.env` file:

| Setting | Default | Description |
| --- | --- | --- |
| `IMAGE_TAG` | `latest` | GHCR image tag to deploy. |
| `PORT` | `7022` | Host port mapped to the container's HTTP port `8080`. |
| `MAX_CONCURRENT_DOWNLOADS` | `4` | Maximum number of concurrent yt-dlp download processes. Extra requests queue and wait. Set to `0` for unlimited concurrent downloads. |
| `DOWNLOAD_TIMEOUT_MINUTES` | `180` | Maximum duration in minutes before an active download process tree is killed. Set to `0` or negative for unlimited. |
| `DISCONNECT_GRACE_SECONDS` | `30` | Grace period in seconds before an active download is aborted when a browser tab disconnects. Set to `0` to cancel immediately. |
| `DOWNLOAD_RETENTION_DAYS` | `0` | Delete downloads older than this many days, based on last write time. `0` keeps files forever. |
| `MAX_DOWNLOADS_SIZE_GB` | `0` | Maximum total downloads folder size in GB. When exceeded, oldest eligible files are deleted; `0` disables the cap. |
| `MIN_FREE_DISK_MB` | `500` | Minimum free disk space required before a download starts. The container measures the host disk behind `./config`; `0` disables the guard. |
| `CLEANUP_INTERVAL_MINUTES` | `60` | Minutes between cleanup sweeps; minimum `5`. |
| `YtDlp__CookieIdleHours` | `24` | Hours before stored cookies are deleted after inactivity; minimum `1`. |
| `YtDlp__MaxCookieBrowsers` | `50` | Maximum browsers with stored cookies; oldest idle entries are evicted when exceeded; minimum `1`. |
| `YtDlp__AllowPrivateNetworkUrls` | `false` | Allow media URLs that resolve to private network addresses. Keep disabled unless this access is needed. |
| `TZ` | `UTC` | Time zone used for application log timestamps and the nightly yt-dlp update schedule (which runs at local midnight). |
| `YtDlp__ExecutablePath` | *(auto)* | Absolute path to the `yt-dlp` executable. Defaults to `/usr/local/bin/yt-dlp` in the Linux container and `tools/yt-dlp.exe` on Windows. |
| `YtDlp__DenoPath` | *(empty)* | Full path to the `deno` executable (optional). When set, yt-dlp uses Deno for JavaScript extraction and its directory is prepended to `PATH`. When empty, the container uses Node.js as yt-dlp's JavaScript runtime for YouTube. |
| `UPDATE_YTDLP` | `1` | Controls whether `docker-entrypoint.sh` updates yt-dlp on startup. When `1`, downloads the latest binary from `YTDLP_URL` before launching the app. |
| `YTDLP_URL` | `https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp` | URL used by `docker-entrypoint.sh` to download or update the `yt-dlp` binary on container startup. |

---

## Persistent Data (`./config`)

All persistent application data lives in the host directory `./config`, which is mounted into `/app/config` inside the container:

- **`config/keys/`**: Stores ASP.NET Core Data Protection keys used for antiforgery and for decrypting stored YouTube cookies. **Must never be committed to source control.**
- **`config/cookies/`**: Stores encrypted YouTube cookies. Anyone who can read the config folder or a backup containing both `config/keys/` and `config/cookies/` can decrypt them. Restrict access and protect the folder and its backups like a secret.
- **`config/logs/`**: Contains `logs.jsonl`. When `logs.jsonl` reaches 5 MB, it automatically rotates to `logs.1.jsonl`, keeping the previous log file.
- **`config/downloads/`**: Storage location for all downloaded media files, converted audio, extracted subtitles, and thumbnails.

---

## Reverse Proxy Setup

YouTube cookie features require HTTPS. Terminate TLS at a trusted reverse proxy, have it set `X-Forwarded-Proto`, and restrict direct access to the app. The server uses the reported scheme and host to decide whether to show cookie controls. The browser's Secure flag protects the browser ID in transit. Direct HTTP also works for these features when the browser uses `localhost`, `127.0.0.1`, or `[::1]` on the server itself. Other HTTP addresses support ordinary downloads only.

> [!WARNING]
> **No Authentication**: `yt-dlp_web` has no built-in authentication or access control. Anyone who can reach the web interface can trigger downloads and read existing files. Protect the application using reverse proxy authentication (e.g., HTTP Basic Auth) or keep it restricted to a private network / VPN.
>
> **Forwarded Headers**: The application trusts `X-Forwarded-For` from any upstream proxy by default (`KnownNetworks.Clear()`). If the container is exposed directly to the public internet without a trusted reverse proxy, clients can spoof the client IP shown in logs.

### Nginx (Recommended)

When using Nginx to terminate TLS and forward requests to `yt-dlp_web`:

```nginx
location / {
    proxy_pass http://<host>:7022;
    proxy_http_version 1.1;
    proxy_set_header Upgrade $http_upgrade;
    proxy_set_header Connection "upgrade";
    proxy_set_header Host $http_host;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_read_timeout 1h;
    proxy_buffering off;
}
```

**Directives Explained**:
- `Upgrade` and `Connection "upgrade"`: Required for Blazor Server's WebSocket connection at `/_blazor`.
- `proxy_read_timeout 1h`: Keeps long-lived Blazor WebSocket connections open without premature proxy disconnects.
- `X-Forwarded-For`: Passes the real client IP address to the application for accurate logging.
- `proxy_buffering off`: Disables response buffering so large file downloads stream directly to the client without eating proxy memory or disk cache.

### Caddy (Optional)

If using Caddy as a reverse proxy, the included `caddy/Caddyfile` proxies all traffic including WebSockets automatically:

```caddyfile
# Replace :80 with your domain name (e.g. ytdlp.example.com) for automatic HTTPS
:80 {
	encode gzip
	reverse_proxy yt-dlp-web:8080
}
```

---

## Localization & Culture Note

The Alpine runtime image ships with `icu-libs` and `icu-data-en` (English-only ICU data). Setting `LANG` or `LC_ALL` alone (e.g. `LANG=de_DE.UTF-8`) will set the culture name but falls back to English/invariant number and date formats. Real locale-specific formatting (such as German decimal commas) requires installing `icu-data-full` in the Alpine container.
