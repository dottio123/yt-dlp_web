# Design draft: clip, sponsor skipping, download queue (DRH-222, DRH-219)

Status: approved by user (Q21) 2026-12-09.

## Clip a time range (DRH-222)
- Q1: flexible input (90, 1:30, 0:01:30); start or end may be blank. Server validates, then `--download-sections "*start-end"`.
- Q2: always exact cuts (`--force-keyframes-at-cuts`).
- Q3: one range per download.
- Q4: validate against preview length when known.
- Q17: clip fields disabled when more than one URL is entered.
- Q19: clipped files get a suffix like `(clip 1m30s-2m05s)` built from validated times.

## Skip sponsor segments (DRH-222)
- Q5: setting Off / Remove / Mark as chapters (`--sponsorblock-remove` / `--sponsorblock-mark`).
- Q6: default categories sponsor, selfpromo, interaction, music_offtopic. Server allow-list: sponsor, selfpromo, interaction, intro, outro, preview, filler, music_offtopic.
- Q7: category checkboxes in options panel, remembered per browser.

## Download queue (DRH-219)
- Q8: URL box grows to several lines (Q16 note skipped).
- Q9: shared options for the batch.
- Q10: opt-in "Keep downloading if I close this tab", off by default.
- Q11: jobs visible only to the browser that started them (secure browser ID).
- Q12: in-memory registry only.
- Q13: job list on the Download page under the form.
- Q14: cancel, retry, clear finished (no reorder).
- Q15: max 25 URLs per batch.
- Q18: every download (also single URL) is a job; result card still opens for a job started in this tab.
- Q20: keep-running checkbox remembered per browser.

## Lead defaults (stated at sign-off)
- Link preview only for a single URL.
- Finished jobs stay listed until cleared; registry drops a browser's jobs after 24 h idle and keeps at most 50 per browser.
- Concurrency stays with DownloadLimiter (MaxConcurrentDownloads).

## Build order
1. Clip + sponsor skipping (small; OpenCode Go DeepSeek V4.1 Flash high; Gemini Hydrogen review).
2. Queue: Codex Sol 6.2 medium writes the plan (job registry, Home refactor); Go implements; Codex Sol 6.2 review (concurrency).

## Decisions after sign-off
- 2026-12-09 Q22 (plain HTTP, non-loopback, no secure browser ID): per-tab fallback. Downloads, batch box and job list still work, but jobs belong to that tab only: not restored on reload, always cancelled on tab close (keep-running checkbox hidden). Note: "Use HTTPS to keep jobs across reloads." Full features over HTTPS or localhost. BrowserCookieSession unchanged. Overrides plan "Open questions" gating.
- 2026-12-09 Q23/Q24: options panel redesigned to layout C (two-column grid, summary pills, SponsorBlock chips, compact inline clip fields); mockup designs/options-panel-mockups.html. User: auto-scroll to result must still work well.
