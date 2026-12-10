# Task release-1.6.0: version bump + changelog for v1.6.0

The user asked to cut v1.6.0. The Lead tags and publishes after your PR merges; you only prepare the PR.

## Scope
- `yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj` `<Version>` 1.5.0 -> 1.6.0.
- `Components/AboutModal.razor`: version badge v1.6.0 and a new v1.6.0 changelog entry at the top, in the same markup style as v1.5.0. Keep the older entries and move the "current" styling to the new one, the way v1.5.0 did.
- `CHANGELOG.md`: a new `## v1.6.0 — 2026-12-10` entry in the v1.5.0 style (one-line summary + bold-labelled bullets), covering the merged PRs since v1.5.0. Get them with `git log --merges v1.5.0..origin/master` and read titles and bodies with `gh pr view <n>`. Group them for users, e.g.:
  - Download feedback: browser notifications (Notify me), progress in the tab title, a "started" notification, button feedback, sticky mini progress bar, batch-wide progress.
  - Queue and History: video titles instead of URLs, History search, placeholders, batch results, Download Another goes to the top, clean file chips, delete feedback.
  - Clips: the full-video download bug fixed, embed subtitles shown as a separate .vtt with a hint.
  - Logs: counts, search, copy, local time zone.
  - Reliability: UTF-8 titles on Windows, fewer YouTube 429s on subtitles (translated tracks skipped), reconnect restores the progress bar, auto-reload keeps retrying, two-tab queue fixes.
  - Clean code pass (internal; one line).
  Mention any new settings by env var name. Use plain words for users. Leave out PR numbers that are only docs.
- Check README.md for a feature list or settings table that should mention these, and update it if one exists.
- Any test that pins the version string: update it.

## Do not touch
Workflows, tags, releases (the Lead does those), config/, .env/key files, auth/cookies code, History.razor, Logs.razor, app.css (another branch).

## Check (careful proof: this ships to users)
- Docker test fallback in AGENTS.md: all tests pass (state the count).
- `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-rel .` succeeds. Run it on :7032; `curl localhost:7032/healthz` returns ok, and the About modal HTML shows v1.6.0 (curl the page). Stop and remove the container.
- Run bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Worktree branch `release/1.6.0` (never master). Commit, push `origin HEAD:release/1.6.0`, write docs/orchestration/reports/release-1.6.0.md (8 lines max: files changed, test count, image build + healthz + About check) and end your turn with it. Do not publish Live pages or run ghostex show.
