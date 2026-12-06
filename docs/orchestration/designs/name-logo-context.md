# Name + logo brainstorm: context for Goldfish reviewers

FeatureConcept: Give the self-hosted yt-dlp web app a new standalone name (app, GitHub repo and Docker image)
and a new logo that keeps red but drops the YouTube-style play button. It must read clearly everywhere, from a
16px browser tab to a 512px phone icon and GitHub/Docker listings, and suit both the owner and strangers who
self-host it from the repo.

## What the app is
- Self-hosted web front-end for yt-dlp (ASP.NET Core 8 Blazor Server, Docker). Paste a media link (YouTube and
  the ~1,800 other sites yt-dlp supports), pick quality/audio-only/subtitles, the server downloads it; preview,
  download, zip, delete in History. Installable as a PWA; "Share -> app" from the phone YouTube app fills the link.
- No accounts. Users: the owner and people they share it with; anyone can self-host it from the public repo.
- Pages: Download, History, Cookies (YouTube cookies for age/region-locked videos), Logs. Dark + light themes.

## Current identity (the user's verdict: "very basic and derivative, early AI quality")
- Name: "YT-DLP Web" (repo dottio123/yt-dlp_web, image ghcr.io/dottio123/yt-dlp_web).
- Logo: wwwroot/favicon.svg = red gradient rounded square with a white play triangle (reads as a YouTube clone).
- Brand red: #d90429 (accent), light bg #f6f7f9, dark bg #0b0c10. Font: Inter.

## User answers (fixed constraints)
- Rename the app AND the repo; the Docker image path changing is OK.
- The name can stand alone: it does not need to mention yt-dlp or YouTube. Tone is open.
- Keep the red. Logo must work everywhere (16px favicon, 180/192/512 PWA icons incl. maskable full-bleed,
  GitHub social preview, README header, sidebar header at ~28px next to the name, collapsed icon rail).
- No specific likes/dislikes given.

## Where the name/logo appear in the repo (D:\Git\yt-dlp_web)
- yt-dlp_web/yt-dlp_web/Components/AboutModal.razor (title), Components/Layout/NavMenu.razor (sidebar brand),
  page titles in Components/Pages/*.razor, Components/App.razor (apple-mobile-web-app-title, icon links),
  wwwroot/manifest.webmanifest (name, short_name), wwwroot/favicon.svg/.png/.ico, wwwroot/icons/*.png.
- yt-dlp_web.slnx, yt-dlp_web/yt-dlp_web/yt-dlp_web.csproj (namespace yt_dlp_web), docker-compose.yml,
  .github/workflows/image.yml (GHCR path), README.md, docs/docker-setup.md, AGENTS.md.

## What we want from you
- Name candidates (aim for 5-8 per lens where your lens allows) with a one-line rationale each. Flag risks:
  trademark (avoid "YouTube"/"YT"/"Tube"-style marks), existing GitHub repos/Docker images or well-known apps
  with the same name, hard spelling, bad meaning.
- Logo concepts that keep red and are not a play triangle: describe the shape precisely enough to draw as a
  simple SVG, and say how it holds up at 16px and as a full-bleed maskable icon.
- Risks of the rename itself (links, GHCR image path, existing self-hosters' docker-compose, namespace churn)
  and how to stage it.
