# Cleanup leftovers review — FIX FIRST

Reviewed `master` (`9f82471`) ... `origin/chore/cleanup-leftovers` (`012536b`), 15 files.

- **BLOCKER — `YtDlpArguments.cs:48`, `YtDlpArgumentsTests.cs:343`.** The shared English list silently drops tracks outside its 13 tags. yt-dlp 2026.12.06 selected `en-x-autogen` and `en-KE` with `en.*` in an offline selector fixture. The new value dropped both. Vimeo uses `en-x-autogen` for English captions. Preserve genuine English tracks while filtering translations, and add coverage for extractor-specific tags. [Vimeo track documentation](https://developer.vimeo.com/player/sdk/embed), [yt-dlp matching](https://github.com/yt-dlp/yt-dlp/blob/master/yt_dlp/utils/_utils.py#L4942-L4967).
- **SHOULD — `Home.razor:370,715–720`.** Every open circuit keeps full snapshots for every terminal job it sees, including other tabs’ pruned results, without expiry or a capacity limit. This retains result payloads and file lists indefinitely. Bound click history or retain compact details only for jobs that can produce a clickable notification.
- **SHOULD — `Home.razor:739–741,804–813,1230–1236`.** Clicking a pruned sign-in failure sets and preserves `cookieRetryJobId`, so the UI offers “Try again” and an upload can end with “Nothing to retry.” Keep the restored error visible and only arm cookie retry for a live failed row.

- **Verified.** Registry prune, clear, lookup and expiry share `_gate`. The cache exposes entries for up to 2 minutes and caps each owner at 200, with expiry removed on access or writes. The tracker deduplicates live and pruned IDs and consumes each pending outcome once. The resolver routes listed cancellations to Downloads and pruned successes to History.
- **Verified.** UTF-8 flags leave the progress template and line parsing unchanged. yt-dlp 2026.12.06 accepted `--encoding utf-8`. Searches confirmed the removal of `TitleOnly` from code and tests. `--sub-langs` is one allow-listed `ArgumentList` value, `all` stays `all`, and the URL still follows `--`.
- **Proof.** Docker SDK 8 ran 695 tests with zero failures or skips. `git diff --check` passed. The offline yt-dlp fixture retained `en-orig`, removed `en-ar`, and reproduced the English-track losses above.
- **Untested.** Live two-tab browser behavior, notification clicks, Windows/IIS decoding, and YouTube rate limiting.
