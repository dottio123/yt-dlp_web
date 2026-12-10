# cleanup-leftovers — DRH-255 + UTF-8/TitleOnly fixes, plus Codex review fixes
- Subtitles: `en.*` plus leading-dash exclusion `-en-(?!orig$|x-|regions)(ISO639-1+ceb/fil/hmn/iw/jw/yue)(-.+)?`; keeps en/en-orig/en-US/en-KE/en-x-autogen/Vimeo tags, drops en-ar/en-de; "all" stays "all".
- Click history: `TerminalClickHistory` keeps only locally submitted singles' Done/Failed (Done state-only, Failed snapshot), 30-min expiry, cap 100 — no unbounded/other-tab retention.
- Cookie retry: `ShowFailure(mayArmCookieRetry)` arms sign-in cookie retry only for live failed rows; pruned sign-in click keeps the error visible with Retry disabled (`CanRetryErrorJob` live-only).
- Unchanged from 012536b: registry pruned record (2 min, max 200) feeding trackers, fitted queue-full message, UTF-8 ProcessStartInfo + `--encoding utf-8`, TitleOnly removal.
- Tests: Docker SDK 8 build 0 warnings, 700 passed/0 failed; offline yt-dlp 2026.12.6 `orderedSet_from_options` fixture keeps en/en-orig/en-US/en-KE/en-x-autogen, drops en-ar/en-de. Diff vs master: 17 files, 780 insertions(+), 92 deletions(-) (incl. this report). Untested: live two-tab clicks, Windows mojibake, live 429.
