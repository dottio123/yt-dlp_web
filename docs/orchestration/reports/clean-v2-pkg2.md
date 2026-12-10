# Clean code wave 2 — Package 2: Browser interop ownership

Branch `chore/clean-interop` from `origin/master` (`d11b5c0`). Only the files
Package 2 lists were changed in production code, plus a new Node test harness
and this report (the brief requires tests; the package lists no test file and
the behaviours are JS-side, so `tests/js/browser-interop.test.js` using the
built-in `node:test` runner was added — no new dependencies).

## Findings

### 1. Instance tokens for register/teardown (notify, nav, sticky bar) — DONE (notify/nav), ALREADY FIXED (sticky)

Re-checked against current code and reproduced in Node before the fix:
`init(old) → init(new) → dispose()` left the new DotNet ref with no calls and
removed all three listeners (`focus`/`blur`/`visibilitychange`).

- `wwwroot/notify.js`: `init(ref, token)` stores `ownerToken`;
  `dispose(token)` returns early on token mismatch, leaving the replacement's
  callback and all three listeners intact. Tokenless dispose keeps the legacy
  unconditional teardown. Owner dispose clears ref, token and listeners.
- `Components/Home/DownloadNotifier.razor`: per-instance `notifyToken`
  (`Guid.NewGuid().ToString("N")`, same pattern as the sticky bar) passed to
  `ytNotify.init` and to both `ytNotify.dispose` call sites (dispose-while-
  pending and `DisposeAsync`).
- `wwwroot/nav.js` + `Components/Layout/NavMenu.razor`: already owner-scoped
  by DotNetObjectReference identity (prior review fix); upgraded to an
  explicit token — `watchMobileDrawer(ref, token)` /
  `unwatchMobileDrawer(ref, token)` with the token checked first and the ref
  check kept as the no-token fallback. `NavMenu` passes `_mobileNavToken` at
  both watch/unwatch sites and in the disposed-while-registering teardown.
- Sticky bar: already token-scoped (`stickyToken` in
  `DownloadStickyBar.razor`, token check in `stickybar.js` `unwatch`) —
  verified, no change needed there; `DownloadStickyBar.razor` is untouched.
  A regression test covers old-watch/new-watch/old-unwatch ordering.

### 2. Single reconnect-modal observer publishing the recovered transition — DONE

- `wwwroot/js/reconnect.js` is now the only observer of
  `#components-reconnect-modal`. It captures the initial show state when
  watching starts (preserving the case where the modal is already showing),
  and on a show → clear transition publishes a `yt-circuit-recovered` window
  event (`CustomEvent`), exactly once per falling edge.
- Terminal failure wins: if the failed/rejected classes (or failure text) are
  present in the same mutation batch, the existing disconnect + `/healthz`
  poll/reload path runs and **nothing is published**. The initial-failure
  path is unchanged (`polling` guard, observer still created as before).
- `wwwroot/stickybar.js`: removed its own modal `MutationObserver`
  (`modalObserver`/`reconnectShowing`/`stopReconnectWatch` deleted). It now
  subscribes once to `yt-circuit-recovered` (in `ensureReconnectWatch`, bound
  at watch time) alongside the existing Blazor `circuitreconnected`
  subscription; both call `replay()`. First-watch sync is preserved:
  `watch()` still replays immediately, `current()` still live-computes, and
  the recovered subscription is bound once and left across `unwatch`
  (`replay()` no-ops with no owner; next watch re-reads state).
  `.NET` dedupes identical visibility values, so a double replay
  (circuitreconnected + recovered) is harmless, as before.

### 3. Sticky observer callback: one geometry read/send per callback — DONE

`onEntries` no longer loops the entries: empty callbacks return early;
otherwise `computeNotFullyVisible()` runs once and one invoke is sent. The
result is stored in `latestNotFullyVisible` before invoking (invoke already
swallows errors), so the latest state stays available for replay even when
the browser callback fails — covered by a test with a throwing invoke plus
the target-gone fallback in `current()`.

## Tests

- New `tests/js/browser-interop.test.js` (Node built-in test runner, fake
  window/document in a `vm` sandbox): **8 tests, 8 passed** — notify
  old/new/old-dispose, notify legacy tokenless dispose, nav
  old/new/old-unwatch, sticky one-read/one-send (+ empty callback + throwing
  invoke keeps latest), sticky token-scoped unwatch, reconnect recovered
  transition (single modal observer, rising edge publishes nothing, falling
  edge replays once), recovered after modal-already-showing first watch,
  terminal failure (no publish, observer disconnected, one `/healthz` fetch,
  one reload).
- `node --check` clean on `notify.js`, `nav.js`, `stickybar.js`,
  `js/reconnect.js`.
- .NET (Docker SDK 8 fallback from AGENTS.md, csproj built directly):
  `dotnet test` — **714 passed, 0 failed**.
- Pre-fix Node reproduction (scratch, not committed) confirmed both live
  bugs: notify replacement got zero calls with all listeners removed; a
  3-entry sticky callback caused 3 geometry reads + 3 invokes.

Untested: no live-browser check (per brief: no screenshots/Live pages) — the
real Blazor modal class lifecycle and `CustomEvent` dispatch are covered only
by the fake-DOM harness; enhanced-navigation re-registration ordering is
covered at the JS level, not in a browser.

## Diff stat

Production files (6): 83 insertions, 44 deletions —
`DownloadNotifier.razor`, `NavMenu.razor`, `wwwroot/notify.js`,
`wwwroot/nav.js`, `wwwroot/stickybar.js`, `wwwroot/js/reconnect.js`.
Plus `tests/js/browser-interop.test.js` (new, 346 lines) and this report.
`DownloadStickyBar.razor` unchanged (finding 1 sticky part already fixed).
No UI layout changes; behaviour changes only where the plan marks them.

## Review fix (Codex review of `ac95099`, `review-clean-v2-pkg2.md`)

1. **BLOCKER — real reconnect UI**: verified no `#components-reconnect-modal`
   element exists in `App.razor`/layout, so Blazor 8.0.34 creates its
   **default** modal dynamically and shows/hides it via inline `display`
   (`block`/`none`), never the show class; the class path is only for a
   user-specified modal element. `reconnect.js` now detects recovery on
   either signal (`components-reconnect-show` cleared / hide class, or
   inline `display` leaving `block`), observes `style` as well as `class`
   mutations, and keeps the reconnect UI markup/styling unchanged. Failure
   text detection also covers the default modal's retry-exhaustion message
   (“Reconnection failed… reloading the page”), which the old regex missed;
   terminal failure (rejected or exhausted) publishes nothing, disconnects,
   and polls `/healthz` as before. Three Node tests simulate
   `DefaultReconnectDisplay` show/update/hide, `rejected()`, and `failed()`.
2. **SHOULD — NavMenu disposal ordering**: `NavMenu.razor` now checks
   `disposed` after each awaited JS read (before `StateHasChanged`, between
   reads, and before allocating `_mobileNavRef`/watching), so a disposed
   instance can no longer register over its replacement; the
   disposed-while-watching branch now also disposes and nulls the reference
   it allocated.
3. **SHOULD — test wiring**: `.github/workflows` untouched (needs user
   approval); the Node command (`node --test tests/js/browser-interop.test.js`)
   was added to the **Build and run** section of `AGENTS.md`.

Re-verified after the fix: Node tests **11/11 passed**, Docker SDK 8
`dotnet test` **714 passed / 0 failed**. Still no live-browser test
(per brief); the default-modal path is covered by the fake-DOM harness
simulating the framework's exact display/text transitions.

## Round 2 fix (review of `21dedb1`)

- **BLOCKER — retry chain never retried**: `pollHealthAndReload` set
  `polling = true` and scheduled itself via timer, so the timer re-entry
  returned immediately (one request, zero reloads after a 503/network
  error). The chain is now sequential: `attemptHealthReload` runs one
  fetch; only its settle handler schedules the single retry timer
  (`scheduleHealthRetry`), so a timer never coexists with an in-flight
  request; success clears any pending timer, releases the guard, and
  reloads. Node tests: 503 → 503 → 200 reloads exactly once (no request
  before each timer fires, none after reload), and network-error → 200.
- **SHOULD — already-terminal at discovery**: `startWatching` now returns
  immediately after starting polling when the modal is already terminal,
  without attaching the (inert) observer. Covered by a Node test asserting
  polling starts and zero modal observers are created.

Re-verified: Node tests **14/14 passed**, Docker SDK 8 `dotnet test`
**714 passed / 0 failed**.
