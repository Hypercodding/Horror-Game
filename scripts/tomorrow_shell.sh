#!/usr/bin/env bash
# Tomorrow's Files mode shell on a device or the emulator (research/31 P3): launch with -tomorrowtest (office -> drawer ->
# the opening call -> Tomorrow -> home -> Today -> the Deadline -> home, no taps), wait for the verdict, pull the step
# screenshots and the summary into reports/screens/tomorrow_shell/.
#   scripts/tomorrow_shell.sh [serial]
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
serial="${1:-}"
adb() { if [ -n "$serial" ]; then "$ADB" -s "$serial" "$@"; else "$ADB" "$@"; fi; }
out="$here/reports/screens/tomorrow_shell"
mkdir -p "$out"
files="/sdcard/Android/data/$APP_ID/files"
adb shell am force-stop "$APP_ID"
adb shell "rm -f $files/tomorrow_shell_*.png $files/tomorrow_shell.json" || true
adb logcat -c
# UNEASE_SOAK=1: stay ~7 min in Tomorrow first so the scare layer fires (screens tomorrow_shell_unease_*)
args="-tomorrowtest"; [ "${UNEASE_SOAK:-0}" = 1 ] && args="-tomorrowsoak"
adb logcat -G 16M >/dev/null 2>&1 || true            # a 10-minute run overflows the default log buffer
adb shell "am start -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity '$args'" >/dev/null
echo "running -tomorrowtest ..."
verdict=""
for _ in $(seq 1 $([ "${UNEASE_SOAK:-0}" = 1 ] && echo 600 || echo 300)); do
  sleep 2
  verdict=$(adb logcat -d -s Unity:V | grep -aoE "\[TomorrowTest\] (PASS|FAIL \([0-9]+\)): [0-9]+/[0-9]+ checks" | tail -1 || true)
  [ -n "$verdict" ] && break
done
adb logcat -d -s Unity:V | grep -aE "\[TomorrowTest\]|\[Story\]|Exception" > "$out/log.txt" || true
rm -f "$out"/tomorrow_shell_*.png
adb pull "$files/." "$out/raw" >/dev/null 2>&1 || true
mv "$out"/raw/tomorrow_shell_* "$out"/ 2>/dev/null || true
rm -rf "$out/raw"
ls "$out" | head -40
echo "${verdict:-no verdict in time (see $out/log.txt)}"
[[ "$verdict" == *PASS* ]]
