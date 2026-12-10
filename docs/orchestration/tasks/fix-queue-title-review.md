# Fix round 1: queue-title-and-result-width (branch fix/queue-title-and-result-width)

Review: D:/Git/yt-dlp_web/docs/orchestration/reports/review-queue-title-and-result-width.md. Lead confirmed the BLOCKER.

1. BLOCKER: `ProgressParser.TitleTemplate` has no valid yt-dlp type prefix, so both `--progress-template` values are the `download` type and the second replaces the first: percent/speed/ETA lines stop. Remove the second `--progress-template` (`YtDlpArguments.cs:148-149`). Carry the title in the single download template instead: append `|%(info.title)s` as the LAST field of `ProgressParser.Template`, and parse with a bounded split so a title containing `|` stays whole. Keep `TitleOnly`/registry behaviour as is (title updates without regressing progress). Update tests to match, including a title with `|` and `:`.
2. Real check, required: run the container/local yt-dlp with the exact args the app builds against a short public video and grep the output for `download-progress:`; show that percent lines appear AND carry the title. Put 2 sample lines in the report.
3. NIT: drop the redundant `AnsiRegex.Replace` in `NormalizeTitle` (`ProgressParser.cs:214`).
4. Fix the report so it states what the code really does.

Constraints: don't touch clip/`--download-sections` code. Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

Check: `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (Docker fallback in AGENTS.md).

Report: commit, push `origin HEAD:fix/queue-title-and-result-width`, update docs/orchestration/reports/queue-title-and-result-width.md (15 lines max) and end your turn with it. Report tersely.
