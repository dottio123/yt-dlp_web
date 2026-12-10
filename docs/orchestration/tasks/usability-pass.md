# Task usability-pass: find UX improvements (read-only audit)

The user wants a usability pass over the whole app: what can be made easier, clearer or faster for someone self-hosting it. Audit only: do NOT edit project code.

## How
- Use the running test server http://localhost:7023 (current master: download queue, clip/SponsorBlock, link preview, History, Logs, Cookies page, notifications + tab title, PWA, dark/light). Walk the real flows in a browser at 1280 px and 390 px, both themes: paste link -> options -> download -> progress -> result/player -> Save; batch of several links; clip; History (play, select, zip, delete); Logs filters; Cookies upload; About; errors (bad URL, failed download).
- YouTube is rate-limiting this machine: for real downloads use a small non-YouTube file (e.g. https://samplelib.com/mp4/sample-5s.mp4) and judge YouTube-only parts from the UI and code (`Components/`, `wwwroot/app.css`).
- Already decided/being changed, don't re-propose: clip + Embed subtitles hint (another thread is changing that label now), notification design (docs/orchestration/designs/notify-tab-progress.md).
- Look for: confusing labels or option grouping, too many clicks, missing feedback or empty/loading/error states, defaults, keyboard and screen-reader gaps, mobile layout, consistency between pages, things a first-time user wouldn't find.

## Output
1. A Live page file at D:/Git/yt-dlp_web/docs/orchestration/reports/usability-pass.html, title exactly "Usability pass". Start with `ghostex visual guide pages` for the page rules. Findings grouped into 3-6 bundles (e.g. "Download form", "Progress and results", "History", "Mobile", "Accessibility"), each finding: what's wrong (one line), the fix (one line), effort S/M/L, impact high/med/low; at most 25 findings, best first. Embed at most one screenshot per bundle (inline data URI or relative path next to the html) where it shows the problem. End with a question: which bundles to build (multi-pick), with your recommendation marked.
2. Do not publish the page (`ghostex show` is the Lead's job). Report the file's full path.

## Constraints
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).
- No code changes, no commits on master.

## Report
End your turn with 8 lines max: the page path, bundle names with finding counts, your top 3 picks. Report tersely.
