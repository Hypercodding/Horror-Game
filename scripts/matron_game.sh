#!/usr/bin/env bash
# The Matron, hero -> game asset: real-time meshes, hair cards, baked textures, animations, FBX for Unity.
#   scripts/matron_game.sh
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
B="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
s="$here/blender/scripts/matron"; m="$here/blender/matron"; tex="$here/unity/Assets/Art/Monsters/Textures"
run() { "$B" -b "$@" 2>&1 | grep -E "^\[matron|Error|Traceback|line [0-9]+" || true; }
run "$m/matron_final.blend" -P "$s/game_mesh.py" -- --out "$m/matron_game.blend"
run "$m/matron_game.blend" -P "$s/hair_cards.py" -- --out "$m/matron_game.blend" --tex "$tex"
run "$m/matron_game.blend" -P "$s/game_bake.py" -- --out "$m/matron_game.blend" --tex "$tex" --size 2048 --samples 8
run "$m/matron_game.blend" -P "$s/gown_details.py" -- --tex "$tex"     # apron, straps, belt, grime (by body position)
[ -f "$s/animate.py" ] && run "$m/matron_game.blend" -P "$s/animate.py" -- --out "$m/matron_game.blend" --fbx "$here/unity/Assets/Art/Monsters/SK_Matron.fbx"
rm -f "$m"/*.blend1
