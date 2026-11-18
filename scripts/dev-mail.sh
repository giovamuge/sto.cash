#!/usr/bin/env bash
#
# Inbound mail in development, without the Cloudflare tunnel: messages are
# handed to POST /dev/email/simulate, which runs the same pipeline as
# /inbound/email (attribution by ingest address included).
#
#   scripts/dev-mail.sh google <ingest-address>
#       Google's forwarding confirmation, so the "forward" step shows its link.
#   scripts/dev-mail.sh notify <ingest-address> <bank-sender> <amount> [reference]
#       A bank's incoming-transfer notice, e.g.
#       scripts/dev-mail.sh notify v1abc…@in.localhost.sto.cash avvisi@intesasanpaolo.com 25,00 PAYX7K29Q4M
#
# The probe needs nothing: with Development:ProbeLoopback (on in
# appsettings.Development.json) "Send the test email" connects the mailbox.
# The ingest address is on the mailbox's page in the console. The sender must
# match a bank set up for detection on that mailbox.
#
# STOCASH_API_URL overrides the API (default http://localhost:5145).

set -euo pipefail

API="${STOCASH_API_URL:-http://localhost:5145}"

usage() { sed -n '3,18p' "$0" | sed 's/^# \{0,1\}//'; exit 2; }

# JSON-encodes its argument (quotes, newlines) without depending on jq.
json() { python3 -c 'import json,sys; print(json.dumps(sys.argv[1]))' "$1"; }

post() {
	local from="$1" subject="$2" body="$3" to="$4"
	curl -sS -X POST "$API/dev/email/simulate" \
		-H 'Content-Type: application/json' \
		-d "{\"from\":$(json "$from"),\"subject\":$(json "$subject"),\"body\":$(json "$body"),\"deliveredTo\":$(json "$to")}" \
		-w '\n→ HTTP %{http_code}\n'
}

case "${1:-}" in
	google)
		[[ $# -eq 2 ]] || usage
		code="$(printf '%09d' $((RANDOM * RANDOM % 1000000000)))"
		post "forwarding-noreply@google.com" \
			"(#$code) Gmail Forwarding Confirmation" \
			"https://mail-settings.google.com/mail/vf-dev-$code
Confirmation code: $code" \
			"$2"
		;;
	notify)
		[[ $# -ge 4 && $# -le 5 ]] || usage
		reference="${5:-}"
		body="Gentile cliente,

Hai ricevuto un bonifico di $4 EUR da Mario Rossi."
		[[ -n "$reference" ]] && body+="
Causale: $reference"
		body+="

Questo messaggio è generato automaticamente."
		post "$3" "Bonifico in entrata" "$body" "$2"
		;;
	*) usage ;;
esac
