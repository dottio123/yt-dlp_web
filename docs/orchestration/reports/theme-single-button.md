# theme-single-button
- Restored the single cycling theme button (Dark -> Light -> System via `ytTheme.toggleTheme`, `yt_dlp_theme` unchanged); tooltip/aria-label now name current + next, e.g. "Theme: Light. Click for System".
- Removed the PR #53 segmented radiogroup from `NavMenu.razor`/`.razor.css`, the `theme.js` key guard and `app.css` segment rules; deleted `ThemeChoice.cs` + its tests. PR #53 headings and `aria-label="Sidebar"` kept.
- Collapsed 72px rail: the button reuses `.nav-utility-btn` (label hidden as before) and gains the rail tooltip via `data-tooltip` + `.nav-theme-btn[data-tooltip]` in `app.css`; expanded/mobile are the unchanged full-width button.
- Checks (Docker SDK 8 fallback): `dotnet build` 0 warnings, 0 errors; `dotnet test` Passed 647, Failed 0; `node --check theme.js` OK.
- Untested: browser visuals/interaction (no screenshots per task).
