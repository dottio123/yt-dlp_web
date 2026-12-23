#!/bin/sh
set -eu

# yt-dlp lives in a directory owned by appuser, because the in-app updater (yt-dlp -U) must be
# able to write both the file and its directory. Update it as appuser too: running this as root
# would leave a root-owned file that the nightly update can't replace.
YTDLP_BIN=/opt/yt-dlp/yt-dlp
tmp="$YTDLP_BIN.tmp"

# Optional: update yt-dlp at container start if UPDATE_YTDLP is set to '1'
update_ytdlp() {
if [ "${UPDATE_YTDLP:-0}" = "1" ]; then
  echo "Updating yt-dlp to latest..."
  if command -v curl > /dev/null 2>&1; then
    su-exec appuser curl -fsSL -o "$tmp" "${YTDLP_URL:-https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp}" || return 1
    test -s "$tmp" || return 1
    if head -c 512 "$tmp" | grep -Eiq '<!doctype html|<html'; then
      echo "Downloaded yt-dlp file is HTML; keeping existing executable" >&2
      return 1
    fi
    su-exec appuser chmod +x "$tmp" || return 1
    su-exec appuser "$tmp" --version >/dev/null 2>&1 || return 1
    su-exec appuser mv "$tmp" "$YTDLP_BIN" || return 1

    echo "yt-dlp updated"
  else
    echo "curl not available to update yt-dlp"
  fi
fi
}

if ! update_ytdlp; then
  su-exec appuser rm -f "$tmp"
  echo "yt-dlp update failed; keeping existing executable" >&2
fi

# Fix permissions on the volume-mounted config directory and its subdirectories.
# This runs as root so it can chown even files created by the host or previous containers.
mkdir -p /app/config/keys /app/config/logs /app/config/downloads /app/config/cookies
chown -R appuser:appgroup /app/config

# Drop privileges and start the application as appuser
exec su-exec appuser dotnet yt-dlp_web.dll "$@"
