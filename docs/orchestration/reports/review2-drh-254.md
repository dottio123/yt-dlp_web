# DRH-254 review, round 2 (015def4..2d1f2ec)

Both round 1 BLOCKERS are fixed. The new toggle persistence adds 1 new BLOCKER on Home. Docker SDK 8: 504/504 tests passed. `merge-tree` with origin/master 7dffbec has 1 conflict in `tests/yt-dlp_web.Tests/DownloadOptionsStateTests.cs`. Both sides added tests after line 56, so keep both.

**Round 1 BLOCKER 1 (fixed).** `Cookies.razor:98` → `ArmDeleteConfirm` only arms. `:96` → `ConfirmDeleteCookies` deletes only through `TryConfirm`, which needs an existing, unexpired arm. Blazor sends a queued click to the old handler id, which is still `ArmDeleteConfirm`. So no number of clicks on the original button can delete. Tests cover repeated arms, confirm without an arm, and confirm at and after the window ends.

**Round 1 BLOCKER 2 (fixed, but see below).** Home now saves `UseCookies` in `ytDownloadOptions` (`Home.razor:644`, `:765`) and restores it (`:422`). `Cookies.razor:171` reads the same key, so the two pages agree.

**BLOCKER.** `Home.razor:422-423` restores a saved `UseCookies=true` even when this browser has no cookies. Every `SaveOptions` call writes the current value (option changes, download start, `:590`). So a user who once had cookies saves `true`. When the cookies are deleted on this page, or expire after the 24 h idle default, Home loads with Use cookies on and no cookies. `CanStartDownload` (`:661`) then disables Download. If the options panel is collapsed, nothing on screen says why.
- Fix: `useCookies = savedUseCookies && cookieStatus is not null;` on Home, and in `CookieDeleteConfirm.HomeUseCookiesOn` return `hasStoredCookies && (saved ?? true)`.

**SHOULD-FIX.** `Home.razor:644` also saves `UseCookies=false` for a browser that has no cookies and never touched the toggle. Changing any option is enough. After that, uploading cookies leaves Home Off, where before this branch it turned on by itself. Cookies says Off, so the two pages agree, but the default has changed without anyone choosing it.
- Fix: add a `useCookiesTouched` flag like `keepRunningTouched`. Save `UseCookies` only after the user flips the toggle or the sign-in path turns it on (`null` otherwise). Skip the restore at `:422` when the flag is set, which also closes the race between loading and the user toggling.

**NIT.** `Cookies.razor:78` reads "Use cookies On — Home will send this browser's cookies" when no cookies are stored and the saved value is true. The BLOCKER fix above clears this too.

Not tested: a live browser run (queued double-click, 390 px layout). This is a code-only check.
