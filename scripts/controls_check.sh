#!/usr/bin/env bash
# Scripted feel check (grey sandbox): rim push walks, dragging up past the ring sprints, sideways never sprints,
# and how many degrees a swipe turns. Reads the -selftest state lines from logcat.
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
read -r W H < <("$ADB" shell wm size | awk -F'[ x]' '/Physical/{print $4, $3}')
sx() { echo $(( $1 * W / 2400 )); }; sy() { echo $(( $1 * H / 1080 )); }
stick() { "$ADB" shell input motionevent DOWN "$(sx 450)" "$(sy 750)"; "$ADB" shell input motionevent MOVE "$(sx $((450 + $1)))" "$(sy $((750 + $2)))"; sleep "$3"; "$ADB" shell input motionevent UP "$(sx $((450 + $1)))" "$(sy $((750 + $2)))"; }
state() { "$ADB" logcat -d -v time Unity:V '*:S' | grep -a "\[Selftest\]" | tail -1 | sed 's/.*\[Selftest\] //'; }
"$ADB" shell pm clear "$APP_ID" >/dev/null; "$ADB" logcat -c
"$ADB" shell "am start -W -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity '-selftest -sandbox'" >/dev/null
sleep 7
echo "rim push up (inside the ring):";       stick 0 -125 2.2; state
echo "drag up past the ring:";               stick 0 -200 2.2; state
"$ADB" exec-out screencap -p > "$here/reports/selftest/controls_sprint.png" &
stick 0 -200 1.5; wait
echo "drag hard sideways:";                  stick 220 0 2.2; state
y0=$(state | sed 's/.*yaw=\([0-9]*\).*/\1/')
"$ADB" shell input swipe "$(sx 1500)" "$(sy 500)" "$(sx 2000)" "$(sy 500)" 300; sleep 1.5
y1=$(state | sed 's/.*yaw=\([0-9]*\).*/\1/')
echo "swipe of 500 px (of 2400): yaw $y0 -> $y1"
