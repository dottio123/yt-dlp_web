# PWA: install as an app + share links to it (DRH-227)

Approved: 2026-12-06 (W18 Q25, "I approve all of the above"). Picked for the next release in Q24.
Ships as v1.4.0 together with the W17 layout fixes.

## Goal
Install YT-DLP Web on a phone home screen / desktop, and "Share -> YT-DLP Web" from the YouTube app
opens the Download page with the link filled in.

## Decisions
- Manifest + icons (192, 512, 512 maskable, 180 apple-touch-icon), standalone display, start_url `/`. (Q25)
- Share target: GET to `/` with `title`, `text`, `url` params. Android YouTube puts the link in `text`,
  so Home picks the first http(s) link from `url`, then `text`. (Q25)
- Shared link fills the box and shows the link preview; the user still taps Download (no auto-start). (Q25)
- `/?url=<link>` gives the same result for bookmarklets and iPhone Shortcuts (iOS has no web share target). (Q25)
- No service worker / offline cache: Blazor Server needs a live connection; caching risks stale pages. (Q25)
- Needs HTTPS (or localhost), like cookies. (Q25)
- Icons come from the current logo for now; a new logo and possibly a new name are being brainstormed
  (Q25 follow-up, EGM brainstorm). Keep icons and the app name easy to swap.

## Rejected
- Auto-start download on share (Q25 offered it; user approved the fill + preview flow).
- Offline service worker (see above).

## Risks
- Some browsers may still want a service worker before offering install; if so, add a minimal pass-through SW (no caching).
- Query values are untrusted: only http/https absolute URLs, length-capped, never passed to yt-dlp without the normal request path.

## Plan
1 pwa-1 (task tasks/pwa-1.md): manifest, icons, head tags, shared-link parsing + Home prefill, unit tests. OpenCode Nemotron (free pool).
2 Icon swap after the logo/name decision (separate task).
