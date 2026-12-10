# Clean Packages 5 & 6 — stylesheet cleanup and tests that misstate coverage

Branch `chore/clean-css-tests` from `master` (`da61d8a`). Plan:
`docs/orchestration/designs/clean-code-plan.md` Packages 5 and 6 only, plus the
dead `DownloadProgressCard` deletion from the task brief. No new features, no UI
layout changes. `Home.razor`, `DownloadNotifier.razor`, `DownloadService.cs`,
`YtDlpArguments.cs` and the registry/tracker files were not touched.

## Package 5 — stylesheet cleanup (`yt-dlp_web/yt-dlp_web/wwwroot/app.css`)

### Finding: dead selectors at 1481, 1907, 2263, 2276, 2543

- `.callout-icon-success` (was 1481) — **done.** No Razor/JS/C# consumer
  (siblings `.callout-icon-error`, `-warning`, `-brand` are live and kept).
  Selector block removed.
- `.history-file-cell` (was 1907) — **done.** No consumer (live neighbours are
  `.history-files-cell` and `.history-file-col`, both untouched). Removed from
  the grouped rule; the active `.history-title-cell` remains as a single
  selector with the same declarations.
- `.log-filter-tab.active .about-version-badge` (was 2263) — **not removed;
  plan claim contradicted by the code.** The badge does appear inside an
  element with the `log-filter-tab` class: `Components/AboutModal.razor:44-47`
  puts the `about-version-badge` span inside the Changelog button, which gets
  the `active` class when that tab is selected. The Logs page tabs indeed
  contain no badge, but the About modal reuses the class, so the selector is
  live. Removing it would change the active-tab badge contrast on the red tab
  background — a UI change, and this finding is not marked as a behaviour
  change. Selector kept; flagging for the lead to overrule explicitly if the
  visual change is actually wanted.
- Legacy modal classes (was 2276) — **done for the two dead classes.**
  `.modal-backdrop-custom` and `.modal-content-custom` have no consumers
  anywhere and were removed. `.modal-header-custom` / `.modal-footer-custom`
  are live (About, ConfirmDialog, MediaPlayer modals) and kept, as are the
  native-dialog selectors `dialog.modal-dialog-custom`, `.modal-dialog-inner`
  and `::backdrop`.
- Stale reduced-motion entries (was 2543) — **done.** Removed the
  `.modal-backdrop-custom` / `.modal-content-custom` entries from the
  reduced-motion group; `dialog.modal-dialog-custom`, its `::backdrop` and
  `.preview-fade-in` kept. Shared keyframes (`fadeIn`, `slideUp`, `revealOpen`,
  `revealClip`, `iconSpin`) kept.

### Finding: duplicate mobile History search blocks at 2665, 2676

- **Done.** The two `.history-search` blocks inside the `max-width: 575.98px`
  breakpoint are now one block (`flex: none; width: 100%; min-height: 44px`)
  at the same single-class specificity. The select rule is now independent:
  `.history-filter-selects .form-select { min-height: 44px; }`. Declaration
  set unchanged, no specificity increase.

### Task-brief extra: dead `DownloadProgressCard` component

- `Components/Home/DownloadProgressCard.razor` deleted. Verified first: no
  Razor/C#/JS references anywhere (only mentions in older docs/reports).
- CSS used only by that component removed: `.progress-card`, `.progress-track`,
  `.progress-bar-red`, `.progress-indeterminate` (+ its lone
  `indeterminateBounce` keyframes), `.stat-chips-grid`, `.stat-chip`,
  `.stat-chip-label`, `.stat-chip-value`, `.progress-percent`, `.stage-badge`,
  `.stage-badge-dot` (+ its lone `pulseDot` keyframes).
- Stale reduced-motion references removed with them: the
  `:not(.progress-indeterminate):not(.progress-bar-red)` clauses (×3) and the
  `.stage-badge-dot` entry (`.skeleton-shimmer::after` kept).
- Shared classes the dead component also used are kept: `.arrive-reveal`,
  `.arrive-reveal-inner`, `.icon-sm`, `.spinner-border`.

## Package 6 — tests that misstate coverage

### Finding: unsupported fixtures pass with no assertions (MediaPreviewTests:10, DownloadStoreTests:82,128,143)

- `MediaPreviewTests.Service_BlocksPrivateNetworkUrlsByDefaultAndAllowsConfiguredOverride`
  — **done.** `[Fact]` plus `if (OperatingSystem.IsWindows()) return;` replaced
  by the existing `[UnixProcessFact]` (defined in `DownloadCookieTests.cs`,
  same test assembly/namespace), so Windows now reports Skipped with the
  Docker-command reason instead of Passed. The `SetUnixFileMode` call keeps the
  `if (!OperatingSystem.IsWindows())` guard already used by
  `DownloadCookieTests.Setup`, which keeps the build free of a new CA1416
  warning; the attribute keeps the body unreachable on Windows.
- The three symlink tests in `DownloadStoreTests`
  (`TryResolve_RejectsSymlinkWhereSupported`,
  `DeleteRegularFile_RejectsSymlinkWhereSupported`,
  `DeleteAndDeleteAll_RejectReparsePoints`) — **done.** The
  `catch (IOException or UnauthorizedAccessException or NotSupportedException) { return; }`
  blocks are gone, so unexpected fixture errors now fail the test instead of
  passing silently. They use a new `[SymlinkFact]` attribute mirroring
  `UnixProcessFact`: on Windows it sets `Skip` with a reason pointing at the
  Docker test command. (xUnit 2.5.3 has no runtime/dynamic skip — that is
  xUnit v3 — so the attribute `Skip` mechanism already used in this repo is
  the correct vehicle.) On the link-capable Docker/Linux job the tests run
  their assertions: in the run below they passed, not skipped, so coverage is
  not hidden.
- `DownloadCookieTests.cs` — **no change needed.** Inspected: it has no
  silently-returning tests; it hosts the reused `UnixProcessFact` /
  `UnixProcessTheory` attributes unchanged.

### Finding: constant-only assertion (DownloadSubmitFeedbackTests:15)

- **Done.** Dropped `ConfirmationLastsAboutTwoSeconds` (asserting the
  `Duration` constant equals 2s cannot detect superseded feedback or a timer
  touching a disposed component). The four observable label cases retained.
  `DownloadSubmitFeedback.Duration` itself untouched — `Home.razor` still
  uses it (Home package owns reset/disposal UI verification).

## Behaviour changes

Only the test-reporting changes marked in the plan: on Windows the shell
preview test and the three symlink tests now report Skipped instead of
Passed-with-no-assertions, and the constant-only feedback test no longer
exists. No production behaviour or UI layout changes (see the retained
About-badge selector above).

## Diff stat (code changes, excluding this report)

```
 tests/yt-dlp_web.Tests/DownloadStoreTests.cs       |  37 +++--
 .../DownloadSubmitFeedbackTests.cs                 |   4 -
 tests/yt-dlp_web.Tests/MediaPreviewTests.cs        |   6 +-
 .../Components/Home/DownloadProgressCard.razor     | 101 -------------
 yt-dlp_web/yt-dlp_web/wwwroot/app.css              | 159 +--------------------
 5 files changed, 32 insertions(+), 275 deletions(-)
```

## Verification

Docker SDK 8 fallback from AGENTS.md (csproj built directly in
`mcr.microsoft.com/dotnet/sdk:8.0-alpine`):

- Baseline (master): **682 passed, 0 failed.**
- After changes: **681 passed, 0 failed, 0 skipped** (Linux container is
  link-capable and runs the shell fixture, so the converted tests execute
  their assertions; 682 − 1 removed constant test = 681). No compiler
  warnings.
- CSS brace balance 407/407; removed selector tokens grep-clean in both
  `app.css` and all Razor/C#/JS code; kept selectors (`.history-title-cell`,
  native-dialog, `.modal-header-custom`, `.preview-fade-in` reduced-motion)
  verified present.
- Not verified on Windows (no local dotnet): the new Skipped reporting relies
  on the same attribute `Skip` mechanism as the existing `UnixProcessFact`.
