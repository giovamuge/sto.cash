#!/usr/bin/env bash
#
# Build, install and launch the mobile app on a simulator or emulator.
#
#   scripts/mobile.sh ios [device-name]      default: iPhone 16e
#   scripts/mobile.sh android [avd-name]     default: the first AVD
#   scripts/mobile.sh ios --logs             follow the app log after launch
#   scripts/mobile.sh ios-device             the paired iPhone, on this Wi-Fi
#
# ios-device points the app at this Mac's LAN address (the API must listen
# on it: dotnet run ... --urls http://0.0.0.0:5145). Signing is whatever
# Xcode has for cash.sto.app, or STOCASH_CODESIGN_KEY and
# STOCASH_PROVISION when several identities would match.
#
# Deliberately a script and not only a VS Code task: the same command has to
# work from a bare terminal, from CI, and from an editor nobody has configured
# yet. The VS Code entries in .vscode call this rather than restating it.

set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$ROOT/src/StoCash.Mobile/StoCash.Mobile.csproj"
BUNDLE_ID="cash.sto.app"
CONFIGURATION="${CONFIGURATION:-Debug}"

die() { printf '\033[31m%s\033[0m\n' "$*" >&2; exit 1; }
step() { printf '\033[2m→ %s\033[0m\n' "$*"; }

run_ios() {
	local wanted="${1:-iPhone 16e}"

	command -v xcrun >/dev/null || die "Xcode command line tools are not installed."

	# Prefer a simulator that is already booted: re-booting one that is
	# running costs ten seconds and loses whatever state it had.
	local udid
	udid="$(xcrun simctl list devices available \
		| awk -v want="$wanted" '$0 ~ want && /\(Booted\)/ {print; exit}' \
		| grep -oE '[0-9A-F-]{36}' || true)"

	if [ -z "$udid" ]; then
		udid="$(xcrun simctl list devices available \
			| awk -v want="$wanted" '$0 ~ want {print; exit}' \
			| grep -oE '[0-9A-F-]{36}' || true)"
		[ -n "$udid" ] || die "No simulator matching '$wanted'. Try: xcrun simctl list devices available"
		step "booting $wanted"
		# Tolerated: a device booted by something else is not an error here.
		xcrun simctl boot "$udid" 2>/dev/null || true
	fi

	open -a Simulator --args -CurrentDeviceUDID "$udid" 2>/dev/null || true

	step "building $CONFIGURATION for iossimulator-arm64"
	dotnet build "$PROJECT" -f net10.0-ios \
		-c "$CONFIGURATION" \
		-p:RuntimeIdentifier=iossimulator-arm64 \
		-v quiet --nologo

	local app
	app="$(find "$ROOT/src/StoCash.Mobile/bin/$CONFIGURATION" -maxdepth 4 \
		-name 'StoCash.Mobile.app' -type d -path '*iossimulator*' | head -1)"
	[ -n "$app" ] || die "Build produced no .app bundle."

	step "installing"
	xcrun simctl terminate "$udid" "$BUNDLE_ID" 2>/dev/null || true
	xcrun simctl install "$udid" "$app"

	step "launching"
	xcrun simctl launch "$udid" "$BUNDLE_ID"

	if [ "${FOLLOW_LOGS:-0}" = "1" ]; then
		step "following log — ctrl-c to stop"
		xcrun simctl spawn "$udid" log stream \
			--predicate "process == \"StoCash.Mobile\"" --style compact
	fi
}

run_android() {
	local avd="${1:-}"

	[ -n "${ANDROID_HOME:-${ANDROID_SDK_ROOT:-}}" ] \
		|| die "No Android SDK. Set ANDROID_HOME, or install it: https://aka.ms/dotnet-android-install-sdk"

	local sdk="${ANDROID_HOME:-$ANDROID_SDK_ROOT}"
	local adb="$sdk/platform-tools/adb"
	local emulator="$sdk/emulator/emulator"

	# Start an emulator only if none is already attached.
	if ! "$adb" devices | grep -q "emulator.*device$"; then
		[ -n "$avd" ] || avd="$("$emulator" -list-avds | head -1)"
		[ -n "$avd" ] || die "No AVD defined. Create one in Android Studio first."
		step "starting emulator $avd"
		"$emulator" -avd "$avd" -no-snapshot-save >/dev/null 2>&1 &
		"$adb" wait-for-device
		# wait-for-device returns as soon as adb sees it; the system is not
		# ready to install until the boot animation has finished.
		until [ "$("$adb" shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = "1" ]; do
			sleep 2
		done
	fi

	step "building $CONFIGURATION and deploying"
	dotnet build "$PROJECT" -f net10.0-android \
		-c "$CONFIGURATION" -t:Run -v quiet --nologo

	if [ "${FOLLOW_LOGS:-0}" = "1" ]; then
		step "following logcat — ctrl-c to stop"
		"$adb" logcat -s DOTNET:V mono-stdout:V
	fi
}

run_ios_device() {
	command -v xcrun >/dev/null || die "Xcode command line tools are not installed."

	local udid host
	udid="$(xcrun devicectl list devices 2>/dev/null \
		| awk '(/available \(paired\)/ || /  connected  /) && /iPhone/ { for (i = 1; i <= NF; i++) if (length($i) == 36 && $i ~ /^[0-9A-F-]+$/) { print $i; exit } }')"
	[ -n "$udid" ] || die "No paired iPhone available. Connect it, unlock it, and trust this Mac."
	host="$(ipconfig getifaddr en0 || ipconfig getifaddr en1 || true)"
	[ -n "$host" ] || die "This Mac has no Wi-Fi/Ethernet address for the phone to reach."

	step "building $CONFIGURATION for ios-arm64, API at http://$host:5145"
	local signing=()
	[ -n "${STOCASH_CODESIGN_KEY:-}" ] && signing+=("-p:CodesignKey=$STOCASH_CODESIGN_KEY")
	[ -n "${STOCASH_PROVISION:-}" ] && signing+=("-p:CodesignProvision=$STOCASH_PROVISION")
	dotnet build "$PROJECT" -f net10.0-ios -c "$CONFIGURATION" \
		-p:RuntimeIdentifier=ios-arm64 -p:StoCashHost="$host" \
		${signing[@]+"${signing[@]}"} -v quiet --nologo

	local app
	app="$(find "$ROOT/src/StoCash.Mobile/bin/$CONFIGURATION" -maxdepth 4 \
		-name 'StoCash.Mobile.app' -type d -path '*ios-arm64*' | head -1)"
	[ -n "$app" ] || die "Build produced no .app bundle."

	step "installing on $udid"
	xcrun devicectl device install app --device "$udid" "$app" >/dev/null

	step "launching (unlock the phone if this fails)"
	xcrun devicectl device process launch --device "$udid" --terminate-existing "$BUNDLE_ID"
}

TARGET="${1:-}"
shift || true

DEVICE=""
for argument in "$@"; do
	case "$argument" in
		--logs) FOLLOW_LOGS=1 ;;
		--release) CONFIGURATION=Release ;;
		*) DEVICE="$argument" ;;
	esac
done
export FOLLOW_LOGS="${FOLLOW_LOGS:-0}"

case "$TARGET" in
	ios) run_ios "$DEVICE" ;;
	ios-device) run_ios_device ;;
	android) run_android "$DEVICE" ;;
	*) die "Usage: scripts/mobile.sh {ios|ios-device|android} [device] [--logs] [--release]" ;;
esac
