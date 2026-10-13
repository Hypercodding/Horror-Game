#!/usr/bin/env bash
# One command from a clean .blend to an imported Unity asset with LODs (research/27 Day 43).
#   scripts/asset_pipeline.sh blender/props/SM_Barrel.blend --class prop
#   scripts/asset_pipeline.sh <file.blend> --class prop --no-unity    # stop after export (Unity editor open, CI without licence)
# Steps: validate LOD0 -> make LODs -> validate all -> bake normal/AO (if *_high meshes) -> export FBX
#        -> contact sheet -> provenance line -> Unity import + LOD Group check.
# The source .blend is never modified: work happens on a copy in builds/assets/.
set -euo pipefail
here="$(cd "$(dirname "$0")/.." && pwd)"
BLENDER="${BLENDER:-/Applications/Blender.app/Contents/MacOS/Blender}"
src=""; cls=""; unity=1
while [ $# -gt 0 ]; do
  case "$1" in --class) cls="$2"; shift 2 ;; --no-unity) unity=0; shift ;; *) src="$1"; shift ;; esac
done
[ -f "$src" ] && [ -n "$cls" ] || { echo "usage: scripts/asset_pipeline.sh <file.blend> --class <class>" >&2; exit 2; }
[ -x "$BLENDER" ] || { echo "Blender not found at $BLENDER (set BLENDER=...)" >&2; exit 1; }

py="$here/tools/.venv/bin/python"
folder=$("$py" -c "import json,sys; print(json.load(open('$here/blender/config/asset_budgets.json'))['classes']['$cls']['unity_folder'])")
lods=$("$py" -c "import json; print(len(json.load(open('$here/blender/config/asset_budgets.json'))['classes']['$cls']['lod']))")
name="$(basename "$src" .blend)"
work="$here/builds/assets/$name.blend"
art="$here/unity/Assets/Art/$folder"
reports="$here/reports/assets"
mkdir -p "$(dirname "$work")" "$art" "$reports"
cp "$src" "$work"
s="$here/blender/scripts"
b() {
  local log c; log="$(mktemp)"
  if "$BLENDER" -b "$work" -P "$s/$1" -- "${@:2}" >"$log" 2>&1; then c=0; else c=$?; fi
  grep -E "^\[|PASS|FAIL|ERROR|warn|Traceback|Error" "$log" | grep -v "^HL_RESULT" || true
  rm -f "$log"; return $c
}

echo "1/7 validate LOD0";          b validate_asset.py --class "$cls" --allow-missing-lods --json "$reports/${name}_lod0.json"
echo "2/7 LODs";                   b make_lods.py --class "$cls" --save
echo "3/7 validate all LODs";      b validate_asset.py --class "$cls" --json "$reports/${name}.json"
echo "4/7 bake";                   b bake.py --class "$cls" --out "$art"
echo "5/7 export FBX";             b export_unity.py --out "$art/$name.fbx"
echo "6/7 contact sheet";          b contact_sheet.py --out "$reports/${name}_sheet.png"

# provenance: one line per shipped asset, from the hl_provenance tag the validator required
"$py" - "$reports/${name}.json" "$name" "Assets/Art/$folder/$name.fbx" "$here/provenance/assets.jsonl" <<'PY'
import json, sys, datetime
result, name, path, out = json.load(open(sys.argv[1])), sys.argv[2], sys.argv[3], sys.argv[4]
try:
    tag = json.loads(result["stats"]["provenance"])
except (KeyError, ValueError):
    tag = {"note": result["stats"].get("provenance", "")}
lines = open(out).read().splitlines() if __import__("os").path.exists(out) else []
if any(json.loads(l).get("asset") == name for l in lines if l.strip()):
    print(f"provenance: {name} already listed")
else:
    entry = {"asset": name, "path": path, "date": datetime.date.today().isoformat(), **tag}
    open(out, "a").write(json.dumps(entry) + "\n")
    print(f"provenance: added {name}")
PY

if [ $unity -eq 1 ]; then
  echo "7/7 Unity import"
  version="$(sed -n 's/^m_EditorVersion: //p' "$here/unity/ProjectSettings/ProjectVersion.txt")"
  "/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity" -batchmode -nographics -projectPath "$here/unity" \
    -executeMethod HollowLaws.EditorTools.ArtImport.ImportFromCommandLine -asset "Assets/Art/$folder/$name.fbx" -lods "$lods" \
    -logFile "$here/logs/art_import.log" || { grep "\[ArtImport\]\|Exception" "$here/logs/art_import.log"; exit 1; }
  grep "\[ArtImport\]" "$here/logs/art_import.log"
else
  echo "7/7 Unity import skipped (--no-unity)"
fi
echo "done: unity/Assets/Art/$folder/$name.fbx, reports/assets/${name}_sheet.png"
