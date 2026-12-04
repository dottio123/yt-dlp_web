# Design: YouTube cookies for restricted videos

Status: APPROVED (Q12, 2026-12-04)

## Goal
Let a user upload a cookies.txt from their own signed-in browser so restricted YouTube videos
(age-gated, members-only, "Sign in to confirm you're not a bot") download, without logins and
without holding that session longer than needed.

## Decisions
| # | Decision | Settled by |
|---|---|---|
| 1 | Cookies are per browser: random 256-bit id in an HttpOnly, SameSite=Strict app cookie; no login. | Q3 |
| 2 | Used only on retry: first attempt runs without cookies; on a sign-in/age/bot-check error, retry once with that browser's cookies (progress stage "Retrying with your cookies"). | Q4 |
| 3 | Stored encrypted with ASP.NET Data Protection under `config/cookies/<sha256(id)>.bin`. Per run: decrypt to an owner-only temp file, pass `--cookies <temp>`, re-encrypt what yt-dlp wrote back, delete temp (also on failure/cancel). | Q5 |
| 4 | Upload keeps only `.youtube.com` / `.google.com` (and subdomains) lines of a Netscape cookies.txt; shows kept/dropped counts. Max 1 MB; reject anything not Netscape format. | Q6 |
| 5 | New Cookies page in the sidebar (upload, status: uploaded time, cookie count, earliest expiry, idle expiry; "Delete my cookies now"; extension instructions), a link to it from sign-in errors on Home, and `docs/cookies.md`. | Q7 |
| 6 | Deleted after 24 h idle (setting `YtDlp__CookieIdleHours`, default 24). Activity = opening the app or a download in that browser; a running download keeps them alive. | Q9 |
| 7 | Not deleted on browser close; persistent id cookie lives until the idle timeout. | Q10 |
| 8 | `POST /api/download` never uses cookies. No cookie upload/delete API. | Q11 (supersedes Q8) |
| 9 | Lead defaults: at most 50 browsers hold cookies (oldest idle evicted); a background job sweeps idle files; cookies never logged. | Lead, round 2 note |

## Instructions content
Chrome/Edge: "Get cookies.txt LOCALLY". Firefox: "cookies.txt". Steps: private window → sign in
to YouTube → export for youtube.com → close the private window → upload. Warn against the old
"Get cookies.txt" (no LOCALLY), pulled for stealing data.

## Rejected
One shared file (Q3), per-download upload (Q3), checkbox/always-on cookies (Q4), plain-text
storage (Q5), keep every domain (Q6), API cookies by request body or session id (Q11).

## Risks
- yt-dlp/YouTube error wording changes → retry trigger misses; match several phrases, unit-test them.
- Decrypted temp file exists while yt-dlp runs; owner-only perms, deleted in `finally`.
- Data Protection key loss → stored cookies unreadable; treat as "no cookies", user re-uploads.
- Blazor Server can't read HttpOnly cookies after the circuit starts; the id is captured from the
  initial HTTP request and handed to the circuit.
- No auth: anyone with access to that browser profile can use its cookies (accepted).


## Change 2026-12-04 (user, after testing)
- Cookies are no longer a hidden retry. A "Use cookies" checkbox in Download Options decides; default on when this browser has saved cookies.
- On a sign-in failure the Options list opens, the checkbox ticks itself and an inline uploader with "Try again" appears.
- Sign-in detection also matches yt-dlp's own login hint ("Use --cookies-from-browser or --cookies for the authentication"), e.g. "Please sign in. This helps protect our community."
- Browser id cookie is SameSite=Lax (Strict lost the id after external-link visits).
