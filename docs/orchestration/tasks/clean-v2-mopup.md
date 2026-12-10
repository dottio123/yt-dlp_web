# Clean code wave 3: mop-up of plan v2 extras

Read D:/Git/yt-dlp_web/docs/orchestration/designs/clean-code-plan-v2.md. Packages 1-6 of v1 and v2 are merged (PRs #58-#64), except these v2 findings, which are yours. Branch `chore/clean-mopup` from current master. Line numbers have drifted, so re-check each finding against the current code and skip any that is already fixed, saying so.
1. Package 3: "Collapsed groups still build and render their full file tables" (History.razor). Render the file table only for expanded groups. Keep expand/collapse, focus, selection and ZIP behaviour.
2. Package 5: Logs.razor "search and clipboard renders recount the same capped log set three times". Compute the counts once per change.
3. Package 6: the remaining app.css items. Dead selectors at the plan's lines 679 and 2404 if still unused (search Razor, .razor.css, C# strings and JS first). Mobile History search/expand sizing split across repeated selectors. The select padding duplicated between app.css and NavMenu.razor.css. Consolidate without changing specificity or the reduced-motion cascade.

Rules: no new features and no layout changes. Keep both themes and the mobile breakpoint identical. Keep every test green and add tests where logic changes. Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Run the Docker SDK 8 test fallback in AGENTS.md, plus the Node test command in AGENTS.md. Logs over about 200 lines are never read whole. Do not publish Live pages or run ghostex show. No screenshots.

Report: commit, push `origin HEAD:chore/clean-mopup`, write docs/orchestration/reports/clean-v2-mopup.md (each finding -> done/skipped/how, diff stat, test count), and end your turn with a 5-line report that starts with your model id.
