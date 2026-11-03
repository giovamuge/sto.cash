#!/usr/bin/env bash
#
# Stop whatever still listens on a local TCP port:
#
#   scripts/free-port.sh 5145
#
# Runs after a debug session (.vscode postDebugTask) and before the next one,
# so a process the debugger left behind — `next dev`'s server child, an API
# whose stop did not reach it — cannot hold the port and fail the next start
# with "address already in use". SIGTERM first, so the host shuts down
# cleanly (SQLite checkpoints its WAL); SIGKILL only if it is still there
# after five seconds.

set -euo pipefail

port="${1:?usage: scripts/free-port.sh <port>}"

pids="$(lsof -ti "tcp:$port" -sTCP:LISTEN 2>/dev/null || true)"
[[ -z "$pids" ]] && exit 0

printf '→ Stopping what listens on %s (pid %s)\n' "$port" "$(echo "$pids" | tr '\n' ' ')"
# shellcheck disable=SC2086 # one pid per word
kill -TERM $pids 2>/dev/null || true

for _ in $(seq 1 20); do
	lsof -ti "tcp:$port" -sTCP:LISTEN >/dev/null 2>&1 || exit 0
	sleep 0.25
done

remaining="$(lsof -ti "tcp:$port" -sTCP:LISTEN 2>/dev/null || true)"
if [[ -n "$remaining" ]]; then
	printf '→ Still running after 5s, killing (pid %s)\n' "$(echo "$remaining" | tr '\n' ' ')"
	# shellcheck disable=SC2086
	kill -KILL $remaining 2>/dev/null || true
fi
