# Review DRH-248 (ux/drh-248 @ 4025337), read-only
All task bullets done. Merges cleanly (`merge-tree` OK, no conflicts). Traversal/symlinks OK: tokens are regex-validated, entries come from `store.List()` (reparse points excluded), each file goes through `TryResolve` (rejects reparse points), entry names are bare file names, no temp files. Content-Disposition: ASCII fallback plus `filename*` UTF-8 (tested `Café`). Dialog: Escape and backdrop -> `RequestClose` -> cancel; Cancel focused on open; `DisposeAsync` closes and frees the ref; interop guarded like `AboutModal`. Tests cover happy path, form post, unknown, traversal, empty and over-cap. Tests not re-run.

BLOCKER
- History.razor:129 (toolbar `<form method="post" action="/download-zip">`): with more than 50 selected (Select all on a large history), the 400 response, or a 404 when a group was deleted elsewhere, replaces the page with a blank error and the circuit is lost. Fix: disable the button with a hint when `selectedZipTokens.Count > DownloadZipHelper.MaxTokenCount`, and post into a hidden `<iframe name>` target (or a new tab) so errors never unload the page.

SHOULD-FIX
- Program.cs:255-267: no request size limit. `JsonDocument.ParseAsync` reads up to Kestrel's 30 MB before the 50-token cap is checked. `ReadFormAsync` accepts multipart (file parts are buffered to temp disk), and `InvalidDataException` (more than 1024 form values) becomes a 500. Fix: set `IHttpMaxRequestBodySizeFeature.MaxRequestBodySize` to about 16 KB, accept only `application/x-www-form-urlencoded` or JSON, and map `InvalidDataException`/`BadHttpRequestException` to 400/413.
- Program.cs:358 (and the old GET at 237): an `IOException` from reading a file (not a client abort) ends the response normally. The browser saves a zip that is quietly missing data. Fix: call `ctx.Abort()` in the catch unless `RequestAborted` is set.
- ConfirmDialog.razor:63 + dialog.js `restoreFocus`: after a confirmed delete, the opener (row Delete button, or the Delete all toolbar when the list empties) is gone, so focus falls to `<body>`. Fix: History moves focus to the status callout (`tabindex="-1"`) or the search box after the delete.

NIT
- History.razor:124/142: the zip badge shows `selectedCount`, but untokened groups are left out of the zip. Show `selectedZipTokens.Count`.
- History.razor:33: `actionStatus` wins in the live region until dismissed, so a later "No matches" filter result is never announced, and the same delete message twice is not re-announced. Clear `actionStatus` when the filter changes.
- DownloadZipHelper.cs:90: DEL (0x7F) passes the ASCII fallback, and Kestrel rejects it in headers (500). Use `c < 32 || c == 127`. Pre-existing.
