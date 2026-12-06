✅ **Done:**
- Updated production Compose defaults, runtime safeguards, environment settings, and port binding; synced deployment and source-build docs.
- Diff: 4 files; 62 insertions, 26 deletions.
- Commit: `[skip ci]` on `ghostex/2ef302fe`; not pushed.
- `docker compose config`: exit 0, no warnings; GHCR `:latest`, restart, init, log rotation; no build block.
- `docker compose -f docs/orchestration/test-server/docker-compose.test.yml config`: exit 0.
- `git diff --check`: pass.

🧪 **Untested:**
- No container was started; verification covered Compose configuration only.

⚠️ **Read this:**
- Source builds must use the documented `docker build` command to produce the Compose image tag.
