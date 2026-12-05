# drh-217-221-review: review the Quality picker + embed options branch (read-only)
Review `git diff master...ghostex/3dbc4554` (branch in worktree D:/Git/yt-dlp_web-3dbc4554; commits 941358a, 6c8d391,
4e0ed59). Task it implemented: docs/orchestration/tasks/drh-217-221.md. Its report: D:/Git/yt-dlp_web-3dbc4554/docs/orchestration/reports/drh-217-221.md.
Read-only: do not edit, commit, push or run downloads. You may run the Docker fallback tests from AGENTS.md against that worktree.
Focus, in this order:
1. YtDlpArguments: every new value is allow-listed, ArgumentList only, `--` before URL, no page text reaches `-f`/`-S`;
   Quality+Format rejection; audio mode ignores Quality; PreferMp4 only for video.
2. DownloadService WebM thumbnail fallback: matches only the exact yt-dlp line; success only when the located output file
   exists; can't mask a real failure, a partial file, a timeout/cancel, or another postprocessor error; no race with
   cleanup/disk guard/limiter/disconnect cancel.
3. Home.razor + options.js: old saved options load; new fields saved; controls disabled/hidden correctly in audio mode;
   dark and light themes.
4. Dockerfile py3-mutagen line; AGENTS.md API note; test quality (each mapping and flag covered).
Report only real defects with file:line, why it breaks, and the smallest fix; mark each Blocker / Should fix / Nit.
No style opinions. If nothing blocks, say so plainly.
Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`, don't read raw.
Report: write docs/orchestration/reports/drh-217-221-review.md in the main folder D:/Git/yt-dlp_web (<=20 lines) and end your
  turn with the same text. Don't commit it.
Report tersely: fragments, no filler, don't restate the task; each line = thing, action, reason; keep code, paths, commands, errors and numbers verbatim.
