BLOCKER: none
SHOULD-FIX: none
NIT: `yt-dlp_web/yt-dlp_web/Components/Home/DownloadOptionsPanel.razor:145` — `.options-chip-toggles` not dimmed when `SponsorBlockMode == "off"` (mockup C used `opacity: 0.52`); keep or add `.is-dimmed` later.
NIT: `yt-dlp_web/yt-dlp_web/Components/Pages/Home.razor:122` — `.options-summary-row` sits on its own row (right at 1280, left at 390) since `Keep downloading` row isn't on this branch yet; works cleanly.

Code review:
- `DownloadOptionsPanel.razor`: all `@bind`, IDs (`#quality`, `#clipStart`, `#clipEnd`, `#sponsorBlockMode`, `#sponsor-*`, `#useCookies`), and `[role="alert"]` validation unchanged.
- `DownloadOptionsPanel.razor:150-156`, `app.css:780-793`: SponsorBlock chips are real `<input type="checkbox">` inside `<label>` with `opacity: 0` + `:focus-within` `2px solid var(--accent-red)` ring.
- `Home.razor:467-500`: `QualityPill`, `ClipPill` (hidden on `ClipError`), `SponsorBlockPill` render accurately; `app.css:645-870` uses existing CSS variables.

UI pass (1280x900 & 390x844, dark & light):
- Grid: 2-col (`442px` cards, `419px` panel height) at 1280, 1-col (`281px` cards, `821px` height) at 390; `0` horizontal overflow.
- Clip & chips: `78px` mono clip inputs align cleanly; SponsorBlock chips wrap 1 row (1280) / 4 rows (390); focus ring verified (`2px solid rgb(255, 59, 92)`).
- Error states: `2:00`–`1:00` shows `"Clip end must be after clip start."`, hides `ClipPill`, disables Download; `Remove` + 0 categories shows `"Select at least one sponsor category."`, disables Download.
- Auto-scroll (`https://example.com/nothing`): `ytScroll.to("download-error")` smooth-scrolls cleanly with no overshoot or sticky-header occlusion (`1280`: `scrollY=43`, rect `727..856`; `390`: `scrollY=749`, rect `593..781`).

Screenshots:
- `D:\Git\yt-dlp_web-8cac0f1b\docs\orchestration\reports\DRH-222-ui-c\1280-dark.png`
- `D:\Git\yt-dlp_web-8cac0f1b\docs\orchestration\reports\DRH-222-ui-c\1280-light.png`
- `D:\Git\yt-dlp_web-8cac0f1b\docs\orchestration\reports\DRH-222-ui-c\390-dark.png`
- `D:\Git\yt-dlp_web-8cac0f1b\docs\orchestration\reports\DRH-222-ui-c\390-light.png`
- `D:\Git\yt-dlp_web-8cac0f1b\docs\orchestration\reports\DRH-222-ui-c\scroll-390.png`
