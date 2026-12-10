# Review DRH-244 (ux/drh-244 @ bf1a281)
No blockers. All 3 task bullets done; merge-tree vs master clean; no overlap with ux/drh-247/250/253 (merge-tree clean).

SHOULD-FIX
- DownloadOptionsState.cs:76-80: the file type comes from any dot in the URL path or title. A thumbless preview titled "Ep. 12 - Foo" shows "host ·  12 - FOO"; page.html shows "HTML". Fix: keep the extension only if `MediaFileTypes.IsPlayable` (AGENTS.md: one shared file-type list), and add a test for a dotted title.
- DownloadOptionsPanel.razor:48,50: Chapters and Subtitles are disabled but stay checked, and Home.razor:633 still sends them. Audio-only downloads then still get `--write-subs`/`--write-auto-subs` sidecar .vtt files, and the user can't untick them without turning Extract audio off first. Fix: send `EmbedChapters/EmbedSubs && !ExtractAudio` in the request mapping (Home.razor:633), and test it.

NIT
- Home.razor:819: host/type text shows for every preview without a thumbnail (e.g. "soundcloud.com · Artist"), not only direct media links. Fine if that's intended.
- app.css:723: `.options-sub-label { margin-bottom: var(--space-2) }` repeats `.options-section-label`, so it does nothing. Also, "Save as separate files" plus `form-check mt-2` stacks two gaps. Drop one of them.

Checked: chips Off->Remove with chip state kept, plus 3 tests; clip label and hint unchanged; `.is-compact` drops the 108px min-height (preview is cleared before loading, so the skeleton is unaffected; the 390px column rule still applies); only existing CSS variables used (`--space-2/3`); Home.razor changes are limited to the preview block (top bar untouched); no server changes.
Untested: I did not build, run tests or open a browser (read-only). The implementer reports 496 passed and 0 build warnings (Docker SDK8, csproj).
