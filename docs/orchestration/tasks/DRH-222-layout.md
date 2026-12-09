# Task DRH-222-layout: build options panel layout C (round 3 on your branch)

User picked layout C from D:/Git/yt-dlp_web/docs/orchestration/designs/options-panel-mockups.html (section "C. Two-column grid + active…"; report: D:/Git/yt-dlp_web/docs/orchestration/reports/options-panel-mockups.md). Read section C of that HTML for structure and CSS; the mockup is the spec. It is ~88 KB: read only section C and its CSS rules (grep for the class names), not the whole file.

## Build (on feat/drh-222-clip-sponsorblock, this worktree)
- `Components/Home/DownloadOptionsPanel.razor`: 2-column grid on desktop, 1 column at phone widths; summary pills for active choices as in C; SponsorBlock categories as chip toggles (keep them real checkboxes or `aria-pressed` buttons, keyboard-focusable, visible focus ring); compact inline clip fields (`Start [  ] – End [  ]`, ~78px, `tabular-nums`, placeholders `0:00` and `End`).
- Styles in `wwwroot/app.css` with existing CSS variables; both dark and light themes. Bump the app.css version query where it is referenced if the project versions it.
- Keep every existing option, binding, persistence (options.js) and validation message working. Do NOT add the queue's URL textarea or keep-running checkbox (later task).
- User note: "make sure the auto scroll down still works well". The Download page scrolls to the result/error card when a download finishes (DRH-235). Confirm that code path still targets the right element after the layout change and that a taller/shorter panel does not break it; fix if needed.

## Do not touch
Services/*, auth/cookies code, config/, .env/key files, CI workflows.

## Check (must pass)
Docker test fallback in AGENTS.md; plus `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-layout .` succeeds. Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Commit, push `origin HEAD:feat/drh-222-clip-sponsorblock`, append "Round 3" to docs/orchestration/reports/DRH-222.md (8 lines max, include how you checked auto-scroll) and end your turn with it. Do not publish pages. Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
