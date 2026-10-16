#!/usr/bin/env bash
# The Warden and the other night-shift teammates: CC0 base body -> uniform -> game meshes -> baked atlases -> rig + clips -> FBX.
#   scripts/warden_game.sh                       # the Warden, full build (about 10 minutes on an M-series Mac)
#   HL_CHAR=wardenF scripts/warden_game.sh       # the woman (SK_WardenF); HL_CHAR=wardenB: the older, heavier man
#   scripts/warden_game.sh --from anim           # resume from a stage: body | clothes | game | bake | anim | hair | mocap | renders
# hair: hair (and the Senior Warden's beard) as cards + a fading scalp shell, and the strand atlas (hair.py).
# mocap: the CMU motion-capture clips retargeted onto each Warden (mocap.py; takes from scripts/fetch_cmu.sh); the
#   renders then show the captured clips (warden_mocap.blend in the work folder, git-ignored).
# Outputs are STAGED in blender/warden/out/ (SK_<Tag>.fbx + .json, textures/T_<Tag>_*.png); copy them into
# unity/Assets/Art/Characters/ from the Unity side. Contact sheets go to reports/warden/.
# First-person arms (built from the Warden): blender/scripts/warden/fp_arms.py, see its docstring.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
B="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
export HL_CHAR="${HL_CHAR:-warden}"
case "$HL_CHAR" in
  warden)  tag=Warden;  w="$here/blender/warden" ;;
  wardenF) tag=WardenF; w="$here/blender/warden/f" ;;
  wardenB) tag=WardenB; w="$here/blender/warden/b" ;;
  *) echo "unknown HL_CHAR $HL_CHAR"; exit 2 ;;
esac
s="$here/blender/scripts/warden"; out="$here/blender/warden/out"; rep="$here/reports/warden"
from="${2:-body}"; [ "${1:-}" = "--from" ] || from="body"
mkdir -p "$out/textures" "$rep" "$w"
run() { "$B" -b "$@" 2>&1 | grep -E "^\[warden|Error|Traceback|line [0-9]+" || true; }
stages=(body clothes game bake anim hair mocap renders); go=0
lc="$(echo "$tag" | tr '[:upper:]' '[:lower:]')"
for st in "${stages[@]}"; do
  [ "$st" = "$from" ] && go=1; [ $go -eq 1 ] || continue
  case "$st" in
    body)    run --factory-startup -P "$s/body.py" -- --out "$w/warden_body.blend" ;;
    clothes) run "$w/warden_body.blend" -P "$s/clothes.py" -- --out "$w/warden_dressed.blend" ;;
    game)    run "$w/warden_dressed.blend" -P "$s/game_mesh.py" -- --out "$w/warden_game.blend"
             run "$w/warden_game.blend" -P "$s/materials.py" -- --out "$w/warden_game.blend" ;;
    bake)    run "$w/warden_game.blend" -P "$s/game_bake.py" -- --out "$w/warden_baked.blend" --tex "$out/textures" --size 1024 --samples 4 ;;
    anim)    run "$w/warden_baked.blend" -P "$s/animate.py" -- --out "$w/warden_final.blend" --fbx "$out/SK_$tag.fbx" ;;
    hair)    run "$w/warden_final.blend" -P "$s/hair.py" -- --tex "$out/textures" --fbx "$out/SK_$tag.fbx" ;;
    mocap)   "$here/scripts/fetch_cmu.sh" >/dev/null
             run "$w/warden_final.blend" -P "$s/mocap.py" -- --cmu "$here/blender/incoming/cmu" --fbx "$out/SK_$tag.fbx" --out "$w/warden_mocap.blend" ;;
    renders) run "$w/warden_final.blend" -P "$s/studio.py" -- --out "$rep/${lc}_studio.png" --face
             run "$w/warden_final.blend" -P "$s/studio.py" -- --out "$rep/${lc}_torchlit.png" --torch
             run "$w/warden_mocap.blend" -P "$s/studio.py" -- --out "$rep/${lc}_anim_side.png" --clips Warden_Idle,Warden_Walk,Warden_Jog,Warden_Run,Warden_Crouch,Warden_LookAround,Warden_Revive --frames 6 --samples 16
             run "$w/warden_mocap.blend" -P "$s/studio.py" -- --out "$rep/${lc}_anim_front.png" --clips Warden_Idle,Warden_WalkCareful,Warden_Walk,Warden_Run,Warden_CrouchFast,Warden_TurnL,Warden_Turn180R,Warden_Downed --frames 6 --view tq --samples 16 ;;
  esac
done
rm -f "$w"/*.blend1
