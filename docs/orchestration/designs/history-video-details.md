# History video details (W5, approved Q32, 2026-12-09)

Goal: each History row shows length, resolution, container and codecs so files can be told apart at a glance.

## Decisions
- Details: length, resolution, container, video/audio codec (Q28). No frame rate, bitrate (except audio-only), or channel/link.
- Placement: the muted line under the title replaces the token text, e.g. `12:34 · 1080p · MP4 · H.264/AAC`; the token moves to a `title` tooltip on that line (Q29). No new columns.
- Source: `ffprobe` on the group's main file; in-memory cache keyed by full path + size + last-write UTC (Q30). No sidecar files.
- Display only: no new sort or filter (Q31).

## Defaults (Lead, in the Q32 sign-off)
- Audio-only: `4:05 · M4A · AAC 128 kbps`. Images and subtitles: no probe, line shows the token as today.
- Rows render at once; details fill in as probes finish. At most 2 probes at a time, 10 s timeout each (kill process tree). Missing/failed ffprobe: token shown as today, error not surfaced to the user (log once at warning level).
- Length `m:ss`, or `h:mm:ss` from 1 h. Resolution = the smaller of width/height + "p" (portrait 1080x1920 -> 1080p). Container = file extension upper-cased.
- Codec names: h264 H.264, hevc H.265, vp9 VP9, av1 AV1, aac AAC, opus Opus, mp3 MP3, vorbis Vorbis, flac FLAC; others upper-cased.

## Rejected
New columns (crowd laptop widths); yt-dlp info files (new downloads only, extra files in downloads/).

## Risks
Large History on first open runs many probes: bounded by the 2-slot limit and the cache. ffprobe is a new process call: ArgumentList only, `-i <path>`, path only from `IDownloadStore`.

## Plan
1. Build (OpenCode Go DeepSeek V4.1 Flash high): service + parser/formatter + tests + History line. Task: tasks/history-video-details.md.
2. Review (higher tier, memory note 1) + Gemini Hydrogen UI pass (memory note 2), then user visual check.
