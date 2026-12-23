Dispatch: OpenCode | opencode-go/deepseek-v4.1-flash | high | New thread | Free pool: no
# Task release-1.6.1: verify the nightly-update fix, add version bump, open PR

Your worktree starts from `origin/fix/nightly-ytdlp-update` (commit 6a36404, written by another agent). Confirm with `git log -1`; if HEAD is not 6a36404, run `git reset --hard 6a36404` in YOUR worktree only.
Problem it fixes: `yt-dlp -U` as `appuser` fails with exit code 100 because /usr/local/bin is root-owned. Fix: yt-dlp lives in app-owned `/opt/yt-dlp`, symlinked from `/usr/local/bin/yt-dlp`; the startup update runs through `su-exec appuser`.

## 1. Verify independently (Docker; do not trust the other agent's claims)
Build with an old yt-dlp: `docker build -f yt-dlp_web/yt-dlp_web/Dockerfile --build-arg YTDLP_URL=https://github.com/yt-dlp/yt-dlp/releases/download/2026.11.23/yt-dlp -t ytdlp-161 .` Use containers named `ytdlp161-*` on port 7032 only, one at a time. Record actual output for each:
- A. Baseline: `ghcr.io/dottio123/yt-dlp_web:1.6.0` with UPDATE_YTDLP=1: `POST /api/update` fails (exit code 100).
- B. Fix, UPDATE_YTDLP=0: version is 2026.11.23; `POST /api/update` returns success and `/usr/local/bin/yt-dlp --version` is newer; a second POST says up to date.
- C. After B: symlink still intact; `/opt/yt-dlp` and its file owned by appuser, still executable; `docker restart` comes back healthy with the new version.
- D. Fix, UPDATE_YTDLP=1: startup update works, file owned by appuser, `POST /api/update` succeeds.
- E. Fix, UPDATE_YTDLP=1 with a runtime YTDLP_URL that 404s, then one that returns an HTML page: container still starts, old binary kept, no `yt-dlp.tmp` left.
- F. `/healthz` is ok in B and D, and `docker top` shows the app running as uid 1000.
If a check exposes a defect in the fix, make the smallest correction in Dockerfile/entrypoint, re-run the affected checks, and say so in the report.

## 2. Version bump
- `yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj` `<Version>` 1.6.0 -> 1.6.1.
- `CHANGELOG.md`: `## v1.6.1 — 2026-12-23` on top, v1.6.0 style: one summary line and one bold-labelled bullet. Plain words: nightly and on-demand yt-dlp updates in the Docker image work again (they failed with a permissions error); pull the new image, no compose changes.
- `Components/AboutModal.razor`: badge v1.6.1 and a matching top entry; move the "current" styling to it the way v1.6.0 did. Keep older entries.
- Update any test that pins the version string.

## Exclusions
No tags, releases, merging, workflow edits, compose edits, config/, .env/key files or auth/cookie code. Never touch containers or images you did not create (:7022, :7023). Never work in D:\Git\yt-dlp_web itself.

## Acceptance
- All .NET tests pass using the Docker fallback in AGENTS.md (state the count); checks A-F recorded; final image rebuilt after the bump and the page HTML contains v1.6.1.
- Remove your ytdlp161-* containers and the ytdlp-161 image afterwards.
- Logs over about 200 lines are never read whole: read only the failing lines (tail, or grep for error/fail).

## Report
Write `docs/orchestration/reports/release-1.6.1.md` (15 lines max: A-F results, test summary, diff stat, open issues). Report tersely: fragments, no filler; keep commands, errors and numbers verbatim. Commit everything with `[skip ci]` in the message, `git push origin HEAD:fix/nightly-ytdlp-update` (fast-forward only, no force), open a PR to master titled `Fix nightly yt-dlp updates; release 1.6.1 [skip ci]`. Do not merge. Close your work item with `item done --wake` and end your turn with the report. Use `--wake` for a blocker too.
