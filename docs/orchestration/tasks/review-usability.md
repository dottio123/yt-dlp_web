# Review a DRH-243 usability branch (read-only)

Read-only review. Do not edit, commit or push anything. The message that sent you this file names the issue id (DRH-2xx) and branch (ux/drh-2xx).

- Task the branch implements: D:/Git/yt-dlp_web/docs/orchestration/tasks/<issue id lowercase>.md (+ usability-common.md). Implementer report: D:/Git/yt-dlp_web/docs/orchestration/reports/<issue id lowercase>.md.
- Diff: `git fetch origin && git diff origin/master...origin/ux/<issue id lowercase>`.
- Check: every bullet of the task is really done; no regressions in the touched page's existing behaviour; Blazor interop guarded like existing code; dark/light CSS uses existing variables; no layout break at 390 px visible from the CSS; tests cover the C# logic; files outside the task's list untouched; server changes follow AGENTS.md rules.
- Mergeability: `git merge-tree --write-tree origin/master origin/ux/<issue id lowercase>`; report conflicts.
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

Report: BLOCKER / SHOULD-FIX / NIT, each with file:line, the failure and a one-line fix, 20 lines or fewer; say "No blockers" plainly when there are none. Write it to D:/Git/yt-dlp_web/docs/orchestration/reports/review-<issue id lowercase>.md and end your turn with the same text. Report tersely.
