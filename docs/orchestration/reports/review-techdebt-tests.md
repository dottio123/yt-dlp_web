✅ **Done:**
- Deleted stray `yt-dlp_web/Program.cs` (empty file); kept `yt-dlp_web/yt-dlp_web/Program.cs` untouched.
- Deleted unused `yt-dlp_web/yt-dlp_web/wwwroot/index.html`.
- `yt-dlp_web.slnx`: removed `/Solution Items/` entries for `bin/Debug/net8.0/tools/ffmpeg.exe` and `yt-dlp.exe`.
- `docker-compose.yml`: removed unused `yt-dlp-web_data` volume; replaced `UPDATE_YTDLP=1` with `UPDATE_YTDLP=${UPDATE_YTDLP:-1}`.
- `tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj`: added `Microsoft.AspNetCore.Mvc.Testing 8.0.*`.
- Added `tests/yt-dlp_web.Tests/ApiEndpointsTests.cs`: `WebApplicationFactory<Program>` with isolated temp ContentRoot; covers `/healthz`, `/api/downloads` GET/DELETE, `/download/{fileName}` (200/404/traversal), `/download-zip/{token}` (zip/400), `/api/download` (400/200), `/api/update` (200).
- Added `tests/yt-dlp_web.Tests/FileVersionServiceTests.cs`: `Version()` hash for existing file, "0" fallback for missing file, caching, empty input.
- Expanded `tests/yt-dlp_web.Tests/UpdateServiceTests.cs`: missing-executable failure, subprocess execution via temp script (up-to-date, updated, failure exit code).
- Guarded all 4 `File.SetUnixFileMode` calls with `if (!OperatingSystem.IsWindows())` (zero CA1416 warnings).
- Stubbed `IDownloadService` and kept `IUpdateService` backed by real `UpdateService` + fake stub script so `/api/update` works on any OS.
- Commit `8ffe39f` on branch `ghostex/b00a92d7` with `[skip ci]`; not pushed.

📊 **Diff stat:** 10 files changed, 408 insertions(+), 28 deletions(-).

🧪 **Tests:** 275 passed, 0 failed, 0 skipped, 0 warnings (Docker: `mcr.microsoft.com/dotnet/sdk:8.0-alpine`).
