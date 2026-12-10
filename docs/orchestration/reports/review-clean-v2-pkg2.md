# FIX FIRST · Package 2 · ac95099 vs master (d11b5c0)

App paths below are relative to `yt-dlp_web/yt-dlp_web/`.

- **BLOCKER** · `wwwroot/js/reconnect.js:75`, `:84` · The app uses Blazor 8.0.34's default modal, which shows/hides via inline `display`. The observer watches class changes and requires a show-class falling edge, so real recovery publishes no event and sticky visibility can stay stale. The `circuitreconnected` fallback is also absent from the framework's success path. Master had the same signal mismatch. Observe the default modal's transition and test that path while preserving the existing UI. [Default display](https://github.com/dotnet/aspnetcore/blob/v8.0.34/src/Components/Web.JS/src/Platform/Circuits/DefaultReconnectDisplay.ts#L78-L101) · [Circuit recovery](https://github.com/dotnet/aspnetcore/blob/v8.0.34/src/Components/Web.JS/src/Platform/Circuits/CircuitManager.ts#L191-L213)
- **SHOULD** · `Components/Layout/NavMenu.razor:170` · If disposal runs during either preceding JS read, the old continuation can still allocate a .NET callback reference and register over a replacement. Its subsequent unwatch can remove the active Escape listener and leaves the newly allocated reference undisposed. This ordering predates the branch. Check `disposed` before allocation and watch.
- **SHOULD** · `.github/workflows/ci.yml:36`, `tests/js/browser-interop.test.js:3` · The JS suite is manual only. Its header gives the command and the builder report mentions the suite. CI and the standing test docs omit it. Add the Node invocation to the normal test workflow.

The supplied tests confirm notify/nav replacement ownership and owner teardown in the requested order. Sticky caches before invoking and sends once per nonempty callback. Reconnect markup and styling are unchanged. The sole modal observer suppresses recovery on terminal failure.

Verification · 8/8 Node tests and 714/714 Docker .NET tests passed. A separate default-modal simulation reproduced zero recovery events and zero sticky replays on success and confirmed silence for rejection and retry exhaustion. Live-browser navigation and reconnect were untested.

## Round 2 · FIX FIRST · ac95099..21dedb1

- **BLOCKER** · `wwwroot/js/reconnect.js:55` · The retry timer re-enters the function with `polling` still true. A 503 or network error yields one request and zero reloads even when the next request would succeed. The defect predates this patch and now affects newly detected retry exhaustion. Keep one sequential retry chain and stop it on reload.
- **SHOULD** · `wwwroot/js/reconnect.js:79` · Discovery of an already-terminal modal starts polling and still attaches an observer that stays active and inert. Return after starting polling, as the mutation path already disconnects before polling.
- **Verified** · The default-modal probe produced zero startup events and one event and replay per recovery across three cycles, with one observer and no accumulating timers. Rejection and exhaustion emitted nothing. NavMenu guards stale continuations and AGENTS.md documents the manual Node command.
- **Tests** · 11/11 branch Node tests and 714/714 Docker .NET tests passed. Independent probes reproduced both retry failures and the observer retention. Live-browser behavior was untested.
