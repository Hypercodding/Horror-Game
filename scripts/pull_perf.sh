#!/usr/bin/env bash
# Pull performance sessions from the device and build reports (research/27 Day 26).
#   scripts/pull_perf.sh                      # pull every session on the device, report the new ones
#   scripts/pull_perf.sh --run 20             # launch the looping benchmark with -perf, wait 20 min, then pull + report
#   scripts/pull_perf.sh --run 5 --tier 1     # same, forcing the Mid tier
#   scripts/pull_perf.sh --run 3 --stress 40  # add 40 ms of CPU work per frame: the governor must step down in order
# Reports: reports/perf/<device>-<date>.md (+ PNG charts). Raw JSON: reports/perf/raw/.
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
raw="$here/reports/perf/raw"
mkdir -p "$raw"

minutes=""; tier=""; extra=""
while [ $# -gt 0 ]; do
  case "$1" in --run) minutes="$2"; shift 2 ;; --tier) tier="$2"; shift 2 ;; --stress) extra="$extra -stress $2"; shift 2 ;; --overlay) extra="$extra -overlay"; shift ;; *) echo "unknown option $1" >&2; exit 1 ;; esac
done
"$ADB" get-state >/dev/null

if [ -n "$minutes" ]; then
  args="-perf -benchmark${tier:+ -tier $tier}$extra"
  "$ADB" shell am force-stop "$APP_ID"
  # one remote command string so the device shell keeps the arguments together as a single extra
  "$ADB" shell "am start -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity '$args'" >/dev/null
  echo "recording ${minutes} min ($args) on $("$ADB" shell getprop ro.product.model | tr -d '\r') ..."
  sleep $(( minutes * 60 + 6 ))
  "$ADB" shell input keyevent KEYCODE_HOME   # pause flushes the last window to disk
  sleep 2
fi

device_dir="/sdcard/Android/data/$APP_ID/files/perf"
before=$(ls "$raw" 2>/dev/null | sort)
"$ADB" pull "$device_dir/." "$raw/" >/dev/null 2>&1 || { echo "no perf sessions on the device ($device_dir)"; exit 1; }
after=$(ls "$raw" | sort)
new=$(comm -13 <(echo "$before") <(echo "$after") | grep '\.json$' || true)
[ -n "$minutes" ] && new=$(ls -t "$raw"/*.json | head -1 | xargs basename)
[ -n "$new" ] || { echo "no new sessions"; exit 0; }
for f in $new; do "$here/tools/perf_report" "$raw/$f"; done
