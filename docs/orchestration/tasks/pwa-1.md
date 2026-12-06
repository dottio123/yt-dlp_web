# pwa-1: install as an app + share links to the Download page (DRH-227)
Design (approved): docs/orchestration/designs/pwa.md - read it and AGENTS.md first.
Shell: plain `bash` starts WSL here. Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`.

## Change
1 `wwwroot/manifest.webmanifest`: name "YT-DLP Web", short_name "YT-DLP Web", start_url "/", scope "/", display "standalone",
  background_color + theme_color from the app's light theme, icons below, and
  `share_target: { action: "/", method: "GET", params: { title: "title", text: "text", url: "url" } }`.
  Check `curl -I` serves it as `application/manifest+json`; if not, add the mapping in Program.cs static files.
2 Icons in `wwwroot/icons/`: icon-192.png, icon-512.png, icon-maskable-512.png (logo inside the 80% safe zone on a solid bg),
  apple-touch-icon.png (180). Render them from `wwwroot/favicon.svg` (e.g. a throwaway alpine container with librsvg `rsvg-convert`).
  The logo will be replaced later: keep every icon path in the manifest/App.razor only, no hard-coded copies elsewhere.
3 `Components/App.razor` head: `<link rel="manifest">`, `<link rel="apple-touch-icon">`, `<meta name="theme-color">` (light + dark via media),
  `<meta name="mobile-web-app-capable" content="yes">`, `<meta name="apple-mobile-web-app-title" content="YT-DLP Web">`.
4 Shared link parsing: new `Services/SharedLinkParser.cs` (static, pure): `string? Extract(string? url, string? text)` returns the first
  absolute http/https link found in `url`, else in `text` (e.g. "Check this https://youtu.be/x?si=1" -> the link); trims trailing
  punctuation like `).,!?"'`; rejects other schemes, whitespace-only, and inputs over 2048 chars.
5 `Components/Pages/Home.razor`: `[SupplyParameterFromQuery]` for url, text, title. If `SharedLinkParser.Extract` finds a link and the
  box is empty: set `videoUrl` and call the existing `QueuePreview()` ONCE, only after the circuit is interactive
  (OnAfterRenderAsync firstRender, not during prerender). Then `Nav.NavigateTo("/", replace: true)` so a reload doesn't refill.
  Never auto-start the download. Never put query text into HTML other than through normal Blazor binding.
No service worker. Do not touch History/Logs/MainLayout/app.css (another thread is editing them), config/, Package/, build outputs.

## Check
- Unit tests for SharedLinkParser in tests/yt-dlp_web.Tests (YouTube share text, url param wins, javascript:/ftp: rejected,
  trailing punctuation, too long, null/empty). Docker test fallback from AGENTS.md: all tests pass.
- `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t pwa1 .`, run it on a free port, then `curl -I /manifest.webmanifest`,
  `curl -I /icons/icon-192.png`, and `curl -s "/?text=hi%20https://youtu.be/jNQXAC9IVRw"` returns 200; stop container, `docker rmi pwa1`.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`.

## Deliver
- Commit: "PWA manifest, icons and share-to-app link prefill". Do NOT push.
- End your turn with: commit hash, `git diff --stat origin/master`, test summary line, build + curl results.
Report tersely: fragments, no filler; keep commands and numbers verbatim.
