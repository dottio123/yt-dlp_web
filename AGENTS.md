# AGENTS.md

Guidance for AI coding agents working in this repository.

## What this is

`yt-dlp_web` is a self-hosted web front-end for [yt-dlp](https://github.com/yt-dlp/yt-dlp).
A user pastes a media URL, the server shells out to the `yt-dlp` binary, and the resulting
file is stored on the server for preview, download, and deletion.

- Stack: ASP.NET Core 8 (`net8.0`), Blazor Web App with **Interactive Server** render mode.
- No database. All state is files under `<ContentRoot>/config/`.
- No authentication or authorization. Every endpoint and page is anonymous.

## Layout

```
yt-dlp_web.slnx                         solution (server + client + tests)
docker-compose.yml                      single service, host 7022 -> container 8080, ./config mounted
caddy/Caddyfile                         optional reverse proxy
docs/docker-setup.md                    Docker and reverse proxy deployment documentation
Package/                                MSDeploy/IIS package artifacts (v1.2 zips, deploy.cmd)
config/                                 runtime data mounted into the container (keys/, cookies/, logs/, downloads/)
tests/yt-dlp_web.Tests/                 xUnit test project (arguments, store, locator, parser, limiter, etc.)
yt-dlp_web/yt-dlp_web/                  server project (the app)
  Program.cs                            DI, middleware, and all minimal API endpoints
  Services/DownloadService.cs           orchestrates downloads, process lifecycle, and progress reporting
  Services/DownloadStore.cs             IDownloadStore: safe path traversal validation, file listing, deletion
  Services/DownloadOutputLocator.cs     locates finished download files by unique per-job token (`yyyyMMdd_HHmmss_` plus 8 hex characters)
  Services/DownloadLimiter.cs           concurrency limiter with queuing and saturation detection
  Services/BrowserCookieSession.cs     secure browser identity and same-origin cookie renewal
  Services/CookieStore.cs              encrypted per-browser YouTube cookies
  Services/CircuitConnectionTracker.cs  tracks browser disconnects to abort active downloads after grace period
  Services/ProgressParser.cs            parses yt-dlp stdout/stderr progress templates and lifecycle stages
  Services/MediaFileTypes.cs            centralized file extension checks (audio, video, image, subtitles)
  Services/YtDlpArguments.cs            safe argument builder with allow-list validation
  Services/YtDlpOptions.cs              strongly-typed settings (paths, concurrency, timeouts, grace period)
  Services/UpdateService.cs             BackgroundService: runs yt-dlp update nightly + on demand
  Services/LoggingService.cs            append-only JSONL log with 5 MB rotation (logs.jsonl -> logs.1.jsonl)
  Services/ClientInfoService.cs         client IP from X-Forwarded-For / X-Real-IP / CF-Connecting-IP
  Components/Pages/Home.razor           download form, live progress, result player
  Components/Pages/Cookies.razor        browser cookie upload, status, and instructions
  Components/Pages/History.razor        list/play/delete files in config/downloads
  Components/Pages/Logs.razor           log viewer with filters
  Components/MediaPlayerModal.razor     <video>/<audio> preview modal
  Components/AboutModal.razor           about/changelog modal
  Components/Layout/*                   sidebar layout, nav, theme toggle
  wwwroot/theme.js                      dark/light theme persistence (localStorage key yt_dlp_theme)
  wwwroot/app.css                       global styles (CSS variables, dark/light themes)
  Dockerfile, docker-entrypoint.sh      Alpine image; yt-dlp lives in app-owned /opt/yt-dlp (symlinked from /usr/local/bin); drops to uid 1000 via su-exec
  web.config, installNotes.txt          legacy IIS hosting
```

## HTTP surface (Program.cs)

| Method | Path | Purpose |
| --- | --- | --- |
| POST | `/api/download` | JSON `DownloadRequest` (format/quality and embedding options) -> runs yt-dlp, returns file URLs (ignores caller `clientIp`) |
| GET | `/healthz` | app, downloads directory write access, and yt-dlp executable health |
| GET | `/api/downloads` | list files in `config/downloads` |
| DELETE | `/api/downloads/{fileName}` | delete one file |
| DELETE | `/api/downloads` | delete every file |
| POST | `/api/update` | run `yt-dlp -U` |
| GET | `/download/{fileName}` | file with `Content-Disposition: attachment`, range enabled |
| GET | `/download-zip/{token}` | zip of every file in a tokened download group |
| GET | `/downloads/*` | static file serving of `config/downloads` (inline playback) |
| POST | `/_browser/activity` | same-origin renewal of the existing secure browser ID |

Pages inject services directly; the `/api/*` endpoints are for external callers.

## Build and run

```bash
# build
dotnet build yt-dlp_web.slnx

# test
dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj

# JS interop tests (Node built-in runner, no dependencies)
node --test tests/js/browser-interop.test.js

# test fallback (when Windows App Control blocks the test host from loading local unsigned DLLs)
docker run --rm -v "${PWD}:/host:ro" mcr.microsoft.com/dotnet/sdk:8.0-alpine sh -c \
  "mkdir -p /work && cp -r /host/yt-dlp_web /host/tests /host/yt-dlp_web.slnx /work/ && \
   rm -rf /work/*/bin /work/*/obj /work/*/*/bin /work/*/*/obj && \
   dotnet test /work/tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj"

# container (pulls the published GHCR image; override IMAGE_TAG to pin a release)
docker compose up -d               # http://localhost:7022
# local image build: docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ghcr.io/dottio123/yt-dlp_web:latest .
# CI: .github/workflows (build+test on PRs/master; GHCR image on v* tags). Not a required check: if Actions minutes run out, run the Docker test fallback locally before merging.
```

### Settings (`YtDlp` Section / Environment Variables)

- `MaxConcurrentDownloads` (`YtDlp__MaxConcurrentDownloads`): default `4`. Extra requests wait in queue. Set to `0` for unlimited.
- `TimeoutMinutes` (`YtDlp__TimeoutMinutes`): default `180`. Kills active process tree if exceeded. Set to `0` for unlimited.
- `DisconnectGraceSeconds` (`YtDlp__DisconnectGraceSeconds`): default `30`. Cancels active download if browser tab disconnects for longer than this duration.
- `CircuitRetentionMinutes` (`YtDlp__CircuitRetentionMinutes`): default `30`, minimum `3`. Blazor disconnected circuit retention period.
- `CookieIdleHours` (`YtDlp__CookieIdleHours`): default `24`. Cookies are deleted after this many hours idle (minimum `1`).
- `MaxCookieBrowsers` (`YtDlp__MaxCookieBrowsers`): default `50`. Maximum browsers with stored cookies (minimum `1`); oldest idle entries are evicted.
- `DownloadRetentionDays` (`YtDlp__DownloadRetentionDays`): default `0` (keep forever). Values above `0` delete downloads older than this many days.
- `MaxDownloadsSizeGB` (`YtDlp__MaxDownloadsSizeGB`): default `0` (no cap). Values above `0` delete oldest eligible files when total downloads exceed this size.
- `MinFreeDiskMB` (`YtDlp__MinFreeDiskMB`): default `500`. Downloads fail when free space on the downloads drive is below this threshold; `0` disables the guard.
- `CleanupIntervalMinutes` (`YtDlp__CleanupIntervalMinutes`): default `60`, minimum `5`. Interval between cleanup sweeps.
- `ExecutablePath` (`YtDlp__ExecutablePath`): full path to yt-dlp executable. Defaults to `/usr/local/bin/yt-dlp` in container and `tools/yt-dlp.exe` on Windows.
- `DenoPath` (`YtDlp__DenoPath`): full path to the `deno` executable (optional). Its directory is prepended to PATH for yt-dlp. When empty, yt-dlp is given `--js-runtimes node` (the container ships Node.js for YouTube extraction).
- `FfprobePath` (`YtDlp__FfprobePath`): full path to the `ffprobe` executable. Defaults to `ffprobe` (container has it via the ffmpeg package); on Windows uses `tools/ffprobe.exe` when it exists, else `ffprobe`.
- Kestrel listens on `http://0.0.0.0:8080` (appsettings + `ASPNETCORE_URLS`). HTTPS/HSTS are expected to be terminated by a reverse proxy.
- YouTube cookie features require HTTPS or a loopback browser host (`localhost`, `127.0.0.1`, or `[::1]`). The browser ID uses `__Host-ytdlp_browser` with Secure, HttpOnly, SameSite=Lax, and Path=/.

## Conventions

- C# with nullable reference types and implicit usings enabled; file-scoped namespaces
  (`namespace yt_dlp_web.Services;`).
- Services are interface + implementation pairs registered in `Program.cs`
  (`IDownloadService` scoped, `IDownloadStore` singleton, `ILoggingService` singleton, `IUpdateService` singleton + hosted service).
- Pages declare `@rendermode InteractiveServer` individually; `App.razor`/`Routes.razor` are static.
- Styling uses CSS variables in `wwwroot/app.css` (`--accent-red`, `--bg-card-secondary`, ...) and
  Bootstrap utilities; icons are inline SVG. Keep both dark and light themes working.
- All persistent data lives under `config/` (`keys/`, `cookies/`, `logs/`, `downloads/`). Protect the directory and its backups as secrets because `keys/` can decrypt `cookies/`. Do not write to `wwwroot`.
- Log user-visible events through `ILoggingService` (`LogDownload`, `LogUpdate`, `LogError` with a
  `relatedType` of `"Download"` or `"Update"` so the Logs page filters work).

## Rules for changes

- **Never build a process command line by string concatenation.** Use
  `ProcessStartInfo.ArgumentList`, and pass user input only as values of options you control. Put
  `--` before the URL. Validate `Format`, `AudioFormat`, and `SubLangs` against an allow-list.
- Any endpoint that takes a file name must resolve it with `IDownloadStore.TryResolve`; don't write a
  new check.
- Do not commit anything under `config/` (Data Protection keys, logs, downloads). `config/` is
  git-ignored. An old Data Protection key is still in git history; treat it as compromised and never reuse it.
- Do not add new loopback `HttpClient` calls from server components; inject the service instead.
- Keep file-type lists (audio/video/image/subtitle extensions) in one shared place; use `MediaFileTypes`.
- Do not commit build outputs or the `Package/*.zip` artifacts when changing code.
- Edit files directly on disk; check git status after committing (stale editor buffers have reverted committed files before).

## Known issues (see code review)

- No authentication or authorization, by design. The app must be protected by a reverse proxy or kept on a private network.
- `X-Forwarded-For` can be faked when the app is exposed directly without a trusted reverse proxy.
