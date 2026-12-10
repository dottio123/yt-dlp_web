# Clean code wave 2 — Package 1: Download capacity and file discovery

Branch `chore/clean-download-capacity` from `master` (`d11b5c0`). Scope is
Package 1 of `docs/orchestration/designs/clean-code-plan-v2.md` only, touching
only the six files that package lists. No new features, no UI layout changes.
`History.razor` / `HistoryPresentation.cs` untouched. Each finding was
re-checked against current master (post PRs #58–#60) before editing.

**Review-fix update:** Codex review `review-clean-v2-pkg1.md` flagged the
Finding 1 reorder as FIX FIRST (a throwing synchronous cookie check-in in the
shared `finally` skipped token unregistration and permit release; queued
downloads holding the browser jar starved same-browser previews of cookies;
the whole same-browser backlog joining the checkout waiter's race). Per the
coordinator decision, the ordering change is reverted: `DownloadService.cs`
(and `CookieStore.cs`, never touched) are now identical to base master.
Findings 2 and 3 are retained, as they do not depend on the reorder.

## Findings

### 1. `DownloadService.cs` — checkout wait consumed a permit (behaviour change) — reverted per review

Originally implemented as planned (checkout before permit), then **reverted
to master's behaviour** after review: permit first (`WaitAsync` on the
caller/timeout-linked token, saturated "Waiting…" progress before it), then
job-token registration and checkout inside the nested try, with master's
nested cleanup — `using var checkout` / `using var attemptCts` inside the
try whose `finally` unregisters the active token and releases the permit.
Because the `using` disposal runs inside that outer `finally`'s protection,
a throwing check-in still releases the permit (see test below), quarantined
checkouts (`QuarantineUntil`) keep their deferred check-in/unregistration,
and cancellation attribution (caller vs timeout vs cookie revocation) is
exactly master's. `git diff d11b5c0` for `DownloadService.cs` and
`CookieStore.cs` is empty.

Tests in `DownloadCookieTests.cs` (POSIX fake yt-dlp `checkout-block` mode:
holds only URLs containing `hold=1`, succeeds instantly otherwise;
`TwoPermits()` helper):

- `ThrowingCookieCheckInStillReleasesPermit` (added per the review) — a fake
  `ICookieStore` whose checkout's check-in throws `InvalidOperationException`
  on dispose: the download surfaces that failure after a successful process
  run, the active token is unregistered, the single permit is unsaturated and
  immediately re-acquirable. This is the BLOCKER regression test; it fails
  against the reordered shared-`finally` cleanup.
- `CancellingCheckoutWaitReleasesPermit` — caller cancellation while waiting
  for the first same-browser download's checkout returns "Download
  cancelled", starts no second process, and both permits are provably
  reusable afterwards (two external acquires saturate).
- `CancellingPermitWaitPreservesAttribution` (×2) — caller cancellation and
  timeout (`ManualTimeoutClock`) during the permit wait return
  "Download cancelled" / "Download timed out after 180 minutes" with
  `TimedOut` set accordingly, no process started, and a following
  same-browser download still runs with cookies.
- Removed with the revert (they asserted the reordered behaviour):
  `BlockedSameBrowserCheckoutDoesNotConsumePermitWhileCookieFreeRuns` and
  `DeletingCookiesWhileWaitingForPermitCancelsWithoutStartingProcess`.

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
cached preview and releases the slot/checkout with no process. These rechecks
do not depend on the Finding 1 ordering and are retained (the review also
noted they preserve key/TTL and unwind slot and checkout on hits).

Test added in `MediaPreviewTests.cs`:
`QueuedRequestRechecksCacheAfterSlotAdmission` — three concurrent previews
hold all slots in a held fake process (trace-counted); a fourth same-key
request queues; after release all four return the preview but the trace shows
exactly 3 processes.

Sub-item "use the existing Unix fact attribute in
`MediaPreviewTests.cs:10`": **skipped — already fixed.** Current master already
uses `[UnixProcessFact]` there (landed in clean pkg 5+6, PR #58–#60 range), so
the POSIX fixture already reports Skipped on Windows.

## Diff stat (code changes vs base master, excluding this report)

`DownloadService.cs` and `CookieStore.cs` have no diff vs base master after
the revert.

```
 tests/yt-dlp_web.Tests/DownloadCookieTests.cs      | 147 ++++++++++++++++++++-
 tests/yt-dlp_web.Tests/DownloadOutputLocatorTests.cs |  38 +++++
 tests/yt-dlp_web.Tests/MediaPreviewTests.cs        |  34 ++++
 .../yt-dlp_web/Services/DownloadOutputLocator.cs   |  54 ++++--
 .../yt-dlp_web/Services/MediaPreviewService.cs     |   5 +
 5 files changed, 257 insertions(+), 21 deletions(-)
```

## Verification

Docker SDK 8 fallback from AGENTS.md (csproj built directly in
`mcr.microsoft.com/dotnet/sdk:8.0-alpine`, repo mounted read-only):

- Relevant classes before changes: **50 passed, 0 failed**
  (`DownloadCookieTests|DownloadOutputLocatorTests|MediaPreviewTests`).
- Relevant classes after the review fix: **57 passed, 0 failed** (+7 new cases
  over baseline: 4 cookie/checkout cases counting the 2-case attribution
  theory, 2 locator, 1 preview; the 2 reorder-only tests were removed).
- Full suite after the review fix: **721 passed, 0 failed, 0 skipped.**
- The new checkout/permit cases (`ThrowingCookieCheckInStillReleasesPermit`,
  `CancellingCheckoutWaitReleasesPermit`, `CancellingPermitWaitPreservesAttribution`)
  were also run 5× consecutively (`--no-build`): 4 passed each run.
- Not run: Windows-local test execution (per task rules the Docker fallback
  is the test route); the POSIX-process tests skip on Windows by design.
