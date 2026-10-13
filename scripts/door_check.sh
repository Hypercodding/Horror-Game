#!/usr/bin/env bash
# Scripted check on the emulator/phone: walk to the first door on the left, look at it, open it, step inside.
# Screenshots to reports/selftest/door_*.png. Coordinates assume 2400x1080 landscape, scaled like selftest_android.sh.
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
out="$here/reports/selftest"; mkdir -p "$out"
read -r W H < <("$ADB" shell wm size | awk -F'[ x]' '/Physical/{print $4, $3}')
sx() { echo $(( $1 * W / 2400 )); }; sy() { echo $(( $1 * H / 1080 )); }
shot() { "$ADB" exec-out screencap -p > "$out/$1.png"; echo "  shot $1"; }
stick() { "$ADB" shell input motionevent DOWN "$(sx 450)" "$(sy 750)"; "$ADB" shell input motionevent MOVE "$(sx $((450 + $1)))" "$(sy $((750 + $2)))"; sleep "$3"; "$ADB" shell input motionevent UP "$(sx $((450 + $1)))" "$(sy $((750 + $2)))"; }
swipe() { "$ADB" shell input swipe "$(sx "$1")" "$(sy "$2")" "$(sx "$3")" "$(sy "$4")" "$5"; }
"$ADB" shell pm clear "$APP_ID" >/dev/null
"$ADB" logcat -c
"$ADB" shell "am start -W -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity -selftest" >/dev/null
sleep 7; shot door_0_start
echo "walk 3.4 m to the first left door, turn left to face it"
stick 0 -70 2.6; sleep 0.5
swipe 2000 500 1500 500 500; sleep 0.8; shot door_1_facing   # ~90 degrees at the default look speed (360 per screen width)
echo "tap the door icon (it floats on the door, near the middle of the screen when you face it)"
"$ADB" shell input tap "$(sx 886)" "$(sy 756)"; sleep 1.8; shot door_2_opened   # where the icon sits on this door
echo "walk in"
stick 0 -70 2.2; sleep 0.5; shot door_3_inside
"$ADB" logcat -d -v time Unity:V '*:S' | grep -a "\[Selftest\]" | tail -3 | sed 's/.*\[Selftest\] /  /'
