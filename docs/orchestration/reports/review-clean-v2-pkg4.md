# MERGE — Package 4 review

Reviewed `origin/chore/clean-home` (`43fb40a`) against `master` (`d11b5c0`). Paths below are relative to `yt-dlp_web/yt-dlp_web/`.

- NIT — `Components/Home/DownloadUrlList.cs:35` and `Components/Home/DownloadUrlList.cs:50`. The public list overloads make the previously valid `CountLabel(null)` and `Error(null)` ambiguous at compile time. Existing callers pass typed arguments. Make the list overloads private to preserve the nullable string API.
- Both accepted retries transfer batch membership and update both trackers before refresh. The registry clones the authoritative request for the replacement and its attempt. The removed Home dictionary only served its own bookkeeping.
- Thumbnail attachment generation still escapes the filename and passes the URL to the result card. Closing or replacing the result clears the attachment link.
- Typing and paste refresh the URL cache through `UrlChanged`. Share prefill and clear refresh it directly. Retry uses the stored request, editing uses the input binding, and saved options never write the URL. Preview cancellation and submission still use the current input.
- First render keeps options, share prefill, runner open/refresh/start, shortcut bind and final syncs in order. Later renders acknowledge terminal jobs before interop and retain the disposal guards and result/error/jobs/URL scroll order, with focus after URL scroll.
- Older saved payloads retain the same defaults and null-category behavior. Touched cookie and keep-running choices, missing-cookie handling and remembered quality retain their precedence.
- Docker SDK 8 ran 730 tests with zero failures or skips. Diff whitespace check passed. Home interaction paths were traced in source. Browser journeys were not run.
