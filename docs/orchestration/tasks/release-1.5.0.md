# Task release-1.5.0: version bump + changelog for v1.5.0

User asked to cut v1.5.0. The Lead tags and publishes after your PR merges; you only prepare the PR.

## Scope
- `yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj` `<Version>` 1.4.1 -> 1.5.0.
- `Components/AboutModal.razor`: version badge v1.5.0 and a new v1.5.0 changelog entry at the top in the same markup style as v1.4.1 (keep older entries; move the "current" styling to the new one the way v1.4.1 did).
- `CHANGELOG.md`: new `## v1.5.0 — 2026-12-10` entry in the v1.4.1 style (one-line summary + bold-labelled bullets), covering PRs #32-#37 since v1.4.1 (`git log --merges v1.4.1..origin/master`, read each PR title/body with `gh pr view <n>`):
  - #32 clip a time range + SponsorBlock skip/mark + options panel redesign (layout C)
  - #33 download queue / batch (several URLs, per-browser job list, keep-running option, per-tab over HTTP)
  - #34 1440p and 2160p (4K) quality; #35 "Up to" quality labels (quality is a ceiling, per video in a batch)
  - #36 pages survive 30 min of sleep, auto-reload after (`YtDlp__CircuitRetentionMinutes`)
  - #37 History rows show length, resolution, container, codecs via ffprobe (`YtDlp__FfprobePath`)
  Mention new settings by env var name. Plain words, user-facing.
- Check README.md for a feature list or settings table that should mention these; update it if one exists.
- Any test that pins the version string: update it.

## Do not touch
Workflows, tags, releases (the Lead does those), config/, .env/key files, auth/cookies code.

## Check (careful proof: this ships to users)
- Docker test fallback in AGENTS.md: all tests pass (state the count).
- `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile -t ytdlp-rel .` succeeds; run it on :7032, `curl localhost:7032/healthz` ok, and the About modal HTML shows v1.5.0 (curl the page or Playwright). Stop/remove the container.
- Bash as `"C:\Program Files\Git\bin\bash.exe" -lc '<command>'`. Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Worktree branch `release/1.5.0` (never master). Commit, push `origin HEAD:release/1.5.0`, write docs/orchestration/reports/release-1.5.0.md (8 lines max: files changed, test count, image build + healthz + About check) and end your turn with it. Do not publish pages. Report tersely.
