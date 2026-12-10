# clip-range-full-download: clip downloads the rest of the video

- Cause (round 0): yt-dlp cuts media for `--download-sections` but fetches/embeds the subtitle track for the whole video (clip + `--embed-subs` -> mkv/webm 1105.640 s) and embeds whole-video chapters (`--embed-metadata`, `--embed-chapters`, `--sponsorblock-mark`).
- Merge: `origin/master` (c5d27de, PR #39 title template) merged clean in c8fc9ab.
- SF1 fixed: `--no-embed-chapters` now emitted for every clip (addchapters=False beats the implied True from `--embed-metadata`/`--sponsorblock-mark`); tests `Build_ClipSuppressesChapters`, `Build_ClipWithSponsorBlockMark_SuppressesImpliedChapters`, `Build_ClipWithoutEmbedOptions_StillSuppressesChapters`. ffprobe clip+`--sponsorblock-mark`: before 13 chapters + `data` track 1120 s (mp4); after (app image) 0 chapters, 161.008 s.
- SF2 fixed: every `ClipFile` call is wrapped in `catch (Exception)` -> `_logger.LogWarning(..., "Download")`; `SubtitleClipper` drops cues/word stamps above 1e9 s instead of overflowing `TimeSpan`; test `Clip_AbsurdCueTime_IsDroppedWithoutThrowing`.
- SF3 fixed: inline `<hh:mm:ss.mmm>` word timestamps are shifted by -clipStart and clamped inside the shifted cue; tests `Clip_ShiftsInlineWordTimestamps`, `Clip_ClampsInlineWordTimestampsInsideTheCue`.
- NITs fixed: tab after end time (`IndexOfAny([' ', '\t'])`), ms derived from total ms, UTF-8 BOM kept, `ClipFile` only for `.vtt`/`.srt` (others logged as skipped via `CanClip`), `SubtitleClipper` returns `Unchanged`/`Clipped`/`Failed` and `Failed` logs a warning, one-line UI hint in `DownloadOptionsPanel.razor` clip card.
- Tests: `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` (Docker `sdk:8.0-alpine` fallback) 463 passed, 0 failed on the merged tree.
- ffprobe after (app image, 480p, clip 1:19-4:00): clip+embed-subs -> webm 161.008 s, 0 chapters, sidecar `.en.vtt` 42 cues `00:00:00.000`-`00:02:41.000`; clip+sponsorblock-mark -> 161.008 s, 0 chapters; plain clip (720p bestvideo+bestaudio) 161.000 s.
- Skipped: `--sub-langs en.*` 429s on YouTube auto-translate tracks (out of scope); subtitles on clips stay sidecar files by design (see UI hint).
