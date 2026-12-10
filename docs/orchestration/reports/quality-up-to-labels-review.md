# quality-up-to-labels-review
- **BLOCKER**: None.
- **SHOULD-FIX**: None.
- **NIT**: None.
- **Code**: `DownloadOptionsPanel.razor` relabels 2160p–480p options to `"Up to …"` (values & `PreviewQuality.IsEnabled` gating unchanged); `Home.razor` `QualityPill` outputs `"≤{quality}p"` / `"≤{quality}p · MP4"`. No other UI (History, job list, queue rows) shows quality labels.
- **UI**: **PASS** (Docker `ytdlp-review` on `:7031`, stopped/removed). At 1280px & 360px (dark/light), `"Up to 2160p (4K)"` (~98px) fits the 145px select without clipping/overflow, `"≤2160p · MP4"` fits single-line (93.4×22.2px), and `≤` renders cleanly.
- **Screenshots**: `D:\Git\yt-dlp_web-d3181684\docs\orchestration\reports\quality-up-to-ui\picker-1280-dark.png`, `D:\Git\yt-dlp_web-d3181684\docs\orchestration\reports\quality-up-to-ui\picker-360-light.png`, `D:\Git\yt-dlp_web-d3181684\docs\orchestration\reports\quality-up-to-ui\pill-360-dark.png`.
