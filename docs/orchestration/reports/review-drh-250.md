# Review DRH-250 (ux/drh-250, 8aacb67)

No blockers. Merge: `git merge-tree` clean (tree e7bf0b5), no conflicts. Files: only NavMenu.razor/.razor.css, app.css nav section, nav.js (+ report); theme toggle untouched.
Task bullets: Escape close done (nav.js keydown -> `CloseMobileNav`, mobile-only, skips `dialog[open]`); outside tap + backdrop done; collapsed-rail `::after` tooltip on `:hover`/`:focus-visible` done, existing CSS vars, dark/light OK.

SHOULD-FIX
- NavMenu.razor.css:209-213 — `.sidebar` (z-index 100) is the stacking context, so the backdrop (z 0) paints over the sidebar's own background and shows through the transparent `.sidebar-header`/`.sidebar-collapse` (z 1): the open drawer and header are dimmed too (clearly grey in light theme, no contrast with the dimmed page). Fix: add `background-color: var(--bg-sidebar);` to that rule.
- NavMenu.razor.css:201 — the backdrop is a plain `div` with a delegated Blazor `@onclick`; iOS Safari may not send taps on a non-clickable element up to the document listener. Fix: add `cursor: pointer;` to `.nav-backdrop`.

NIT
- nav.js:62 — `unwatchMobileDrawer()` clears whatever ref is stored, so an old NavMenu disposed after a new one registered would remove the new listener. Fix: pass the ref and only clear when it matches `mobileDrawerRef`.
- NavMenu.razor:149 — the new watch call runs before the theme/collapse reads, adding one round-trip before the theme icon updates. Fix: register after the two state reads.
- docs/orchestration/reports/drh-250.md:1 — stray first line `muse-ember-1.1-free`. Fix: delete it.

No C# logic to unit-test (UI + JS only); interop guarded like existing code (JSException; JSDisconnectedException in dispose); 390 px: backdrop and drawer only under 768 px, tooltips only at 768 px and up.
Untested: not built or run; no browser check (code review only).
