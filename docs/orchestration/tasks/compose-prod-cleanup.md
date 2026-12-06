# compose-prod-cleanup: Production Docker Compose Cleanup

Goal: Adjust `docker-compose.yml` for production image-pull deployment (not building from Dockerfile) and clean it up generally; keep `docs/docker-setup.md` and `AGENTS.md` in sync.
Scope: `docker-compose.yml`, `docs/docker-setup.md`, `AGENTS.md`.
Do not touch: `yt-dlp_web/**`, `tests/**`, `docs/orchestration/test-server/**`, `.github/**`, `config/`, `Package/*.zip`.

Required changes:
1. `docker-compose.yml`:
   - Pull the published GHCR image by default: `image: ghcr.io/dottio123/yt-dlp_web:${IMAGE_TAG:-latest}` (remove the active `build:` section so users can deploy with just `docker-compose.yml` without cloning the repo).
   - Add production essentials: `restart: unless-stopped`, `init: true` (reaps zombie yt-dlp/ffmpeg processes), and `logging` (`driver: json-file`, `options: { max-size: "10m", max-file: "3" }`).
   - Parameterize port (`"${PORT:-7022}:8080"`) with a short comment noting `"127.0.0.1:${PORT:-7022}:8080"` when behind a host reverse proxy.
   - Clean up `environment`: parameterize `YTDLP_URL` (`${YTDLP_URL:-https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp}`), drop redundant `ASPNETCORE_ENVIRONMENT=Production`, group core vs storage/cleanup env vars cleanly, and add a brief commented section for optional settings (`YtDlp__CookieIdleHours`, `YtDlp__MaxCookieBrowsers`, `YtDlp__AllowPrivateNetworkUrls`, `YtDlp__DenoPath`).
   - Keep `container_name: yt-dlp-web`, `volumes: ["./config:/app/config"]`, and `healthcheck`. Remove the boilerplate `networks: yt-net` block (Compose provides a default bridge network automatically).
2. `docs/docker-setup.md`:
   - Update Quick Start to `docker compose up -d` (pulling GHCR image), add brief "Updating" (`docker compose pull && docker compose up -d`) and "Building from source" sections.
   - Document `IMAGE_TAG`, `PORT`, `YtDlp__CookieIdleHours`, `YtDlp__MaxCookieBrowsers`, and `YtDlp__AllowPrivateNetworkUrls` in the Configuration Settings table.
3. `AGENTS.md`: update the container run snippet under `## Build and run` to reflect `docker compose up -d` (GHCR image) vs local image build.

Constraints:
- Run bash commands via `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'` (plain `bash` starts WSL).
- Work ONLY in this worktree branch; commit with `[skip ci]` in the commit message; do NOT push. No screenshots.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.

Acceptance:
- `docker compose config` exits 0 with zero warnings, shows `image: ghcr.io/dottio123/yt-dlp_web:latest`, `restart: unless-stopped`, `init: true`, `logging` rotation, and NO `build:` block.
- `docker compose -f docs/orchestration/test-server/docker-compose.test.yml config` still exits 0.

Report: write `docs/orchestration/reports/compose-prod-cleanup.md` (<=15 lines: changes, diff stat, checks, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
