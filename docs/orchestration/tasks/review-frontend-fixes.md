# review-frontend-fixes: Frontend Interop, A11y, Perf, and UI Polish

Goal: Implement frontend/UI/a11y findings from `docs/orchestration/reports/code-review-2026-12-06.md`.
Scope: `yt-dlp_web/yt-dlp_web/Components/**`, `yt-dlp_web/yt-dlp_web/wwwroot/**`.
Do not touch: `Program.cs`, `Services/**`, `Dockerfile`, `docker-entrypoint.sh`, `docker-compose.yml`, `tests/**`, `yt-dlp_web.slnx`, `.github/**`, `config/`, `Package/*.zip`.

Required fixes:
1. `Components/Pages/Home.razor`: wrap `JS.InvokeAsync<DownloadOptions?>("ytDownloadOptions.get")`, `SaveOptions()`, and both `ytScroll.to` calls in `try/catch (Exception ex) when (ex is JSException or JSDisconnectedException)`.
2. `Components/Pages/Home.razor`: add `role="progressbar"`, `aria-valuemin="0"`, `aria-valuemax="100"`, `aria-label`, and conditional `aria-valuenow` (omitted when indeterminate) to the download progress bar.
3. `Components/Pages/Home.razor`: refactor the 1,029-line page by extracting focused child components (e.g. under `Components/Home/`: options panel, progress card, result/error cards) with zero behavioral or visual regressions.
4. `Components/Pages/History.razor`: wrap all `JSRuntime.InvokeAsync<bool>("confirm", ...)` calls in a safe helper catching `JSException`/`JSDisconnectedException` (returns `false`); fix duplicate `id="group-"` / `aria-controls="group-"` when `group.Token` is `null` using a unique fallback key; replace Bootstrap `.spinner-border` on the refresh `<svg>` with a clean CSS spin class.
5. `Components/Pages/Logs.razor`: load logs once on init/refresh and filter `allLogs` in memory when switching filter tabs (`All`/`Downloads`/`Updates`/`Errors`) instead of calling `LoggingService` on every tab click.
6. `Components/AboutModal.razor` & `Components/MediaPlayerModal.razor`: migrate both modals to native `<dialog>` using `showModal()` via a small JS helper (loaded in `App.razor` with `FileVersion.Url`), supporting Escape dismissal, focus trapping, backdrop click close, and focus restoration to the opener; keep exact look in both dark and light themes. Replace inline `rgba(255,255,255,0.18)` badge in `AboutModal.razor` with a theme-aware CSS class in `wwwroot/app.css`.
7. `wwwroot/manifest.webmanifest`: align `"background_color"` to `"#0b0c10"` (matching default dark theme).

Constraints: Keep dark and light themes working; use existing CSS variables in `wwwroot/app.css`; keep `Components/_Imports.razor` updated if adding sub-namespaces; follow `AGENTS.md`. Finish all items, commit to this branch with `[skip ci]` in message, do not push. No screenshots.
Acceptance: Docker build + test command passes cleanly:
`docker run --rm -v "${PWD}:/host:ro" mcr.microsoft.com/dotnet/sdk:8.0-alpine sh -c "mkdir -p /work && cp -r /host/yt-dlp_web /host/tests /host/yt-dlp_web.slnx /work/ && rm -rf /work/*/bin /work/*/obj /work/*/*/bin /work/*/*/obj && dotnet test /work/tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj"`
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: write `docs/orchestration/reports/review-frontend-fixes.md` (<=15 lines: changes, diff stat, tests, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
