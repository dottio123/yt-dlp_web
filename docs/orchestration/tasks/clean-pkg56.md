# Clean code: Packages 5 (stylesheet cleanup) and 6 (tests that misstate coverage)

Read D:/Git/yt-dlp_web/docs/orchestration/designs/clean-code-plan.md and do only Packages 5 (stylesheet cleanup) and 6 (tests that misstate coverage), exactly as described there, touching only the files that package lists.
Also delete the dead component `yt-dlp_web/yt-dlp_web/Components/Home/DownloadProgressCard.razor` (no users anywhere; check with a search first) and any CSS that only it used. Branch `chore/clean-css-tests` from master.

Rules: no new features and no UI layout changes. Behaviour changes only where the plan marks them. Keep every existing test green and add or adjust tests for what you change. Don't touch Home.razor, DownloadNotifier.razor, DownloadService.cs, YtDlpArguments.cs or the registry/tracker files, because another branch is changing them. Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Tests use the Docker SDK 8 fallback in AGENTS.md (build the csproj directly). Logs over about 200 lines are never read whole. Do not publish Live pages or run ghostex show. No screenshots.

Report: commit, push `origin HEAD:chore/clean-css-tests`, write docs/orchestration/reports/clean-pkg56.md (each finding -> done/how, diff stat, test count), and end your turn with a 6-line report that starts with your model id.
