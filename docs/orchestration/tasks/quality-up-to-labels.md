# Task quality-up-to-labels: label quality choices as "Up to …"

User request: make it clear that the quality picker is a ceiling. In a batch, a 4K video downloads in 4K and a 1080p video in 1080p; nothing is upscaled.

## Scope
- `Components/Home/DownloadOptionsPanel.razor` quality `<select>`: numbered options read "Up to 2160p (4K)", "Up to 1440p", "Up to 1080p", "Up to 720p", and so on. "Best" and "Smallest" keep their labels.
- Keep option `value`s, the `PreviewQuality.IsEnabled(...)` gating and saved-preference keys unchanged.
- Summary pill (`Components/Pages/Home.razor` `QualityPill`): keep it short; show "≤2160p" style or leave as is, whichever fits the pill without wrapping at 360px wide.
- If a hint line or tooltip exists for quality, add one short sentence: "Each video downloads at its best quality up to this limit." Otherwise do not add new UI.
- Update any tests that assert the old labels.

## Do not touch
`Services/YtDlpArguments.cs` format strings, auth/cookies code, config/, .env/key files, CI workflows, version/changelog.

## Check (must pass)
Docker test fallback in AGENTS.md. Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Work in a worktree branch `feat/quality-up-to-labels` (never on master). Commit, push `origin HEAD:feat/quality-up-to-labels`, write docs/orchestration/reports/quality-up-to-labels.md (6 lines max: changes, test count) and end your turn with it. Do not publish pages. Report tersely: fragments, no filler; keep code, paths, commands, errors and numbers verbatim.
