# Clean code wave 2: Package 1 (Download capacity and file discovery)

Read D:/Git/yt-dlp_web/docs/orchestration/designs/clean-code-plan-v2.md and do only Package 1 (Download capacity and file discovery), as described there, touching only the files that package lists. Branch `chore/clean-download-capacity` from current master. Master has changed since the plan was written (PRs #58-#60: cleanup leftovers, ZIP/logs, CSS/tests), so line numbers may drift. Re-check each finding against current code and skip any that is already fixed, saying so in your report.

Rules: no new features and no UI layout changes. Behaviour changes only where the plan marks them. Keep every existing test green and add tests for what you change. Don't touch History.razor or HistoryPresentation.cs (another branch). Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Tests use the Docker SDK 8 fallback in AGENTS.md (build the csproj directly). Logs over about 200 lines are never read whole. Do not publish Live pages or run ghostex show. No screenshots.

Report: commit, push `origin HEAD:chore/clean-download-capacity`, write docs/orchestration/reports/clean-v2-pkg1.md (each finding -> done/skipped/how, diff stat, test count), and end your turn with a 6-line report that starts with your model id.
