#!/usr/bin/env bash
# Scripted self-playtest on a connected device or emulator: drives real touch input with adb and records screenshots,
# logcat errors, launch time and memory into reports/selftest/. Run after scripts/build_android.sh.
#   scripts/selftest_android.sh
# Screen coordinates assume a landscape 2400x1080 display (the default emulator); they are scaled to the real size.
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
out="$here/reports/selftest"
mkdir -p "$out"
rm -f "$out"/*.png
"$ADB" get-state >/dev/null

read -r W H < <("$ADB" shell wm size | awk -F'[ x]' '/Physical/{print $4, $3}')   # physical is portrait: swap for landscape
sx() { echo $(( $1 * W / 2400 )); }
sy() { echo $(( $2 * H / 1080 )); }
touch_down() { "$ADB" shell input motionevent DOWN "$(sx "$1")" "$(sy 0 "$2")"; }
touch_move() { "$ADB" shell input motionevent MOVE "$(sx "$1")" "$(sy 0 "$2")"; }
touch_up()   { "$ADB" shell input motionevent UP "$(sx "$1")" "$(sy 0 "$2")"; }
tap()        { "$ADB" shell input tap "$(sx "$1")" "$(sy 0 "$2")"; }
swipe()      { "$ADB" shell input swipe "$(sx "$1")" "$(sy 0 "$2")" "$(sx "$3")" "$(sy 0 "$4")" "$5"; }
shot()       { "$ADB" exec-out screencap -p > "$out/$1.png"; echo "  shot $1"; }
# hold the left stick at (dx, dy) pixels from where the thumb lands, for N seconds
stick() { local dx=$1 dy=$2 secs=$3; touch_down 450 750; touch_move $((450 + dx)) $((750 + dy)); sleep "$secs"; touch_up $((450 + dx)) $((750 + dy)); }

report="$out/report.md"
{
  echo "# Self-playtest — $(date '+%Y-%m-%d %H:%M')"
  echo
  echo "Device: $("$ADB" shell getprop ro.product.model | tr -d '\r'), Android $("$ADB" shell getprop ro.build.version.release | tr -d '\r'), screen ${W}x${H}"
  echo
} > "$report"

echo "1. cold launch from a clean install state (saved settings cleared, so runs are independent)"
"$ADB" shell pm clear "$APP_ID" >/dev/null
"$ADB" logcat -c
launch=$("$ADB" shell "am start -W -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity '-selftest -sandbox'" | awk -F': ' '/TotalTime/{print $2}' | tr -d '\r')
sleep 6; shot 01_start
echo "- Cold launch to first activity frame: ${launch} ms" >> "$report"

echo "2. walk forward 4 s (half push: walk, not sprint)"
stick 0 -70 4; sleep 0.5; shot 02_walked

echo "3. sprint until exhausted (stick at the rim for 7 s)"
stick 0 -200 7; shot 03_exhausted

echo "4. crouch (button at 1970,950), walk crouched 2 s, stand"
tap 1970 950; sleep 0.5
stick 0 -90 2; shot 04_crouched
tap 1970 950; sleep 0.5

echo "5. look right ~45 degrees and walk on"
swipe 1700 500 2300 500 400; sleep 0.5
stick 0 -90 3; sleep 0.5; shot 05_room_b

echo "6. walk into a wall for 3 s (should stop, not pass through)"
stick 0 -90 3; sleep 0.5; shot 06_wall

echo "7. turn around"
swipe 1300 500 2300 500 300; swipe 1300 500 2300 500 300; sleep 0.5; shot 07_turned

echo "8. settings: change field of view, close, restart app, reopen"
tap 2328 70; sleep 1; shot 08_settings_before
swipe 620 538 800 538 300; sleep 0.5            # drag the FOV slider handle right
tap 2230 990; sleep 0.5                           # DONE
"$ADB" shell am force-stop "$APP_ID"
"$ADB" shell "am start -W -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity -e unity '-selftest -sandbox'" >/dev/null
sleep 6
tap 2328 70; sleep 1; shot 09_settings_after_restart
tap 2230 990; sleep 0.5

echo "9. memory and errors"
mem=$("$ADB" shell dumpsys meminfo "$APP_ID" | awk '/TOTAL PSS:/{print $3; exit} /TOTAL:/{print $2; exit}' | tr -d '\r')
"$ADB" logcat -d -v time Unity:V AndroidRuntime:E CRASH:E DEBUG:E '*:S' > "$out/logcat.txt"
grep -a "\[Selftest\]" "$out/logcat.txt" | sed 's/.*\[Selftest\] //' > "$out/state.txt" || true
errors=$(grep -aciE "exception|error|crash|fatal" "$out/logcat.txt" || true)
{
  echo "- Memory (PSS) after the run: $(( ${mem:-0} / 1024 )) MB (LOW budget: 1.2 GB total app memory)"
  echo "- Logcat lines mentioning exception/error/crash: ${errors}"
  echo "- Player state, one line a second (-selftest launch argument): $(wc -l < "$out/state.txt" | tr -d ' ') lines in state.txt"
  echo
  echo "Screenshots: $(ls "$out"/*.png | xargs -n1 basename | tr '\n' ' ')"
} >> "$report"
cat "$report"
