# Clean code Package 2 — History rendering and delete feedback

Branch `chore/clean-history` (from `master`), code commits `e40bfdb`
("chore: clean History rendering and delete feedback"), review fixes
`ddfd5ea` and `f19bccb` (round 2). Only the files the
package lists were touched, plus this report. No new features, no UI layout
changes; the only behaviour change is the one the plan marks (finding 3).

## Findings

1. **Repeated filter/sort and ZIP-token rebuilds** (`History.razor:486,615`,
   `HistoryPresentation.cs:199`) — done.
   `filteredGroups` is now a materialized field rebuilt once in
   `RecomputeVisibleGroups()` on refresh (`RefreshList`) and on filter changes
   (`OnFilterChanged`, wired to the search input, sort and type selects via
   `@bind:after`, and reused by `ClearSearch`/`ResetFilters`). Selected visible
   groups, count and ZIP tokens are derived once per selection/visible-set change
   in `RecomputeSelection()` via the new
   `HistoryPresentation.SelectedVisibleGroups` + existing `ZipTokensFor`;
   `isZipOverLimit` is cached with them (ZIP cap semantics unchanged), and the
   header `totalSize` is recomputed on refresh instead of summing per render.
   Hidden selections stay in `selectedGroupKeys` and are excluded from the
   count/tokens; refresh still prunes keys for groups that no longer exist;
   `Filter` itself is unchanged, so sort order/ties are identical. The live
   region, toolbar, header and rows now read fields only.

2. **Expanded-file markup rebuilt siblings and badges per row**
   (`History.razor:323,335`, `HistoryPresentation.cs:120`) — done.
   The file table moved verbatim (same classes, icons/SVG paths, titles and
   mobile actions) into new `Components/History/HistoryFileTable.razor` with
   typed `EventCallback<DownloadFileInfo>` `OnPlay`/`OnDelete` parameters
   (the parent binds `PlayMedia` and `file => RequestDeleteFile(group, file)`).
   New `HistoryPresentation.FileRows(group)` builds the sibling badges/labels
   once per group and returns `HistoryFileRow(File, Badges, Label)` with the
   label joined from those same badges (used for the badge tooltip and the
   play/download/delete accessible names); the collision/format-discriminator
   rule matches the existing `FileBadges(fileName, groupFileNames)`.
   `FormatFileSize` moved verbatim to `HistoryPresentation` so the component
   and page share it.

3. **Duplicated named-delete loops; refresh error beside a success that wins
   focus** (`History.razor:653,743,780,843`) — done, **behaviour change** as
   marked. Group, selected and single-file deletes now share
   `DeleteNamedFiles(names)` (returns undeleted names; a thrown `Store.Delete`
   still reaches the caller's catch with its original message, and partial
   failures are preserved) and finish through `ApplyDeleteOutcome`, which reads
   the outcome `RefreshList()` now returns (`bool`; on failure it still sets
   `actionError`). `HistoryPresentation.DeleteOutcome` reports a success status
   when every targeted file was removed, reports the refresh error alongside
   that success, and — when a named delete failed — shows only the failed file
   names with any refresh error dropped, exactly as on master (see the review
   fix below). Delete
   All goes through the same outcome path. Confirm-time snapshots (titles,
   counts, file names), the per-delete error wording, selection clearing for
   selected deletes, and `DeleteAll`'s bulk call are unchanged.
   `HistoryPresentation.DeleteFocusTarget` focuses the error callout
   (new `@ref`/`tabindex="-1"` on it) only in the marked case — error and
   success both present — while success-only still focuses the status callout
   and error-only/neither still fall back to the search box. That focus is
   sequenced on the dialog's awaited close (`ConfirmDialog.CloseAsync`), so
   it lands only after the confirm dialog has closed (see the review fix
   below).

4. **Custom reference-equality comparer** (`History.razor:455,966`) — done.
   All four sites now use
   `System.Collections.Generic.ReferenceEqualityComparer.Instance` (the
   `ToDictionary` call takes explicit type arguments so inference picks
   `DownloadGroup`), the nested comparer class is removed, and the now-unused
   `System.Runtime.CompilerServices` using is gone. Probe/expansion state stays
   scoped to the current group instances.

## Review fixes (Codex review-clean-pkg2; commits `ddfd5ea`, `f19bccb`)

- **BLOCKER — error focus raced the dialog close.** Focusing the error in the
  `OnAfterRenderAsync` pass that closes the native confirm dialog could fail
  (focus outside an open modal) and was then overridden when the close
  restored focus to its still-present opener (the row survives a failed
  refresh). Round 2 found the first fix's render-pass staging racy (an earlier
  probe render could advance the stage before the dialog closed), so it was
  replaced with an explicit sequence (`f19bccb`): `ConfirmDialog.CloseAsync()`
  owns the close interop (`ytDialog.close` — modal closed, opener focus
  restored) and completes only when it finishes; the render-driven close path
  and `DisposeAsync` reuse it, leaving other callers unchanged. In the
  success+refresh-error case `ConfirmDeleteAsync` awaits `CloseAsync()` first
  and only then pends the error focus for the next render, so the error
  callout is focused after the dialog closed and keeps final focus — for any
  interleaving of renders, because the pending flag is set strictly after the
  awaited close completes. `HistoryErrorFocusStage`/`AdvanceErrorFocus` were
  removed. Covered by `ConfirmDialogCloseTests`: a gated fake `IJSRuntime`
  pins that `CloseAsync` does not complete while the close interop is in
  flight, and that a second close does not re-invoke it (so opener focus
  cannot be restored again afterwards). (No browser focus run was made; per
  task rules, no screenshots/Live pages.)
- **SHOULD — double-failure wording.** `DeleteOutcome` no longer combines a
  named-delete failure with a refresh failure: that case shows only the failed
  file names, as on master. Only "removals succeeded, refresh failed" reports
  both messages (the marked behaviour change). Covered by
  `DeleteOutcome_DeleteAndRefreshFailuresShowOnlyDeleteFailure`.

Fix diff stats are in each commit (`ddfd5ea` then `f19bccb` on top of
`e40bfdb`); the first fix's stat was:

```
 tests/yt-dlp_web.Tests/HistoryPresentationTests.cs | 54 +++++++++++++++++++++-
 .../yt-dlp_web/Components/Pages/History.razor      | 27 ++++++++---
 .../yt-dlp_web/Services/HistoryPresentation.cs     | 41 ++++++++++++----
 3 files changed, 104 insertions(+), 18 deletions(-)
```

## Diff stat (`e40bfdb`)

```
 tests/yt-dlp_web.Tests/HistoryPresentationTests.cs | 137 +++++++++
 .../Components/History/HistoryFileTable.razor      | 116 ++++++++
 .../yt-dlp_web/Components/Pages/History.razor      | 322 +++++++++------------
 .../yt-dlp_web/Services/HistoryPresentation.cs     |  97 +++++++
 4 files changed, 488 insertions(+), 184 deletions(-)
```

## Tests

18 new test cases (12 facts across `HistoryPresentationTests` and
`ConfirmDialogCloseTests` + a 6-case theory in `HistoryPresentationTests`):
`GroupKey`,
`SelectedVisibleGroups` (visible order, hidden excluded, ZIP tokens from the
visible selection), `FileRows` (collision discriminator, label joined from the
same badges, no-collision unchanged), `DeleteOutcome` (success, delete
failure, success+refresh failure, delete+refresh failures showing only the
delete failure), `DeleteFocusTarget` (error+success → Error, success-only →
Status, error-only/neither → Search), `FormatFileSize` units, and
`ConfirmDialogCloseTests.CloseAsync_*` (awaited close interop, idempotent,
no-op when not open).

Full suite via the Docker SDK 8 alpine fallback in `AGENTS.md`
(`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj`):

```
Passed!  - Failed: 0, Passed: 700, Skipped: 0, Total: 700
```

No local `dotnet` is installed on this host, so the Docker run is the test
evidence; no browser/UI run was done (per task rules: no screenshots/Live
pages).
