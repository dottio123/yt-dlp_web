# page-session-timeout

Changes: Added YtDlpOptions.CircuitRetentionMinutes (default 30, min 3) with EffectiveCircuitRetentionMinutes clamp used by Program.cs and App.razor; App.razor starts Blazor manually with circuit.reconnectionOptions scaled to retention; wwwroot/js/reconnect.js watches the default reconnect modal and auto-reloads once /healthz answers after failure (one-shot polling guard). Added tests and AGENTS.md settings line.

Tests: 391 passed, 0 failed (docker test fallback). Manual check: PASS — pause 15s+unpause reconnects keeping URL; restart auto-reloads; no "Blazor already started" error.
