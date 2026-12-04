✅ **Done**

- Reviewed `master...18b37e3` on `feat/youtube-cookies`. Docker solution build, Release publish, `git diff --check`, and 116 tests passed. Reviewed all eight screenshots. [cookies-7.md](D:/Git/yt-dlp_web/docs/orchestration/reports/cookies-7.md)
- `cookies-4` closed for `--ignore-config`, stderr sign-in matching, validated progress, per-browser checkout serialization, and circuit renewal. Inherited-pipe draining is bounded. Checkout releases on normal exits and handled exceptions.
- Q14 covers co-located keys, Q15 covers the `__Host-` Secure cookie, and Q16 covers shared History. Retry diagnostics are suppressed. Browser ID travels in `Set-Cookie` and the protected Blazor marker.

🧪 **Untested**

- Live signed-in YouTube, reverse-proxy TLS, Windows ACLs and process teardown, and a fresh browser run.

⚠️ **Findings**

- BLOCKER `yt-dlp_web/yt-dlp_web/Program.cs:32` — Q14 leaves the historical-key finding open for upgrades. Retire the previously committed key from existing rings before cookie use and document re-upload after rotation.
- BLOCKER `yt-dlp_web/yt-dlp_web/Services/BrowserCookieSession.cs:86` — A cross-site top-level visit omits the Strict cookie and overwrites it, stranding the upload. Bootstrap new IDs from a same-origin request and test an external-link visit followed by reload. [Cookie specification](https://httpwg.org/http-extensions/draft-ietf-httpbis-rfc6265bis.html)
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/DownloadService.cs:269` — Failed kill leaves the checkout and Delete waiting indefinitely. Bound termination, quarantine the checkout until exit is confirmed, and await deletion asynchronously in the circuit.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/CookieStore.cs:301` — Startup and sweep reclaim current-format orphans. Legacy `ytdlp-cookies-*` jars remain outside the root and repeat removal failures are silent. Document legacy cleanup and warn on sweep failures without paths or contents.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/BrowserCookieSession.cs:69` — Renewal gates cross-origin requests and creates no store entry. Throttle writes for existing IDs server-side and test absent ID, wrong or missing Origin, and wrong method.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/BrowserCookieSession.cs:98` — Q15 accepts a spoofable loopback Host or forwarded scheme server-side. A browser on the actual LAN HTTP URL still withholds Secure cookies. Document this boundary and require trusted ingress for forwarded HTTPS. [MDN](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Set-Cookie) · [Microsoft](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/8/forwarded-headers-unknown-proxies)
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Services/BrowserCookieSession.cs:92` — First-hit static and API responses can emit a browser ID without `no-store`. Issue IDs only for the page bootstrap and mark identity responses `no-store`.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/Components/App.razor:24` — Sidebar and gutters missing in both browsers. Layout markup and matching scoped CSS served with HTTP 200 in the test image. Trace CSS loading in the screenshot deployment and assert desktop nav visibility.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/wwwroot/app.css:161` — Disabled chooser shows white-on-light “No file chosen”. Theme the disabled background and `::file-selector-button` using existing tokens.
- SHOULD-FIX `yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj:14` — Existing `NU1903` on `Microsoft.AspNetCore.Components.WebAssembly.Server` `8.0.25`. Update to `8.0.32` or later in the .NET 8 line. [Advisory](https://github.com/advisories/GHSA-qjpx-jqm5-h2c4)
- NIT `yt-dlp_web/yt-dlp_web/Components/Pages/Cookies.razor:116` — `ToLocalTime()` uses the server zone, hence `+00:00` in the UTC test container. Render and label UTC explicitly.
