# Cleanup leftovers Round 2 — FIX FIRST
Reviewed `012536b..736f5dd` and the call sites it touches.

- **BLOCKER — `YtDlpArguments.cs:56–65`, `YtDlpArgumentsTests.cs:344`.** The yt-dlp 2026.12.06 selector kept YouTube translation-shaped keys `en-ca`, `en-my`, `en-mt`, `en-haw`, and `en-bho`, and rejected genuine English tags `en-NO`, `en-BE`, and `en-CA-x-autogen`. The same case-insensitive key can represent a region or a translation. Use extractor context or translation metadata and cover both cases. [YouTube language codes](https://github.com/yt-dlp/yt-dlp/issues/14889) · [yt-dlp selector](https://github.com/yt-dlp/yt-dlp/blob/2026.12.06/yt_dlp/utils/_utils.py#L4942-L4967).
- **SHOULD — `TerminalClickHistory.cs:44–51,69–77`.** Expiry removes dictionary entries but leaves IDs in the eviction queue. A C# probe left 300 queued IDs with zero live entries. Re-recording an expired ID also let its stale queue node evict a newer entry before the oldest current one. Expire both structures together.
- **SHOULD — `Home.razor:179,816–824,1212–1215,1227–1250`.** Clicking a pruned sign-in failure no longer arms its retry, and the error card disables Retry. If another live failure already armed the cookie prompt, the prompt stays visible beside the restored error and “Try again” retries the other download. Bind the visible prompt to the displayed failure.

- **Verified.** `en`, `en-orig`, `en-US`, `en-KE`, and `en-x-autogen` survive. `en-ar`, `en-de`, and `en-zh-Hans` are excluded. The selector is one `ArgumentList` value, and `all` remains unchanged (`YtDlpArguments.cs:185–190`, `DownloadService.cs:101`).
- **Proof.** Docker SDK 8 passed all 700 tests. `git diff --check` passed. The selector and history probes ran offline. Live browser notification clicks, cookie upload, and YouTube rate limiting remain untested.

## Round 3 — FIX FIRST
Reviewed `736f5dd..f54a645` and the call sites it touches.

- **BLOCKER — `YtDlpArguments.cs:169–182,200–203`.** In yt-dlp 2026.12.06, `skip=translated_subs` skips translations of manual captions. With Embed Subtitles enabling automatic captions, a French automatic track still produces English `en` with `tlang=en`, which `en.*` selects. An offline probe of the upstream loop reproduced this and confirmed original English still yields `en` and `en-orig`. Filter translated automatic tracks using track metadata. [YouTube extractor](https://github.com/yt-dlp/yt-dlp/blob/2026.12.06/yt_dlp/extractor/youtube/_video.py#L4385-L4420).
- **SHOULD — `Home.razor:775–776,1234–1239,1257`, `DownloadOptionsPanel.razor:129–134`.** Restoring a pruned failure hides another job's retry prompt. With no saved cookies, the generic upload remains visible and still captures the other job's armed ID. Bind the ID at upload start only when the retry prompt applies to the displayed failure.
- **Verified.** Both history structures expire together and eviction preserves re-recorded entries. `en.*` keeps regional and extractor tags. The extractor option has one `ArgumentList` value and is omitted for `all` and requests without subtitles.
- **Proof.** All 706 Docker tests and `git diff --check` passed. Live cookie uploads and YouTube rate limiting remain untested.
