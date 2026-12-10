# Docker Compose Example

Production `docker-compose.yml` for YT-DLP Web, pulling the pre-built image from GitHub Container Registry.

> **Note:** Older examples that used port `80`, a local `build:` or custom image name, or a `yt-net` network are outdated and have been replaced by the configuration below.

```yaml
services:
  yt-dlp-web:
    container_name: yt-dlp-web
    # Pin a specific release with IMAGE_TAG (defaults to latest)
    image: ghcr.io/dottio123/yt-dlp_web:${IMAGE_TAG:-latest}
    restart: unless-stopped
    init: true
    # Keep container logs bounded
    logging:
      driver: json-file
      options:
        max-size: "10m"
        max-file: "3"
    environment:
      # Core application and yt-dlp update settings
      - TZ=${TZ:-UTC}
      - UPDATE_YTDLP=${UPDATE_YTDLP:-1}
      - YTDLP_URL=${YTDLP_URL:-https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp}
      - YtDlp__MaxConcurrentDownloads=${MAX_CONCURRENT_DOWNLOADS:-4}
      - YtDlp__TimeoutMinutes=${DOWNLOAD_TIMEOUT_MINUTES:-180}
      - YtDlp__DisconnectGraceSeconds=${DISCONNECT_GRACE_SECONDS:-30}
      # Storage and cleanup settings
      - YtDlp__DownloadRetentionDays=${DOWNLOAD_RETENTION_DAYS:-0}
      - YtDlp__MaxDownloadsSizeGB=${MAX_DOWNLOADS_SIZE_GB:-0}
      - YtDlp__MinFreeDiskMB=${MIN_FREE_DISK_MB:-500}
      - YtDlp__CleanupIntervalMinutes=${CLEANUP_INTERVAL_MINUTES:-60}
      # Optional cookie and URL settings
      # - YtDlp__CookieIdleHours=24
      # - YtDlp__MaxCookieBrowsers=50
      # - YtDlp__AllowPrivateNetworkUrls=false
      # - YtDlp__DenoPath=
    ports:
      # Behind a host reverse proxy, bind locally: 127.0.0.1:${PORT:-7022}:8080
      - "${PORT:-7022}:8080"
    healthcheck:
      test: ["CMD-SHELL", "curl -fsS http://127.0.0.1:8080/healthz || exit 1"]
      interval: 30s
      timeout: 5s
      start_period: 20s
      retries: 3
    volumes:
      # Persists keys, encrypted cookies, logs, and downloads
      - ./config:/app/config
```
