# Review: queue-title-and-result-width

- **BLOCKER** `yt-dlp_web/yt-dlp_web/Services/ProgressParser.cs:12`, `yt-dlp_web/yt-dlp_web/Services/YtDlpArguments.cs:148-149`: `TitleTemplate` (`"title-progress:%(info.title)s"`) has no recognized yt-dlp `TYPES:` prefix, so yt-dlp defaults both `--progress-template` flags to `download:` and the second overwrites `ProgressParser.Template`, suppressing all `download-progress:` percent/speed/ETA lines (and `download-title:` only emits OSC console-title escapes when `--console-title` is set, which `AnsiRegex` does not strip).
  - Fix: Append `|%(info.title)s` to the end of `ProgressParser.Template` and parse with `Split('|', 6)` (or use `--print "before_dl:title-progress:%(info.title)s"` with `--no-simulate`) instead of a second `--progress-template`.
- **SHOULD-FIX** `docs/orchestration/reports/queue-title-and-result-width.md:5`: Report claims `--progress-template "download-title:title-progress:%(info.title)s"` and does not match `ProgressParser.TitleTemplate`; live yt-dlp check only verified `title-progress:` printed, missing that `download-progress:` was suppressed.
  - Fix: Remove or update the report after fixing the template and re-verifying both `title-progress:` and `download-progress:` with yt-dlp.
- **NIT** `yt-dlp_web/yt-dlp_web/Services/ProgressParser.cs:214`: `NormalizeTitle` runs `AnsiRegex.Replace` a second time on `clean[TitlePrefix.Length..]` which already had `AnsiRegex` stripped on line 41.
  - Fix: Drop the redundant `AnsiRegex.Replace` inside `NormalizeTitle`.

Verified OK: `DownloadJobRegistry.cs` (`TitleOnly` preserves `job.Progress` and `State`, `TryRetry` carries `Title`, all under `_gate`); `DownloadJobDisplay.cs` + `DownloadJobList.razor` + `DownloadProgressCard.razor` (fallback `file -> title -> url`, URL tooltip, Razor-encoded); `wwwroot/app.css` (`.arrive-reveal` `grid-template-columns: 100%` + `min-width: 0; max-width: 100%` preserves animations and other `.arrive-reveal` cards).
