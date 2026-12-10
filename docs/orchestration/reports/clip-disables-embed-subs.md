# clip-disables-embed-subs

- Clip on: Embed subtitles checkbox disabled + unchecked, Subtitle Languages disabled, clip hint now "Subtitles can't be embedded in clips."
- Rule in `DownloadOptionsState`: `IsClipping`, `EmbedSubsChecked`, `RequestsEmbedSubs(allowClip)`; Home `BuildRequest` sends `EmbedSubs=false` when a clip applies. User's saved choice untouched.
- Files: `Components/Home/DownloadOptionsState.cs`, `Components/Home/DownloadOptionsPanel.razor`, `Components/Pages/Home.razor`, new `tests/yt-dlp_web.Tests/DownloadOptionsStateTests.cs`.
- Tests: `dotnet test` via Docker fallback: 489 passed, 1 pre-existing CRLF failure `SubtitleClipperTests.Clip_ShiftsCuesToClipStartAndDropsOutsideCues` (Windows checkout literals); `--filter DownloadOptionsStateTests`: 6/6 pass.
