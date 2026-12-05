# drh-238 step 2: implement the visual cleanup (Linear DRH-238)
User picked ALL four bundles (Q18). Source: docs/orchestration/reports/drh-238-audit.md (your audit). Polish only:
no new features, settings, endpoints or behaviour changes beyond fixing UI bugs. Read AGENTS.md "Rules for changes".
First: `git fetch && git rebase origin/master` on your branch (only your audit commit is on it).
1 Phone layout and History buttons: History toolbar at 390px (search full width, no clipping, predictable stack);
  Logs filter tabs fit or scroll inside their own row at 390px; History rows on phone show title + actions first (the
  table may still scroll inside its box: user accepted that in round 1, don't switch to cards); stop propagation on
  every row action (play, download, delete, zip, checkbox) so only the chevron/row toggles; accessible names
  (aria-label) on icon-only buttons; >=40px tap targets on mobile; bigger checkbox hit area, same visual size.
2 Readability, focus and motion: light `--text-muted` to >=4.5:1 on its real backgrounds (measure, write the ratio
  in the report); dark theme checked too; consistent `:focus-visible` ring on buttons, links, nav items, theme toggle,
  selects, checkboxes (both themes); About + MediaPlayer modals: max-height with internal scroll, close reachable at
  390x640; one shared `prefers-reduced-motion` override for nonessential animations/transitions.
3 Page polish: URL input gets an id + label `for`; preview card text column `min-width:0`, long titles wrap/clamp
  (2 lines), thumbnail alt = title; preview failure line gets a short hint ("Check the link, or download anyway");
  clearer progress/error status hierarchy (no logic change); Logs spacing/type, long values wrap, distinct "No logs
  yet" vs "No matches" with a Reset filters button; Cookies instructions as short numbered steps, consistent status
  treatment and button heights (copy meaning unchanged; don't touch cookie logic, CookieStore, BrowserCookieSession).
4 Behind the scenes: consistent page gutters/heading spacing at 1280/390; repeated hard-coded colours in razor
  inline styles and app.css -> existing CSS variables (add tokens only if needed, both themes); move inline styles
  you touch into classes; group/format app.css by component. Also fix the stray literal `\n` / `` `n `` artifacts in
  docs/orchestration/reports/drh-238-audit.md.
Do not touch: services/endpoints behaviour, DownloadService, cookie code, config/, Package/, build outputs.
Checks:
- Docker fallback tests from AGENTS.md pass (217 on master). `docker build` passes.
- Run the image on 7037 with a fixture config dir (tokened groups + an untokened file in downloads/, and real log
  lines: copy the format from LoggingService/LogEntry so Logs renders properly). Playwright (temp npm dir outside the
  repo): every page in dark + light at 1280 and 390: no horizontal page overflow, History toolbar and Logs tabs fit,
  row actions don't toggle rows, focus ring visible on Tab, About modal scrolls at 390x640, reduced-motion emulation
  stops animations, light muted text ratio >= 4.5. Paste a YouTube link (jNQXAC9IVRw) and check the preview card.
  Screenshots only for your own eyes in the temp dir, not committed or sent. `docker rm -f drh238` after.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`.
Commit on your branch: "Visual cleanup: layout, readability, polish (DRH-238)" (more than one commit is fine). No push.
Report: docs/orchestration/reports/drh-238.md (<=20 lines: changes per bundle, diff stat, tests, browser checks,
  contrast ratios, anything skipped and why) and end your turn with the same text.
Report tersely: fragments, no filler; keep paths, commands, errors and numbers verbatim.
