# Clean code: Package 2 (History rendering and delete feedback)

Read D:/Git/yt-dlp_web/docs/orchestration/designs/clean-code-plan.md and do only Package 2 (History rendering and delete feedback), exactly as described there, touching only the files that package lists. Branch `chore/clean-history` from master.

Rules: no new features and no UI layout changes. Behaviour changes only where the plan marks them. Keep every existing test green and add or adjust tests for what you change. Don't touch Home.razor, DownloadNotifier.razor, DownloadService.cs, YtDlpArguments.cs or the registry/tracker files, because another branch is changing them. Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Tests use the Docker SDK 8 fallback in AGENTS.md (build the csproj directly). Logs over about 200 lines are never read whole. Do not publish Live pages or run ghostex show. No screenshots.

Report: commit, push `origin HEAD:chore/clean-history`, write docs/orchestration/reports/clean-pkg2.md (each finding -> done/how, diff stat, test count), and end your turn with a 6-line report that starts with your model id.
