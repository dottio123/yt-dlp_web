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
- Caveat: backend retry keeps the row's recorded cookie choice. Sign-in retry after uploading cookies therefore submits a fresh job with `UseSavedCookies: true`; the failed row stays until Clear finished.
