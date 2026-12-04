✅ **Done**

- Reviewed `master...573f5d8` on `feat/youtube-cookies`. `git diff --check master...573f5d8` passed. [cookies-4.md](D:/Git/yt-dlp_web/docs/orchestration/reports/cookies-4.md)

🧪 **Untested**

- Tests, live Blazor hand-off, and Windows/Linux process teardown.

⚠️ **Findings**

- BLOCKER `yt-dlp_web/yt-dlp_web/Program.cs:32` — Unwrapped keys and cookie ciphertext share the config volume. Use a fresh ring with key wrapping backed outside that volume and retire the historically committed key. [ASP.NET Core key storage](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/implementation/key-encryption-at-rest)
- BLOCKER `yt-dlp_web/yt-dlp_web/Services/CookieStore.cs:247` — App crash or failed deletion leaves a plaintext jar outside sweep coverage. Use a dedicated owner-only temp root and reclaim orphaned jars at startup and failed deletions during sweep.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/DownloadService.cs:258` — Inherited pipes can outlive yt-dlp and stall cleanup past timeout. Bound pipe draining on exit and cancellation, then release the checkout independently.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/DownloadService.cs:245` — Cookie retries still forward unchecked progress text from child output. Parse exact progress records and emit only validated numeric values and fixed stage text.
- BLOCKER `yt-dlp_web/yt-dlp_web/Services/BrowserCookieSession.cs:36` — HTTP exposes the browser bearer ID, and the current cookie name permits sibling-domain fixation. Require trusted HTTPS for cookie operations and use a `__Host-` cookie with `Secure`.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Components/BrowserCookieBridge.razor:18` — Circuit activity refreshes the store without renewing the browser cookie. Renew both through same-origin HTTP so reloading after 24 h of circuit use retains access.
- BLOCKER `yt-dlp_web/yt-dlp_web/Services/YtDlpArguments.cs:64` — Ambient yt-dlp config can add cookies to the initial attempt and `/api/download`. Pass `--ignore-config` on every attempt. [yt-dlp configuration](https://github.com/yt-dlp/yt-dlp#configuration)
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/DownloadService.cs:290` — Sign-in substrings in arbitrary output can trigger authenticated retries. Match known YouTube sign-in diagnostics and exclude normal output.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/CookieStore.cs:230` — Parallel retries from one browser discard the second jar update. Serialize checkout through check-in per browser and retain the ciphertext check for upload and delete races.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/CookieStore.cs:132` — Deleting during a retry leaves that session usable in the running child. Cancel and drain active checkouts before reporting deletion complete.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Program.cs:106` — Successful cookie-assisted files enter the anonymous downloads directory. Keep those outputs private and gate listing, playback, and download on the owning browser ID.
