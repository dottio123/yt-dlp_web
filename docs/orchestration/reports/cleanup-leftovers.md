# cleanup-leftovers — DRH-255 + Windows UTF-8 / TitleOnly / sub-langs NITs
- DRH-255 prune: registry keeps pruned/cleared terminal snapshots 2 min (max 200); Home feeds them via DownloadNotifier to tracker `Observe(..., prunedTerminal)`, counting pending ids found there (two-tab probe test).
- DRH-255 queue msg: at cap with nothing queued/running -> "Finished downloads are still updating; try again."; active rows keep the Queue-full/Cancel text.
- DRH-255 click: `terminalSnapshots` (final snapshot) + `NotificationJobClick` resolver; pruned Failed -> ShowFailure (retained across refresh), still-listed Cancelled -> scroll to list, pruned Done -> History.
- UTF-8: `DownloadService.CreateProcessStartInfo` sets StandardOutput/ErrorEncoding=UTF8 + `PYTHONIOENCODING=utf-8`; Build adds `--encoding utf-8` (current yt-dlp accepts it).
- TitleOnly: property, registry branch and stale comment removed; title-with-progress and retry tests kept/rewritten.
- Subtitles: `en.*` replaced by explicit `EnglishSubLangs` en,en-orig,en-US,en-GB,en-AU,en-CA,en-NZ,en-IE,en-IN,en-SG,en-ZA,en-PH,en-001 (yt-dlp regex matching is case-insensitive, so regions can't be separated from translations by pattern); EmbedSubs auto-subs gate updated; "all" stays "all".
- Tests: Docker SDK 8 build 0 warnings; `dotnet test` 695 passed, 0 failed (new: two-tab prune, queue msg, pruned TTL/bound, tracker pruned batch/single, click resolver, UTF-8 psi, sub-lang keep/skip).
- Diff: 15 files changed, 531 insertions(+), 85 deletions(-) (incl. this report).
- Untested: live two-tab browser session, real notification clicks, Windows/IIS mojibake, live YouTube 429. Branch `chore/cleanup-leftovers`.
