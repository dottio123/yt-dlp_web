# drh-221-followup: embed fixes + Download Options layout (Linear DRH-221 follow-up to PR #10)
User tested PR #10 on the test server (yt-dlp 2026.11.23 in image). Quality and chapters work. Problems:
A. MKV download (Best quality) has chapters but no visible embedded thumbnail; the MP4 has one.
B. Neither MKV nor MP4 shows embedded subtitles in VLC.
C. Layout: the "Embed in file" section also holds unrelated options; split them up.
Part 1, diagnose A and B first (in the container, with real short public videos; YouTube 429 on subs happened before:
  retry with a pause, or try another site/video with manual English subs):
- A: ffprobe the MKV. If a cover attachment (mimetype image/jpeg, filename cover.*) exists, it's a player limitation:
  note it (VLC/Explorer don't show MKV attachments as cover art) and change nothing. If missing, find why and fix.
- B: check what yt-dlp gets: manual subs vs auto-captions (`--list-subs`), whether `--embed-subs` ran, the stderr.
  Likely causes: video has only auto-captions (needs `--write-auto-subs`), sub-langs mismatch (`en` vs `en-US`/`en.*`),
  429, or mov_text conversion. Fix in YtDlpArguments (allow-listed flags only). If auto-captions are the cause, embed them
  when no manual subs exist for the chosen language (yt-dlp prefers manual when both are requested). Unit-test the args.
- Confirm with ffprobe: MP4 has a mov_text subtitle stream, MKV has a subrip/ass/webvtt subtitle stream, both with chapters.
Part 2, C (Home.razor options panel + app.css if needed; dark and light themes):
- Group the options under their own small headings, in this order:
  Quality (Quality, Prefer MP4) · Audio (Extract audio only + audio format) · Embed in file (metadata, chapters, thumbnail,
  subtitles) · Extra files (Download subtitles, Include thumbnail image, plus their sub-langs choice) · Access (Use cookies).
- Same controls, ids, bindings and saved option keys; layout only. Match existing heading/spacing styles.
Do not touch: config/, Package/*.zip, build outputs, cookie code, cleanup/disk guard, limiter, UpdateService, theme files.
Rules: AGENTS.md (ArgumentList only, allow-lists, `--` before URL).
Checks: Docker fallback tests from AGENTS.md (187 before) all pass; `docker build` passes; ffprobe results for A and B;
  one screenshot of the options panel in dark and one in light, saved as docs/orchestration/reports/drh-221-followup-*.png.
Don't commit downloaded media.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Commit on your branch: "Embed fixes and options layout (DRH-221)". Do not push.
Report: write docs/orchestration/reports/drh-221-followup.md (<=20 lines: cause of A, cause of B, changes, diff stat, tests,
  ffprobe results, screenshot paths, open issues) and end your turn with the same text.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
