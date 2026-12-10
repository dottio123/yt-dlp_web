# FIX FIRST — History rendering and delete feedback

Reviewed `e40bfdb` and builder report `c5ee8bd` against master `ae8a3d9` (merge base `da61d8a`). Source paths below are relative to `yt-dlp_web/yt-dlp_web`.

- BLOCKER `Components/Pages/History.razor:450`, `Components/ConfirmDialog.razor:63`, `wwwroot/dialog.js:50` — The page attempts to focus the error in its own render callback, without waiting for the child to close the native modal. Focus outside an open modal can fail, and closing restores the opener, which is still present when refresh fails. Close and finish opener handling before focusing the error, and verify that the error owns final focus.
- SHOULD `Services/HistoryPresentation.cs:109` — Combining a named-delete failure with a refresh failure changes a second user-visible case. Master shows only the failed filenames in that case. Keep that outcome unless the plan explicitly expands the change.

- Search, type, sort, clear/reset and refresh rebuild the visible list. Toggle, select-all and refresh rebuild the visible selection and ZIP state, including after selected delete clears the keys. Hidden selections, stable ties, untokened exclusions and the 50-token cap match master. Failed refresh retains the prior list as before.
- File-table rows, format badges, responsive action classes and callback targets match master. Group, selected and single-file targets are snapshotted at dialog open. Named deletes continue after false returns and preserve exception handling. Delete All retains its bulk call.
- No AGENTS.md violations found. Docker SDK 8 passed all 698 tests at `e40bfdb`. Whitespace check passed. Mobile rendering and native focus were reviewed in source only.

## Round 2 — FIX FIRST (`e40bfdb..ddfd5ea`)

- BLOCKER `Components/Pages/History.razor:451,470,925` — `StateHasChanged()` requests the next render, but an in-flight probe batch can be acknowledged after Confirm sets Pending and promote it early. The actual closing batch then attempts focus before `ConfirmDialog.razor:63` closes the modal and `wwwroot/dialog.js:50` restores its opener.
- Signal completion from the dialog after its close interop returns, then focus the error. The stage tests drive the helper directly and do not exercise overlapping render acknowledgments. [Blazor renderer](https://github.com/dotnet/aspnetcore/blob/v8.0.0/src/Components/Components/src/RenderTree/Renderer.cs#L757-L790)
- RESOLVED `Services/HistoryPresentation.cs:116` — A named-delete failure with a refresh failure shows only the delete error and no success status, matching master.
- Docker SDK 8 passed all 702 tests. Whitespace check passed. Browser focus was assessed from source.

## Round 3 — FIX FIRST (`ddfd5ea..f19bccb`)

- BLOCKER `Components/Pages/History.razor:696`, `Components/ConfirmDialog.razor:58,75` — The connected path waits for opener restoration before focusing the error. But the event sends close interop before the closing render is acknowledged. If the connection drops before close reaches the browser, Blazor replays the render on reconnect, while the close call can time out. With `_wasOpen` already false, render-driven close is skipped and the empty native modal can trap focus. [Blazor render replay](https://github.com/dotnet/aspnetcore/blob/v8.0.0/src/Components/Server/src/Circuits/RemoteRenderer.cs#L167-L224)
- Keep close tied to the acknowledged render and signal History after successful close interop. Preserve a retry path for an interrupted close.
- History is the only caller. Escape, backdrop, Cancel, normal single/group/bulk delete paths, disposal during render-driven close, and permanent `JSDisconnectedException` handling retain their prior paths.
- Docker SDK 8 passed all 700 tests. Whitespace check passed. Browser focus and reconnect were assessed from source.
