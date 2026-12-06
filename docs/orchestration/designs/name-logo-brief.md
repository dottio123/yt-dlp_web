# Name and logo: concepts brief

Author: dottio123 · Date: 2026-12-06 · Status: draft for review (W20)
Context: [name-logo-context.md](name-logo-context.md). Seven Goldfish lenses ran: Design Critic, Codebase Details,
Zoom Out, Comprehension, Implementation Readiness, Structural, Inventive Catalyst.

## Overview
Give the app a standalone name (app, repo, image) and a red logo that is not a play button and works from a 16px
tab icon to a 512px phone icon. Keep "yt-dlp" in the description so people can still find it.

## Analysis (critique first)
1. **A clear logo and a distinct logo pull apart.** The clearest mark is a down-arrow into a tray, but it is the
   same picture as the Download item in the sidebar rail (they would sit on top of each other) and it is what ad-heavy
   downloader sites use. Separately, a red rounded tile reads as YouTube even with no triangle. A red shape on a
   neutral background (or a white glyph that is not a download arrow) avoids both.
2. **The rename is mostly risk in the places nobody sees.** Some "yt-dlp" strings are not branding, they are keys to
   stored data. Renaming them silently drops every stored YouTube cookie or resets settings. GHCR does not redirect
   image paths, so people on `ghcr.io/dottio123/yt-dlp_web:latest` would stop getting updates with no error.
3. **Many good names are taken in this exact niche.** Out: Haul (a self-hosted download manager), Spool (Spoolman),
   Snag (Snagit), Siphon (yt-siphon), Stash (stashapp), Pullbox, MediaGrab, anything with Tube/YT/Fetch-ly, Kestrel
   (ASP.NET's server), Harbor, Scoop, Pocket, Ladle, Stow. None of the remaining names below has had a trademark search.

## Goals
- One plain ASCII word, 12 characters or fewer (phone home-screen and Share menu), easy to say aloud.
- Logo: flat `#d90429`, no gradient or glow, one master SVG on a 64-unit grid, a 16px variant, a maskable version,
  all PNG/ICO files rebuilt by a committed script.
- A README and link-preview tags so the new name always arrives with "a self-hosted web UI for yt-dlp".

## Non-goals
- No rename of the C# namespace, project, folders or test project (about 120 files, nothing users see).
- No change to persisted identifiers. Frozen, with a pin test:
  `SetApplicationName("ytdlp_web")` (Program.cs:35), protector `"yt-dlp_web.Cookies.v1"` (CookieStore.cs:112),
  cookies `__Host-ytdlp_browser` / `ytdlp_browser`, localStorage `yt_dlp_theme`, `yt_dlp_nav_collapsed`,
  `yt_dlp_download_options`, temp prefixes `ytdlp-cookie-jars-` / `ytdlp-cookies-*`, `YtDlp__*` env vars, manifest
  `start_url`/`scope` "/".
- No change to the compose service name `yt-dlp-web` (Caddyfiles point at it), or add a network alias if it changes.

## Alternatives weighed
Names (collision notes from GitHub/Docker Hub/web search, not legal clearance):

| Name | Idea | Risk |
|---|---|---|
| Sluice | A gate that lets the stream through onto your disk | Low; spelling needs saying once |
| Redwax | Records "on wax" + a sealed keepsake; red built in | Some shops/labels use "Red Wax"; GitHub unchecked |
| Pluck | Pluck media off the web; verb | Low; small Rails/Android libraries |
| Redwing | Red in the name; wing mark | Low; Red Wing Shoes is another field |
| Corral | Gather media into one pen | Low as far as checked |
| Ferry | Carries media from the web to your server | Generic word, weak search |
| Jackdaw | A bird that hoards shiny things | Clojure Kafka library; bird hard at 16px |
| Fetchbox | Fetch it into a box; most guessable | "Fetch" names crowded (MediaFetch, Fetchly) |

Logos (all flat, white or red on 64 units):
- **Arrow into tray**: clearest; duplicates the Download nav icon and looks generic.
- **Sluice gate**: two posts, raised gate, stream below; distinct, but the stream triangle alone is a download icon.
- **Wax seal**: scalloped red disc with a drip and an inner ring, on a neutral tile; most distinctive and avoids the
  red-tile-YouTube read; at 16px it is a red disc with a ring.
- **Captured dot**: a dot dropping into an open cup; abstract, survives any rename, no arrow.
- Rejected: monogram (ties logo to name), chain link (reads as URL shortener), bookmark ribbon (Pocket), reel/spool
  (turns into a donut at 16px), cloud (implies a cloud service).

## Key decisions and staging
1. User picks a shortlist of names and one or two logo directions (this review).
2. Lead checks the shortlist on GitHub, GHCR, Docker Hub and a trademark search; user picks the name and the slug.
3. Thread draws the logo master + 16px + maskable + monochrome, commits a render script, adds a `Brand` class and a
   `BrandMark` component, changes the display strings, removes the "WEB" badge, deletes the stale
   `wwwroot/index.html`, adds Open Graph tags and writes the README ("formerly YT-DLP Web"). Pin tests for the frozen
   identifiers.
4. Repo rename (repo setting: user approval).
5. Image workflow publishes to old and new GHCR paths for a few releases, new package made public (workflow change:
   user approval).
6. Tag v1.4.0 with the History fixes, PWA and new identity. iOS users re-add the home-screen icon.
