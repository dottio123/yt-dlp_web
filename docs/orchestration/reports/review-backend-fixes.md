✅ **Done:**
- Round 1 backend fixes: `825dfe7`; round 2 findings: `a0901b9`; both commits include `[skip ci]`.
- Round 2: UTC token dates converted to local time; block `.internal`, DNS-resolved private targets, and IPv4 `0/8`; verify yt-dlp with `--version`; cap post-kill waits at 5s.
- Docker SDK Alpine tests: 253 passed, 0 failed, 0 skipped; normalized `docker-entrypoint.sh` passed `sh -n`.
- Diff stats: round 1, 16 files, +306/-74; round 2, 7 files, +34/-8.

🧪 **Untested:**
- Runtime Docker image build, live GitHub yt-dlp download, and live API disconnect behavior.

⚠️ **Read this:**
- Branch remains 2 commits behind `origin/master`; commits are local and were not pushed.