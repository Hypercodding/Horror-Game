#!/usr/bin/env bash
# Rebuilds the whole sanatorium kit from scripts: textures -> modules -> validate/LODs/export -> Unity import.
#   scripts/kit_pipeline.sh            # everything
#   Surfaces are CC0 photoscans now (tools/hl/scans.py); the procedural bake only runs with --procedural-bake.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
tex="$here/unity/Assets/Art/Environment/Textures"
if [ "${1:-}" = "--procedural-bake" ]; then
  "$BLENDER" -b --factory-startup -P "$here/blender/scripts/kit/bake_materials.py" -- --out "$tex" --size 1024 --only TileWall Plaster FloorTerrazzo | grep "^\[bake"
  "$BLENDER" -b --factory-startup -P "$here/blender/scripts/kit/bake_materials.py" -- --out "$tex" --size 512 --only Rust PaintedWood | grep "^\[bake"
fi
"$here/tools/.venv/bin/python" "$here/blender/scripts/kit/texture_provenance.py"
"$BLENDER" -b --factory-startup -P "$here/blender/scripts/kit/modules.py" -- --out "$here/blender/kit" | grep "^\[modules"
"$BLENDER" -b --factory-startup -P "$here/blender/scripts/kit/entity_standin.py" -- --out "$here/blender/kit" | grep "^\[entity"
# golden assets (research/27 Days 44-45): rebuilt from their scripts; add --bake to a script's line to re-bake its textures
for g in door bed lantern trim; do
  "$BLENDER" -b --factory-startup -P "$here/blender/scripts/kit/golden/$g.py" -- --out "$here/blender/kit" | grep -E "^\[(door|bed|lantern|trim)\]"
done
fail=0
for f in "$here"/blender/kit/*.blend; do
  name="$(basename "$f" .blend)"
  cls="$("$here/tools/.venv/bin/python" -c "import json; print(json.load(open('$here/blender/kit/classes.json'))['$name'])")"
  if "$here/scripts/asset_pipeline.sh" "$f" --class "$cls" --no-unity > "$here/logs/kit_$name.log" 2>&1; then
    echo "ok   $name ($cls)"
  else
    echo "FAIL $name ($cls): see logs/kit_$name.log"; fail=1
  fi
done
exit $fail
