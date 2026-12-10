# clip-disables-embed-subs

- Clip on: Embed subtitles stays enabled with the user's choice; label "Subtitles (separate .vtt file)" and hint "Clips can't embed subtitles. They're saved as a separate .vtt file trimmed to the clip." Clip off: "Subtitles", no hint. Duplicate clip-card sidecar line removed.
- `DownloadOptionsState`: `IsClipping`, `EmbedSubsLabel`, `EmbedSubsHint` (`[JsonIgnore]`); `Home.BuildRequest` sends `EmbedSubs` unchanged; greyed-out rule and restore logic removed.
- CRLF: `SubtitleClipperTests` raw literal normalized to LF; `SubtitleClipper` keeps CRLF input (covered by `Clip_KeepsCueSettingsAndCrLfLineEndings`).
- Files: `Components/Home/DownloadOptionsState.cs`, `Components/Home/DownloadOptionsPanel.razor`, `Components/Pages/Home.razor`, `tests/yt-dlp_web.Tests/DownloadOptionsStateTests.cs`, `tests/yt-dlp_web.Tests/SubtitleClipperTests.cs`.
- Tests (Docker fallback): 490 passed, 0 failed.
