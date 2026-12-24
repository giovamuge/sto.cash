#!/usr/bin/env bash
#
# The whole product, really running: the API on a throwaway database, the
# Postman collection against it, then a browser going from sign-up to paid
# requests through the console, the public pages, the worker, a pretend bank
# and a pretend mail server.
#
#   scripts/live.sh
#
# Runs from a temporary directory on purpose: a .env is searched for upward
# from the current one, and the owner's own credentials must never be used
# here — no real mail is read or sent. Logs are kept when something fails.

set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
api_port="${LIVE_API_PORT:-5245}"
export LIVE_WEB_PORT="${LIVE_WEB_PORT:-4528}"
export LIVE_BANK_PORT="${LIVE_BANK_PORT:-4529}"
export LIVE_MAIL_PORT="${LIVE_MAIL_PORT:-4530}"
# localhost, not 127.0.0.1: the session cookie is Secure, and only this name
# is trusted without TLS.
export LIVE_API_URL="http://localhost:$api_port"
export LIVE_WEB_URL="http://localhost:$LIVE_WEB_PORT"
export LIVE_WORKER="$root/src/StoCash.Worker/bin/Debug/net10.0/StoCash.Worker.dll"
LIVE_DIR="$(mktemp -d)"
export LIVE_DIR

api_pid=""
finish() {
	status=$?
	[[ -n "$api_pid" ]] && kill "$api_pid" 2>/dev/null
	if [[ $status -eq 0 ]]; then
		rm -rf "$LIVE_DIR"
	else
		printf '\nfailed; API log: %s\n' "$LIVE_DIR/api.log"
	fi
}
trap finish EXIT

dotnet build "$root/src/StoCash/StoCash.csproj" -v q --nologo
dotnet build "$root/src/StoCash.Worker/StoCash.Worker.csproj" -v q --nologo

# Read by the API and, through the browser test, by the worker.
openssl genrsa -out "$LIVE_DIR/bank.pem" 2048 2>/dev/null
Security__EncryptionKey="$(openssl rand -base64 32)"
export Security__EncryptionKey
export ConnectionStrings__Default="Data Source=$LIVE_DIR/live.db"
export Deployment__Mode=Cloud
export OAuth__RedirectBaseUrl="$LIVE_WEB_URL"
export EnableBanking__ApplicationId=live-test
export EnableBanking__PrivateKeyPath="$LIVE_DIR/bank.pem"
export EnableBanking__ApiBase="http://127.0.0.1:$LIVE_BANK_PORT"
export Banking__MinSyncInterval=00:00:00

cd "$LIVE_DIR"
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS="$LIVE_API_URL" \
	RateLimits__AuthPerMinute=1000 RateLimits__PublicPaymentPerMinute=1000 \
	RateLimits__CodeCheckoutPerMinute=1000 \
	dotnet "$root/src/StoCash/bin/Debug/net10.0/StoCash.dll" \
	--contentRoot "$root/src/StoCash" >"$LIVE_DIR/api.log" 2>&1 &
api_pid=$!

for _ in $(seq 60); do
	# Its own process, so a stranger already on the port is not mistaken for it.
	kill -0 "$api_pid" 2>/dev/null || { tail -20 "$LIVE_DIR/api.log"; exit 1; }
	grep -q 'Application started' "$LIVE_DIR/api.log" && break
	sleep 0.5
done

newman=(npx --yes newman)
command -v newman >/dev/null && newman=(newman)
"${newman[@]}" run "$root/postman/StoCash.postman_collection.json" \
	--env-var "baseUrl=$LIVE_API_URL" --reporters cli --reporter-cli-no-success-assertions \
	--reporter-cli-no-banner

cd "$root/web"
npx playwright test -c playwright.live.config.ts
printf '\n✔ live run passed: Postman collection and browser journeys\n'
