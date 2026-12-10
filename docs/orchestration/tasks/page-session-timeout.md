# Task page-session-timeout: keep sleeping pages alive for 30 minutes

User request (Q33): pages show "Reconnecting… / Reload" and lose typed input after a tab sleeps, the phone locks or Wi-Fi drops for more than 3 minutes (ASP.NET defaults). Make it 30 minutes.

## Scope
- New `YtDlpOptions.CircuitRetentionMinutes` (`YtDlp__CircuitRetentionMinutes`), default 30, minimum 3. Add one line to AGENTS.md Settings.
- `Program.cs`: `AddInteractiveServerComponents(o => o.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(...))` from that option. Keep `DisconnectedCircuitMaxRetained` at its default (100).
- `Components/App.razor`: start Blazor manually (`autostart="false"`) with reconnection options so the browser keeps retrying for the same window (e.g. retry every few seconds with backoff, total about the retention period); pass the value from the server (render it into the page) rather than hard-coding. When the server says the session is gone (rejoin rejected / circuit expired), reload the page automatically instead of waiting for a Reload click. Keep the default reconnect UI otherwise; check `wwwroot` scripts (theme.js, options.js, etc.) still start correctly with manual start.
- Do NOT change `DisconnectGraceSeconds` or download-cancel behaviour (downloads still cancel 30 s after a tab disconnects unless "Keep downloading" is ticked).
- Tests: option default/minimum binding; anything testable about the rendered retention value.
- Manual check: run the app in Docker, open Home, `docker pause` the container for 10 s then `docker unpause`: page reconnects with state kept. Then `docker restart` it: page reloads by itself once the server is back.

## Do not touch
Download flow, `CircuitConnectionTracker` cancel logic, auth/cookies code, config/, .env/key files, CI workflows, version/changelog.

## Check (must pass)
Docker test fallback in AGENTS.md. Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Work in a worktree branch `feat/page-session-timeout` (never on master). Another branch (`feat/history-video-details`) also adds a Program.cs registration and an AGENTS.md settings line; keep your edits small there. Commit, push `origin HEAD:feat/page-session-timeout`, write docs/orchestration/reports/page-session-timeout.md (8 lines max: changes, test count, manual check result) and end your turn with it. Do not publish pages. Report tersely: fragments, no filler; keep code, paths, commands, errors and numbers verbatim.
