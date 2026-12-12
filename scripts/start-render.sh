#!/bin/sh
set -eu
umask 077
port="${PORT:-10000}"
case "$port" in ''|*[!0-9]*) echo 'PORT must be numeric.' >&2; exit 1;; esac
if [ "$port" -lt 1024 ] || [ "$port" -gt 65535 ]; then echo 'PORT must be between 1024 and 65535.' >&2; exit 1; fi
export ASPNETCORE_URLS="http://0.0.0.0:$port"
if [ -n "${RENDER_EXTERNAL_HOSTNAME:-}" ]; then
  case "$RENDER_EXTERNAL_HOSTNAME" in *[!a-zA-Z0-9.-]*|'') echo 'Invalid Render hostname.' >&2; exit 1;; esac
  export AllowedHosts="$RENDER_EXTERNAL_HOSTNAME"
fi
# Keys are ephemeral on Render Free. No account initialization or data writes occur here.
exec dotnet /app/SurenosTours.Api.dll
