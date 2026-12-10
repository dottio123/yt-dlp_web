# Review: branch chore/cleanup-leftovers (read-only)

Review `git diff master...origin/chore/cleanup-leftovers` (15 files). Builder's report: docs/orchestration/reports/cleanup-leftovers.md on that branch. Task it built: docs/orchestration/tasks/cleanup-leftovers.md.

Check: DRH-255 pruned-snapshot retention (2 min, max 200) is thread-safe and bounded, the tracker counts pruned batch jobs once, notification click resolver; `--encoding utf-8` + StandardOutput/ErrorEncoding UTF-8 + PYTHONIOENCODING don't break progress parsing; TitleOnly removal leaves nothing dangling; `EnglishSubLangs` list is passed via ArgumentList and matches yt-dlp `--sub-langs` semantics (does dropping `en.*` lose real tracks like `en-x-autogen`?). AGENTS.md rules.

Do not edit code, commit or push. Do not publish Live pages or run ghostex show. Logs over about 200 lines are never read whole. Write docs/orchestration/reports/review-cleanup-leftovers.md (verdict MERGE / FIX FIRST, findings as BLOCKER/SHOULD/NIT with file:line, 30 lines max) and end your turn with a 5-line summary.
