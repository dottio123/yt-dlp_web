✅ **Done**

- Filtered ≤1 MB Netscape uploads to YouTube and Google domains, encrypted per browser, swept after 24 h idle, and capped at 50 browsers. Verified `/app/config/cookies` uid 1000.
- Passed `ytdlp_browser` into the Blazor circuit. Retried YouTube sign-in failures once with a fresh job token and private temp file. Verified `POST /api/download` stays anonymous.
- UI API uses `BrowserCookieSession.BrowserId` with `ICookieStore.SaveAsync(id, stream, ct)`, `GetStatus(id)`, and `Delete(id)`. Call `IDownloadService.DownloadAsync(req, progress, ct, browserId: id)` and read `DownloadResult.IsSignInError`.
- Docker passed `dotnet build yt-dlp_web.slnx` and `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` (93 passed).
- Committed locally on `feat/youtube-cookies`. Diff stat 16 files, +1081/−50. [cookies-1.md](D:/Git/yt-dlp_web/docs/orchestration/reports/cookies-1.md)

🧪 **Untested**

- Live YouTube, browser circuit interaction, and Windows temp ACLs.

⚠️ **Read this**

- Existing `NU1903` for `Microsoft.AspNetCore.Components.WebAssembly.Server` 8.0.25. Download activity extends storage retention. The browser cookie renews on HTTP page loads.
