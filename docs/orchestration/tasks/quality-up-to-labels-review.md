# Task quality-up-to-labels-review: review + UI pass (read-only)

PR: https://github.com/dottio123/yt-dlp_web/pull/35 (branch checked out here). Diff: `origin/master...HEAD`. Builder report: docs/orchestration/reports/quality-up-to-labels.md. Read-only: do NOT edit, commit or push anything except your report and screenshots.
1. Code: quality option labels "Up to …" (values, `PreviewQuality.IsEnabled` gating unchanged); summary pill `QualityPill` "≤2160p" / "≤2160p · MP4". Anything else showing the old labels (History, job list, queue rows)?
2. UI pass: `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-review .`, `docker run --rm -d -p 7031:8080 --name ytdlp-review ytdlp-review`, http://localhost:7031. At 1280 and 360 wide (dark and light): the longer labels fit the quality select in the options grid without clipping or overflow; the pill with "≤2160p · MP4" fits without wrapping; the "≤" glyph renders. Stop/remove the container.
Screenshots to docs/orchestration/reports/quality-up-to-ui/: picker-1280-dark.png, picker-360-light.png, pill-360-dark.png. List full paths.
Report: docs/orchestration/reports/quality-up-to-labels-review.md, BLOCKER / SHOULD-FIX / NIT + UI pass/fail, 10 lines max; end your turn with it. Do not publish pages. Report tersely. Logs over about 200 lines are never read whole: read only the failing lines.
