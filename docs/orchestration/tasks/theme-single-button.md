# Task theme-single-button: go back to the single theme button

User (2026-12-10): the Dark / Light / Auto segmented control from PR #53 (DRH-251) is misaligned on the collapsed rail and they don't like it. Restore the previous single theme button (look and behaviour as on master before PR #53: one button cycling Dark -> Light -> System, `yt_dlp_theme` storage unchanged). Only addition: its tooltip and aria-label name the current theme and the next one (e.g. "Theme: Light. Click for System"), so the cycle is clear without changing the look.

## Do
- Revert only the theme-control parts of PR #53 (`NavMenu.razor`, `NavMenu.razor.css`, `wwwroot/theme.js`, `app.css` theme rules, `ThemeChoice.cs` and its tests if they become unused). Keep PR #53's heading changes and `aria-label="Sidebar"`. Use `git show d9ecdc1^1:<path>` / the PR diff to see the old code.
- Make sure the single button sits right in the expanded sidebar, the collapsed 72 px rail (with the rail tooltip from PR #44) and the mobile drawer.

## Constraints
- Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines. No screenshots. Do not publish Live pages or run ghostex show.
- Check: `dotnet build` 0 warnings, `dotnet test tests/yt-dlp_web.Tests/yt-dlp_web.Tests.csproj` passes (Docker fallback in AGENTS.md).

## Report
Branch `fix/theme-single-button`, commit, push `origin HEAD:fix/theme-single-button`. Write docs/orchestration/reports/theme-single-button.md (6 lines max) and end your turn with it. Report tersely.
