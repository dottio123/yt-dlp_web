# Packages 5 and 6 review — FIX FIRST

Reviewed `e01c167` against `master` (`ae8a3d9`). The branch introduces six files' worth of changes from the shared base (`da61d8a`) and merges cleanly over Package 4.

- **SHOULD** — `tests/yt-dlp_web.Tests/DownloadStoreTests.cs:175` — `SymlinkFact` skips all Windows runs. On this Windows host, the fixture's exact `File.CreateSymbolicLink` call created a readable link in the temp directory. Gate on symlink capability so supported Windows runners exercise the assertions. Skip known unsupported cases and let unexpected fixture errors fail.
- **SHOULD** — `yt-dlp_web/yt-dlp_web/wwwroot/app.css:2375` — Removing the dead `:not()` clauses drops the reduced-motion reset from specificity `0,4,0` to `0,2,0`. The later important shorthand at line 2387 now wins on `.collapsible-reveal.is-open` and `.sidebar-collapse.is-collapsed`, changing opacity transitions from 0.01 ms to 120 ms in both themes. Preserve the previous cascade for these live states.
- Removed classes and keyframes have no live consumers in Razor, scoped CSS, C# or wwwroot JS, including dynamic class construction. The progress classes were confined to `Components/Home/DownloadProgressCard.razor`, which had no callers.
- At `wwwroot/app.css:2520`, mobile `.history-search` retains `flex: none`, `width: 100%`, `min-height: 44px` and specificity `0,1,0` at `max-width: 575.98px` in both themes. The select still has its own 44 px minimum.
- `Components/AboutModal.razor:44` applies `active` to the Changelog tab around the badge at line 46. The retained rule at `wwwroot/app.css:2145` is live.
- `tests/yt-dlp_web.Tests/MediaPreviewTests.cs:10` correctly uses the existing Windows skip for the POSIX shell fixture. Setup errors propagate when the test runs. The dropped feedback test asserted only the two-second duration field, and all four label cases remain.
- Verified with Docker SDK 8 Alpine on the pinned commit. 681 passed, 0 failed, 0 skipped. Windows xUnit and rendered theme checks were untested.
