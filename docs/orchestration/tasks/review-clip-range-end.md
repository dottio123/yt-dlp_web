# Review: clip-range-end (read-only)

Read-only review. Do not edit, commit or push anything.

Diff: `git diff origin/master...origin/fix/clip-range-end` (6 files, +473/-3). Implementer report: D:/Git/yt-dlp_web/docs/orchestration/reports/clip-range-full-download.md.
Bug: a clip 1:19-4:00 came out as long as the whole video. Cause found: whole-video subtitle track (`--embed-subs`) and chapters stretched the container. Fix: clips keep subtitles as sidecar files trimmed by new `Services/SubtitleClipper.cs`, and suppress embedded chapters.

Check:
- `YtDlpArguments.cs`: clip arg changes keep AGENTS.md rules (ArgumentList, allow-lists, `--` before URL); non-clip downloads unchanged; option order (`--no-embed-chapters` after `--embed-metadata`) really works in yt-dlp.
- `SubtitleClipper.cs`: VTT/SRT/ASS handling (or a safe skip for formats it can't parse), timestamp math (hours, ms, cues crossing start/end), encoding/BOM, styling blocks, large files; files resolved only inside the job's download folder (no path traversal); failures don't fail the download.
- `DownloadService.cs`: runs once per finished clip, on the right files, before results are listed.
- Mergeability: master gained PR #39 (`ProgressParser`/`YtDlpArguments.cs` progress template). Run `git merge-tree` or a trial merge in a temp branch and report conflicts.
- Tests cover the above.

Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
BLOCKER / SHOULD-FIX / NIT, each with file:line, the failure and a one-line fix, 25 lines or fewer; say "No blockers" plainly when there are none. Write it to D:/Git/yt-dlp_web/docs/orchestration/reports/review-clip-range-end.md and end your turn with the same text. Report tersely: fragments, no filler; keep code, paths and numbers verbatim.
