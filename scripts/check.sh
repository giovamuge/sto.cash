#!/usr/bin/env bash
#
# Everything a pull request has to pass, run on this machine instead of a paid
# CI runner. Stops at the first step that fails and says what it was.
#
#   scripts/check.sh            backend + web (unit, lint, types, format)
#   scripts/check.sh --full     also the web e2e baseline, the live run
#                               (scripts/live.sh) and the Docker images
#
# The mobile app is built only when its workloads are installed for the pinned
# SDK (global.json); otherwise it is reported as skipped, never as passed.

set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

full=false
if [[ "${1:-}" == "--full" ]]; then
	full=true
fi

step() {
	printf '\n\033[1m▶ %s\033[0m\n' "$1"
}

skipped=()

step "SDK $(dotnet --version) (pinned in global.json)"

step "restore in locked mode"
for project in src/*/*.csproj tests/*/*.csproj bench/*/*.csproj; do
	if [[ "$project" == src/StoCash.Mobile/* ]]; then
		continue
	fi
	dotnet restore "$project" --locked-mode -v q --nologo
done

step "build (backend)"
for project in tests/*.Tests src/StoCash src/StoCash.Worker; do
	dotnet build "$project" --no-restore -v q --nologo
done

step "AOT analyzers on StoCash.Domain"
dotnet build src/StoCash.Domain/StoCash.Domain.csproj --no-incremental -warnaserror -v q --nologo

# From here on nothing depends on anything else, so it runs together. Only
# the mobile app still builds; the others read what is built above.
logs="$(mktemp -d)"
trap 'rm -rf "$logs"' EXIT
names=()
pids=()

together() {
	local name="$1"
	shift
	"$@" >"$logs/${#pids[@]}" 2>&1 &
	names+=("$name")
	pids+=($!)
}

# Waits for every one, so a run reports all that failed, not just the first.
finish_together() {
	local failed=0 index
	for index in "${!pids[@]}"; do
		if wait "${pids[$index]}"; then
			printf '  ✔ %s\n' "${names[$index]}"
		else
			failed=1
			printf '  ✘ %s\n' "${names[$index]}"
			cat "$logs/$index"
		fi
	done
	return "$failed"
}

backend_tests() {
	local project failed=0
	for project in tests/*.Tests; do
		dotnet test "$project" --no-build -v q --nologo || failed=1
	done
	return "$failed"
}

step "tests, formatting, lint, types, mobile app"
together "backend tests" backend_tests
together "EF model matches the last migration" \
	dotnet ef migrations has-pending-model-changes --no-build \
	--project src/StoCash.Infrastructure --startup-project src/StoCash
together "C# formatting" dotnet csharpier check .
together "web unit tests" npm --prefix web test
together "web lint" npm --prefix web run lint
together "web types" npm --prefix web run typecheck
together "web format" bash -c \
	'cd web && npx prettier --check app components lib e2e e2e-live'
if dotnet workload list | grep -q '^maui'; then
	together "mobile app" dotnet build src/StoCash.Mobile/StoCash.Mobile.csproj \
		-f net10.0-ios -v q --nologo
else
	skipped+=("mobile app: run 'sudo dotnet workload restore' to build it")
fi
finish_together

if $full; then
	step "web: e2e visual and accessibility baseline"
	(cd web && npm run e2e)

	step "the whole product, live"
	scripts/live.sh

	step "Docker images"
	docker build --target api -t stocash:check .
	docker build --target worker -t stocash-worker:check .
else
	skipped+=("web e2e, live run and Docker images: run with --full")
fi

printf '\n\033[1;32m✔ all checks passed\033[0m\n'
for item in ${skipped[@]+"${skipped[@]}"}; do
	printf '  skipped: %s\n' "$item"
done
