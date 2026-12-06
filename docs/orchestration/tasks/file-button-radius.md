# file-button-radius: Choose File button corners clash with its pill
User: on the Cookies page, the "Choose File" button inside the "Cookies file (.txt)" input has corner rounding
that clashes with the rounded input it sits in. Read AGENTS.md first.
Shell: plain `bash` starts WSL here. Run bash commands as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`.

## Change
- `wwwroot/app.css` around line 510: `.form-control[type="file"]::file-selector-button` (plus its hover/disabled rules).
- Make the button sit flush inside the input: its left corners follow the input's own radius (inherit or match the
  input's border-radius token, minus the border), its right corners are square, and it fills the input's full height
  with no visible gap or second rounded outline. A divider line between button and file name is fine.
- Check the same rule in both dark and light themes, and at phone width (< 576px).
- Change only this file-input styling. No other pages, no services, no config/, Package/ or build outputs.

## Check
- `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t fbr .` passes, then `docker rmi fbr`. No tests needed (CSS only). No screenshots.
- Logs over ~200 lines: pipe to `powershell.exe -NoProfile -ExecutionPolicy Bypass -File D:\Ghostex\scripts\ollama-draft.ps1 -Mode triage`.

## Deliver
- Commit: "Choose File button sits flush in its input". Do NOT push.
- End your turn with: commit hash, `git diff --stat origin/master`, build result. Tersely.
