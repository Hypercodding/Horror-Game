#!/usr/bin/env bash
# Front-end walk-through on the emulator: splash, office, Play, Case files, Settings, then Solo into the ward.
# Screenshots to reports/screens/front_*.png. Taps assume a 2400x1080 landscape screen (canvas 1920x1080, match height).
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
source "$here/scripts/android_env.sh"
out="$here/reports/screens"; mkdir -p "$out"
shot() { "$ADB" exec-out screencap -p > "$out/front_$1.png"; }
tap() { "$ADB" shell input tap "$1" "$2"; sleep "${3:-1.5}"; }
"$ADB" shell am force-stop "$APP_ID"
"$ADB" logcat -c
"$ADB" shell "am start -n $APP_ID/com.unity3d.player.UnityPlayerGameActivity" >/dev/null
sleep 2.0; shot 1_splash
sleep 7;   shot 2_office
tap 2100 390;  shot 3_play          # PLAY
tap 90 90;     shot 4_back_home     # back
tap 2100 520;  shot 5_cases         # CASE FILES
tap 90 90 1
tap 2100 650;  shot 6_settings      # SETTINGS
tap 1810 160 1                      # Done
tap 2100 390 1.5                    # PLAY
tap 555 774 0.9; shot 7_going_in    # SOLO: GO IN
sleep 7;       shot 8_ward
"$ADB" logcat -d -v time Unity:V AndroidRuntime:E '*:S' | grep -E "\[Boot\]|\[SceneFlow\]|Exception|Error" | head -20 || true
