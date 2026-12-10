# Design: browser notifications and tab-title progress (DRH-226, part 1)

Linear: https://linear.app/dontrehudson/issue/DRH-226 — this part covers browser notifications and tab-title progress only. The webhook option (ntfy / Discord / JSON POST) is out of scope for now.

## Goal
Long downloads shouldn't need you to watch the tab: the tab title shows progress, and the browser notifies you when downloads end.

## Decisions (design round 1, 2026-12-10, all answered by user)
- Q1 Events: notify on finished AND failed.
- Q2 When: only when the tab is in the background (`document.hidden` or window not focused).
- Q3 Opt-in: a "Notify me" toggle on Home; the browser permission prompt runs when it is switched on; choice stored per browser (localStorage). Toggle disabled with a short hint when notifications are unavailable (not a secure context, API missing, or permission denied).
- Q4 Batches: jobs submitted together get ONE summary notification when the whole batch has ended ("5 finished, 1 failed"); a single download gets its own notification (title + Finished/Failed).
- Q5 Tab title shows progress always while downloading: `42% · YT-DLP Web`.
- Q6 Several active: `3 downloading · 42% · YT-DLP Web` (average percent across active downloads). (changed 2026-12-10: run-based overall progress — `N of M · P% · YT-DLP Web` over all jobs since the last idle moment, finished = 100, queued = 0, so a batch percent keeps rising instead of resetting per download)
- Q7 After the last download ends: `✓ Done · YT-DLP Web` or `✕ Failed · YT-DLP Web` (any failure in the last run) until the tab becomes visible/focused again, then the normal title.
- Q8 Click: focus the tab and open that download's result card; a batch summary focuses the tab on the Downloads list.

## Lead decisions (defaults, easy to change)
- Client-side only: Blazor Home page drives a small JS module via interop; no server push, no service worker, no new endpoints.
- Notification text never contains cookies, browser IDs or full file paths: video title (or file name) only.
- Queued jobs count as active for the count but not the average until they report progress.
- Keep dark/light themes; toggle sits with the Downloads card controls.

## Rejected
- Ask permission automatically on first download (browsers often block unprompted requests).
- One notification per download in a batch (noisy).
- Background-only tab title (more states, same value).

## Risks
- Notifications need HTTPS or localhost; on plain-HTTP LAN installs the toggle is disabled with a hint.
- Background tabs throttle timers; title updates come from Blazor render, which still runs over the SignalR circuit.
- Muse Ember 1.1 free (user's choice) ends 2026-12-15; review by Claude Opus until 17:00 2026-12-10, then Gemini Hydrogen.

## Addendum 2026-12-10: download-started feedback (Q15)
User picked (Q15): button feedback, sticky mini progress bar, and a "started" notification through the notifications system (instead of a toast), controlled by the Notify me toggle.
- Button: Download shows a spinner while submitting, then "Added ✓" / "Added N ✓" for about 2 s, then returns to normal (still usable for more links).
- Sticky bar: while the Downloads card is out of view and downloads are active, a slim bar pinned to the bottom of the window shows the active download title (or "N downloading") and overall %; click scrolls to the Downloads card; hidden when the card is in view or nothing is active. Both themes, 390 px.
- Started notification (Lead decision, easy to change): when Notify me is on, a "Download started" notification (title or "N downloads started") shows on submit even while the tab is visible (exception to Q2 for start events only), auto-closes after about 4 s; clicking focuses the tab and scrolls to Downloads. Finish/fail notifications keep the Q2 background-only rule.
