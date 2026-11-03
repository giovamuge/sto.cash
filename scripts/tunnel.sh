#!/usr/bin/env bash
#
# The local end of inbound mail: a Cloudflare tunnel that hands the Email
# Worker's POST /inbound/email to the API running on this machine.
#
#   scripts/tunnel.sh start     start it in the background, wait until connected
#   scripts/tunnel.sh stop      stop it
#   scripts/tunnel.sh status    is it connected, and does the API answer through it
#   scripts/tunnel.sh logs      follow its log
#
# bank → Gmail filter → v1…@<ingest domain> → Cloudflare Email Routing
#      → Email Worker (deploy/cloudflare) → https://<tunnel host>/inbound/email
#      → this tunnel → http://localhost:5145
#
# The tunnel's config is per machine, because its credentials are:
# STOCASH_TUNNEL_CONFIG, default ~/.cloudflared/stocash-dev.yml (setup and an
# example in deploy/cloudflare/README.md). It exposes /inbound/email and
# nothing else, and that route only accepts messages signed with the relay
# secret.
#
# Start returns once the tunnel is connected, so it can run before a debug
# session (.vscode: "API + email tunnel") and stop with it. A script rather
# than only a task, for the same reason as scripts/mobile.sh.

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
CONFIG="${STOCASH_TUNNEL_CONFIG:-$HOME/.cloudflared/stocash-dev.yml}"
METRICS="${STOCASH_TUNNEL_METRICS:-127.0.0.1:20241}"
STATE="${TMPDIR:-/tmp}"
PID_FILE="${STATE%/}/stocash-tunnel.pid"
LOG_FILE="${STATE%/}/stocash-tunnel.log"
READY_TIMEOUT="${STOCASH_TUNNEL_TIMEOUT:-30}"

die() { printf '\033[31m%s\033[0m\n' "$*" >&2; exit 1; }
step() { printf '\033[2m→ %s\033[0m\n' "$*"; }
ok() { printf '\033[32m%s\033[0m\n' "$*"; }

pid() {
	[[ -f "$PID_FILE" ]] || return 1
	local value
	value="$(<"$PID_FILE")"
	kill -0 "$value" 2>/dev/null || return 1
	printf '%s' "$value"
}

ready() { curl -fsS --max-time 2 "http://$METRICS/ready" >/dev/null 2>&1; }

# The public URL the Worker posts to, read from its own config so the two
# cannot disagree. Empty when the Worker has not been configured here.
ingest_url() {
	[[ -n "${STOCASH_INGEST_URL:-}" ]] && { printf '%s' "$STOCASH_INGEST_URL"; return; }
	local wrangler="$ROOT/deploy/cloudflare/wrangler.toml"
	[[ -f "$wrangler" ]] || return 0
	sed -nE 's/^[[:space:]]*INGEST_URL[[:space:]]*=[[:space:]]*"([^"]+)".*/\1/p' "$wrangler" | head -n 1
}

start() {
	command -v cloudflared >/dev/null || die "cloudflared is not installed: brew install cloudflared"
	[[ -f "$CONFIG" ]] || die "No tunnel config at $CONFIG. Setup: deploy/cloudflare/README.md, \"Local development\"."

	if pid >/dev/null && ready; then
		ok "Tunnel already connected (pid $(pid))."
		return
	fi
	stop_quietly

	step "Starting the tunnel ($CONFIG)"
	# Its own process group and no SIGHUP: the task terminal that started it
	# closes as soon as this script returns, and must not take it along.
	set -m
	nohup cloudflared tunnel \
		--config "$CONFIG" \
		--metrics "$METRICS" \
		--no-autoupdate \
		--grace-period 2s \
		run >"$LOG_FILE" 2>&1 &
	echo $! >"$PID_FILE"
	set +m

	local waited=0
	until ready; do
		if ! pid >/dev/null; then
			tail -n 20 "$LOG_FILE" >&2 || true
			die "The tunnel exited. Full log: $LOG_FILE"
		fi
		if ((waited >= READY_TIMEOUT)); then
			tail -n 20 "$LOG_FILE" >&2 || true
			stop_quietly
			die "The tunnel did not connect within ${READY_TIMEOUT}s. Full log: $LOG_FILE"
		fi
		sleep 1
		waited=$((waited + 1))
	done

	ok "Tunnel connected (pid $(pid)). Log: $LOG_FILE"
	local url
	url="$(ingest_url)"
	[[ -n "$url" ]] && step "The Email Worker posts to $url"
	return 0
}

stop_quietly() {
	local running
	running="$(pid)" || { rm -f "$PID_FILE"; return 0; }

	kill -TERM "$running" 2>/dev/null || true
	for _ in $(seq 1 20); do
		kill -0 "$running" 2>/dev/null || break
		sleep 0.25
	done
	kill -KILL "$running" 2>/dev/null || true
	rm -f "$PID_FILE"
}

stop() {
	if pid >/dev/null; then
		stop_quietly
		ok "Tunnel stopped."
	else
		rm -f "$PID_FILE"
		step "No tunnel running."
	fi
}

status() {
	local running
	if ! running="$(pid)"; then
		die "Tunnel not running. Start it: scripts/tunnel.sh start"
	fi
	ready || die "Tunnel running (pid $running) but not connected to Cloudflare. Log: $LOG_FILE"
	ok "Tunnel connected (pid $running)."

	local url
	url="$(ingest_url)"
	if [[ -z "$url" ]]; then
		step "No INGEST_URL (deploy/cloudflare/wrangler.toml or STOCASH_INGEST_URL): skipping the end-to-end check."
		return
	fi

	# An unsigned, empty POST: the API refuses it, which is the point — any
	# answer from the API proves the path. 502/530 come from Cloudflare when
	# nothing listens behind the tunnel.
	local code
	code="$(curl -s -o /dev/null -w '%{http_code}' --max-time 10 -X POST "$url" || true)"
	case "$code" in
		502 | 503 | 530 | 000)
			die "Cloudflare answered $code for $url: the API is not reachable behind the tunnel (is it running on localhost:5145?)." ;;
		*)
			ok "The API answers through the tunnel ($url → $code, unsigned request refused as expected)." ;;
	esac
}

case "${1:-}" in
	start) start ;;
	stop) stop ;;
	status) status ;;
	logs)
		[[ -f "$LOG_FILE" ]] || die "No log yet: $LOG_FILE"
		tail -n 50 -f "$LOG_FILE"
		;;
	*)
		sed -n '3,9p' "$0" | sed 's/^# \{0,1\}//'
		exit 2
		;;
esac
