# FIX FIRST — History rendering and delete feedback

Reviewed `e40bfdb` and builder report `c5ee8bd` against master `ae8a3d9` (merge base `da61d8a`). Source paths below are relative to `yt-dlp_web/yt-dlp_web`.

- BLOCKER `Components/Pages/History.razor:450`, `Components/ConfirmDialog.razor:63`, `wwwroot/dialog.js:50` — The page attempts to focus the error in its own render callback, without waiting for the child to close the native modal. Focus outside an open modal can fail, and closing restores the opener, which is still present when refresh fails. Close and finish opener handling before focusing the error, and verify that the error owns final focus.
- SHOULD `Services/HistoryPresentation.cs:109` — Combining a named-delete failure with a refresh failure changes a second user-visible case. Master shows only the failed filenames in that case. Keep that outcome unless the plan explicitly expands the change.

- Search, type, sort, clear/reset and refresh rebuild the visible list. Toggle, select-all and refresh rebuild the visible selection and ZIP state, including after selected delete clears the keys. Hidden selections, stable ties, untokened exclusions and the 50-token cap match master. Failed refresh retains the prior list as before.
- File-table rows, format badges, responsive action classes and callback targets match master. Group, selected and single-file targets are snapshotted at dialog open. Named deletes continue after false returns and preserve exception handling. Delete All retains its bulk call.
- No AGENTS.md violations found. Docker SDK 8 passed all 698 tests at `e40bfdb`. Whitespace check passed. Mobile rendering and native focus were reviewed in source only.
