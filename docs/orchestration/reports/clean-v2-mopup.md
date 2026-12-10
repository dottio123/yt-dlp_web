# Clean code wave 3: mop-up of plan v2 extras

Branch `chore/clean-mopup` from master (`609ad28`). Plan:
`docs/orchestration/designs/clean-code-plan-v2.md`. No new features, no layout
changes; both themes and the `max-width: 575.98px` breakpoint values unchanged.
Each finding was re-checked against current code before touching it.

## 1. Package 3 — collapsed History groups built full file tables

- **Done.** `Components/Pages/History.razor`: `<HistoryFileTable>` is mounted
  lazily — groups are added to `mountedTableGroups` the first time they are
  expanded (`ToggleGroup`), and the table renders only for mounted groups, so
  never-expanded collapsed groups never build their per-file rows or `FileRows`
  badges. Once mounted, a table stays mounted while collapsed (the existing
  `inert`/`aria-hidden` wrapper applies), so the close transition animates as
  on master. `RefreshList` intersects the mounted set with the current groups,
  forgetting tables for groups that no longer exist (a successful refresh
  creates new group instances, so the set empties; a failed refresh keeps it).
  The subrow, `.collapsible-reveal` wrapper and `aria-controls` target div are
  unchanged, as are selection and ZIP state (both derive from the group header
  rows, not the file table).

## 2. Package 5 — Logs search/clipboard renders recounted three times

- **Done.** New `LogListFilter.TabCountsFor` counts All/Downloads/Updates/Errors
  in a single pass (each category matched independently via the existing
  `MatchesCategory`, so overlaps such as a Download-related error still count
  under both Downloads and Errors). `Logs.razor` computes the counts once in
  `RefreshLogs` into `downloadCount`/`updateCount`/`errorCount` fields and the
  tab markup renders those fields; search (`ApplyFilter`) and clipboard renders
  no longer recount the capped set. Counts remain search-independent and are
  taken over the same `TakeLatest` capped list (200 cap unchanged).
- `LogListFilter.CountFor` removed: its only production caller was the Logs
  markup just replaced.
- Tests: the five-case `CountFor` theory in `LogListFilterTests` is replaced by
  three `TabCountsFor` facts covering the same counts on the overlapping sample
  (All 8, Download 4, Update 2, Error 3), the empty set, and a full 200-entry
  capped set.

## 3. Package 6 — remaining stylesheet items

- **Plan line 679, `.options-section + .options-section` — done (removed).**
  Grep-verified no consumer of the bare `options-section` class in Razor,
  `.razor.css`, C# or JS. `.options-section-label` (live in
  `DownloadOptionsPanel.razor` and `AboutModal.razor`) is kept.
- **Plan line 2404, `.blazor-error-boundary` — done (removed).** No
  `ErrorBoundary` component or class consumer anywhere in Razor/C#/JS. The
  separate `#blazor-error-ui` rule and its `MainLayout.razor` markup are kept.
- **Other plan bullet-2 selectors — already fixed, skipped.** Re-checked:
  `.callout-icon-success`, `.history-file-cell`, `.modal-backdrop-custom` /
  `.modal-content-custom` and their reduced-motion entries are already gone
  (earlier cleanup merge); the `.log-filter-tab.active .about-version-badge`
  combination is live (About modal changelog tab) and was already kept for that
  reason, so it stays.
- **Mobile History search sizing — already fixed, skipped.** The
  `max-width: 575.98px` block already has a single `.history-search` block
  (`flex: none; width: 100%; min-height: 44px`) with the select rule separate.
- **Mobile History expand sizing — done.** `.history-expand` appeared both in
  the grouped `min-height: 40px` rule and in its own `width/height: 40px` block
  inside the same breakpoint; it is now a single block
  (`width: 40px; height: 40px; min-height: 40px`) and removed from the group.
  Specificity stays `0,1,0` and every value is identical (the expand button is
  also a `.btn`, so the grouped rule applied the same 40px regardless).
- **Select padding — done in `app.css`; skipped in `NavMenu.razor.css` (nothing
  there).** `.form-control-sm` and `.form-select-sm` shared one padding rule
  plus a `.form-select-sm { padding-right: 2rem }` override; they are now two
  single-selector rules with explicit padding
  (`.form-select-sm`: `0.4rem 2rem 0.4rem 0.75rem` — the exact computed padding
  before), each still `0,1,0`. `NavMenu.razor.css` contains no
  `select`/`form-select` rule at all (grep-verified), so there is no cross-file
  duplication to consolidate; the NavMenu half of the same plan bullet, the
  mobile-header split, is done below.
- **Rail brand tooltip (same plan bullet) — done.** The shared collapsed-rail
  tooltip rule now positions with `left: var(--rail-tooltip-left, calc(100% + 12px))`
  and the brand-only override sets only `--rail-tooltip-left: 65px`. Selectors
  and specificity are unchanged; brand resolves to 65px, the other three items
  to the previous `calc(100% + 12px)` fallback.
- **NavMenu mobile header (same plan bullet) — done.** Inside
  `max-width: 767.98px`, `.sidebar-header` and `.sidebar-collapse` shared a
  grouped positioning rule with header-only padding/justify in a second block;
  each selector now appears once with its full declaration set. Computed styles
  are identical (same values, same scoped specificity, sibling `.sidebar-footer`
  rule untouched).
- **Reduced-motion cascade untouched:** no hunks in the
  `prefers-reduced-motion` block; the `.collapsible-reveal.is-open` /
  `.sidebar-collapse.is-collapsed` restated-reset rule from the earlier review
  fix is preserved verbatim.

## Behaviour changes

Only the intended History change: never-expanded groups' file tables are no
longer built or rendered (per section 1). Log tab counts are
the same values, computed once per refresh instead of per render. All CSS
consolidations above are computed-style identical by inspection (same values,
same specificity, same breakpoint).

## Diff stat (code changes, excluding this report)

```
 tests/yt-dlp_web.Tests/LogListFilterTests.cs                          | 35 ++++++---
 yt-dlp_web/yt-dlp_web/Components/Layout/NavMenu.razor.css             | 12 ++---
 yt-dlp_web/yt-dlp_web/Components/Pages/History.razor                  | 24 +++++++++++----
 yt-dlp_web/yt-dlp_web/Components/Pages/Logs.razor                     | 16 +++++--
 yt-dlp_web/yt-dlp_web/Services/LogListFilter.cs                       | 27 +++++++++--
 yt-dlp_web/yt-dlp_web/wwwroot/app.css                                 | 30 +++++-----------
 6 files changed, 97 insertions(+), 47 deletions(-)
```

## Verification

- Docker SDK 8 fallback from AGENTS.md (volume mounted via `pwd -W` for Git
  Bash on Windows): **749 passed, 0 failed, 0 skipped.** The test build also
  compiles the Razor and scoped CSS changed here. (The LogListFilter theory
  replacement is net −2 test cases: five cases became three facts.)
- Node interop tests (`node --test tests/js/browser-interop.test.js`):
  **14 passed, 0 failed.**
- CSS brace balance: `app.css` 406/406, `NavMenu.razor.css` 29/29. Removed
  selector tokens (`options-section +`, `blazor-error-boundary`) grep-clean in
  code; kept selectors (`#blazor-error-ui`, `.options-section-label`,
  `.history-title-cell`, native-dialog rules) verified present.
- Not done, per brief: no browser/screenshot check. CSS equivalence and History
  focus behaviour are by inspection plus the unchanged inert/toggle structure,
  not exercised live.
