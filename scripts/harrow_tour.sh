#!/usr/bin/env bash
# Harrow Court greybox walk test on the connected device/emulator (Tomorrow's Files P2, docs/tomorrow/harrow_greybox.md).
#   scripts/harrow_tour.sh tomorrow 0     # state (tomorrow|today), quality tier (0 Low, 1 Mid, 2 High)
# Launches -map harrow -state S -harrowtour -perf -tier T, waits for "[HarrowTour] tour done", then saves:
#   logs/harrow_tour_<state>_t<tier>.log, the device's PSS (dumpsys meminfo) at the end of the tour,
#   reports/screens/harrow_greybox/device/t<tier>_<picture>.jpg and harrow_tour_<state>_t<tier>.json, the perf session.
# The emulator is not a phone: frame times there say little about an A05s (research/07).
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
state="${1:-tomorrow}"; tier="${2:-0}"
out="$here/reports/screens/harrow_greybox/device"; mkdir -p "$out" "$here/logs"
log="$here/logs/harrow_tour_${state}_t${tier}.log"
files="/sdcard/Android/data/$APP_ID/files"
"$ADB" get-state >/dev/null
"$ADB" shell input keyevent KEYCODE_WAKEUP || true
"$ADB" shell wm dismiss-keyguard || true
"$ADB" shell am force-stop "$APP_ID"
"$ADB" shell "rm -f $files/harrow_${state}_* $files/harrow_tour_${state}.json" || true
"$ADB" logcat -c
"$ADB" shell "am start -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity '-map harrow -state $state -harrowtour -perf -tier $tier'" >/dev/null
echo "tour: $state, tier $tier ..."
for _ in $(seq 1 120); do
  sleep 5
  "$ADB" logcat -d -v time -s Unity > "$log" 2>/dev/null || true
  grep -q "\[HarrowTour\] tour done" "$log" && break
done
grep -q "\[HarrowTour\] tour done" "$log" || { echo "the tour did not finish (see $log)" >&2; exit 1; }
"$ADB" shell dumpsys meminfo "$APP_ID" | grep -E "TOTAL PSS|TOTAL RSS" | tee -a "$log"
"$ADB" shell input keyevent KEYCODE_HOME          # pause: PerfRecorder flushes its last window
sleep 3
tmp="$(mktemp -d)"
"$ADB" pull "$files/." "$tmp/" >/dev/null 2>&1 || true
for f in "$tmp"/harrow_"$state"_*.png; do
  [ -f "$f" ] && sips -s format jpeg -s formatOptions 80 -Z 1280 "$f" --out "$out/t${tier}_$(basename "${f%.png}").jpg" >/dev/null
done
cp "$tmp/harrow_tour_$state.json" "$out/harrow_tour_${state}_t${tier}.json"
perf="$(ls -t "$tmp"/perf/*.json 2>/dev/null | head -1 || true)"
[ -n "$perf" ] && { mkdir -p "$here/reports/perf/raw"; cp "$perf" "$here/reports/perf/raw/harrow_${state}_t${tier}_$(basename "$perf")"; }
rm -rf "$tmp"
grep -E "\[HarrowTour\]" "$log" | sed 's/^.*): //' | grep -v "shot "
echo "pictures and results -> $out"
