# Clean code Package 2 — History rendering and delete feedback

Branch `chore/clean-history` (from `master`), code commit `e40bfdb`
("chore: clean History rendering and delete feedback"). Only the files the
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
   that success, and combines refresh + delete-failure errors when both occur
   (previously the refresh error was overwritten by the delete result). Delete
   All goes through the same outcome path. Confirm-time snapshots (titles,
   counts, file names), the per-delete error wording, selection clearing for
   selected deletes, and `DeleteAll`'s bulk call are unchanged.
   `HistoryPresentation.DeleteFocusTarget` focuses the error callout
   (new `@ref`/`tabindex="-1"` + `_focusErrorPending` handling in
   `OnAfterRenderAsync`) only in the marked case — error and success both
   present — while success-only still focuses the status callout and
   error-only/neither still fall back to the search box.

4. **Custom reference-equality comparer** (`History.razor:455,966`) — done.
   All four sites now use
   `System.Collections.Generic.ReferenceEqualityComparer.Instance` (the
   `ToDictionary` call takes explicit type arguments so inference picks
   `DownloadGroup`), the nested comparer class is removed, and the now-unused
   `System.Runtime.CompilerServices` using is gone. Probe/expansion state stays
   scoped to the current group instances.

## Diff stat

```
 tests/yt-dlp_web.Tests/HistoryPresentationTests.cs | 137 +++++++++
 .../Components/History/HistoryFileTable.razor      | 116 ++++++++
 .../yt-dlp_web/Components/Pages/History.razor      | 322 +++++++++------------
 .../yt-dlp_web/Services/HistoryPresentation.cs     |  97 +++++++
 4 files changed, 488 insertions(+), 184 deletions(-)
```

## Tests

16 new test cases in `HistoryPresentationTests` (10 facts + a 6-case theory):
`GroupKey`, `SelectedVisibleGroups` (visible order, hidden excluded, ZIP tokens
from the visible selection), `FileRows` (collision discriminator, label joined
from the same badges, no-collision unchanged), `DeleteOutcome` (success,
delete failure, success+refresh failure, combined failures),
`DeleteFocusTarget` (error+success → Error, success-only → Status,
error-only/neither → Search), and `FormatFileSize` units.

Full suite via the Docker SDK 8 alpine fallback in `AGENTS.md`
(`dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj`):

```
Passed!  - Failed: 0, Passed: 698, Skipped: 0, Total: 698
```

No local `dotnet` is installed on this host, so the Docker run is the test
evidence; no browser/UI run was done (per task rules: no screenshots/Live
pages).
