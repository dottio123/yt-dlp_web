# Review round 2: queue-title-and-result-width

No blockers. Round 1 BLOCKER fixed (d1e52a4).

- **NIT** `yt-dlp_web/yt-dlp_web/Services/DownloadService.cs:12-14`, `Services/DownloadJobRegistry.cs:85`: `TitleOnly` is now dead. Nothing in production sets it; only `DownloadJobRegistryTests.cs:215` does. The comment "The title line repeats on every progress tick" describes the removed second template.
  - Fix: drop `TitleOnly`, its registry branch and the test's title-only call; keep the title/retry asserts.
- **NIT** `Components/Home/DownloadProgressCard.razor:12-15`: the title block is unreachable because `Home.razor` never renders `DownloadProgressCard` (the implementer's report says so too).
  - Fix: remove it, or leave it and note that it is unused.
- **NIT (unverified, Windows/IIS only)** `Services/DownloadService.cs` ~L246 `ProcessStartInfo`: no `StandardOutputEncoding` and no `--encoding utf-8`. On Windows, non-ASCII titles (CJK, emoji) may show as mojibake. The Linux container is fine: UTF-8 confirmed live.
  - Fix: set `StandardOutputEncoding`/`StandardErrorEncoding = Encoding.UTF8` and pass `PYTHONIOENCODING=utf-8`.
- **NIT** `tests/yt-dlp_web.Tests/DownloadCookieTests.cs:506,538`: fixtures now print `Fixture Title`, but no service-level test checks that the job or registry gets the title.
  - Fix: assert `Title == "Fixture Title"` on the job snapshot in one existing fake-yt-dlp test.

Verified OK:
- Template: exactly one `--progress-template` (`YtDlpArguments.cs:146-147`, test `Build_RequestsTitleAndProgressInOneTemplate`), with the title as the last field.
- Parsing: `Split('|', 6)` keeps titles that contain `|`. Fields 0-4 are parsed by the same code. `NA` and empty titles give null. The title is captured before the emit throttle, so throttled lines still record it, and it is attached to later stage lines (`[Merger]` test).
- Live yt-dlp 2026.12.06 (Docker, `file://`, the exact flags) prints `download-progress: 54.0%|  12.96KiB|       N/A|   4.82MiB/s|00:00|Artist： Part 1 | Part 2 日本語 🎵`. Percent lines flow and the title is whole.
- Nothing else parses the template: the only `download-progress`/`Split('|'` hits are `ProgressParser` and the test fixtures. The `Split('|')` calls in `DownloadCookieTests.cs` parse the fake's invocation log, not progress.
- Registry: the title update is inside `_gate` and checked against terminal state. It sets only when non-blank, so it never clears or regresses `Progress`/`State`. `TryRetry` copies `Title`. `Limit` caps it at 500 (the parser caps at 300).
- Display: file name -> title -> URL -> `Download`, and the tooltip is the URL. Razor encodes `@title`/`title="@tooltip"`.
- CSS: `grid-template-columns: 100%` leaves `revealOpen` (which animates rows) and the reduced-motion override (`app.css:2124`) intact. The other `.arrive-reveal` users (CookieUpload, ErrorCard, ResultCard, Home, Cookies) just get one full-width column.
- Tests: 428 passed, 0 failed (`dotnet test` in `sdk:8.0-alpine` on the branch tree).
