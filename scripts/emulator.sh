#!/usr/bin/env bash
# Create (once) and boot the Android emulator, then wait until Android has finished starting.
#   scripts/emulator.sh          # boots with a window you can play in
#   scripts/emulator.sh --stop   # shuts it down
# Good for: install/launch checks, controls, logs. NOT for performance: it runs on the Mac's GPU, not a phone's.
set -euo pipefail
source "$(dirname "$0")/android_env.sh"

if [ "${1:-}" = "--stop" ]; then "$ADB" emu kill 2>/dev/null || true; echo "emulator stopped"; exit 0; fi

[ -x "$EMULATOR" ] || { echo "emulator missing: $SDKMANAGER --sdk_root=$ANDROID_HOME emulator \"$AVD_IMAGE\"" >&2; exit 1; }
if ! "$EMULATOR" -list-avds | grep -qx "$AVD_NAME"; then
  echo "no" | "$AVDMANAGER" create avd -n "$AVD_NAME" -k "$AVD_IMAGE" -d pixel_6 >/dev/null
  cfg="$HOME/.android/avd/$AVD_NAME.avd/config.ini"
  # a mid-range phone: 4 GB RAM, hardware keyboard on (handy on a Mac), GPU from the host
  { echo "hw.ramSize=4096"; echo "hw.keyboard=yes"; echo "hw.gpu.enabled=yes"; echo "hw.gpu.mode=host"; } >> "$cfg"
  echo "created AVD $AVD_NAME"
fi

if "$ADB" devices | grep -q "^emulator-"; then
  echo "emulator already running"
else
  nohup "$EMULATOR" -avd "$AVD_NAME" -gpu host -no-snapshot-save -no-boot-anim >"$here/logs/emulator.log" 2>&1 &
  echo "booting $AVD_NAME ..."
fi
"$ADB" wait-for-device
for _ in $(seq 1 180); do
  [ "$("$ADB" shell getprop sys.boot_completed 2>/dev/null | tr -d '\r')" = "1" ] && { echo "emulator ready: $("$ADB" shell getprop ro.build.version.release | tr -d '\r') (API $("$ADB" shell getprop ro.build.version.sdk | tr -d '\r'))"; exit 0; }
  sleep 2
done
echo "emulator did not finish booting in 6 minutes (see logs/emulator.log)" >&2
exit 1
