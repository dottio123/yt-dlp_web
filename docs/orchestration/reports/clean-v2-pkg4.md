# Clean code wave 2, Package 4 — Home state and page responsibilities

Branch `chore/clean-home` from `master` (`d11b5c0`). Plan:
`docs/orchestration/designs/clean-code-plan-v2.md` Package 4 only. No new
features, no UI layout changes. `History.razor` / `HistoryPresentation.cs`
untouched. All five findings were re-checked against current master first;
none was already fixed by PRs #58–#60 / DRH-255, so none was skipped.
(`DownloadResultCard.razor` needed no edit: its `ThumbFullUrl` parameter is
the retained active-link surface.)

## Finding 1 — `localRequests` copied/moved/pruned with no consumer — done

- Removed the `localRequests` dictionary, its prune loop in `ApplySnapshot`,
  the `CloneRequest` copy stored in `SubmitRequests`, and the move logic in
  both retry paths. Verified first: the dictionary was only written, moved
  between ids on retry, and pruned — never read for any decision; the job
  runner keeps the authoritative request copy.
- Shared the accepted-retry bookkeeping between cookie retry
  (`CookiesSubmitted`) and ordinary retry (`TryRetryJob`) as
  `TrackRetryReplacement(failedId, replacementId)`: `localJobIds.Add`,
  batch-membership move, `notificationTracker.ReplaceJob` and
  `runProgressTracker.ReplaceJob`, always before `RefreshJobs()`.
  Caller-specific behaviour is unchanged: cookie retry keeps its guards and
  "already cleared or retried" summary; ordinary retry keeps clearing the
  error card fields on success.

## Finding 2 — redundant thumbnail fields — done

- Removed `thumbUrl` (written, never read) and the `thumbFileName` field
  (only used to build the attachment URL). `thumbFileName` is now a local in
  `ShowResult`; `thumbFullUrl` is retained for the Thumbnail link in
  `DownloadResultCard`. URL encoding and the `"thumbnail"` fallback are
  unchanged; `ClearResultCard` no longer clears the removed fields.

## Finding 3 — render/preview/submit each split and validate the input — done

- `DownloadUrlList.Analyze(value)` parses once and derives URLs, count label
  and batch error together, via new list overloads
  `CountLabel(IReadOnlyList<string>)` / `Error(IReadOnlyList<string>)`. The
  string overloads delegate to them, so existing callers/tests are unchanged.
- Home caches the derivation (`parsedUrls` / `urlCountLabel` / `urlError`),
  refreshed by `RefreshUrlState()` at every `videoUrl` change: `UrlChanged`
  (the `@bind:after` hook, which the paste path also goes through),
  `ClearUrl`, and the share prefill in first render. `NormalizedUrls`,
  `UrlCountLabel` and `UrlError` now read the cache instead of re-parsing on
  every access. Over-limit and malformed-line messages are byte-identical.

## Finding 4 — persisted-option normalization interleaved with interactive state — done

- Pure normalization moved into `DownloadOptionsState`:
  - `CopyPersistedValuesFrom(saved)` copies persisted fields with the same
    allow-lists as before (`YtDlpArguments.AudioFormats` /
    `SubtitleLanguages` — Home's duplicate arrays are deleted — quality and
    SponsorBlock-mode patterns, known-category filter preserving saved
    order, null category list keeps the current categories). Clip bounds,
    `KeepRunning` and `UseCookies` are deliberately not copied.
  - `ToPersistedState(quality, keepRunning, useCookies)` builds the saved
    snapshot with categories in canonical allow-list order (a null-category
    guard was added; unreachable in current flows).
- Touched-field precedence stays in Home: `keepRunningTouched`,
  `useCookiesTouched` / `loadedUseCookies` (load and
  `CookieDeleteConfirm.UseCookiesToSave`) and `rememberedQuality` are still
  resolved in `LoadSavedOptionsAsync` / `SaveOptions` and passed in.
  Clip bounds remain unpersisted, as before.

## Finding 5 — long render hook; `toggleOptions` naming — done

- `OnAfterRenderAsync` is now a dispatch only. First render goes to
  `InitializeFirstRenderAsync` (queue-refresh creation, `LoadSavedOptionsAsync`,
  share prefill, runner open/refresh/start, `BindUrlBoxShortcutsAsync`,
  then `StateHasChanged` / auto-grow / syncs). Later renders keep the exact
  order: terminal acknowledgement (`MarkObservedTerminalJobs`) first, then
  `SyncPasteButtonBindingAsync`, the URL-grow flag,
  `HandlePendingScrollsAsync`, then the unload/title syncs.
- The three identical scroll try/catch blocks share `ScrollToElementAsync`;
  `FocusUrlBoxAsync` keeps its combined try with the disposed check between
  scroll and focus. The bind helpers return `bool` to encode the old early
  returns (disposed-mid-bind teardown included; the paste-bind catch still
  falls through to the remaining post-render steps, as before).
- `toggleOptions` renamed to `ToggleOptions` (method and markup).

## Tests

Docker SDK 8 fallback (`dotnet test` on the csproj), before and after:

- Baseline on `master`: **714 passed**.
- After: **730 passed, 0 failed** (714 existing untouched + 16 new).
  - `DownloadUrlListTests`: `Analyze` derives URLs/count/error together
    (matches the string helpers), over-limit label+error, whitespace
    normalization.
  - `DownloadOptionsStateTests`: invalid allow-listed values fall back,
    valid values kept, JSON-null older payloads fall back and keep current
    categories, unknown categories filtered in saved order, clip/
    keep-running/use-cookies not copied, `ToPersistedState` quality/
    keep-running/use-cookies pass-through, canonical category order,
    clip bounds not persisted.
- Home-private paths changed by findings 1, 2 and 5 (retry tracking,
  thumbnail locals, render-hook split) have no unit harness in this suite
  (no bUnit); they are covered by compilation plus the full existing suite,
  and the disposal/order preservation was diff-reviewed line by line.

## Diff stat (code + tests, excluding this report)

```
 tests/yt-dlp_web.Tests/DownloadOptionsStateTests.cs  | 149 ++++++++
 tests/yt-dlp_web.Tests/DownloadUrlListTests.cs       |  43 +++
 .../Components/Home/DownloadOptionsState.cs          |  61 +++
 .../yt-dlp_web/Components/Home/DownloadUrlList.cs    |  25 +-
 yt-dlp_web/yt-dlp_web/Components/Pages/Home.razor    | 424 ++++++++++-----------
 5 files changed, 472 insertions(+), 230 deletions(-)
```
