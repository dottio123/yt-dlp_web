# Plan: YouTube cookies (design: youtube-cookies.md, approved Q12 2026-12-04)

Branch: `feat/youtube-cookies` (from master). Tasks run in order; T3 starts after T1+T2 land.

## T1+T2 — Backend: cookie store, browser id, retry (Codex gpt-6.2-sol, medium; Claude 5h at 82% so moved off Sonnet) — task: tasks/cookies-1.md
Files: Services/CookieStore.cs (+ICookieStore), Services/CookieSweepService.cs, Services/YtDlpOptions.cs,
Services/YtDlpArguments.cs, Services/DownloadService.cs, Program.cs, App.razor (id hand-off),
docker-entrypoint.sh (config/cookies dir), tests/yt-dlp_web.Tests/*.
Acceptance: build + all tests pass; new tests cover parser/filter/limits, encrypt round-trip,
idle sweep + 50 cap, sign-in error detection, `--cookies` placed before `--`, retry happens once
and only with stored cookies, API path never uses cookies, temp file deleted on success/failure/cancel.
Design sections: Decisions 1–4, 6–9; Risks.

## T3 — UI + docs: Cookies page, nav, error link, docs/cookies.md (Gemini Hydrogen, medium) — task: tasks/cookies-3.md
Files: Components/Pages/Cookies.razor, Components/Layout/NavMenu.razor, Components/Pages/Home.razor,
wwwroot/app.css, docs/cookies.md, README/AGENTS.md table rows.
Acceptance: build passes; screenshots dark + light of Cookies page with and without cookies; upload
of a sample file shows kept/dropped counts; Home sign-in error shows the link. Design: Decisions 5, Instructions.
(Docs bundled with UI so page and doc share one instructions text.)

## T4 — Security review (Gemini Hydrogen, medium, read-only) — task: tasks/cookies-4.md
Thermo-nuclear review of `master...feat/youtube-cookies`; fixes go to a cheap implementer, not the reviewer.

## T5 — Lead: user visual review of screenshots, PR, merge, release notes.
