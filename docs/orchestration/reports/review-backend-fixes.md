✅ **Done:**
- Hardened download validation, ZIP streaming, cleanup, error privacy, storage deletion, update process bounds, private URL handling, logging, cookie check-in, and yt-dlp image/startup downloads.
- Added regression coverage for URL policy, preview output bounds, reparse-point deletion, update subscribers, and ClientInfoService.
- Docker SDK Alpine tests: 250 passed, 0 failed, 0 skipped; normalized entrypoint shell syntax passed.
- Implementation commit: `825dfe7` (`[skip ci]`), branch `ghostex/harden-yt-dlp-backend`; 16 files, +306/-74.

🧪 **Untested:**
- Runtime Docker image build and live GitHub yt-dlp download; no live API disconnect test.

⚠️ **Read this:**
- Branch was 2 commits behind `origin/master` at commit time; no push performed.