# DRH-219 UI report

- Task 4: Home admits every single-URL download through `DownloadJobRunner`; `BrowserSession.BrowserId` owner or `DownloadJobOwner.NewTab()` (Q22), 1 s snapshots, cancel via runner, result/error cards from job results, scroll kept.
- Task 5: `DownloadJobList.razor` under the form: queued/downloading %, done title + Save/Show result, failed reason, cancelled; cancel/retry/clear finished; local-only auto-focus, reload and second tab can open results.
- Task 6: 25-line textarea with count, CRLF/LF/blank normalization, per-line errors before admission, preview only for one URL (version guard), clip disabled and omitted for batches, shared options and SponsorBlock per request.
- Task 7: keep-running checkbox restored once from `yt_dlp_download_options` (`KeepRunning`), persisted on change, captured per submission, hidden without a secure browser ID.
- Task 8: API tests cover abort propagation, server-derived IP, response shape, no queue row, and real `DownloadService` + POSIX fake sharing one permit (waiter cancelled launches nothing, running job partial removed, successor done); `DownloadUrlListTests` covers 0/1/25/26 and malformed lines.
- Diff: 8 files changed, 1110 insertions(+), 162 deletions(-). Commits: `020ef7b`, `262a2f9`, `b352e62`, `3d8ee14`, `9033b3e`.
- Checks: full Docker fallback 363 passed, 0 failed, 0 skipped; `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-queue .` OK; smoke container `/` renders textarea, queue and note paths.
- Not checked: real-browser journies (reload/reconnect/opt-in, cookie upload after sign-in, localStorage persistence, dark/light visual pass); no browser tool in this environment.
- Services untouched; no extra accessor was needed.
- Caveat (superseded by Round 2): the original sign-in retry submitted a fresh job and left the failed row; the atomic cookie-enabled retry replaced it.

## Round 2
- Item 1: upload binds the failed job id at `UploadingChanged(true)`; completion calls `Retry(..., useSavedCookies: true)` which atomically replaces the row, keeps its keep-running choice, and reports "already cleared or retried" on a null claim.
- Item 2: `DownloadQueueRefresh` is created before the storage await, the post-await continuation stops when disposed, `DisposeAsync` cancels and joins the loop, and preview/update callbacks guard `disposed`.
- Items 3/4: `DownloadJobRunner.Retry` returns the exact replacement id now (registry gained an optional `useSavedCookies` override for item 1), and the page picks the latest completion by `UpdatedAt`.
- Item 5: API tests use the real browser identity, gate both waiting snapshots through a TCS (300 ms delay removed), and new tests cover atomic/cleared/cookie retry and refresh-loop disposal.
- Checks: Docker fallback 370 passed, image build and `/` smoke OK. Not checked: dispose during the init JS await (no bUnit); that guard is inspection-only, loop join is tested.

## Round 3
- Merged the two non-HTTPS notes into `Jobs stay in this tab only. Use HTTPS to keep jobs across reloads.`
- Batch failures now name the item (`DownloadFailureText`: file title or URL); single-URL failures keep the plain message.
- URL box auto-grows 2→8 rows then scrolls (`textarea.js` + `max-height`) for typing and programmatic changes; Docker fallback 375 passed, image build and `/` smoke OK; visual growth not browser-tested here.

## Round 4
- 1: `CookieUpload` fires the start/stop callbacks for the "Try again" path with existing cookies; Home binds the failed id at start, retries it atomically with saved cookies, and clears the prompt only if it still matches that id.
- 2: the API progress poller is now an awaited, timeout-linked cancellable loop with no detached task.
- Checks: Docker fallback 377 passed; new `CookieUploadTests` covers the Try-again callback sequence and the no-existing-cookies no-op.
