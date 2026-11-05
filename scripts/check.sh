#!/usr/bin/env bash
#
# Everything a pull request has to pass, run on this machine instead of a paid
# CI runner. Stops at the first failure and says which step it was.
#
#   scripts/check.sh            backend + web (unit, lint, types, format)
#   scripts/check.sh --full     also the web e2e baseline and the Docker images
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

step "build and test (backend)"
for project in tests/*.Tests; do
	dotnet test "$project" -v q --nologo
done

step "AOT analyzers on StoCash.Domain"
dotnet build src/StoCash.Domain/StoCash.Domain.csproj --no-incremental -warnaserror -v q --nologo

step "EF model matches the last migration"
dotnet ef migrations has-pending-model-changes \
	--project src/StoCash.Infrastructure --startup-project src/StoCash

step "C# formatting"
dotnet csharpier check .

step "mobile app"
if dotnet workload list | grep -q '^maui'; then
	dotnet build src/StoCash.Mobile/StoCash.Mobile.csproj -f net10.0-ios -v q --nologo
else
	skipped+=("mobile app: run 'sudo dotnet workload restore' to build it")
fi

step "web: unit tests, lint, types, format"
(
	cd web
	npm test
	npm run lint
	npm run typecheck
	npx prettier --check app components lib e2e
)

if $full; then
	step "web: e2e visual and accessibility baseline"
	(cd web && npm run e2e)

	step "Docker images"
	docker build --target api -t stocash:check .
	docker build --target worker -t stocash-worker:check .
else
	skipped+=("web e2e and Docker images: run with --full")
fi

printf '\n\033[1;32m✔ all checks passed\033[0m\n'
for item in ${skipped[@]+"${skipped[@]}"}; do
	printf '  skipped: %s\n' "$item"
done
