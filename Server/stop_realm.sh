#!/bin/sh
set -eu
realm_pid="${1:-}"
case "$realm_pid" in ''|*[!0-9]*) exit 1 ;; esac
touch /var/lib/rpg-clone/shutdown.request
attempt=0
while kill -0 "$realm_pid" 2>/dev/null && [ "$attempt" -lt 30 ]; do
    sleep 1
    attempt=$((attempt + 1))
done
if kill -0 "$realm_pid" 2>/dev/null; then
    echo 'Realm did not acknowledge graceful shutdown before timeout.' >&2
    exit 1
fi
