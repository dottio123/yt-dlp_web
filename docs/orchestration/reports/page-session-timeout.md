# page-session-timeout

Changes: Added YtDlpOptions.CircuitRetentionMinutes (default 30, min 3), wired into AddInteractiveServerComponents DisconnectedCircuitRetentionPeriod; App.razor starts Blazor manually (autostart="false") with circuit.reconnectionOptions scaled to retention; wwwroot/js/reconnect.js watches the default reconnect modal and auto-reloads once /healthz answers after failure. Added tests and AGENTS.md settings line.

Tests: 391 passed, 0 failed (docker test fallback).

Manual check: PASS — Docker container, pause 15s+unpause (reconnects, URL kept), restart (page auto-reloads), no "Blazor already started" console error.
