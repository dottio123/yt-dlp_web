#!/bin/sh
set -eu

# Optional: update yt-dlp at container start if UPDATE_YTDLP is set to '1'
update_ytdlp() {
if [ "${UPDATE_YTDLP:-0}" = "1" ]; then
  echo "Updating yt-dlp to latest..."
  if command -v curl > /dev/null 2>&1; then
    tmp=/usr/local/bin/yt-dlp.tmp

    curl -fsSL -o "$tmp" "${YTDLP_URL:-https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp}" || return 1
    test -s "$tmp" || return 1
    if head -c 512 "$tmp" | grep -Eiq '<!doctype html|<html'; then
      echo "Downloaded yt-dlp file is HTML; keeping existing executable" >&2
      return 1
    fi
    chmod +x "$tmp" || return 1
    "$tmp" --version >/dev/null 2>&1 || return 1
    mv "$tmp" /usr/local/bin/yt-dlp || return 1

    echo "yt-dlp updated"
  else
    echo "curl not available to update yt-dlp"
  fi
fi
}

if ! update_ytdlp; then
  rm -f "${tmp:-/usr/local/bin/yt-dlp.tmp}"
  echo "yt-dlp update failed; keeping existing executable" >&2
fi

# Fix permissions on the volume-mounted config directory and its subdirectories.
# This runs as root so it can chown even files created by the host or previous containers.
mkdir -p /app/config/keys /app/config/logs /app/config/downloads /app/config/cookies
chown -R appuser:appgroup /app/config

# Drop privileges and start the application as appuser
exec su-exec appuser dotnet yt-dlp_web.dll "$@"
