# page-session-timeout

Changes: Added YtDlpOptions.CircuitRetentionMinutes (default 30, min 3), wired it into AddInteractiveServerComponents DisconnectedCircuitRetentionPeriod; App.razor starts Blazor manually with reconnection options scaled to retention and auto-reloads on connection failure. Added tests and AGENTS.md settings line.

Tests: 391 passed, 0 failed (docker test fallback).

Manual check: not run (Docker desktop unavailable in this env; container smoke test pending).
