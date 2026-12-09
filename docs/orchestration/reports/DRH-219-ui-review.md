# DRH-219 UI Review

## Findings
- BLOCKER: None.
- SHOULD-FIX: None.
- NIT `Home.razor:53,61`: Two separate non-HTTPS notes (`Use HTTPS to keep jobs across reloads.` and `Jobs stay in this tab only.`); merge into one to avoid duplicate copy.
- NIT `Home.razor:527-532`: Mixed batch opens `DownloadErrorCard` (`Download failed.`) without the failing URL alongside `DownloadResultCard`; queue row already shows URL + reason.
- NIT `Home.razor:38`: `<textarea rows="2">` stays 2 lines on 3+ URLs unless manually dragged; auto-growing (e.g. 2–5 rows) fits Q8 better.

## Browser checks (http://localhost:7031, 1280 & 390, dark & light)
- Layout C (1280/390, dark/light): PASS — 0 overflow, textarea + `0 of 25 links`, keep-running row + summary pills, 2-col bento (1-col at 390), focus ring (`2px solid rgb(255, 59, 92)`), contrast OK.
- 1 URL (`https://www.youtube.com/watch?v=jNQXAC9IVRw`, MP3): PASS — job queued -> done, `#download-result` opened and scrolled into view (`top: 576`, `innerHeight: 900`).
- 3 URLs (2 good, 1 `https://example.com/nothing`): PASS — `#clipStart`/`#clipEnd` disabled with `Clip is disabled when more than one URL is entered.`, preview hidden (`0`), statuses updated (`Done`, `Failed`, `Cancelled`), `Failed` showed `Download failed.`, `Cancel`, `Retry`, and `Clear finished` (`0` rows) all worked.
- Reload & keep-running: PASS — `#keepRunning` remembered after reload (`true`); reload mid-download restored job (`Queued` -> `Downloading`); tab close + reopen continued jobs (`Done`, `Done`).
- 26 URLs: PASS — `26 of 25 links`, `Add at most 25 links per batch (26 entered).`, `Download` button disabled.

## Screenshots
- `D:\Git\yt-dlp_web-a78e1957\docs\orchestration\reports\DRH-219-ui\1280-dark.png`
- `D:\Git\yt-dlp_web-a78e1957\docs\orchestration\reports\DRH-219-ui\1280-light.png`
- `D:\Git\yt-dlp_web-a78e1957\docs\orchestration\reports\DRH-219-ui\390-dark.png`
- `D:\Git\yt-dlp_web-a78e1957\docs\orchestration\reports\DRH-219-ui\390-light.png`
- `D:\Git\yt-dlp_web-a78e1957\docs\orchestration\reports\DRH-219-ui\joblist-mixed.png`
