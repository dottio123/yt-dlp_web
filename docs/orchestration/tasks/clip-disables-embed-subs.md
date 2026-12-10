# Task clip-disables-embed-subs: grey out Embed subtitles while clipping is on

User request (2026-12-10): when the clip range is turned on, the "Embed subtitles" option is greyed out (disabled), since clips can't embed subtitles.

## Scope
- `Components/Home/DownloadOptionsPanel.razor`, `Components/Home/DownloadOptionsState.cs` (and Home.razor only if state lives there).
- While clip is on: Embed subtitles checkbox disabled and shown unchecked, with the subtitle language field disabled too; a short hint replaces the current one-line clip hint about sidecar subtitles: "Subtitles can't be embedded in clips." Turning clip off restores the user's previous Embed subtitles choice.
- The request sent to the server has `EmbedSubs = false` whenever clip is on (so no sidecar subtitles are written for clips from the UI). Leave the server-side `SubtitleClipper` code as is (API callers).
- Saved/remembered options (if the panel persists them) must not lose the user's Embed subtitles choice because clip was on.
- Existing CSS variables and disabled styles; dark and light themes.

## Not in scope
- Server args, `SubtitleClipper`, notifications, `en.*` languages.

## Constraints
- Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'` (plain `bash` starts WSL).
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
- No screenshots.

## Check
`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (Docker fallback in AGENTS.md) with a unit test for the state rule (clip on -> EmbedSubs sent false; clip off -> previous choice back), if the rule lives in C#.

## Report
Work on branch `fix/clip-disables-embed-subs`, commit, push `origin HEAD:fix/clip-disables-embed-subs`. Write docs/orchestration/reports/clip-disables-embed-subs.md (10 lines max: changes, diff stat, tests) and end your turn with that same report. Report tersely: fragments, no filler; keep code, paths, commands and numbers verbatim.
