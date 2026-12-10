# Release 1.6.0 report

Files changed: CHANGELOG.md, AboutModal.razor, yt-dlp_web.csproj (3 files; no README.md exists, no new YtDlp__ settings, no tests pin the version)
Commit: 49afd71 on release/1.6.0 (based on origin/master be00822), pushed to origin
Tests: 749 passed, 0 failed (Docker test fallback) + 14 JS interop passed
Image build: docker build -t ytdlp-rel succeeded
Runtime: container on :7032, healthz {"status":"ok"}; container stopped and removed
About: v1.6.0 badge + changelog card verified in source and shipped DLL; curl page 200 but badge absent in prerender (modal closed until clicked)
