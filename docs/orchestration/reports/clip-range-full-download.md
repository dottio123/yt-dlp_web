# clip-range-full-download: clip downloads the rest of the video

- Cause: not the args (`*79-240` alone gives 161.000 s). yt-dlp cuts media for `--download-sections` but fetches the subtitle track for the whole video, so `--embed-subs` makes the container as long as the last cue (webm/mkv 1105.640 s for a 79-240 s clip); `--embed-metadata`/`--embed-chapters` likewise embed whole-video chapters (mp4 chapter track 1120 s).
- Fix: clipped downloads keep subtitles as sidecar files (`--embed-subs` no longer passed) and `SubtitleClipper` shifts cues to the clip start, clamps the cue crossing the end and drops cues outside the range; clips suppress `--embed-chapters` and pass `--no-embed-chapters` after `--embed-metadata`.
- Files: `Services/SubtitleClipper.cs` (new), `Services/YtDlpArguments.cs`, `Services/DownloadService.cs`, `tests/yt-dlp_web.Tests/SubtitleClipperTests.cs` (new), `tests/yt-dlp_web.Tests/ClipAndSponsorTests.cs`.
- Diff: 5 files, +462 -3.
- Tests: `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` (Docker sdk:8.0-alpine fallback, host has no dotnet) 429 passed, 0 failed.
- ffprobe before: clip 1:19-4:00 + `--embed-subs` -> webm 1105.640 s, mkv 1105.640 s (subtitle stream 1105.640); clip + chapters -> mp4 `bin_data` chapter track 1120 s.
- ffprobe after (app image, same request): mkv 161.023 s, 0 chapters, sidecar `.en.vtt` first cue `00:00:00.000`, last cue `00:02:41.000`; mp4/webm clips 161.008 s.
- Unaffected: plain clip (bestvideo+bestaudio, 720p) 161.000 s; mkv clip with thumbnail 161.023 s.
- Open: `--sponsorblock-mark` on a clip still embeds chapters carrying whole-video times; the app's `--sub-langs en.*` hits YouTube 429 on auto-translate tracks (subtitle downloads failed in testing; verification ran the same app with `en` via a wrapper).
