#!/usr/bin/env bash
# The Play Store bundle, checked the way Google Play serves it (bundletool, Apache-2.0, a build tool only, not shipped):
#   scripts/aab_check.sh            # size report (base vs asset packs) + install on the connected device/emulator
# Needs builds/hollowlaws.aab (scripts/build_android.sh --aab) and vendor_downloads/bundletool-all-*.jar (git-ignored;
# https://github.com/google/bundletool/releases). Play's limit: the base download must stay at or under 200 MB.
set -euo pipefail
source "$(dirname "$0")/android_env.sh"
aab="$here/builds/hollowlaws.aab"
apks="$here/builds/hollowlaws.apks"
jar="$(ls "$here"/vendor_downloads/bundletool-all-*.jar | sort -V | tail -1)"
JAVA="$UNITY_APP/PlaybackEngines/AndroidPlayer/OpenJDK/bin/java"
[ -x "$JAVA" ] || JAVA="/Applications/Unity/Hub/Editor/$UNITY_VERSION/PlaybackEngines/AndroidPlayer/OpenJDK/bin/java"
[ -f "$aab" ] || { echo "no bundle at $aab (scripts/build_android.sh --aab)" >&2; exit 1; }
rm -f "$apks"
"$JAVA" -jar "$jar" build-apks --bundle="$aab" --output="$apks" --local-testing --overwrite >/dev/null
echo "== download sizes (bytes, compressed, per device configuration)"
"$JAVA" -jar "$jar" get-size total --apks="$apks" --dimensions=ABI,SCREEN_DENSITY,TEXTURE_COMPRESSION_FORMAT
echo "== by module"
"$JAVA" -jar "$jar" get-size total --apks="$apks" --modules=base --dimensions=ABI | tail -1 | awk -F, '{ printf "base module (max): %.1f MB  (Play limit 200 MB)\n", $NF / 1048576 }'
unzip -l "$apks" | awk '/\.apk$/ { s[$4] = $1 } END { for (k in s) printf "  %-60s %8.1f MB\n", k, s[k] / 1048576 }' | sort -k2 -n -r | head -12
if "$ADB" get-state >/dev/null 2>&1; then
  echo "== installing like the Play Store (base + install-time packs)"
  "$JAVA" -jar "$jar" install-apks --apks="$apks" --adb="$ADB" && echo "installed"
fi
