# Review: fix/clip-range-end (3a2107a)

No blockers.

SHOULD-FIX
- `YtDlpArguments.cs:171`: `--no-embed-chapters` only added when `EmbedMetadata`. yt-dlp `__init__.py:590` sets `addchapters = True` for `addmetadata or sponsorblock_mark` when unset, so clip + SponsorBlock "mark" (metadata off) still embeds whole-video chapters, so the file runs full length again (the report's "Open" item). Fix: add `--no-embed-chapters` for every clip (or reject mark+clip in `Validate`); add a test.
- `DownloadService.cs:449-452` / `SubtitleClipper.cs:222`: only IO/UnauthorizedAccess are caught. A remote cue like `999999999:00:00.000` on a start-only clip throws `OverflowException` in `TimeSpan.FromSeconds`, which fails a finished download. Fix: wrap each `ClipFile` call in `catch (Exception)` and `_logger.LogWarning(..., "Download")`.
- `SubtitleClipper.cs:102-107`: only the timing line is shifted. YouTube auto-subs (`--write-auto-subs` is on for EmbedSubs + `en.*`) carry inline `<00:01:20.640><c>` word timestamps that keep whole-video times, which are invalid inside the shifted cue (WebVTT needs start < t < end; affects `<track>` karaoke styling). Fix: regex-shift (or strip) `<hh:mm:ss.mmm>` tags in cue text.

NIT
- `SubtitleClipper.cs:126`: settings split on `' '` only; a tab after the end time (valid WebVTT) fails the parse and drops the cue. Fix: `IndexOfAny([' ', '\t'])`.
- `SubtitleClipper.cs:223-224`: ms from `Math.Round`, seconds from `Math.Floor`, so `x.9996` prints `x.000` (1 s early). Only reachable with >3 fractional digits. Fix: `var ms = (long)Math.Round(seconds * 1000)` and derive h/m/s from it.
- `SubtitleClipper.cs:21,36`: `ReadAllText`/`WriteAllText` drops a UTF-8 BOM and replaces non-UTF-8 bytes with U+FFFD. yt-dlp-written subs are UTF-8, so low risk. Fix: keep the BOM when it was present.
- `.ass/.ssa/.sub/.lrc` have no `-->`, so they pass through unshifted (safe skip, but silently wrong timeline). Fix: only call `ClipFile` for `.vtt`/`.srt` and log a skip for the others.
- Clip + "Embed subs" now gives sidecar files with no UI hint. Fix: one-line note near the clip fields.
- `ClipFile` result is ignored and nothing is logged. Fix: log a warning when it returns false after a read or write failure.

Checked OK
- ArgumentList only, no new user values, `--` stays last, allow-lists untouched. Non-clip args unchanged (tests `Build_NoClip_*`). `--no-embed-chapters`/`--embed-metadata` are different dests, so order is irrelevant; `store_false` makes `addchapters` non-None and beats the implied True.
- Paths come from `DownloadOutputLocator.Find` (`Directory.GetFiles(downloadsPath)` + job token), so they stay in the downloads root with no traversal. Clipping runs once, after a successful exit and before results are built. Hours, ms, and cues crossing start/end are tested.
- Merge: `git merge-tree --write-tree origin/master origin/fix/clip-range-end` is clean (509c26e), with no conflicts; PR #39 only touches `DownloadProgressUpdate` in `DownloadService.cs`.
- Test gaps: clip+sponsor mark, the exception path, inline timestamps. Tests were not run on the merged tree.
