# DRH-219 Final UI Pass (051d49d)

- **Verdict**: SHOULD-FIX (1 polish regression; all other checks PASS)
- **SHOULD-FIX**: `Home.razor:860` `AutoGrowUrlBox()` calls `ytTextarea.autoGrow("mediaId")`, but `<textarea id="mediaUrl">` (`Home.razor:38`); `getElementById` returns `null`, so box stays 59px (`styleHeight: ""`) for 1, 4, and 10 URLs.
- **1280/390 dark & light**: PASS — clean layout, 0 horizontal overflow at 390px.
- **Textarea growth (1/4/10 URLs)**: FAIL — `clientHeight: 59` across all (`scrollHeight`: 59 / 101 / 228).
- **Batch error card naming**: PASS — `https://example.com/nothing — Download failed.` rendered in `#download-error`.
- **Job list**: PASS — 4-item mixed batch shows Failed, Downloading %, Done + Retry/Cancel/Show result/Save/Clear finished.
- **1-URL result + auto-scroll**: PASS — `#download-result` visible in viewport (`scrollY: 508`, `cardTopInViewport: 489`).
- **Reload restore**: PASS — `Done` job restored after `page.reload()` on `localhost`.
- **Single HTTP note**: PASS (inspection) — one `<span class="url-note">` at `Home.razor:53` (hidden on loopback `localhost`).
- **Screenshots**: `1280-dark.png`, `1280-light.png`, `390-dark.png`, `390-light.png`, `batch-mixed.png` in `docs/orchestration/reports/DRH-219-ui-final/`.

## Recheck (cfea732)
- **Verdict**: PASS — all checks pass; no blockers, should-fix, or nits.
- **Textarea growth (1/4/10 URLs)**: PASS at 1280 (`clientHeight`: 59 / 101 / 186, `overflowY`: hidden / hidden / auto) and 390 (`clientHeight`: 59 / 186 / 186, `overflowY`: hidden / hidden / auto).
- **Screenshots**: overwritten in `docs/orchestration/reports/DRH-219-ui-final/` (`1280-dark.png`, `1280-light.png`, `390-dark.png`, `390-light.png`, `batch-mixed.png`).
