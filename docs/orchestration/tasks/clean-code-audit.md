# Task clean-code-audit: plan a clean code pass (read-only)

Read-only: do NOT edit project code, commit or push. Another thread is fixing small leftovers on branch chore/cleanup-leftovers (queue pruning, process encoding, TitleOnly removal, subtitle languages): skip those.

The user wants a clean code pass over the whole app (~12k lines of C#/Razor in yt-dlp_web/yt-dlp_web, plus wwwroot JS/CSS, 47 test files) and asked to use the available skills. Use the `simplify` skill's lenses (reuse, simplification, efficiency, altitude) and `code-review` (correctness) on the whole codebase, plus AGENTS.md rules. Look especially at what today's 19 PRs (#39-#57, many by a free model) left behind: duplicated helpers, overgrown Home.razor/History.razor, JS interop modules with copy-pasted guard/owner patterns, CSS dead rules and duplicates in app.css, inconsistent naming, tests that test nothing, unused code.

## Output
D:/Git/yt-dlp_web/docs/orchestration/designs/clean-code-plan.md: findings grouped into 3-6 work packages that can each be done by one implementer thread without overlapping files (name the files per package), each finding: file:line, problem, concrete change, risk. Best value first; mark anything behaviour-changing. 60 lines max. Plus 3 lines on what you'd leave alone and why.

Logs over about 200 lines are never read whole. Do not publish Live pages. End your turn with a 6-line summary (packages, finding counts, biggest wins).
