#!/usr/bin/env bash
# The Warden (player character / AI teammates): CC0 base body -> uniform -> game meshes -> baked atlases -> rig + clips -> FBX.
#   scripts/warden_game.sh            # full build (about 10 minutes on an M-series Mac)
#   scripts/warden_game.sh --from bake  # resume from a stage: body | clothes | game | bake | anim | renders
# Outputs are STAGED in blender/warden/out/ (SK_Warden.fbx, textures/T_Warden_*.png); copy them into
# unity/Assets/Art/Characters/ from the Unity side. Contact sheets go to reports/warden/.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
B="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
s="$here/blender/scripts/warden"; w="$here/blender/warden"; out="$w/out"; rep="$here/reports/warden"
from="${2:-body}"; [ "${1:-}" = "--from" ] || from="body"
mkdir -p "$out/textures" "$rep"
run() { "$B" -b "$@" 2>&1 | grep -E "^\[warden|Error|Traceback|line [0-9]+" || true; }
stages=(body clothes game bake anim renders); go=0
for st in "${stages[@]}"; do
  [ "$st" = "$from" ] && go=1; [ $go -eq 1 ] || continue
  case "$st" in
    body)    run --factory-startup -P "$s/body.py" -- --out "$w/warden_body.blend" ;;
    clothes) run "$w/warden_body.blend" -P "$s/clothes.py" -- --out "$w/warden_dressed.blend" ;;
    game)    run "$w/warden_dressed.blend" -P "$s/game_mesh.py" -- --out "$w/warden_game.blend"
             run "$w/warden_game.blend" -P "$s/materials.py" -- --out "$w/warden_game.blend" ;;
    bake)    run "$w/warden_game.blend" -P "$s/game_bake.py" -- --out "$w/warden_baked.blend" --tex "$out/textures" --size 1024 --samples 4 ;;
    anim)    run "$w/warden_baked.blend" -P "$s/animate.py" -- --out "$w/warden_final.blend" --fbx "$out/SK_Warden.fbx" ;;
    renders) run "$w/warden_final.blend" -P "$s/studio.py" -- --out "$rep/studio.png" --face
             run "$w/warden_final.blend" -P "$s/studio.py" -- --out "$rep/studio_torch.png" --torch
             run "$w/warden_final.blend" -P "$s/studio.py" -- --out "$rep/anim_side.png" --clips Warden_Idle,Warden_Walk,Warden_Run,Warden_Crouch --frames 6 --samples 16
             run "$w/warden_final.blend" -P "$s/studio.py" -- --out "$rep/anim_front.png" --clips Warden_Walk,Warden_Run,Warden_Downed --frames 6 --view tq --samples 16 ;;
  esac
done
rm -f "$w"/*.blend1
