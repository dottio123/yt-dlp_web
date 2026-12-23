Dispatch: OpenCode | opencode-go/deepseek-v4.1-flash | high | Follow-up to "Verify update fix, prep 1.6.1" | Free pool: no
# Task release-1.6.1-publish: watch the image build, check it, refresh the test server

PR #67 is merged (0854415) and v1.6.1 is published. Do steps 1 and 2 at the same time, then 3.
1. `gh run watch 51384728490 --exit-status` (Image workflow). On failure: `gh run view 51384728490 --log-failed | tail -40`, report it, don't re-run it.
2. Test server, in D:\Git\yt-dlp_web-testserver (check `git status -s` is clean first; if not, stop and report): `git fetch && git checkout --detach origin/master`, then `docker compose -p yt-dlp-web-test -f docs/orchestration/test-server/docker-compose.test.yml up --build -d`. Check `curl localhost:7023/healthz` and one `POST localhost:7023/api/update`.
3. Pull `ghcr.io/dottio123/yt-dlp_web:1.6.1` and `:latest`; confirm the same digest. Run 1.6.1 as `ytdlp161-pub` on :7032 with UPDATE_YTDLP=0 and check: healthz ok, `/opt/yt-dlp/yt-dlp` owned by appuser, `POST /api/update` success. Remove that container.

Exclusions: no code edits, commits, pushes, tags, release edits or workflow re-runs. Don't touch the :7022 container or other containers. Logs over about 200 lines are never read whole.
Report: write no file; end your turn with 8 lines max (run result and duration, digests, step 2 and 3 outputs verbatim). Close the work item with `item done --landed posted --link https://github.com/dottio123/yt-dlp_web/releases/tag/v1.6.1 --wake`.
