✅ **Done**

- Issuance and renewal use `__Host-ytdlp_browser` with Secure, HttpOnly, SameSite=Strict, Path=/ and no Domain. Legacy IDs expire and are ignored.
- HTTPS, forwarded HTTPS, and HTTP loopback allow cookie features. Plain HTTP LAN disables upload, deletion, and cookie retries. Existing forwarded-header configuration retained.
- Documented shared History and the decryption risk of `config/keys` and `config/cookies` backups in the deployment and cookie guidance. Updated `AGENTS.md`.
- Docker passed `dotnet build yt-dlp_web.slnx` and `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` (116 passed). Local commit on `feat/youtube-cookies`, 8 files, +150/−21. [cookies-6.md](D:/Git/yt-dlp_web/docs/orchestration/reports/cookies-6.md)
- Chrome 158.0.8127.38 and Firefox 155.0 kept and renewed the Secure cookie on `http://localhost`. Fixture upload survived reload. LAN controls disabled. [Chrome start](C:/Users/admin/.local/share/ghostex/i/cookies-6/chrome-localhost.png), [Chrome upload](C:/Users/admin/.local/share/ghostex/i/cookies-6/chrome-upload.png), [Chrome reload](C:/Users/admin/.local/share/ghostex/i/cookies-6/chrome-reload.png), [Chrome LAN](C:/Users/admin/.local/share/ghostex/i/cookies-6/chrome-http-lan.png), [Firefox start](C:/Users/admin/.local/share/ghostex/i/cookies-6/firefox-localhost.png), [Firefox upload](C:/Users/admin/.local/share/ghostex/i/cookies-6/firefox-upload.png), [Firefox reload](C:/Users/admin/.local/share/ghostex/i/cookies-6/firefox-reload.png), [Firefox LAN](C:/Users/admin/.local/share/ghostex/i/cookies-6/firefox-http-lan.png)

🧪 **Untested**

- Live reverse-proxy TLS and signed-in YouTube downloads.

⚠️ **Open issues**

- Legacy uploads need re-uploading. Existing `NU1903` for `Microsoft.AspNetCore.Components.WebAssembly.Server` 8.0.25.
