#!/usr/bin/env bash
# One command: build the Android APK headless, install it on the connected device or emulator, launch it, stream logs.
#   scripts/build_android.sh               # build + install + launch + 30 s of filtered logcat
#   scripts/build_android.sh --no-build    # reinstall the last APK
#   scripts/build_android.sh --development # development build (profiler, script debugging)
#   scripts/build_android.sh --aab         # the Play Store bundle: release + maps in install-time asset packs (no install)
#   scripts/build_android.sh --release     # what players download: no test maps, code stripped hard (test flags that
#                                          # load a test map, e.g. -selftest, do not work in it)
# Records build time and APK size in reports/builds.md (research/27 Day 22).
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
apk="$here/builds/hollowlaws.apk"
for a in "$@"; do [ "$a" = "--aab" ] && apk="$here/builds/hollowlaws.aab"; done
mkdir -p "$here/builds" "$here/logs" "$here/reports"

build=1; dev=""; rel=""; aab=""
for a in "$@"; do
  case "$a" in --no-build) build=0 ;; --development) dev="-development" ;; --release) rel="-release" ;; --aab) aab="-aab"; rel="-release" ;; esac
done

if [ $build -eq 1 ]; then
  "$here/scripts/sync_sim.sh" >/dev/null
  start=$(date +%s)
  set +e
  "$UNITY" -batchmode -nographics -projectPath "$here/unity" -executeMethod HollowLaws.EditorTools.BuildScript.BuildAndroid \
    -buildOutput "$apk" $dev $rel $aab -logFile "$here/logs/build_android.log"
  code=$?
  set -e
  secs=$(( $(date +%s) - start ))
  grep -E "\[Build\]|error CS|BuildFailedException|Exception:" "$here/logs/build_android.log" | head -20 || true
  [ $code -eq 0 ] && [ -f "$apk" ] || { echo "build failed (exit $code) - see logs/build_android.log" >&2; exit 1; }
  size_mb=$(awk "BEGIN { printf \"%.1f\", $(stat -f %z "$apk") / 1048576 }")
  # map bundles ship inside the APK for now (Addressables local paths); "base" is the APK without them (docs/delivery.md)
  maps_b=$(unzip -l "$apk" | awk '/assets\/aa\/.*\.bundle$/ { s += $1 } END { print s + 0 }')
  maps_mb=$(awk "BEGIN { printf \"%.1f\", $maps_b / 1048576 }")
  base_mb=$(awk "BEGIN { printf \"%.1f\", ($(stat -f %z "$apk") - $maps_b) / 1048576 }")
  type=$([ -n "$dev" ] && echo development || { [ -n "$rel" ] && echo "release (store)" || echo "test"; })
  [ -f "$here/reports/builds.md" ] || printf "# Builds\n\n| Date | Target | Type | Unity | Build time | APK size | Base without maps | Map bundles (uncompressed) | Commit |\n|---|---|---|---|---|---|---|---|---|\n" > "$here/reports/builds.md"
  echo "| $(date '+%Y-%m-%d %H:%M') | Android (ARM64, IL2CPP) | $type | $UNITY_VERSION | ${secs}s | ${size_mb} MB | ${base_mb} MB | ${maps_mb} MB | $(git -C "$here" rev-parse --short HEAD) |" >> "$here/reports/builds.md"
  unzip -l "$apk" | awk '/assets\/aa\/.*\.bundle$/ { printf "  bundle %s %.1f MB\n", $4, $1 / 1048576 }'
  [ -n "$aab" ] && unzip -l "$apk" | awk '{ split($4, p, "/"); s[p[1]] += $1 } END { for (k in s) if (s[k] > 1048576) printf "  module %s %.1f MB\n", k, s[k] / 1048576 }'
  echo "built $apk: ${size_mb} MB in ${secs}s"
fi

[ -f "$apk" ] || { echo "no APK at $apk" >&2; exit 1; }
# a store bundle is not installed directly: bundletool turns it into device APKs (scripts/aab_check.sh)
[ -n "$aab" ] && exit 0
# Unity's Android build restarts adb, so give the device a few seconds to reappear
"$ADB" start-server >/dev/null 2>&1 || true
for _ in $(seq 1 10); do "$ADB" get-state >/dev/null 2>&1 && break; sleep 1; done
"$ADB" get-state >/dev/null 2>&1 || { echo "no device: plug in a phone with USB debugging, or run scripts/emulator.sh" >&2; exit 1; }
echo "installing on $("$ADB" shell getprop ro.product.model | tr -d '\r') ..."
"$ADB" install -r -g "$apk" >/dev/null
"$ADB" logcat -c
"$ADB" shell monkey -p "$APP_ID" -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1
echo "launched $APP_ID; logs -> logs/device.log (30 s)"
( sleep 30; pkill -f "adb logcat -v time Unity" ) >/dev/null 2>&1 &
"$ADB" logcat -v time Unity:V CRASH:E AndroidRuntime:E DEBUG:E '*:S' > "$here/logs/device.log" || true
grep -iE "error|exception|crash|fatal" "$here/logs/device.log" | head -20 || echo "no errors in the first 30 s"
