# Clean code wave 2 — Package 1: Download capacity and file discovery

Branch `chore/clean-download-capacity` from `master` (`d11b5c0`). Scope is
Package 1 of `docs/orchestration/designs/clean-code-plan-v2.md` only, touching
only the six files that package lists. No new features, no UI layout changes.
`History.razor` / `HistoryPresentation.cs` untouched. Each finding was
re-checked against current master (post PRs #58–#60) before editing.

## Findings

### 1. `DownloadService.cs` — checkout wait consumed a permit (behaviour change) — done

Was: permit acquired, `IsAcquired` ("Starting download process...") emitted and
the job token registered, then the request waited in `CheckoutAsync` for the
same browser's previous checkout to drain — holding a permit while no process
could start.

Now, in `DownloadAsync`:

- Cookies are checked out **before** the permit wait (`CheckoutAsync` with the
  caller/timeout-linked token, so cancellation/timeout attribution while
  waiting for checkout is unchanged). A same-browser request blocked on
  checkout therefore consumes no permit and emits no acquired progress.
- The attempt token linked to `checkout.Revoked` is created right after
  checkout (when checkout is non-null) **before** the permit wait, so revoking
  the cookies (deletion) cancels the permit wait and returns
  "Download cancelled because your cookies were deleted." (the message the
  running-process path already used; revocation takes precedence over
  caller/timeout when both fire, as before).
- The saturated "Waiting for another download to finish..." progress is emitted
  after checkout, immediately before the permit wait, as before relative to
  the wait.
- `IsAcquired` progress, job-token generation/registration, "Using your
  cookies" and the http→https upgrade now happen only after the permit is
  acquired, in their previous relative order, immediately before
  `RunAttemptAsync`. `permitToken.ThrowIfCancellationRequested()` after the
  wait guards the unlimited-limiter case, whose `WaitAsync` ignores the token,
  and the revoke-after-grant race.
- The permit is released only when `permitAcquired` is true. Cancellation or
  revocation while waiting for checkout/permit releases nothing (previously
  the post-wait `finally` released unconditionally; it now cannot
  over-release `SemaphoreSlim`).
- Quarantine is preserved: the same checkout object is passed to
  `RunAttemptAsync`; its `QuarantineUntil(termination)` path still defers
  check-in and token unregistration. Checkout/attempt-token disposal moved to
  the `finally` (attempt token first, then checkout, then permit release), so
  early returns from checkout/permit waits still drain a pending cookie
  deletion. Caller-cancellation vs timeout attribution still flows through the
  existing `cancellationReason` outer catch.

Tests added in `DownloadCookieTests.cs` (POSIX fake yt-dlp extended with a
`checkout-block` mode: holds only URLs containing `hold=1`, succeeds instantly
otherwise; `TwoPermits()` helper):

- `BlockedSameBrowserCheckoutDoesNotConsumePermitWhileCookieFreeRuns` — first
  cookie download holds its checkout+permit in a held process; a second
  same-browser request stays blocked with no `IsAcquired` and no process
  started while a cookie-free request completes on the second permit; after
  release the blocked request acquires (single `IsAcquired`), runs with
  cookies, and the limiter is unsaturated with no active tokens.
- `CancellingCheckoutWaitReleasesCheckoutWithoutConsumingPermit` — caller
  cancellation while blocked on the first download's checkout returns
  "Download cancelled", no `IsAcquired`, no process; both permits provably
  reusable afterwards (two external acquires saturate).
- `DeletingCookiesWhileWaitingForPermitCancelsWithoutStartingProcess` — with
  the sole permit held externally, a checked-out request waiting for the
  permit is revoked by cookie deletion: cookies-deleted message, deletion
  completes, no process trace, permit reusable by a following download.
- `CancellingPermitWaitWithCookiesHeldPreservesAttribution` (×2) — caller
  cancellation and timeout (`ManualTimeoutClock`) while holding a checkout and
  waiting for the permit return "Download cancelled" / "Download timed out
  after 180 minutes" with `TimedOut` set accordingly; a following same-browser
  download still runs with cookies (checkout was disposed/check-in completed).

### 2. `DownloadOutputLocator.cs` — single enumeration, retain newest — done

Was: `Directory.GetFiles` array, materialised match list, three rescans and
two descending sorts to take the first media/thumbnail.

Now: one `Directory.EnumerateFiles` pass. Non-matching and partial files are
skipped with the same predicates (`_{token}.` ordinal contains on the file
name, `MediaFileTypes.IsPartial`). Subtitles are collected and sorted by file
name (ordinal) exactly as before — the only sort left. Images and other media
retain the newest by `LastWriteTimeUtc` as found; replacement requires a
strictly greater time, so a tie keeps the first file enumerated, matching the
previous stable descending sort's first entry. Missing/blank directory guard
unchanged.

Tests added in `DownloadOutputLocatorTests.cs`:
`Find_ReturnsNewestMediaAndThumbnailAndSortsSubtitlesByName` (newest media and
newest thumbnail win over older counterparts, a newest `.part` is excluded,
subtitles sorted by name) and `Find_MissingDirectory_ReturnsNullMedia`.
Existing token/partial/other-job tests unchanged and green.

### 3. `MediaPreviewService.cs` — recheck cache after admission — done; test-attribute sub-item already fixed (skipped)

Was: cache checked once before `_slots.WaitAsync`; a request queued for a slot
launched a second process even if the request ahead populated the same
browser-scoped cache key meanwhile.

Now the same `(url, browserId)` key is rechecked (a) immediately after slot
admission, before checkout, and (b) after checkout, before process launch.
Key, 10-minute TTL and cancellation semantics untouched; a hit returns the
cached preview and releases the slot/checkout with no process.

Test added in `MediaPreviewTests.cs`:
`QueuedRequestRechecksCacheAfterSlotAdmission` — three concurrent previews
hold all slots in a held fake process (trace-counted); a fourth same-key
request queues; after release all four return the preview but the trace shows
exactly 3 processes.

Sub-item "use the existing Unix fact attribute in
`MediaPreviewTests.cs:10`": **skipped — already fixed.** Current master already
uses `[UnixProcessFact]` there (landed in clean pkg 5+6, PR #58–#60 range), so
the POSIX fixture already reports Skipped on Windows.

## Diff stat (code changes, excluding this report)

```
 tests/yt-dlp_web.Tests/DownloadCookieTests.cs      | 182 +++++++++++++++++++++
 .../yt-dlp_web.Tests/DownloadOutputLocatorTests.cs |  38 +++++
 tests/yt-dlp_web.Tests/MediaPreviewTests.cs        |  34 ++++
 .../yt-dlp_web/Services/DownloadOutputLocator.cs   |  54 ++++--
 yt-dlp_web/yt-dlp_web/Services/DownloadService.cs  | 109 +++++++-----
 .../yt-dlp_web/Services/MediaPreviewService.cs     |   5 +
 6 files changed, 360 insertions(+), 62 deletions(-)
```

## Verification

Docker SDK 8 fallback from AGENTS.md (csproj built directly in
`mcr.microsoft.com/dotnet/sdk:8.0-alpine`, repo mounted read-only):

- Relevant classes before changes: **50 passed, 0 failed**
  (`DownloadCookieTests|DownloadOutputLocatorTests|MediaPreviewTests`).
- Relevant classes after changes: **58 passed, 0 failed** (+8 new cases:
  5 cookie/checkout cases counting the 2-case theory, 2 locator, 1 preview).
- Full suite after changes: **722 passed, 0 failed, 0 skipped.**
- The 7 new concurrency/locator cases were also run 5× consecutively
  (`--no-build`): 7 passed each run, no flakes observed.
- Not run: Windows-local test execution (per task rules the Docker fallback
  is the test route); the POSIX-process tests skip on Windows by design.
