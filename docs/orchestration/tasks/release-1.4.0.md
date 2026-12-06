# release-1.4.0: bump version to 1.4.0 and add changelog entries
User approved releasing v1.4.0. Before the tag, the app must say 1.4.0. Read AGENTS.md first.
Shell: plain `bash` starts WSL here. Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`.

## Change (only these three files)
1 yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj: `<Version>1.3.0</Version>` -> `<Version>1.4.0</Version>`.
2 yt-dlp_web/yt-dlp_web/Components/AboutModal.razor:
  - Header badge `v1.3.0` (line ~45) -> `v1.4.0`.
  - Add a `<!-- v1.4.0 -->` card at the TOP of the changelog timeline, same markup as the v1.3.0 card
    (status-pill-error pill "v1.4.0", "Latest Release"). Title: "Install as an App &amp; History Fixes".
    Bullets (same `<li><strong>Label:</strong> text</li>` style, escape & as &amp;):
    - Install as an App: add it to your phone's home screen or install it from the browser; share a link from another app straight into the download form.
    - History: fits laptop screens without side-scrolling; long titles and file names shorten cleanly; dates and sizes stay on one line.
    - Fixes: the Choose File button sits flush in its box on the Cookies page, the Cookies warning card is aligned, and browsers load the newest styles right after an update.
  - On the v1.3.0 card: pill status-pill-error -> status-pill-neutral and remove its "Latest Release" small text (match v1.2.1).
3 CHANGELOG.md (stale at v1.2.1): add `## v1.4.0 — 2026-12-06` and below it `## v1.3.0 — 2026-12-06` above v1.2.1,
  same style as v1.2.1 (one-line summary, then bullets). v1.4.0 = the three bullets above. v1.3.0 bullets:
  quality picker and audio format; embed thumbnail/metadata/chapters/subtitles; link preview before downloading;
  History grouped per item with search, sort, filter, disk use, multi-select delete and zip download; optional cleanup
  by age or total size plus a free-disk-space guard (`YtDlp__DownloadRetentionDays`, `YtDlp__MaxDownloadsSizeGB`,
  `YtDlp__MinFreeDiskMB`); friendlier errors and scroll to the result; new look (icon-rail sidebar, System theme,
  animations, keyboard and screen-reader support).
Do not touch anything else (no CSS, no config/, Package/, build outputs).

## Check
- Docker test fallback from AGENTS.md: all 233 tests pass.
- `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t rel140 .` passes; then `docker rmi rel140`.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`.

## Deliver
- Commit on your branch: "Release 1.4.0: version bump and changelog". Do NOT push, do NOT tag.
- End your turn with: commit hash, `git diff --stat origin/master`, the test summary line, build result.
Report tersely: fragments, no filler; keep commands and numbers verbatim.
