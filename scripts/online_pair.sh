#!/usr/bin/env bash
# Two phones/emulators into one real Photon room, no taps (research/27 Days 31-37; docs/net-tests.md):
#   scripts/online_pair.sh <host-serial> <guest-serial>
# The host creates a room and starts when both are in and ready; the guest joins with the code read from the host's
# logcat. Then both play the match; pull logs with scripts/pull_perf.sh. Needs a build with the Photon App IDs synced
# (scripts/sync_sim.sh before scripts/build_android.sh). Writes reports/online_pair/*.txt.
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
host="${1:?host device serial (adb devices)}"
guest="${2:?guest device serial}"
out="$here/reports/online_pair"
mkdir -p "$out"
start() { "$ADB" -s "$1" shell "am start -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity '$2'" >/dev/null; }

"$ADB" -s "$host" logcat -c
"$ADB" -s "$guest" logcat -c
start "$host" "-online create -online-start 2 -perf"
code=""
for _ in $(seq 1 60); do
  sleep 1
  code=$("$ADB" -s "$host" logcat -d -s Unity:V | grep -aoE "join_ok: created [A-Z]+-[0-9A-Z]{5}" | tail -1 | awk '{print $3}')
  [ -n "$code" ] && break
done
[ -n "$code" ] || { echo "host made no room (see: adb -s $host logcat -s Unity)"; exit 1; }
echo "room $code"
start "$guest" "-online join $code -online-ready -perf"
sleep 45
for d in "$host" "$guest"; do
  "$ADB" -s "$d" logcat -d -s Unity:V | grep -aE "\[Net\]|\[Fusion\]" > "$out/$d.txt" || true
done
grep -h "match_start\|master\|join_" "$out"/*.txt | head -20
echo "logs in $out"
