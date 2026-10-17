#!/usr/bin/env bash
# Poly Haven CC0 furniture and clutter for Harrow Court's flats (Tomorrow's Files; owner 2026-10-17: the scripted
# 1970s set looks "very fake", free assets only). Same pipeline as scripts/props_pipeline.sh, into the Harrow folders:
#   blender/scripts/props/import_polyhaven.py --class harrow_prop --tex-out .../Harrow/Props --manifest .../ph_props.json
#   -> blender/props/<Name>.blend -> scripts/asset_pipeline.sh --no-unity (validate, LODs, FBX into Harrow/Models)
#   -> sha256 on the FBX provenance line.
#   scripts/harrow_ph_props.sh                 # fetch what is missing, then every prop
#   scripts/harrow_ph_props.sh SM_PhSofa       # one prop
# Downloads: vendor_downloads/polyhaven/<id>/ (git-ignored), glTF 2k + _files.json + _info.json from api.polyhaven.com.
# Materials: HarrowArt.ScannedSets reads the manifest (editor). Placement: HarrowProps (Dress, Clutter).
# Only one Blender at a time (the script runs them one after another).
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
py="$here/tools/.venv/bin/python"
TEX="unity/Assets/Art/Environment/Harrow/Props"
MANIFEST="$TEX/ph_props.json"
mkdir -p "$here/logs"

# name | poly haven id | max texture px | LOD0 triangles | object filter (regex, - = all) | resize (s or 'sx sy sz', - = none)
#      | drop material faces (regex, - = none) | turn (degrees about the vertical, - = none) | placement | description
PROPS=$(cat <<'EOF'
SM_PhSofa|sofa_02|2048|6000|-|-|-|-|floor|Buttoned black leather Chesterfield two-seat sofa
SM_PhArmchair|modern_arm_chair_01|2048|6000|-|-|-|-|floor|Danish-style wooden-framed armchair with black leather cushions
SM_PhSideboard|modern_wooden_cabinet|2048|6000|-|0.72 0.9 1|-|-|floor|Low teak sideboard with slatted doors, resized from 2.44 m to 1.76 m long
SM_PhChest|vintage_wooden_drawer_01|2048|5000|-|0.47|-|-|floor|Low six-drawer wooden chest with brass cup handles, resized from 1.7 m to 0.8 m
SM_PhTV|Television_01|1024|1900|-|-|-|-|surface|Wood-cased portable colour television with a dial tuner
SM_PhCoffeeTable|small_wooden_table_01|1024|3000|-|-|-|-|floor|Plain low wooden table with a stretcher (the coffee table of the living room)
SM_PhPicture|fancy_picture_frame_01|1024|940|-|-|-|-|wall|Gilt-framed landscape painting (a reproduction over the sofa); back at +Z
SM_PhCushion|throw_pillows_01|1024|1500|pillow01$|-|-|-|surface|One chevron-pattern throw cushion in orange, brown and cream
SM_PhBooks|book_encyclopedia_set_01|1024|2500|-|-|-|-|surface|A row of twelve leather-bound encyclopedia volumes
SM_PhElephant|carved_wooden_elephant|512|900|-|-|-|-|surface|Small carved wooden elephant ornament
SM_PhVase|antique_ceramic_vase_01|1024|1600|-|-|-|-|surface|Blue-and-white ceramic vase
SM_PhVaseWhite|ceramic_vase_04|512|2000|-|-|-|-|surface|White glazed ceramic jug vase
SM_PhJug|jug_01|1024|1200|-|-|-|-|surface|White china jug with painted tulips
SM_PhBowl|wooden_bowl_02|512|900|-|1.9|-|-|surface|Turned wooden bowl, resized to a 25 cm fruit bowl
SM_PhApple|food_apple_01|512|1000|-|-|-|-|surface|A red apple
SM_PhBoard|wooden_cutting_board|1024|700|-|-|-|-|surface|Worn wooden chopping board
SM_PhCigarettes|cigarette_pack|512|500|-|-|-|-|surface|Opened packet of cigarettes
SM_PhLighter|vintage_lighter|512|500|-|-|alpha|-|surface|Worn petrol lighter, lid open
SM_PhAlarmClock|alarm_clock_01|1024|3000|-|-|Glass|-|surface|Twin-bell wind-up alarm clock with a glass face
SM_PhPhotoFrame|standing_picture_frame_01|512|700|-|-|glass|180|surface|Standing black photo frame with a black-and-white photograph
SM_PhCandlestick|wooden_candlestick|512|2000|-|-|-|-|surface|Turned wooden candlestick with a used candle
SM_PhBasket|wicker_basket_01|1024|2800|-|-|-|-|surface|Shallow woven wicker basket
SM_PhMousetrap|mousetrap|512|600|-|-|-|-|floor|Wooden spring mousetrap
SM_PhStepladder|wooden_ladder_02|1024|3000|-|-|-|-|floor|Old wooden folding step-ladder (1B under renovation, round 3)
SM_PhStool|painted_wooden_stool|1024|700|-|-|-|-|floor|Small worn painted wooden stool (Mrs Rook stands on it at her peephole, round 3)
EOF
)

# fetch: glTF 2k and the API's _files/_info, for every id not on disk yet
ids=$(printf '%s\n' "$PROPS" | cut -d'|' -f2 | sort -u)
"$py" - "$here/vendor_downloads/polyhaven" $ids <<'PY'
import json, subprocess, sys
from pathlib import Path
root = Path(sys.argv[1])
def get(url):
    return subprocess.run(["curl", "-sSfL", url], capture_output=True, check=True).stdout
for aid in sys.argv[2:]:
    d = root / aid
    if (d / f"{aid}_2k.gltf").exists():
        continue
    d.mkdir(parents=True, exist_ok=True)
    files, info = json.loads(get(f"https://api.polyhaven.com/files/{aid}")), json.loads(get(f"https://api.polyhaven.com/info/{aid}"))
    (d / "_files.json").write_text(json.dumps(files))
    (d / "_info.json").write_text(json.dumps(info))
    e = files["gltf"]["2k"]["gltf"]
    for rel, url in [(f"{aid}_2k.gltf", e["url"])] + [(k, v["url"]) for k, v in e["include"].items()]:
        (d / rel).parent.mkdir(parents=True, exist_ok=True)
        (d / rel).write_bytes(get(url))
    print(f"fetched {aid}")
PY

fail=0
while IFS='|' read -r name id tex tris sel scale drop turn place desc; do
  [ -z "$name" ] && continue
  [ $# -gt 0 ] && [[ " $* " != *" $name "* ]] && continue
  while pgrep -x Blender >/dev/null; do sleep 5; done        # never two Blenders
  log="$here/logs/props_$name.log"
  args=(--id "$id" --name "$name" --class harrow_prop --max-tex "$tex" --target-tris "$tris" --placement "$place"
        --desc "$desc" --tex-out "$TEX" --manifest "$MANIFEST")
  [ "$sel" != "-" ] && args+=(--select "$sel")
  [ "$scale" != "-" ] && args+=(--scale "$scale")
  [ "$drop" != "-" ] && args+=(--drop-mat "$drop")
  [ "$turn" != "-" ] && args+=(--turn "$turn")
  "$py" - "$here/provenance/assets.jsonl" "$name" <<'PY'
import json, sys
p, name = sys.argv[1], sys.argv[2]
lines = [l for l in open(p).read().splitlines() if l.strip()]
open(p, "w").write("".join(l + "\n" for l in lines if json.loads(l).get("asset") != name))
PY
  rm -f "$here/reports/assets/${name}"*.json
  if "$BLENDER" -b --factory-startup -P "$here/blender/scripts/props/import_polyhaven.py" -- "${args[@]}" > "$log" 2>&1 \
     && "$here/scripts/asset_pipeline.sh" "$here/blender/props/$name.blend" --class harrow_prop --no-unity >> "$log" 2>&1; then
    "$py" - "$here/provenance/assets.jsonl" "$name" "$here/unity/Assets/Art/Environment/Harrow/Models/$name.fbx" <<'PY'
import hashlib, json, sys
p, name, fbx = sys.argv[1:]
lines = [json.loads(l) for l in open(p).read().splitlines() if l.strip()]
for l in lines:
    if l.get("asset") == name:
        l["sha256"] = hashlib.sha256(open(fbx, "rb").read()).hexdigest()
open(p, "w").write("".join(json.dumps(l) + "\n" for l in lines))
PY
    echo "ok   $name: $(grep -h '^\[import_polyhaven\]' "$log" | sed 's/.*<- //')"
  else
    echo "FAIL $name: see logs/props_$name.log"; grep -E "ERROR|Traceback|Error|FAIL" "$log" | head -5 || true; fail=1
  fi
done <<< "$PROPS"
exit $fail
