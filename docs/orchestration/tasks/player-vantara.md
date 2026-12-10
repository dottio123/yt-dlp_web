# Task player-vantara: MP4 downloads fine but won't play in the web player

User report: on the test server (http://localhost:7023, container `yt-dlp-web-test`, files in `/app/config/downloads` inside it), the newest file `The Heart of Vantara_20261210_031855_ae7fc7b5.mp4` (Animal Planet, 41 min, 180 MB) does not play in the History/Home web player (`Components/MediaPlayerModal.razor`), but the Download button gives a good file.

Lead's facts so far (ffprobe in the container): H.264 Main L3.0 768x432 + AAC LC, `moov` before `mdat` (faststart), start_time 0; `GET /downloads/<name>` with a Range header returns 206 `video/mp4`. So the codec and file look browser-safe; suspect the player side.

## Do
- Reproduce in a real browser (Playwright Chromium; also Firefox if quick) against :7023: open History, play this file, and also a known-good file (e.g. the Sonic 4K mp4) for comparison. Capture browser console, the `<video>` element's `error.code`/`networkState`/`readyState`, the exact `src` URL it requests, and the server's responses for it (status, headers).
- Check what differs for this file: the URL encoding of its name (spaces, other characters), which file of the group the player picks, MIME/Content-Type, Range handling, size, anything in MediaPlayerModal or History that depends on the name.
- Find the root cause before changing anything (systematic debugging). If the fix is clear and small, make it on a worktree branch `fix/player-vantara` with a test, run the Docker test fallback, and push `origin HEAD:fix/player-vantara`. If it is not a code problem (e.g. a browser limit), change nothing and explain.

## Do not touch
Do not delete or modify files in the test server's downloads. Auth/cookies code, config/, .env/key files, CI workflows, version/changelog.

## Check
Docker test fallback in AGENTS.md if code changed. Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
docs/orchestration/reports/player-vantara.md (10 lines max: root cause with evidence, fix or none, test count) and end your turn with it. Do not publish pages. Report tersely: fragments, no filler; keep code, paths, commands, errors and numbers verbatim.
