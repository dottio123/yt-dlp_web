✅ **Done**

- Matcher recognizes `Please sign in` and yt-dlp’s login hint in YouTube stderr diagnostics. Exact reported error and title false positives covered.
- **Use cookies** defaults on for saved cookies and controls the first attempt. Sign-in failures open Download Options. Home and Cookies share the uploader. API downloads stay anonymous.
- Chrome and Docker fixture verified explicit retries with the original URL and subtitle setting, one invocation per click, saved-cookie defaults, and the HTTP LAN restriction.
- Dark, 1660 × 1000. [Off](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/dark-off.png), [On with uploader](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/dark-on.png), [Sign-in failure](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/dark-sign-in.png), [Saved cookies rejected](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/dark-saved-rejected.png).
- Light, 1660 × 1000. [Off](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/light-off.png), [On with uploader](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/light-on.png), [Sign-in failure](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/light-sign-in.png), [Saved cookies rejected](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/light-saved-rejected.png).
- Docker passed `dotnet build yt-dlp_web.slnx` and `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` (132 passed). Local commit on `feat/youtube-cookies`, 7 files, +287/−118. [All screenshots](C:/Users/admin/AppData/Local/Ghostex/Data/i/cookies-9/) · [cookies-9.md](D:/Git/yt-dlp_web/docs/orchestration/reports/cookies-9.md)

🧪 **Untested**

- Signed-in YouTube downloads with real cookies.
