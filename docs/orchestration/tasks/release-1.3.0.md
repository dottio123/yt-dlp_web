# release-1.3.0: bump version to 1.3.0 and add the About changelog entry
User approved tagging v1.3.0. Before the tag, the app must say 1.3.0. Read AGENTS.md first.
Shell: plain `bash` starts WSL here. Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`.

## Change (only these two files)
1 yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj: `<Version>1.2.1</Version>` -> `<Version>1.3.0</Version>`.
2 yt-dlp_web/yt-dlp_web/Components/AboutModal.razor:
  - Header badge `v1.2.1` (line ~45) -> `v1.3.0`.
  - Add a new `<!-- v1.3.0 -->` card at the TOP of the changelog timeline, same markup as the v1.2.1 card
    (status-pill-error pill "v1.3.0", "Latest Release"). Title: "Quality Picker, History &amp; New Look".
    Bullets (same `<li><strong>Label:</strong> text</li>` style, escape & as &amp;):
    - Quality &amp; Embeds: pick video quality and audio format; embed thumbnail, metadata, chapters and subtitles.
    - Link Preview: paste a link to see its title, channel, length and thumbnail before downloading.
    - History: downloads grouped per item with search, sort, filter and disk use; multi-select delete and zip download.
    - Storage: optional automatic cleanup by age or total size, and a free-disk-space guard.
    - Clearer Errors: friendlier messages with hints; the page scrolls to the result or error when a download ends.
    - New Look: collapsible icon-rail sidebar, System theme option, a cleaner design across every page, smooth animations, and better keyboard and screen-reader support.
  - On the old v1.2.1 card: pill class status-pill-error -> status-pill-neutral and remove its "Latest Release" small text
    (match how the v1.2.0 card looks).
Do not touch anything else (no other files, no CSS, no config/, Package/, build outputs).

## Check
- Docker test fallback from AGENTS.md: all 217 tests pass.
- `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t rel130 .` passes; then `docker rmi rel130`.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`.

## Deliver
- Commit on your branch: "Release 1.3.0: version bump and changelog". Do NOT push, do NOT tag.
- End your turn with: commit hash, `git diff --stat origin/master`, the test summary line, build result.
Report tersely: fragments, no filler; keep commands and numbers verbatim.
