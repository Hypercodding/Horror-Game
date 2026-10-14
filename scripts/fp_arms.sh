#!/usr/bin/env bash
# Rebuilds the first-person hero arms (SK_FPArms) from the CC0 base body: hands and rig -> grip -> sleeves and baked
# textures -> clips and FBX, then stages them for Unity (run scripts/unity.sh ...WardenSetup.RunFromCommandLine after).
#   scripts/fp_arms.sh            # everything (about 3 minutes)
#   scripts/fp_arms.sh --from skin   # start at a later stage: src | grip | skin | arms
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
w="$here/blender/warden"; s="$here/blender/scripts/warden"; out="$w/out"
from="${2:-src}"; [ "${1:-}" = "--from" ] || from=src
run() { "$BLENDER" -b "$@" 2>&1 | grep -E "^\[fp_|Error|Traceback|FAIL" || true; }
stages="src grip skin arms"; go=0
for st in $stages; do
  [ "$st" = "$from" ] && go=1
  [ $go -eq 1 ] || continue
  case $st in
    src)  run --factory-startup -P "$s/fp_src.py" -- --out "$w/fp_src.blend" ;;
    grip) run "$w/fp_src.blend" -P "$s/fp_grip.py" -- --out "$w/fp_grip.blend" ;;
    skin) run "$w/fp_grip.blend" -P "$s/fp_skin.py" -- --out "$w/fp_skin.blend" --tex "$out/textures" ;;
    arms) run "$w/fp_skin.blend" -P "$s/fp_arms.py" -- --out "$w/fp_arms.blend" --fbx "$out/SK_FPArms.fbx" ;;
  esac
done
[ -f "$out/SK_FPArms.fbx" ] || { echo "no FBX"; exit 1; }
cp "$out/SK_FPArms.fbx" "$here/unity/Assets/Art/Characters/SK_FPArms.fbx"
for t in A N MS; do cp "$out/textures/T_FPArms_$t.png" "$here/unity/Assets/Art/Characters/Textures/T_FPArms_$t.png"; done
echo "staged SK_FPArms.fbx and T_FPArms_A/_N/_MS in unity/Assets/Art/Characters"
