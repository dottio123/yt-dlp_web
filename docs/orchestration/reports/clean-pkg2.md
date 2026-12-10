# Clean code Package 2 — History rendering and delete feedback

Branch `chore/clean-history` (from `master`), code commits `e40bfdb`
("chore: clean History rendering and delete feedback"), review fixes
`ddfd5ea`, `f19bccb` (round 2) and `85f5913` (round 3). Only the files the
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
   Focus is not moved to the error: after three review rounds on the
   close/focus race, the coordinator decision (round 3, see below) is to stop
   moving focus — both messages still show when removals succeed but the
   refresh fails, and focus stays where master leaves it (status callout
   when a status is present, else the search box).

4. **Custom reference-equality comparer** (`History.razor:455,966`) — done.
   All four sites now use
   `System.Collections.Generic.ReferenceEqualityComparer.Instance` (the
   `ToDictionary` call takes explicit type arguments so inference picks
   `DownloadGroup`), the nested comparer class is removed, and the now-unused
   `System.Runtime.CompilerServices` using is gone. Probe/expansion state stays
   scoped to the current group instances.

## Review fixes (Codex review-clean-pkg2; commits `ddfd5ea`, `f19bccb`, `85f5913`)

- **BLOCKER — error focus raced the dialog close (rounds 1–3).** Focusing the
  error in the `OnAfterRenderAsync` pass that closes the native confirm dialog
  could fail (focus outside an open modal) and was then overridden when the
  close restored focus to its still-present opener (the row survives a failed
  refresh). Round 1 fix (`ddfd5ea`) staged the focus across render passes;
  round 2 found that racy (an earlier probe render could advance the stage
  before the dialog closed). Round 2 fix (`f19bccb`) awaited an explicit
  `ConfirmDialog.CloseAsync()` before pending the focus; round 3 found that
  racy too (on reconnect, render replay can skip the render-driven close after
  the event-path close was sent but lost, leaving an empty modal trapping
  focus). Coordinator decision for round 3 (`85f5913`): stop moving focus.
  `ConfirmDialog.razor` is restored to master exactly (`wwwroot/dialog.js` was
  never changed and also matches master; verified by an empty diff against
  the merge base, which is also `origin/master` for both files), `CloseAsync`
  and `ConfirmDialogCloseTests` are removed, and History has no pending
  error-focus logic at all (no error `@ref`/`tabindex`, no dialog ref,
  `DeleteFocusTarget`/`HistoryFocusTarget` removed with their tests).
  `ConfirmDeleteAsync` keeps master's focus handling (status callout if a
  status is present, else search box). What remains from finding 3's
  behaviour change is only the reporting: when removals succeed but the
  refresh fails, both the success notice and the refresh error are shown.
  (No browser focus run was made; per task rules, no screenshots/Live pages.)
- **SHOULD — double-failure wording.** `DeleteOutcome` no longer combines a
  named-delete failure with a refresh failure: that case shows only the failed
  file names, as on master. Only "removals succeeded, refresh failed" reports
  both messages (the marked behaviour change). Covered by
  `DeleteOutcome_DeleteAndRefreshFailuresShowOnlyDeleteFailure`.

Fix diff stats are in each commit (`ddfd5ea`, `f19bccb`, then `85f5913` on
top of `e40bfdb`; the round-3 commit supersedes the two earlier focus fixes);
the first fix's stat was:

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

14 new test cases (8 facts + a 6-case theory), all in
`HistoryPresentationTests`: `GroupKey`,
`SelectedVisibleGroups` (visible order, hidden excluded, ZIP tokens from the
visible selection), `FileRows` (collision discriminator, label joined from the
same badges, no-collision unchanged), `DeleteOutcome` (success, delete
failure, success+refresh failure reporting both messages, delete+refresh
failures showing only the delete failure), and `FormatFileSize` units. (The
focus tests from rounds 1–2 were removed with the focus logic in round 3.)

Full suite via the Docker SDK 8 alpine fallback in `AGENTS.md`
(`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj`):

```
Passed!  - Failed: 0, Passed: 696, Skipped: 0, Total: 696
```

No local `dotnet` is installed on this host, so the Docker run is the test
evidence; no browser/UI run was done (per task rules: no screenshots/Live
pages).
