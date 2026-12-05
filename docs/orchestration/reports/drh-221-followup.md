✅ **Done:**
- A: MKV ffprobe found `cover.jpg`, `image/jpeg`; VLC/Explorer not showing an MKV attachment is a player limitation.
- B: `4IVomi9s4BA` has automatic English captions only (`manual_en=`); manual-only yt-dlp reported `There are no subtitles for the requested languages`.
- Changes: Add `--write-auto-subs` only for `EmbedSubs` with resolved `en.*`; preserve manual requests and option keys/bindings; group Home options in requested order.
- Diff: 4 files changed, 102 insertions(+), 61 deletions(-).
- Tests: Docker fallback 189 passed, 0 failed; Docker build passed before this condition update; `git diff --check` passed.
- ffprobe: `kTvHIDKLFqc` MP4 has 3 `mov_text` streams, 3 chapters, JPEG cover image.
- ffprobe: Same MKV has 3 `webvtt` streams, 3 chapters, `cover.jpg` (`image/jpeg`) attachment.
- Screenshots: Skipped per user update; generated PNGs deleted, none committed.
- Report: `docs/orchestration/reports/drh-221-followup.md`.
- Branch/commit: `ghostex/9fa80a8f`; `Embed fixes and options layout (DRH-221)`.
🧪 **Untested:**
- Open: Auto-only post-fix embed remains unverified; YouTube returned `HTTP Error 429` despite `--sleep-subtitles 30`; retry on a non-throttled video.
