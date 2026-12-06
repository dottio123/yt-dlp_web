BLOCKER: None.

SHOULD-FIX:
- `yt-dlp_web/yt-dlp_web/Services/DownloadGroups.cs:79` — `YtDlpArguments.NewJobToken()` switched to `DateTime.UtcNow`, but `DownloadGroups.TryParseToken` creates `new DateTime(...)` (`DateTimeKind.Unspecified`) without `.ToLocalTime()`, so `History.razor:173` shows UTC for tokened downloads vs local time for untokened files — pass `DateTimeKind.Utc` and call `.ToLocalTime()`.
- `yt-dlp_web/yt-dlp_web/Services/YtDlpArguments.cs:203` — `IsPrivateNetworkAddress` only checks `localhost`/`*.localhost` and literal IPs (`IPAddress.TryParse`), so DNS hostnames resolving to private/loopback/metadata IPs (e.g. `metadata.google.internal`, Docker service names) and `0.0.0.0/8` bypass SSRF blocking — check `bytes[0] == 0` and resolve hostnames via `Dns.GetHostAddresses` when `allowPrivateNetworkUrls` is false.

NIT:
- `yt-dlp_web/yt-dlp_web/Dockerfile:35` — `! head -c 512 "$tmp" | grep -Eiq '<!doctype html|<html'` (same in `docker-entrypoint.sh:12`) only rejects HTML error bodies, not plain-text or JSON error responses — verify shebang/ELF magic bytes or run `"$tmp" --version` before `mv`.
- `yt-dlp_web/yt-dlp_web/Services/UpdateService.cs:137` — Post-kill `await proc.WaitForExitAsync()` (same at `UpdateService.cs:209`) has no timeout, so an unkillable child could hold `_runLock` — pass a short timeout `CancellationToken` (e.g., 5s).
- `yt-dlp_web/yt-dlp_web/Services/LoggingService.cs:45` — `DateTimeOffset.Now.DateTime` is identical to `DateTime.Now` (drops offset, keeps `Local` kind); harmless while `LogEntry.Timestamp` remains `DateTime`.
