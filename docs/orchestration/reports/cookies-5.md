✅ **Done**

- Fixed 1 and 5. `--ignore-config` on every invocation. Sign-in errors require a known `ERROR: [youtube]` diagnostic on stderr.
- Fixed 2, 6, and 7. Owner-only temp root with startup and sweep cleanup, serialized checkouts per browser, and cancellation plus drain before deletion returns.
- Fixed 3 and 4. Bounded pipe draining on exit and cancellation. Validated numeric progress and fixed stage text.
- Fixed 8. Circuit activity renews `ytdlp_browser` by same-origin POST, including on HTTP LAN deployments. [Fetch Metadata](https://www.w3.org/TR/fetch-metadata/#fetch-integration)
- Docker passed `dotnet build yt-dlp_web.slnx` and `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` (109 passed). Orphan cleanup passed as uid 1000. Local commit on `feat/youtube-cookies`, 14 files, +712/−186. [cookies-5.md](D:/Git/yt-dlp_web/docs/orchestration/reports/cookies-5.md)

🧪 **Untested**

- Live browser circuit, live YouTube, and Windows ACLs and process teardown.

⚠️ **Open issues**

- WAIT on key wrapping, HTTPS/`__Host-`, and private cookie-assisted downloads. Existing `NU1903` for `Microsoft.AspNetCore.Components.WebAssembly.Server` 8.0.25.
