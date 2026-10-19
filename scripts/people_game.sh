#!/usr/bin/env bash
# Tomorrow's Files people: data/people/<id>.yaml -> CC0 base body + morphs -> period clothes -> game meshes -> baked
# atlases -> LODs + face blend shapes -> hair cards -> motion-capture clips -> SK_<Tag>.fbx (blender/scripts/people).
#   scripts/people_game.sh irene_vale                  # the whole build, one Blender run per stage
#   scripts/people_game.sh irene_vale --from bake      # resume: spec body garments game bake_body bake_outfit anim hair mocap renders
#   scripts/people_game.sh irene_vale --only hair
# Each stage is its own Blender run (a few minutes each), and waits while Unity runs (one heavy app at a time on this
# Mac). Outputs are STAGED in blender/people/out/ (SK_<Tag>.fbx + .json, textures/T_<Tag>_*.png); PeopleSetup copies
# them into unity/Assets/Art/Characters/People/. Contact sheets go to reports/people/.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
B="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
py="$here/tools/.venv/bin/python"
id="${1:?usage: people_game.sh <data/people id> [--from stage | --only stage]}"
src="$here/data/people/$id.yaml"
[ -f "$src" ] || { echo "no $src"; exit 2; }
spec="$("$py" "$here/blender/scripts/people/make_spec.py" "$src")"
w="$(dirname "$spec")"
tag="$("$py" -c "import json,sys;print(json.load(open(sys.argv[1]))['char']['tag'])" "$spec")"
export HL_CHAR="person.$(echo "$tag" | tr '[:upper:]' '[:lower:]')" HL_PERSON_SPEC="$spec"
s="$here/blender/scripts/people"; out="$here/blender/people/out"; rep="$here/reports/people"
mkdir -p "$out/textures" "$rep"
from="spec"; only=""
[ "${2:-}" = "--from" ] && from="$3"
[ "${2:-}" = "--only" ] && { from="$3"; only="$3"; }
wait_unity() {
  local n=0
  while pgrep -x Unity >/dev/null || pgrep -x Blender >/dev/null; do
    [ $n -eq 0 ] && echo "[people] waiting for Unity / another Blender to finish (one heavy app at a time)"
    n=$((n + 1)); sleep 20
  done
}
# a Python error in a stage stops the build (Blender exits 0 on a script error unless told; the grep used to hide it:
# round 4's Leonard ran every later stage on a broken mesh)
run() {
  wait_unity
  set +e
  "$B" -b --python-exit-code 1 "$@" 2>&1 | grep -E "^\[people|^\[warden|Error|Traceback|line [0-9]+|Exception"
  local rc=${PIPESTATUS[0]}
  set -e
  [ "$rc" -eq 0 ] || { echo "[people] STOP: Blender failed (exit $rc) in: $*" >&2; exit "$rc"; }
}
stages=(spec body garments game bake_body bake_outfit anim hair mocap renders); go=0
for st in "${stages[@]}"; do
  [ "$st" = "$from" ] && go=1; [ $go -eq 1 ] || continue
  echo "[people] $tag: $st ($(date +%H:%M:%S))"
  case "$st" in
    spec)        ;;
    body)        run --factory-startup -P "$s/body.py" -- --out "$w/person_body.blend" ;;
    garments)    run "$w/person_body.blend" -P "$s/garments.py" -- --out "$w/person_dressed.blend" ;;
    game)        run "$w/person_dressed.blend" -P "$s/game_mesh.py" -- --out "$w/person_game.blend"
                 run "$w/person_game.blend" -P "$s/materials.py" -- --out "$w/person_game.blend" ;;
    bake_body)   run "$w/person_game.blend" -P "$s/game_bake.py" -- --out "$w/person_game.blend" --tex "$out/textures" --part body --size 2048 --samples 4 ;;
    bake_outfit) run "$w/person_game.blend" -P "$s/game_bake.py" -- --out "$w/person_baked.blend" --tex "$out/textures" --part outfit --size 1024 --samples 4 ;;
    anim)        run "$w/person_baked.blend" -P "$s/animate.py" -- --out "$w/person_final.blend" --fbx "$out/SK_$tag.fbx" ;;
    hair)        run "$w/person_final.blend" -P "$s/hair.py" -- --tex "$out/textures" --fbx "$out/SK_$tag.fbx" ;;
    mocap)       "$here/scripts/fetch_cmu.sh" >/dev/null
                 run "$w/person_final.blend" -P "$s/mocap.py" -- --cmu "$here/blender/incoming/cmu" --fbx "$out/SK_$tag.fbx" --out "$w/person_mocap.blend" ;;
    renders)     lc="$(echo "$tag" | tr '[:upper:]' '[:lower:]')"
                 run "$w/person_mocap.blend" -P "$s/studio.py" -- --out "$rep/${lc}_studio.png" --face --samples 24
                 run "$w/person_mocap.blend" -P "$s/studio.py" -- --out "$rep/${lc}_faces.png" --expressions --samples 24 ;;
  esac
  [ -n "$only" ] && break
done
rm -f "$w"/*.blend1
